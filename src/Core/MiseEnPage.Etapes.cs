using System;
using System.Collections.Generic;
using System.Linq;

namespace CalageMeubles.Core
{
    /// <summary>
    /// Feuilles des étapes : une carte par étape, en colonnes. Chaque carte a son numéro dans une bulle, son titre, une case
    /// à cocher, une vignette 3D de la palette après l'étape (ce que l'on pose en traits épais) et ses consignes.
    /// </summary>
    public static partial class MiseEnPage
    {
        private const double LargeurCarteMin = 120, EcartCartes = 8, TailleVignette = 36;

        /// <summary>
        /// Plusieurs dispositions sont essayées (colonnes égales, ou une colonne pleine hauteur à gauche du cartouche et les autres
        /// au-dessus) ; celle qui demande le moins de feuilles est gardée, à égalité celle aux colonnes les plus larges.
        /// </summary>
        private static List<FeuillePlan> EtapesDePreparation(DossierPreparation d, double W, double H)
        {
            List<PiecePlan> pieces = d.Contenu != null ? CalculEclate.Pieces(d.Contenu, d.Modele, d.Palette, d.ReglagesCornieres) : new List<PiecePlan>();
            return DisposerCartes(d.Titre, d.Etapes, W, H, () =>
            {
                HashSet<string> dejaPosees = new HashSet<string>();
                return new VignettesEtapes
                {
                    Dessiner = (e, x0, yHaut, taille) => VignetteEtape(d, e, pieces, dejaPosees, x0, yHaut, taille),
                    Apres = e =>
                    {
                        foreach (KeyValuePair<PieceNomenclature, int> p in e.Posees)
                            dejaPosees.Add(Cle(p.Key, p.Value));
                    }
                };
            });
        }

        /// <summary>Vignette d'une étape (coin haut gauche, côté du carré) et ce qui suit la pose d'une étape ; une instance par essai de disposition.</summary>
        private class VignettesEtapes
        {
            public Func<EtapePreparation, double, double, double, DessinPlan> Dessiner;
            public Action<EtapePreparation> Apres;
        }

        /// <summary>Cartes des étapes disposées en colonnes, sur le moins de feuilles possible.</summary>
        /// <param name="fabrique">Vignettes, neuves pour chaque disposition essayée.</param>
        private static List<FeuillePlan> DisposerCartes(string titre, IList<EtapePreparation> etapes, double W, double H, Func<VignettesEtapes> fabrique)
        {
            double zone = W - MargeGauche - MargeDroite;
            double xCartouche = W - CartoucheLargeur - 2, hautCartouche = MargeBas + CartoucheHauteur + 6;

            List<List<double[]>> dispositions = new List<List<double[]>>();
            for (int n = 1; n <= 4; n++)
            {
                double l = (zone - (n - 1) * EcartCartes) / n;
                if (l >= 75)
                    dispositions.Add(Enumerable.Range(0, n).Select(k => new[] { MargeGauche + k * (l + EcartCartes), l }).ToList());
            }
            double gauche = xCartouche - 4 - MargeGauche, reste = W - MargeDroite - (xCartouche - 4 + EcartCartes);
            if (gauche >= 65)
                for (int n = 1; n <= 3; n++)
                {
                    double l = (reste - (n - 1) * EcartCartes) / n;
                    if (l >= 75)
                        dispositions.Add(new[] { new[] { MargeGauche, gauche } }
                            .Concat(Enumerable.Range(0, n).Select(k => new[] { xCartouche - 4 + EcartCartes + k * (l + EcartCartes), l })).ToList());
                }

            // Texte normal d'abord ; le texte compact (2,5 mm) n'est gardé que s'il fait gagner une feuille.
            List<FeuillePlan> meilleure = null;
            double largeurMeilleure = 0;
            foreach (bool compact in new[] { false, true })
                foreach (List<double[]> colonnes in dispositions)
                {
                    List<FeuillePlan> feuilles = DisposerEtapes(titre, etapes, W, H, colonnes, xCartouche, hautCartouche, compact, fabrique());
                    double largeurMin = colonnes.Min(c => c[1]);
                    if (meilleure == null || feuilles.Count < meilleure.Count || (!compact && feuilles.Count == meilleure.Count && largeurMin > largeurMeilleure + 1e-6))
                    {
                        meilleure = feuilles;
                        largeurMeilleure = largeurMin;
                    }
                }
            return meilleure;
        }

        /// <param name="colonnes">{x, largeur} de chaque colonne ; une colonne qui passe au-dessus du cartouche s'arrête au-dessus de lui.</param>
        private static List<FeuillePlan> DisposerEtapes(string titre, IList<EtapePreparation> etapes, double W, double H, List<double[]> colonnes,
            double xCartouche, double hautCartouche, bool compact, VignettesEtapes vignettes)
        {
            List<FeuillePlan> feuilles = new List<FeuillePlan>();
            FeuillePlan f = null;
            int col = 0;
            double y = 0, haut = 0;
            foreach (EtapePreparation e in etapes)
            {
                Dictionary<int, DessinPlan> cartes = new Dictionary<int, DessinPlan>();
                Dictionary<int, double> hauteurs = new Dictionary<int, double>();
                while (true)
                {
                    if (f == null)
                    {
                        f = new FeuillePlan(feuilles.Count == 0 ? Langue.T("Étapes") : Langue.T("Étapes (suite)"));
                        haut = TitreFeuille(f.Dessin, titre, feuilles.Count == 0
                            ? Langue.T("Étapes de préparation — sur chaque vignette, en traits épais : ce que l'on pose à l'étape")
                            : Langue.T("Étapes de préparation (suite)"), W, H);
                        feuilles.Add(f);
                        col = 0;
                        y = haut;
                    }
                    double x = colonnes[col][0], lc = colonnes[col][1];
                    // La carte dépend de la largeur de la colonne : une par largeur.
                    int cle = (int)Math.Round(lc * 10);
                    if (!cartes.ContainsKey(cle))
                    {
                        double h;
                        cartes[cle] = CarteEtape(e, vignettes, lc, compact, out h);
                        hauteurs[cle] = h;
                    }
                    double bas = x + lc > xCartouche ? hautCartouche : MargeBas + 2;
                    bool neuve = y >= haut - 1e-9;
                    if (y - hauteurs[cle] >= bas || (neuve && col == 0))
                    {
                        f.Dessin.Ajouter(cartes[cle].Decaler(x, y));
                        y -= hauteurs[cle] + 4;
                        break;
                    }
                    col++;
                    y = haut;
                    if (col >= colonnes.Count)
                        f = null;
                }
                vignettes.Apres(e);
            }
            return feuilles;
        }
        private static string Cle(PieceNomenclature type, int indice)
        {
            return (int)type + ":" + indice;
        }

        /// <summary>
        /// Carte d'une étape, coin haut gauche en (0, 0), de largeur « largeur » ; « hauteur » : sa hauteur. À gauche, une marge
        /// avec le numéro dans sa bulle et la case à cocher ; puis le titre et les consignes ; la vignette en haut à droite,
        /// ou sous le titre si la carte est étroite.
        /// </summary>
        private static DessinPlan CarteEtape(EtapePreparation e, VignettesEtapes vignettes, double largeur, bool compact, out double hauteur)
        {
            DessinPlan c = new DessinPlan();
            string numero = e.Numero.ToString(Fr);
            c.Cercle(5.5, -5.5, 3.5);
            c.Texte(5.5, -5.5, numero, numero.Length > 2 ? 2.2 : numero.Length == 2 ? 3 : 3.5, Alignement.Centre, true);
            c.Rectangle(3.5, -15.5, 7.5, -11.5);

            double taille = compact ? 24 : Math.Max(28, Math.Min(TailleVignette, largeur * 0.3));
            double ht = compact ? 2.5 : TexteCourant, pas = compact ? 3.9 : 4.4;
            const double xt = 11;
            bool aCote = largeur - xt - taille - 5 >= (compact ? 50 : 58);
            DessinPlan vignette = new DessinPlan();
            if (e.Vignette && aCote)
                vignette = vignettes.Dessiner(e, largeur - taille - 2, -2, taille);
            bool cote = vignette.Traits.Count + vignette.TraitsEpais.Count > 0;
            double lt = cote ? largeur - xt - taille - 5 : largeur - xt - 3;

            List<string> titre = Envelopper(e.Titre, lt, TexteSousTitre);
            for (int i = 0; i < titre.Count; i++)
                c.Texte(xt, -5.5 - i * 5.2, titre[i], TexteSousTitre, Alignement.Gauche, true);
            double y = -(5.5 + (titre.Count - 1) * 5.2 + 4.5);
            if (e.Vignette && !aCote)
            {
                vignette = vignettes.Dessiner(e, xt + (lt - taille) / 2, y, taille);
                if (vignette.Traits.Count + vignette.TraitsEpais.Count > 0)
                    y -= taille + 1;
            }
            c.Ajouter(vignette);
            foreach (string consigne in e.Consignes)
            {
                List<string> lignes = Envelopper(consigne, lt - 3.5, ht);
                for (int k = 0; k < lignes.Count; k++)
                {
                    c.Texte(xt + (k == 0 ? 0 : 3.5), y - 2, (k == 0 ? "– " : "") + lignes[k], ht);
                    y -= pas;
                }
            }
            hauteur = Math.Max(Math.Max(-y + 2, 18), cote ? taille + 4 : 0);
            c.Rectangle(0, 0, largeur, -hauteur);
            return c;
        }

        /// <summary>
        /// Vignette 3D (isométrique) de la palette après l'étape, dans le carré de côté « taille » dont le coin haut gauche est
        /// en (x0, yHaut) : les pièces déjà posées en traits fins, celles de l'étape en traits épais. Toutes les vignettes ont
        /// le cadrage de la palette pleine, sauf celles qui ne montrent que les pièces de l'étape. Le film est transparent.
        /// </summary>
        private static DessinPlan VignetteEtape(DossierPreparation d, EtapePreparation e, List<PiecePlan> pieces, HashSet<string> dejaPosees,
            double x0, double yHaut, double taille)
        {
            HashSet<string> etape = new HashSet<string>(e.Posees.Select(p => Cle(p.Key, p.Value)));
            List<PiecePlan> vues = pieces.Where(p => etape.Contains(Cle(p.Type, p.Indice)) || (!e.Seules && dejaPosees.Contains(Cle(p.Type, p.Indice)))).ToList();
            if (vues.Count == 0)
                return new DessinPlan();
            double[] b = e.Seules || d.HorsTout == null ? CalculEclate.HorsTout(vues) : d.HorsTout;
            double u0 = double.MaxValue, u1 = double.MinValue, w0 = double.MaxValue, w1 = double.MinValue;
            for (int i = 0; i < 8; i++)
            {
                double[] q = Projeter(VueStandard.Isometrique, b[(i & 1) == 0 ? 0 : 1], b[(i & 2) == 0 ? 2 : 3], b[(i & 4) == 0 ? 4 : 5]);
                u0 = Math.Min(u0, q[0]); u1 = Math.Max(u1, q[0]);
                w0 = Math.Min(w0, q[1]); w1 = Math.Max(w1, q[1]);
            }
            double k = Math.Max((u1 - u0) / (taille - 2), (w1 - w0) / (taille - 2));
            double cx = x0 + taille / 2, cy = yHaut - taille / 2;
            Func<double, double, double, double[]> versFeuille = (x, y, z) =>
            {
                double[] q = Projeter(VueStandard.Isometrique, x, y, z);
                return new[] { cx + (q[0] - (u0 + u1) / 2) / k, cy + (q[1] - (w0 + w1) / 2) / k };
            };
            return AretesVues(vues.Select(p => p.Boite).ToList(), vues.Select(p => etape.Contains(Cle(p.Type, p.Indice))).ToList(), versFeuille,
                vues.Select(p => p.Type != PieceNomenclature.Film).ToList());
        }
    }
}
