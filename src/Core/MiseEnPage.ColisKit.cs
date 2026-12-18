using System;
using System.Collections.Generic;
using System.Linq;

namespace CalageMeubles.Core
{
    /// <summary>Les colis d'un kit (un carton, ou plusieurs si le kit est partagé), pour leur mise en plan commune.</summary>
    public class PlanColisKit
    {
        public PlanColisKit()
        {
            Colis = new List<DossierKit>();
            Groupes = new List<List<int>>();
        }

        /// <summary>Titre de la mise en plan (celui de chaque colis y ajoute « colis i / n »).</summary>
        public string Titre { get; set; }
        /// <summary>Nom du meuble (sans le numéro de carton).</summary>
        public string Meuble { get; set; }
        public List<DossierKit> Colis { get; private set; }
        /// <summary>Écart entre deux colis sur la vue d'ensemble (mm) et leur disposition, comme dans l'assemblage.</summary>
        public double Espacement { get; set; }
        public DispositionCartons Disposition { get; set; }
        /// <summary>Colis identiques réunis (indices dans Colis), dans l'ordre : une seule feuille par groupe.</summary>
        public List<List<int>> Groupes { get; private set; }

        /// <summary>« 2 », « 2 et 3 », « 2, 4 et 5 » ou « 2 à 5 » (numéros à partir de 1).</summary>
        public static string Numeros(IList<int> indices)
        {
            List<int> n = indices.Select(i => i + 1).ToList();
            if (n.Count == 1)
                return n[0].ToString(Langue.Culture);
            if (n.Count >= 3 && n[n.Count - 1] - n[0] == n.Count - 1)
                return string.Format(Langue.Culture, Langue.T("{0} à {1}"), n[0], n[n.Count - 1]);
            return string.Join(", ", n.Take(n.Count - 1)) + Langue.T(" et ") + n[n.Count - 1];
        }

        /// <summary>Contenu d'un colis : deux colis de même signature ont le même carton et les mêmes pièces aux mêmes places.</summary>
        private static string Signature(DossierKit d)
        {
            CartonKit c = d.Resultat.Carton;
            return string.Format(System.Globalization.CultureInfo.InvariantCulture, "{0:0.##}x{1:0.##}x{2:0.##}|", c.ExterieurLongueur, c.ExterieurLargeur, c.ExterieurHauteur)
                + string.Join("|", d.Nomenclature.Select(l => l.Designation + ";" + l.Quantite + ";" + l.Dimensions + ";" + l.Poids + ";" + l.Pose));
        }

        /// <summary>Dossiers des cartons ; null si l'un d'eux n'est pas calculé.</summary>
        public static PlanColisKit Pour(IList<CartonDuKit> cartons, KitSpec kit, string titre)
        {
            if (cartons == null || cartons.Count == 0 || kit == null || cartons.Any(c => c == null || c.Resultat == null || !c.Resultat.Valide))
                return null;
            PlanColisKit p = new PlanColisKit();
            int panneaux = cartons.Sum(c => c.Resultat.NombrePanneaux);
            string nom = string.IsNullOrWhiteSpace(kit.Nom) ? Langue.T("meuble en kit") : kit.Nom.Trim();
            p.Titre = !string.IsNullOrWhiteSpace(titre) ? titre.Trim()
                : string.Format(Langue.Culture, Langue.T("Colisage en kit — {0} ({1} panneaux)"), nom, panneaux);
            p.Meuble = string.IsNullOrWhiteSpace(kit.Nom) ? "—" : kit.Nom.Trim();
            p.Espacement = Math.Max(0, kit.EspacementCartons);
            p.Disposition = kit.Disposition;
            for (int i = 0; i < cartons.Count; i++)
            {
                string t = cartons.Count > 1 ? string.Format(Langue.Culture, Langue.T("{0} — colis {1} / {2}"), p.Titre, i + 1, cartons.Count) : p.Titre;
                DossierKit d = PreparationKit.Pour(cartons[i].Spec, cartons[i].Resultat, t);
                if (d == null)
                    return null;
                p.Colis.Add(d);
            }
            // Colis identiques : une seule feuille, titrée avec tous leurs numéros.
            Dictionary<string, List<int>> parSignature = new Dictionary<string, List<int>>();
            for (int i = 0; i < p.Colis.Count; i++)
            {
                string sig = Signature(p.Colis[i]);
                List<int> g;
                if (!parSignature.TryGetValue(sig, out g))
                {
                    parSignature[sig] = g = new List<int>();
                    p.Groupes.Add(g);
                }
                g.Add(i);
            }
            foreach (List<int> g in p.Groupes.Where(x => x.Count > 1))
                p.Colis[g[0]].Titre = string.Format(Langue.Culture, Langue.T("{0} — colis {1} / {2} (identiques)"), p.Titre, Numeros(g), cartons.Count);
            return p;
        }
    }

    public static partial class MiseEnPage
    {
        /// <summary>
        /// Mise en plan des colis d'un kit : vue d'ensemble des colis, nomenclature de toutes les pièces, puis pour chaque colis
        /// une feuille avec son éclaté et la nomenclature de ce qu'il contient (suivie de ses couches, étapes et étiquettes si cochées).
        /// Avec un seul colis, la nomenclature de toutes les pièces est celle de sa feuille : elle n'est répétée que si l'éclaté n'est pas coché.
        /// </summary>
        public static List<FeuillePlan> FeuillesColisKit(PlanColisKit p, MiseEnPlanSpec s, double largeur, double hauteur, DateTime? date = null)
        {
            double[] zone = s.ZoneCartouche;
            _cartoucheLargeur = zone[0];
            _cartoucheHauteur = zone[1];
            List<FeuillePlan> feuilles = new List<FeuillePlan>();
            HashSet<FeuillePlan> aEchelle = new HashSet<FeuillePlan>();
            // Colis de chaque feuille (null : feuille commune à tous les colis).
            Dictionary<FeuillePlan, DossierKit> colisDe = new Dictionary<FeuillePlan, DossierKit>();
            FeuillePlan etiquettes = null;
            if (p != null && p.Colis.Count > 0)
            {
                int n = p.Colis.Count;
                if (s.VuesEnsemble)
                {
                    bool inutile;
                    FeuillePlan f = n == 1 ? EnsembleKit(p.Colis[0], true, false, largeur, hauteur, out inutile) : EnsembleColis(p, largeur, hauteur);
                    feuilles.Add(f);
                    aEchelle.Add(f);
                    colisDe[f] = n == 1 ? p.Colis[0] : null;
                }
                if (s.Nomenclature && (n > 1 || !s.VueEclatee))
                    foreach (FeuillePlan f in NomenclatureTousColis(p, largeur, hauteur))
                    {
                        feuilles.Add(f);
                        colisDe[f] = n == 1 ? p.Colis[0] : null;
                    }
                bool etiquettesFaites = false;
                foreach (List<int> groupe in p.Groupes)
                {
                    DossierKit d = p.Colis[groupe[0]];
                    string prefixe = n > 1 ? string.Format(Fr, Langue.T("Colis {0}"), PlanColisKit.Numeros(groupe)) : "";
                    List<FeuillePlan> duColis = new List<FeuillePlan>();
                    if (s.VueEclatee)
                    {
                        bool aPart;
                        FeuillePlan f = EclateKit(d, s.Nomenclature, largeur, hauteur, out aPart);
                        f.Nom = n > 1 ? prefixe : Langue.T("Éclaté");
                        duColis.Add(f);
                        aEchelle.Add(f);
                        if (aPart)
                        {
                            FeuillePlan t = NomenclatureKitAPart(d, largeur, hauteur);
                            if (n > 1)
                                t.Nom = prefixe + Langue.T(" - nomenclature");
                            duColis.Add(t);
                        }
                    }
                    if (s.PlanCouches)
                        foreach (CoucheKit c in d.Resultat.Couches)
                        {
                            List<FeuillePlan> fc = FeuillesCoucheKit(d, c, largeur, hauteur);
                            aEchelle.Add(fc[0]);
                            duColis.AddRange(fc);
                        }
                    if (s.Etapes)
                        duColis.AddRange(EtapesKit(d, largeur, hauteur));
                    foreach (FeuillePlan f in duColis)
                    {
                        if (n > 1 && !f.Nom.StartsWith(prefixe, StringComparison.Ordinal))
                            f.Nom = prefixe + " - " + f.Nom;
                        feuilles.Add(f);
                        colisDe[f] = d;
                    }
                    // Étiquettes : une seule feuille pour tous les colis (elles ne diffèrent que par le numéro du colis).
                    if (!etiquettesFaites && s.VuesEnsemble && d.Etiquettes != null && d.Etiquettes.Poses.Count > 0)
                    {
                        etiquettesFaites = true;
                        FeuillePlan e = FeuilleEtiquettes(d.Etiquettes, n > 1 ? p.Titre : d.Titre, largeur, hauteur,
                            n > 1 ? string.Format(Fr, Langue.T("Étiquettes à coller sur chacun des {0} colis (modèle : colis 1, chaque colis porte son numéro), et leur place"), n) : null);
                        etiquettes = e;
                        colisDe[e] = n > 1 ? null : d;
                    }
                }
                if (etiquettes != null)
                    feuilles.Add(etiquettes);
            }
            HashSet<string> pris = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            foreach (FeuillePlan f in feuilles)
            {
                string nom = f.Nom;
                for (int k = 2; pris.Contains(nom); k++)
                    nom = f.Nom + " " + k;
                f.Nom = nom;
                pris.Add(nom);
            }
            if (s.CadreAddIn)
                for (int i = 0; i < feuilles.Count; i++)
                {
                    DossierKit d = colisDe[feuilles[i]];
                    feuilles[i].Cadre.Ajouter(d != null
                        ? CadreEtCartoucheKit(d, s, feuilles[i], aEchelle.Contains(feuilles[i]), i + 1, feuilles.Count, largeur, hauteur, date ?? DateTime.Today)
                        : CadreEtCartoucheColis(p, s, feuilles[i], aEchelle.Contains(feuilles[i]), i + 1, feuilles.Count, largeur, hauteur, date ?? DateTime.Today));
                }
            return feuilles;
        }

        /// <summary>Cartouche des feuilles communes à tous les colis : le titre du kit, le nombre de colis et le total des panneaux.</summary>
        private static DessinPlan CadreEtCartoucheColis(PlanColisKit p, MiseEnPlanSpec s, FeuillePlan f, bool aEchelle, int numero, int total, double W, double H, DateTime date)
        {
            // Mêmes cases que pour un colis : titre, carton et panneaux de l'ensemble.
            return CadreEtCartoucheKit(p.Colis[0], s, f, aEchelle, numero, total, W, H, date, p.Titre,
                string.Format(Fr, Langue.T("{0} colis"), p.Colis.Count),
                string.Format(Fr, Langue.T("{0} en tout"), p.Colis.Sum(d => d.Resultat.NombrePanneaux)), p.Meuble);
        }

        private static string CarteCarton(DossierKit d)
        {
            CartonKit ct = d.Resultat.Carton;
            return string.Format(Fr, "{0} × {1} × {2}", Nb(ct.ExterieurLongueur), Nb(ct.ExterieurLargeur), Nb(ct.ExterieurHauteur));
        }

        // ------------------------------------------------------------------ Vue d'ensemble des colis

        /// <summary>Décalage de chaque colis {dx, dy, dz} (repère des vues), rangés comme dans l'assemblage : côte à côte, bout à bout ou empilés.</summary>
        public static List<double[]> PlacesColis(PlanColisKit p)
        {
            int axe = p.Disposition == DispositionCartons.BoutABout ? 0 : p.Disposition == DispositionCartons.Empiles ? 1 : 2;
            int sens = axe == 2 ? -1 : 1;
            List<double[]> places = new List<double[]>();
            double curseur = 0;
            for (int i = 0; i < p.Colis.Count; i++)
            {
                double[] b = p.Colis[i].HorsTout;
                double min = b[2 * axe], max = b[2 * axe + 1];
                double decalage = i == 0 ? 0 : sens > 0 ? curseur - min : curseur - max;
                curseur = sens > 0 ? max + decalage + p.Espacement : min + decalage - p.Espacement;
                double[] o = new double[3];
                o[axe] = decalage;
                places.Add(o);
            }
            return places;
        }

        private static double[] Decaler(double[] b, double[] o)
        {
            return new[] { b[0] + o[0], b[1] + o[0], b[2] + o[1], b[3] + o[1], b[4] + o[2], b[5] + o[2] };
        }

        /// <summary>Feuille 1 : les colis en 3D, numérotés, rangés comme dans l'assemblage ; tableau des colis et caractéristiques de l'envoi.</summary>
        private static FeuillePlan EnsembleColis(PlanColisKit p, double W, double H)
        {
            FeuillePlan f = new FeuillePlan(Langue.T("Ensemble des colis"));
            int n = p.Colis.Count;
            double haut = TitreFeuille(f.Dessin, p.Titre, Couper(string.Format(Fr, Langue.T("Vue d'ensemble des {0} colis : {1}, {2} mm entre deux colis"),
                n, AssemblageKit.NomDisposition(p.Disposition).ToLowerInvariant(), Nb(p.Espacement)), W - MargeGauche - MargeDroite, TexteSousTitre), W, H);
            double largeurZone = W - MargeGauche - MargeDroite;
            double hautCartouche = MargeBas + CartoucheHauteur + 6;

            // Tableaux à droite, au-dessus du cartouche.
            double xDroite = W - MargeDroite - Math.Max(CartoucheLargeur, largeurZone * 0.42), largeurDroite = W - MargeDroite - xDroite;
            List<string[]> lignes = new List<string[]> { new[] { Langue.T("Colis"), Langue.T("Carton ext. (mm)"), Langue.T("Poids"), Langue.T("Panneaux") } };
            for (int i = 0; i < n; i++)
            {
                ResultatKit r = p.Colis[i].Resultat;
                lignes.Add(new[] { (i + 1).ToString(Fr), CarteCarton(p.Colis[i]), string.Format(Fr, "{0:0.0} kg", r.PoidsTotal),
                    string.Format(Fr, Langue.T("{0} en {1} couche(s)"), r.NombrePanneaux, r.Couches.Count) });
            }
            double col = Math.Round(largeurDroite / 4, 1);
            double hauteurColis;
            DessinPlan tableauColis = Tableau(xDroite, 0, new[] { 13, largeurDroite - 13 - 20 - col * 1.4, 20, col * 1.4 }, lignes, out hauteurColis, new[] { 0, 2 });
            List<string[]> caracs = new List<string[]>
            {
                new[] { Langue.T("Caractéristique"), Langue.T("Valeur") },
                new[] { Langue.T("Nombre de colis"), n.ToString(Fr) },
                new[] { Langue.T("Poids total"), string.Format(Fr, "{0:0.0} kg", p.Colis.Sum(d => d.Resultat.PoidsTotal)) },
                new[] { Langue.T("Panneaux en tout"), p.Colis.Sum(d => d.Resultat.NombrePanneaux).ToString(Fr) },
                new[] { Langue.T("Disposition"), AssemblageKit.NomDisposition(p.Disposition) }
            };
            double hauteurCaracs;
            double libelle = Math.Min(36, Math.Round(largeurDroite * 0.34, 1));
            DessinPlan tableauCaracs = Tableau(xDroite, 0, new[] { libelle, largeurDroite - libelle }, caracs, out hauteurCaracs, new int[0]);
            double y = haut;
            f.Dessin.Texte(xDroite, y - 2, Langue.T("Colis"), TexteSousTitre, Alignement.Gauche, true);
            f.Dessin.Ajouter(tableauColis.Decaler(0, y - 6));
            y -= 6 + hauteurColis + 8;
            f.Dessin.Texte(xDroite, y - 2, Langue.T("Caractéristiques"), TexteSousTitre, Alignement.Gauche, true);
            f.Dessin.Ajouter(tableauCaracs.Decaler(0, y - 6));

            // Vue 3D des colis à gauche, avec une bulle par colis.
            List<double[]> places = PlacesColis(p);
            List<double[]> boites = new List<double[]>();
            List<bool> epaisses = new List<bool>();
            for (int i = 0; i < n; i++)
            {
                DossierKit d = p.Colis[i];
                boites.Add(Decaler(d.Carton.Boite(0), places[i]));
                epaisses.Add(true);
                foreach (ElementKit e in d.Feuillards)
                {
                    boites.Add(Decaler(e.Boite(0), places[i]));
                    epaisses.Add(false);
                }
            }
            double[] tout = DossierKit.Englober(boites);
            double[] emprise = EmpriseIso(tout);
            double colonneBulles = 2 * RayonRepere + 8;
            double largeurVue = xDroite - 10 - MargeGauche - colonneBulles, hauteurVue = haut - MargeBas - 12;
            int ech = Echelle(emprise[1] - emprise[0], emprise[3] - emprise[2], largeurVue, hauteurVue);
            double cx = MargeGauche + 4 + largeurVue / 2, cy = MargeBas + 10 + hauteurVue / 2;
            Func<double, double, double, double[]> versFeuille = CadrerIso(tout, cx, cy, ech);
            f.Dessin.Ajouter(AretesVues(boites, epaisses, versFeuille));
            for (int i = 0; i < n; i++)
                if (p.Colis[i].Etiquettes != null)
                {
                    double[] o = places[i];
                    f.Dessin.Ajouter(CalculEtiquettes.DessinerSurVue(p.Colis[i].Etiquettes, VueStandard.Isometrique,
                        (x, yy, z) => versFeuille(x + o[0], yy + o[1], z + o[2])));
                }
            double hv = (emprise[3] - emprise[2]) / ech;
            f.Dessin.Texte(cx, cy - hv / 2 - 5, string.Format(Langue.T("Vue 3D des colis 1:{0}"), ech), TexteCourant, Alignement.Centre, true);

            // Bulles : à droite de la vue, reliées au milieu du dessus de chaque carton.
            double xBulle = cx + (emprise[1] - emprise[0]) / ech / 2 + 6 + RayonRepere;
            List<KeyValuePair<int, double[]>> cibles = new List<KeyValuePair<int, double[]>>();
            for (int i = 0; i < n; i++)
            {
                double[] b = boites[boites.Count == 0 ? 0 : IndiceCarton(p, i)];
                cibles.Add(new KeyValuePair<int, double[]>(i + 1, versFeuille((b[0] + b[1]) / 2, b[3], (b[4] + b[5]) / 2)));
            }
            cibles = cibles.OrderByDescending(c => c.Value[1]).ToList();
            double pas = 2 * RayonRepere + 2, yMax = haut - RayonRepere, yMin = MargeBas + RayonRepere;
            double[] yb = new double[cibles.Count];
            for (int i = 0; i < cibles.Count; i++)
                yb[i] = Math.Min(cibles[i].Value[1] + 8, i == 0 ? yMax : yb[i - 1] - pas);
            for (int i = cibles.Count - 1; i >= 0; i--)
                yb[i] = Math.Max(yb[i], i == cibles.Count - 1 ? yMin : yb[i + 1] + pas);
            for (int i = 0; i < cibles.Count; i++)
            {
                double[] t = cibles[i].Value;
                f.Dessin.Cercle(xBulle, yb[i], RayonRepere);
                f.Dessin.Texte(xBulle, yb[i], cibles[i].Key.ToString(Fr), 3.5, Alignement.Centre, true);
                double dx = t[0] - xBulle, dy = t[1] - yb[i], l = Math.Sqrt(dx * dx + dy * dy);
                if (l > RayonRepere + 2)
                {
                    f.Dessin.Trait(xBulle + dx / l * RayonRepere, yb[i] + dy / l * RayonRepere, t[0], t[1]);
                    Fleche(f.Dessin, t[0], t[1], -dx / l, -dy / l);
                }
            }
            return f;
        }

        /// <summary>Rang du carton du colis i dans la liste des boîtes de la vue d'ensemble (chaque colis : carton puis ses feuillards).</summary>
        private static int IndiceCarton(PlanColisKit p, int i)
        {
            int k = 0;
            for (int j = 0; j < i; j++)
                k += 1 + p.Colis[j].Feuillards.Count;
            return k;
        }

        // ------------------------------------------------------------------ Nomenclature de toutes les pièces

        /// <summary>
        /// Lignes de la nomenclature de tous les colis : les pièces identiques (même désignation, mêmes dimensions, même poids) d'un
        /// colis à l'autre sont réunies ; la dernière colonne dit dans quels colis elles sont et combien.
        /// </summary>
        public static List<string[]> LignesTousColis(PlanColisKit p)
        {
            List<string[]> lignes = new List<string[]>();
            Dictionary<string, int> rang = new Dictionary<string, int>();
            List<int> quantites = new List<int>();
            List<List<string>> ou = new List<List<string>>();
            for (int i = 0; i < p.Colis.Count; i++)
                foreach (LigneKit l in p.Colis[i].Nomenclature)
                {
                    string cle = (l.Designation ?? "") + "|" + (l.Dimensions ?? "") + "|" + (l.Poids ?? "");
                    int k;
                    if (!rang.TryGetValue(cle, out k))
                    {
                        k = lignes.Count;
                        rang[cle] = k;
                        lignes.Add(new[] { (k + 1).ToString(Fr), l.Designation, "", Tiret(l.Dimensions), Tiret(l.Poids), "" });
                        quantites.Add(0);
                        ou.Add(new List<string>());
                    }
                    quantites[k] += l.Quantite;
                    ou[k].Add(p.Colis.Count > 1 ? string.Format(Fr, Langue.T("colis {0} : {1}"), i + 1, l.Quantite) : Tiret(l.Pose));
                }
            for (int k = 0; k < lignes.Count; k++)
            {
                lignes[k][2] = quantites[k].ToString(Fr);
                lignes[k][5] = string.Join(" ; ", ou[k]);
            }
            return lignes;
        }

        /// <summary>Feuille 2 : nomenclature de toutes les pièces, sur plusieurs feuilles si elle est longue.</summary>
        private static List<FeuillePlan> NomenclatureTousColis(PlanColisKit p, double W, double H)
        {
            List<FeuillePlan> feuilles = new List<FeuillePlan>();
            string[] entete = EnTeteNomenclature;
            if (p.Colis.Count > 1)
                entete[5] = Langue.T("Colis (quantité)");
            List<string[]> lignes = LignesTousColis(p);
            double largeur = W - MargeGauche - MargeDroite - CartoucheLargeur - 8;
            bool aGauche = largeur >= 160;
            if (!aGauche)
                largeur = W - MargeGauche - MargeDroite;
            double[] colonnes = ColonnesNomenclature(largeur);
            int debut = 0;
            do
            {
                string nom = Langue.T("Nomenclature");
                FeuillePlan f = new FeuillePlan(feuilles.Count == 0 ? nom : nom + " " + (feuilles.Count + 1));
                string sousTitre = p.Colis.Count > 1
                    ? string.Format(Fr, Langue.T("Nomenclature de toutes les pièces des {0} colis"), p.Colis.Count)
                    : Langue.T("Nomenclature du colis en kit");
                double haut = TitreFeuille(f.Dessin, p.Titre, sousTitre, W, H);
                double bas = aGauche ? MargeBas + 2 : MargeBas + CartoucheHauteur + 6;
                // Autant de lignes que la place en laisse (au moins une).
                int fin = debut + 1;
                double hauteur;
                while (fin < lignes.Count)
                {
                    List<string[]> essai = new List<string[]> { entete };
                    essai.AddRange(lignes.Skip(debut).Take(fin - debut + 1));
                    Tableau(MargeGauche, 0, colonnes, essai, out hauteur);
                    if (hauteur > haut - bas)
                        break;
                    fin++;
                }
                List<string[]> morceau = new List<string[]> { entete };
                morceau.AddRange(lignes.Skip(debut).Take(fin - debut));
                f.Dessin.Ajouter(Tableau(MargeGauche, 0, colonnes, morceau, out hauteur).Decaler(0, haut));
                if (fin < lignes.Count)
                    f.Dessin.Texte(MargeGauche, haut - hauteur - 5, Langue.T("Suite sur la feuille suivante."), TexteCourant);
                feuilles.Add(f);
                debut = fin;
            }
            while (debut < lignes.Count);
            return feuilles;
        }
    }
}
