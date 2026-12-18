using System;
using System.Collections.Generic;
using System.Linq;

namespace CalageMeubles.Core
{
    /// <summary>Feuille « Étiquettes » de la mise en plan (palette et kit) : les étiquettes telles qu'imprimées, et leur place sur le colis.</summary>
    public static partial class MiseEnPage
    {
        private const double LargeurSchemaEtiquettes = 130;

        /// <summary>
        /// Les étiquettes du colis dessinées à l'échelle 1:1 (1:2 ou 1:5 si la place manque), et à droite les faces
        /// étiquetées, chacune vue de face, avec la place de chaque étiquette.
        /// </summary>
        public static FeuillePlan FeuilleEtiquettes(EtiquettesColis e, string titre, double W, double H, string sousTitre = null)
        {
            FeuillePlan f = new FeuillePlan(Langue.T("Étiquettes"));
            double haut = TitreFeuille(f.Dessin, titre, sousTitre ?? Langue.T("Étiquettes à coller sur le colis, et leur place"), W, H);
            double hautCartouche = MargeBas + CartoucheHauteur + 6;
            double xSchema = W - MargeDroite - LargeurSchemaEtiquettes;

            // Étiquettes, côte à côte en haut à gauche.
            List<EtiquettePlan> plans = e.Poses.Select(p => p.Nature).Distinct().OrderBy(n => n).Select(n => e.Plan(n)).ToList();
            double ecart = 15, largeurZone = xSchema - 12 - MargeGauche;
            double basZone = xSchema - 12 > W - CartoucheLargeur ? hautCartouche : MargeBas;
            double hauteurZone = haut - 4 - basZone - 10;
            int k = 1;
            foreach (int essai in new[] { 1, 2, 3, 4, 5, 10 })
            {
                k = essai;
                if (plans.Sum(p => p.Largeur) / essai + (plans.Count - 1) * ecart <= largeurZone && plans.Max(p => p.Hauteur) / essai <= hauteurZone)
                    break;
            }
            double x = MargeGauche, yHaut = haut - 4;
            foreach (EtiquettePlan p in plans)
            {
                double y0 = yHaut - p.Hauteur / k;
                f.Dessin.Ajouter(Reduire(p, k, x, y0));
                TextePlan legende = f.Dessin.Texte(x + p.Largeur / k / 2, y0 - 5, p.Nom + (k > 1 ? string.Format(" — 1:{0}", k) : Langue.T(" — taille réelle")), TexteCourant, Alignement.Centre, true);
                legende.X = Math.Max(MargeGauche + legende.Largeur / 2, legende.X);
                x += p.Largeur / k + ecart;
            }

            // Faces étiquetées, vues de face, à droite des étiquettes : une ou deux colonnes, à la plus grande échelle qui tient.
            double[] b = e.Boite;
            double xs = Math.Min(xSchema, x - ecart + 12), ls = W - MargeDroite - xs;
            List<FaceEtiquette> vues = e.Faces;
            double hautSchema = haut - 10, dispo = hautSchema - (hautCartouche + 26);
            int ech = Echelles[Echelles.Length - 1], colonnes = 1;
            foreach (int cols in new[] { 1, 2 })
            {
                if (cols > vues.Count)
                    break;
                int rangs = (vues.Count + cols - 1) / cols;
                foreach (int essai in Echelles)
                {
                    double uMax = vues.Max(v => CalculEtiquettes.TailleFace(v, b)[0]) / essai, vMax = vues.Max(v => CalculEtiquettes.TailleFace(v, b)[1]) / essai;
                    if (cols * uMax + (cols - 1) * 10 <= ls && rangs * (vMax + 9) <= dispo)
                    {
                        if (essai < ech)
                        {
                            ech = essai;
                            colonnes = cols;
                        }
                        break;
                    }
                }
            }
            double largeurCase = vues.Max(v => CalculEtiquettes.TailleFace(v, b)[0]) / ech, hauteurCase = vues.Max(v => CalculEtiquettes.TailleFace(v, b)[1]) / ech + 9;
            double x0 = xs + (ls - (colonnes * largeurCase + (colonnes - 1) * 10)) / 2;
            f.Dessin.Texte(xs + ls / 2, hautSchema + 4, string.Format(Langue.T("Place des étiquettes, faces vues de face 1:{0}"), ech), TexteCourant, Alignement.Centre, true);
            double bas = hautSchema;
            Dictionary<FaceEtiquette, double[]> origines = new Dictionary<FaceEtiquette, double[]>();
            for (int i = 0; i < vues.Count; i++)
            {
                double[] taille = CalculEtiquettes.TailleFace(vues[i], b);
                double u = taille[0] / ech, v = taille[1] / ech;
                double cx = x0 + (i % colonnes) * (largeurCase + 10) + largeurCase / 2, haute = hautSchema - (i / colonnes) * hauteurCase;
                double ox = cx - u / 2, oy = haute - 6 - v;
                f.Dessin.Texte(cx, haute - 2.5, Langue.T("Face ") + CalculEtiquettes.NomFace(vues[i]), TexteTableau, Alignement.Centre, true);
                f.Dessin.Rectangle(ox, oy, ox + u, oy + v, true);
                origines[vues[i]] = new[] { ox, oy };
                bas = Math.Min(bas, oy);
            }
            foreach (PoseEtiquette p in e.Poses)
            {
                double[] r = SurFace(p, b);
                double[] o = origines[p.Face];
                double u0 = o[0] + r[0] / ech, v0 = o[1] + r[1] / ech, u1 = o[0] + r[2] / ech, v1 = o[1] + r[3] / ech;
                f.Dessin.Rectangle(u0, v0, u1, v1, true);
                double cote = Math.Min(u1 - u0, v1 - v0);
                if (cote >= 4)
                    // Repère au centre de l'étiquette.
                    f.Dessin.Texte((u0 + u1) / 2, (v0 + v1) / 2, p.Repere, Math.Min(3.5, cote * 0.55), Alignement.Centre, true);
                else
                {
                    // Étiquette trop petite à cette échelle : hachurée, repère au-dessus.
                    Hachurer(f.Dessin, u0, v0, u1, v1, Math.Max(0.8, cote / 3));
                    f.Dessin.Texte((u0 + u1) / 2, v1 + 2, p.Repere, 1.8, Alignement.Centre, true);
                }
            }
            // Légende et consigne, sous les faces.
            double yt = bas - 7;
            List<string> lignes = new List<string> { CalculEtiquettes.Legende(e), e.Resume(), Langue.T("Coller les étiquettes à plat, flèches « HAUT » vers le haut, sans les recouvrir par le film ni par un feuillard.") };
            foreach (string l in lignes.Where(l => !string.IsNullOrWhiteSpace(l)))
                foreach (string morceau in Envelopper(l, ls, TexteTableau))
                {
                    if (yt < hautCartouche + 2)
                        break;
                    f.Dessin.Texte(xs, yt, morceau, TexteTableau);
                    yt -= TexteTableau * 1.5;
                }            return f;
        }

        /// <summary>Rectangle {u0, v0, u1, v1} d'une étiquette posée, dans le repère de sa face vue en face (inverse de PlaqueSurFace).</summary>
        public static double[] SurFace(PoseEtiquette p, double[] b)
        {
            double[] q = p.Boite;
            switch (p.Face)
            {
                case FaceEtiquette.Arriere: return new[] { b[1] - q[1], q[2] - b[2], b[1] - q[0], q[3] - b[2] };
                case FaceEtiquette.Gauche: return new[] { q[4] - b[4], q[2] - b[2], q[5] - b[4], q[3] - b[2] };
                case FaceEtiquette.Droite: return new[] { b[5] - q[5], q[2] - b[2], b[5] - q[4], q[3] - b[2] };
                case FaceEtiquette.Dessus: return new[] { q[0] - b[0], b[5] - q[5], q[1] - b[0], b[5] - q[4] };
                default: return new[] { q[0] - b[0], q[2] - b[2], q[1] - b[0], q[3] - b[2] };
            }
        }

        /// <summary>Dessin d'une étiquette réduit à 1:k, coin bas gauche en (dx, dy) ; les surfaces pleines deviennent des contours.</summary>
        public static DessinPlan Reduire(EtiquettePlan e, double k, double dx, double dy)
        {
            DessinPlan d = new DessinPlan();
            DessinPlan s = e.Dessin;
            d.Traits.AddRange(s.Traits.Select(t => new[] { dx + t[0] / k, dy + t[1] / k, dx + t[2] / k, dy + t[3] / k }));
            d.TraitsEpais.AddRange(s.TraitsEpais.Select(t => new[] { dx + t[0] / k, dy + t[1] / k, dx + t[2] / k, dy + t[3] / k }));
            d.Cercles.AddRange(s.Cercles.Select(c => new[] { dx + c[0] / k, dy + c[1] / k, c[2] / k }));
            foreach (double[] p in e.Pleins.Concat(e.Blancs))
                for (int i = 0; i + 1 < p.Length; i += 2)
                {
                    int j = (i + 2) % p.Length;
                    d.Trait(dx + p[i] / k, dy + p[i + 1] / k, dx + p[j] / k, dy + p[j + 1] / k);
                }
            foreach (TextePlan t in s.Textes)
            {
                TextePlan c = d.Texte(dx + t.X / k, dy + t.Y / k, t.Texte, t.Hauteur / k, t.Alignement, t.Gras);
                c.Angle = t.Angle;
            }
            return d;
        }
    }
}
