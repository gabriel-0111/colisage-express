using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text;

namespace CalageMeubles.Core
{
    /// <summary>Textes du colisage en kit : résumé de l'empilage, consignes de préparation et carton.</summary>
    public static class TexteKit
    {
        private static CultureInfo Fr { get { return Langue.Culture; } }

        private static string Nb(double v)
        {
            return v.ToString("#,##0.#", Fr);
        }

        public static string NomPanneau(PanneauKit p)
        {
            return string.IsNullOrWhiteSpace(p.Nom) ? Langue.T("Panneau") : p.Nom.Trim();
        }

        public static string NomStyle(StyleCarton s)
        {
            switch (s)
            {
                case StyleCarton.RabatsRecouvrants: return Langue.T("FEFCO 0203 — rabats recouvrants");
                case StyleCarton.Couvercle: return Langue.T("Boîte à couvercle (FEFCO série 03)");
                case StyleCarton.Livre: return Langue.T("Portefeuille, s'ouvre comme un livre (FEFCO série 04)");
                default: return Langue.T("FEFCO 0201 — caisse américaine (classique)");
            }
        }

        /// <summary>Comment s'ouvre le carton, en une phrase.</summary>
        public static string DescriptionStyle(StyleCarton s)
        {
            switch (s)
            {
                case StyleCarton.RabatsRecouvrants: return Langue.T("Carton classique dont les rabats se recouvrent sur toute la largeur : plus solide, un peu plus de carton.");
                case StyleCarton.Couvercle: return Langue.T("Un fond et un couvercle qui s'emboîte par-dessus : on soulève le couvercle comme celui d'une boîte.");
                case StyleCarton.Livre: return Langue.T("Une seule feuille pliée autour des panneaux : le dessus s'ouvre sur le côté, comme la couverture d'un livre.");
                default: return Langue.T("Carton classique : les rabats du dessus et du dessous se rejoignent au milieu.");
            }
        }

        /// <summary>Consignes pour monter le carton vide.</summary>
        public static List<string> MontageCarton(KitSpec k, CartonKit c)
        {
            List<string> l = new List<string>();
            string interieur = string.Format(Fr, "{0} × {1} × {2} mm", Nb(c.InterieurLongueur), Nb(c.InterieurLargeur), Nb(c.InterieurHauteur));
            switch (c.Style)
            {
                case StyleCarton.Couvercle:
                    l.Add(string.Format(Fr, Langue.T("Monter le fond : relever les quatre côtés ({0} mm de haut) et coller ou agrafer les coins ; intérieur {1}."), Nb(c.Rabat), interieur));
                    l.Add(string.Format(Fr, Langue.T("Préparer le couvercle de la même façon ({0} mm de haut) et le garder pour la fermeture."), Nb(c.HauteurCouvercle)));
                    break;
                case StyleCarton.Livre:
                    l.Add(string.Format(Fr, Langue.T("Poser le portefeuille à plat, face intérieure vers le haut ; intérieur une fois plié : {0}."), interieur));
                    l.Add(Langue.T("Relever le dos (le pli entre le fond et le dessus) et les rabats d'extrémité du fond."));
                    break;
                default:
                    l.Add(string.Format(Fr, Langue.T("Monter le carton {0} : intérieur {1}."), NomStyle(k.Style), interieur));
                    l.Add(Langue.T("Fermer le fond au ruban adhésif."));
                    break;
            }
            return l;
        }

        /// <summary>Consignes pour fermer le carton plein.</summary>
        public static List<string> FermetureCarton(KitSpec k, CartonKit c)
        {
            List<string> l = new List<string>();
            switch (c.Style)
            {
                case StyleCarton.Couvercle:
                    l.Add(c.HauteurCouvercle >= c.InterieurHauteur + 2 * k.EpaisseurCarton - 1e-6
                        ? Langue.T("Emboîter le couvercle sur le fond jusqu'en bas (couvercle intégral).")
                        : string.Format(Fr, Langue.T("Emboîter le couvercle sur le fond : il descend de {0} mm sur les côtés."), Nb(c.HauteurCouvercle)));
                    l.Add(Langue.T("Le maintenir par deux bandes de ruban adhésif sur les petits côtés."));
                    break;
                case StyleCarton.Livre:
                    l.Add(Langue.T("Rabattre le dessus sur la pile comme la couverture d'un livre."));
                    l.Add(Langue.T("Replier les rabats d'extrémité du dessus sur ceux du fond, puis rabattre le rabat avant."));
                    l.Add(Langue.T("Fermer le rabat avant et les deux bouts au ruban adhésif."));
                    break;
                default:
                    l.Add(Langue.T("Rabattre les rabats du dessus et les fermer au ruban adhésif."));
                    break;
            }
            return l;
        }

        /// <summary>Lignes du rapport pour les feuilles de carton à découper.</summary>
        public static List<string> LignesPatrons(KitSpec k, CartonKit c)
        {
            List<string> l = new List<string>();
            if (c.Style == StyleCarton.CaisseAmericaine || c.Style == StyleCarton.RabatsRecouvrants)
                l.Add(string.Format(Fr, Langue.T("  Patron à plat : {0} × {1} mm (rabats de {2} mm, patte de collage de {3} mm) — {4:0.00} m², {5:0.00} kg"),
                    Nb(c.PatronLongueur), Nb(c.PatronHauteur), Nb(c.Rabat), Nb(k.PatteCollage), c.Surface, c.Poids));
            else
            {
                foreach (PatronCarton p in c.Patrons)
                    l.Add(string.Format(Fr, Langue.T("  {0} à plat : {1} × {2} mm (côtés de {3} mm) — {4:0.00} m²"), p.Nom, Nb(p.Longueur), Nb(p.Hauteur), Nb(p.Cotes), p.Surface));
                l.Add(string.Format(Fr, Langue.T("  Carton en tout : {0:0.00} m², {1:0.00} kg"), c.Surface, c.Poids));
            }
            return l;
        }

        /// <summary>« 2 × Côté, 1 × Fond » : le contenu d'une couche.</summary>
        public static string ContenuCouche(CoucheKit c)
        {
            List<string> parties = c.Panneaux.GroupBy(p => p.Panneau).Select(g => g.Count() + " × " + NomPanneau(g.Key)).ToList();
            if (c.Sachet != null)
                parties.Add(c.SachetSuite ? Langue.T("passage du sachet") : Langue.T("sachet de quincaillerie"));
            return string.Join(", ", parties);
        }

        /// <summary>Où est le sachet : « posé sur la pile », « dans la couche 2 » ou « à travers les couches 2 à 4 ».</summary>
        public static string PoseSachet(ResultatKit r)
        {
            if (r.SachetDessus)
                return Langue.T("posé sur la pile");
            if (r.CouchesSachet > 1)
                return string.Format(Langue.T("à travers les couches {0} à {1}"), r.CoucheSachet + 1, r.CoucheSachet + r.CouchesSachet);
            return string.Format(Langue.T("dans la couche {0}"), r.CoucheSachet + 1);
        }

        /// <summary>Consigne de découpe des séparations posées sur la couche d'indice i, quand le sachet les traverse ; null sinon.</summary>
        public static string DecoupeSeparation(KitSpec k, ResultatKit r, int i)
        {
            RectangleKit t = r.TrouSeparation(i);
            if (t == null || (k.EpaisseurIntercalaireCouches <= 0 && k.EpaisseurMousseCouches <= 0))
                return null;
            return string.Format(Fr, Langue.T("Découper l'intercalaire et la mousse à la place du sachet : {0} × {1} mm, coin avant gauche à {2} ; {3} mm."),
                Nb(t.Longueur), Nb(t.Largeur), Nb(t.X), Nb(t.Y));
        }

        public static string Resume(ResultatKit r)
        {
            if (!r.Valide)
                return string.Join("\n", r.Erreurs);
            return string.Format(Fr, Langue.T("{0} panneau(x) en {1} couche(s) — pile de {2} × {3} × {4} mm — carton extérieur {5} × {6} × {7} mm — {8:0.0} kg"),
                r.NombrePanneaux, r.Couches.Count, Nb(r.Longueur), Nb(r.Largeur), Nb(r.Hauteur),
                Nb(r.Carton.ExterieurLongueur), Nb(r.Carton.ExterieurLargeur), Nb(r.Carton.ExterieurHauteur), r.PoidsTotal);
        }

        /// <summary>« 3 sens de la largeur, 1 sens de la longueur ».</summary>
        public static string CerclageCourt(ResultatCerclageCarton c)
        {
            return string.Join(", ", c.Cercles.GroupBy(x => x.Sens).OrderBy(g => g.Key == SensCerclage.Largeur ? 0 : g.Key == SensCerclage.Longueur ? 1 : 2)
                .Select(g => g.Count() + " " + CalculCerclage.NomSens(g.Key)));
        }

        /// <summary>Une ligne par cale en polystyrène : dimensions et place.</summary>
        private static void LignesCales(StringBuilder sb, List<CaleKit> cales)
        {
            if (cales.Count == 0)
                return;
            sb.AppendLine(string.Format(Fr, Langue.T("     Caler le sachet avec {0} cale(s) en polystyrène :"), cales.Count));
            foreach (CaleKit c in cales)
                sb.AppendLine(string.Format(Fr, c.SurSachet ? Langue.T("       {0} × {1} × {2} mm, posée sur le sachet") : Langue.T("       {0} × {1} × {2} mm, coin avant gauche à {3} ; {4} mm"),
                    Nb(c.Place.Longueur), Nb(c.Place.Largeur), Nb(c.Hauteur), Nb(c.Place.X), Nb(c.Place.Y)));
        }

        /// <summary>« Cales en polystyrène : 3, 0,004 m³, 0,08 kg ».</summary>
        public static string ResumeCales(KitSpec k, ResultatKit r)
        {
            if (r.Cales.Count == 0)
                return k.CalesSachet && k.Sachet ? Langue.T("Cales en polystyrène : aucun vide assez large autour du sachet.") : "";
            return string.Format(Fr, Langue.T("Cales en polystyrène autour du sachet : {0} cale(s), {1:0.0000} m³ à {2:0} kg/m³ — {3:0.000} kg"),
                r.Cales.Count, r.VolumeCales, k.CalesDensite, r.PoidsCales);
        }

        /// <summary>Résumé de la fenêtre Mousse.</summary>
        public static string ResumeMousse(KitSpec k, ResultatKit r)
        {
            if (!r.Valide)
                return "";
            if (r.NombreMousses == 0 && r.MousseChants <= 0)
                return Langue.T("Pas de mousse : cochez « Mousse entre les couches » ou donnez une épaisseur aux chants.");
            List<string> parties = new List<string>();
            if (r.NombreMousses > 0)
                parties.Add(string.Format(Fr, Langue.T("{0} feuille(s) de {1} × {2} × {3} mm ({4:0.00} m²)"),
                    r.NombreMousses, Nb(r.Longueur), Nb(r.Largeur), Nb(k.EpaisseurMousseCouches), r.SurfaceMousses));
            if (r.MousseChants > 0)
                parties.Add(string.Format(Fr, Langue.T("chants de {0} mm"), Nb(r.MousseChants)));
            return string.Join(" + ", parties) + string.Format(Fr, Langue.T(" — {0:0.000} m³, {1:0.00} kg — pile de {2} × {3} × {4} mm"),
                r.VolumeMousse, r.PoidsMousse, Nb(r.EncombrementLongueur), Nb(r.EncombrementLargeur), Nb(r.Hauteur));
        }

        public static string Rapport(KitSpec k, ResultatKit r)
        {
            StringBuilder sb = new StringBuilder();
            if (!r.Valide)
            {
                sb.AppendLine(Langue.T("Calcul impossible, corrigez les points suivants :"));
                foreach (string e in r.Erreurs)
                    sb.AppendLine("  – " + e);
                return sb.ToString();
            }
            string nom = string.IsNullOrWhiteSpace(k.Nom) ? "" : " " + string.Format(Langue.T("« {0} »"), k.Nom.Trim());
            sb.AppendLine(string.Format(Fr, Langue.T("Meuble en kit{0} : {1} panneau(x) en {2} couche(s)"), nom, r.NombrePanneaux, r.Couches.Count));
            sb.AppendLine(string.Format(Fr, Langue.T("Pile : {0} × {1} × {2} mm (intercalaires, mousse et sachet compris)"), Nb(r.Longueur), Nb(r.Largeur), Nb(r.Hauteur)));
            sb.AppendLine();
            sb.AppendLine(Langue.T("Préparation, de bas en haut :"));
            int etape = 1;
            double em = k.EpaisseurMousseCouches, ei = k.EpaisseurIntercalaireCouches;
            if (r.MousseChants > 0)
                sb.AppendLine(string.Format(Fr, Langue.T("{0}. Garnir les quatre côtés du carton de mousse de {1} mm, sur {2} mm de haut."), etape++, Nb(r.MousseChants), Nb(r.Hauteur)));
            if (k.IntercalairesDessusDessous && ei > 0)
                sb.AppendLine(string.Format(Fr, Langue.T("{0}. Poser un intercalaire au fond du carton."), etape++));
            if (k.MousseDessusDessous && em > 0)
                sb.AppendLine(string.Format(Fr, Langue.T("{0}. Poser une feuille de mousse au fond ({1} mm)."), etape++, Nb(em)));
            for (int i = 0; i < r.Couches.Count; i++)
            {
                CoucheKit c = r.Couches[i];
                sb.AppendLine(string.Format(Fr, Langue.T("{0}. Couche {1} ({2} mm) : {3}."), etape++, c.Numero, Nb(c.Epaisseur), ContenuCouche(c)));
                foreach (PanneauPlace p in c.Panneaux)
                    sb.AppendLine(string.Format(Fr, Langue.T("     n° {0} {1} {2} × {3} × {4} mm, coin avant gauche à {5} ; {6} mm{7}"),
                        p.Numero, NomPanneau(p.Panneau), Nb(p.Place.Longueur), Nb(p.Place.Largeur), Nb(p.Panneau.Epaisseur),
                        Nb(p.Place.X), Nb(p.Place.Y), p.Tourne ? Langue.T(" (tourné d'un quart de tour)") : ""));
                if (c.Sachet != null)
                {
                    if (c.SachetSuite)
                        sb.AppendLine(string.Format(Fr, Langue.T("     Laisser libre le passage du sachet : {0} × {1} mm, coin avant gauche à {2} ; {3} mm."),
                            Nb(c.Sachet.Longueur), Nb(c.Sachet.Largeur), Nb(c.Sachet.X), Nb(c.Sachet.Y)));
                    else if (r.CouchesSachet > 1)
                        sb.AppendLine(string.Format(Fr, Langue.T("     Sachet de quincaillerie dans la zone libre, coin avant gauche à {0} ; {1} mm : il traverse les couches {2} à {3}."),
                            Nb(c.Sachet.X), Nb(c.Sachet.Y), c.Numero, c.Numero + r.CouchesSachet - 1));
                    else
                        sb.AppendLine(string.Format(Fr, Langue.T("     Sachet de quincaillerie dans la zone libre, coin avant gauche à {0} ; {1} mm."), Nb(c.Sachet.X), Nb(c.Sachet.Y)));
                    LignesCales(sb, r.Cales.Where(x => x.Couche == c.Numero).ToList());
                }
                if (c.Libres.Count > 0)
                    sb.AppendLine(string.Format(Fr, Langue.T("     Caler {0} zone(s) libre(s) ({1:0.00} m²) avec des chutes de carton."), c.Libres.Count, c.Libres.Sum(l => l.Surface) / 1e6));
                if (c.Panneaux.Any(p => p.Panneau.Epaisseur < c.Epaisseur - 1e-6))
                    sb.AppendLine(Langue.T("     Panneaux moins épais que la couche : compléter leur épaisseur avec du carton."));
                bool dernier = i == r.Couches.Count - 1;
                bool entreDeux = !dernier || r.SachetDessus;
                if (em > 0 && (entreDeux || k.MousseDessusDessous))
                    sb.AppendLine(string.Format(Fr, Langue.T("{0}. Poser une feuille de mousse de {1} × {2} mm ({3} mm)."), etape++,
                        Nb(r.Longueur), Nb(r.Largeur), Nb(em)));
                if (ei > 0 && (entreDeux || k.IntercalairesDessusDessous))
                    sb.AppendLine(string.Format(Fr, Langue.T("{0}. Poser un intercalaire en carton de {1} × {2} mm ({3} mm)."), etape++,
                        Nb(r.Longueur), Nb(r.Largeur), Nb(ei)));
                string decoupe = DecoupeSeparation(k, r, i);
                if (decoupe != null)
                    sb.AppendLine("     " + decoupe);
            }
            if (r.SachetDessus)
            {
                sb.AppendLine(string.Format(Fr, Langue.T("{0}. Poser le sachet de quincaillerie sur la pile et le caler."), etape++));
                LignesCales(sb, r.Cales.Where(x => x.Couche == 0).ToList());
                if (k.MousseDessusDessous && em > 0)
                    sb.AppendLine(string.Format(Fr, Langue.T("{0}. Poser une feuille de mousse sur le dessus."), etape++));
                if (k.IntercalairesDessusDessous && ei > 0)
                    sb.AppendLine(string.Format(Fr, Langue.T("{0}. Poser un intercalaire sur le dessus."), etape++));
            }
            sb.AppendLine(string.Format(Fr, Langue.T("{0}. Fermer le carton et l'étiqueter : {1}"), etape++, string.Join(" ", FermetureCarton(k, r.Carton))));
            ResultatCerclageCarton cerc = r.Cerclage;
            if (cerc != null && cerc.Cercles.Count > 0)
                sb.AppendLine(string.Format(Fr, Langue.T("{0}. Cercler le carton : {1}{2}."), etape, CerclageCourt(cerc),
                    cerc.ProtegeCoins > 0 ? Langue.T(", avec un protège-coins à chaque arête") : ""));
            sb.AppendLine();

            if (r.NombreIntercalaires > 0)
                sb.AppendLine(string.Format(Fr, Langue.T("Intercalaires : {0} × {1} × {2} mm, {3} mm d'épaisseur — {4:0.00} m², {5:0.00} kg"),
                    r.NombreIntercalaires, Nb(r.Longueur), Nb(r.Largeur), Nb(k.EpaisseurIntercalaire), r.SurfaceIntercalaires, r.PoidsIntercalaires));
            else
                sb.AppendLine(Langue.T("Intercalaires : aucun (désactivés)"));
            if (r.NombreMousses > 0)
                sb.AppendLine(string.Format(Fr, Langue.T("Mousse entre les couches : {0} × {1} × {2} mm, {3} mm d'épaisseur — {4:0.00} m²"),
                    r.NombreMousses, Nb(r.Longueur), Nb(r.Largeur), Nb(em), r.SurfaceMousses));
            if (r.MousseChants > 0)
                sb.AppendLine(string.Format(Fr, Langue.T("Mousse des chants : {0} mm autour de la pile, {1} mm de haut"), Nb(r.MousseChants), Nb(r.Hauteur)));
            if (r.Cales.Count > 0)
                sb.AppendLine(ResumeCales(k, r));
            if (r.VolumeMousse > 0)
                sb.AppendLine(string.Format(Fr, Langue.T("Mousse : {0:0.000} m³ à {1:0} kg/m³ — {2:0.00} kg"), r.VolumeMousse, k.MousseDensite, r.PoidsMousse));
            if (k.Sachet)
                sb.AppendLine(string.Format(Fr, Langue.T("Sachet de quincaillerie : {0} × {1} × {2} mm, {3:0.00} kg — {4}"),
                    Nb(k.SachetLongueur), Nb(k.SachetLargeur), Nb(k.SachetEpaisseur), k.SachetPoids,
                    PoseSachet(r)));
            sb.AppendLine();

            CartonKit c2 = r.Carton;
            sb.AppendLine(string.Format(Fr, Langue.T("Carton : {0}, {1} mm, {2:0.00} kg/m², jeu de {3} mm par côté"),
                NomStyle(k.Style), Nb(k.EpaisseurCarton), k.GrammageCarton, Nb(k.JeuCarton)));
            sb.AppendLine(string.Format(Fr, Langue.T("  Intérieur : {0} × {1} × {2} mm"), Nb(c2.InterieurLongueur), Nb(c2.InterieurLargeur), Nb(c2.InterieurHauteur)));
            sb.AppendLine(string.Format(Fr, Langue.T("  Extérieur : {0} × {1} × {2} mm"), Nb(c2.ExterieurLongueur), Nb(c2.ExterieurLargeur), Nb(c2.ExterieurHauteur)));
            foreach (string l in LignesPatrons(k, c2))
                sb.AppendLine(l);
            sb.AppendLine(Langue.T("  Ouverture : ") + DescriptionStyle(k.Style));
            if (cerc != null && cerc.Cercles.Count > 0)
            {
                CerclageCartonSpec cs = k.Cerclage ?? new CerclageCartonSpec();
                sb.AppendLine(string.Format(Fr, Langue.T("Cerclage : feuillard {0} {1} × {2} mm, recouvrement {3} mm"),
                    CalculCerclageCarton.NomMatiere(cs.Matiere), Nb(cs.Largeur), cs.Epaisseur.ToString("0.##", Fr), Nb(cs.Recouvrement)));
                foreach (CercleCarton x in cerc.Cercles)
                    sb.AppendLine(string.Format(Fr, Langue.T("  {0} à {1} mm : {2} mm de feuillard"), CalculCerclage.NomSens(x.Sens), Nb(x.Position), Nb(x.Developpe)));
                sb.AppendLine(string.Format(Fr, Langue.T("  Total : {0:0.00} m, {1:0.000} kg{2} — colis cerclé {3} × {4} × {5} mm"), cerc.LongueurTotale, cerc.Poids,
                    cerc.ProtegeCoins > 0 ? string.Format(Fr, Langue.T(", {0} protège-coins"), cerc.ProtegeCoins) : "",
                    Nb(cerc.ColisLongueur), Nb(cerc.ColisLargeur), Nb(cerc.ColisHauteur)));
            }
            sb.AppendLine(string.Format(Fr, Langue.T("Poids du colis : {0:0.00} kg (panneaux {1:0.00} kg, intercalaires {2:0.00} kg, mousse {3:0.00} kg, sachet {4:0.00} kg, cales {5:0.00} kg, carton {6:0.00} kg, cerclage {7:0.000} kg){8}"),
                r.PoidsTotal, r.PoidsPanneaux, r.PoidsIntercalaires, r.PoidsMousse, r.PoidsSachet, r.PoidsCales, c2.Poids, r.PoidsCerclage,
                k.PoidsMax > 0 ? string.Format(Fr, Langue.T(" — maximum {0:0.0} kg"), k.PoidsMax) : ""));
            foreach (string remarque in r.Remarques)
                sb.AppendLine(Langue.T("Attention : ") + remarque);
            return sb.ToString();
        }
    }
}
