using System;
using System.Reflection;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;

namespace CalageMeubles.Core
{
    [Obfuscation(Exclude = true, ApplyToMembers = true)]
    public enum TypeElementKit
    {
        Panneau,
        Intercalaire,
        Mousse,
        Sachet,
        Cale,
        MousseChant,
        Carton,
        Feuillard,
        /// <summary>Étiquette collée sur le colis (assemblage seulement).</summary>
        Etiquette
    }

    /// <summary>
    /// Une pièce du colis en kit, en boîte. Repère du kit : X le long de la longueur, Y vers l'arrière (avant à Y = 0), Z vers le haut ;
    /// origine au coin avant gauche du dessous de la pile, mousse des chants comprise.
    /// </summary>
    public class ElementKit
    {
        public TypeElementKit Type { get; set; }
        public double X { get; set; }
        public double Y { get; set; }
        public double Z { get; set; }
        public double L { get; set; }
        public double W { get; set; }
        public double H { get; set; }
        /// <summary>Rang de pose, de bas en haut (une couche, ou les séparations entre deux couches) ; -1 = hors de l'éclaté.</summary>
        public int Niveau { get; set; }
        /// <summary>Numéro de la couche (0 = hors couche).</summary>
        public int Couche { get; set; }
        /// <summary>Clé de la ligne de nomenclature.</summary>
        public string Cle { get; set; }
        /// <summary>Numéro de pose du panneau (0 pour les autres pièces).</summary>
        public int Numero { get; set; }

        /// <summary>Boîte dans le repère des vues (comme la palette : X longueur, Y vertical, Z vers l'avant), relevée de dz.</summary>
        public double[] Boite(double dz)
        {
            return new[] { X, X + L, Z + dz, Z + H + dz, -(Y + W), -Y };
        }
    }

    public class LigneKit
    {
        public int Repere { get; set; }
        public string Cle { get; set; }
        public string Designation { get; set; }
        public int Quantite { get; set; }
        public string Dimensions { get; set; }
        public string Poids { get; set; }
        public string Pose { get; set; }
    }

    /// <summary>Ce que montre la vignette d'une étape : les pièces posées à l'étape en traits épais, les autres en traits fins.</summary>
    public class VignetteKit
    {
        public VignetteKit()
        {
            Epais = new List<ElementKit>();
            Fins = new List<ElementKit>();
        }

        public List<ElementKit> Epais { get; private set; }
        public List<ElementKit> Fins { get; private set; }
    }

    /// <summary>Dossier de préparation d'un colis en kit : de quoi dessiner sa mise en plan.</summary>
    public class DossierKit
    {
        public DossierKit()
        {
            Elements = new List<ElementKit>();
            Feuillards = new List<ElementKit>();
            Nomenclature = new List<LigneKit>();
            Caracteristiques = new List<string[]>();
            Etapes = new List<EtapePreparation>();
            Vignettes = new Dictionary<EtapePreparation, VignetteKit>();
        }

        public string Titre { get; set; }
        public KitSpec Kit { get; set; }
        public ResultatKit Resultat { get; set; }
        /// <summary>Panneaux, séparations, sachet, cales et mousse des chants, en place.</summary>
        public List<ElementKit> Elements { get; private set; }
        public ElementKit Carton { get; set; }
        /// <summary>Brins de feuillard autour du carton.</summary>
        public List<ElementKit> Feuillards { get; private set; }
        public int NombreNiveaux { get; set; }
        /// <summary>Écart entre deux niveaux dans la vue éclatée (mm).</summary>
        public double EcartEclate { get; set; }
        public List<LigneKit> Nomenclature { get; private set; }
        /// <summary>{libellé, valeur}.</summary>
        public List<string[]> Caracteristiques { get; private set; }
        public List<EtapePreparation> Etapes { get; private set; }
        public Dictionary<EtapePreparation, VignetteKit> Vignettes { get; private set; }
        /// <summary>Étiquettes collées sur le carton (aucune si l'onglet Étiquettes ne les pose pas sur le colis).</summary>
        public EtiquettesColis Etiquettes { get; set; }

        /// <summary>Encombrement du colis, carton et feuillard compris {minX, maxX, minY, maxY, minZ, maxZ} (repère des vues).</summary>
        public double[] HorsTout
        {
            get { return Englober(new[] { Carton }.Concat(Feuillards).Select(e => e.Boite(0))); }
        }

        /// <summary>Encombrement de la vue éclatée (repère des vues).</summary>
        public double[] HorsToutEclate
        {
            get { return Englober(Elements.Where(e => e.Niveau >= 0).Select(e => e.Boite(e.Niveau * EcartEclate))); }
        }

        public static double[] Englober(IEnumerable<double[]> boites)
        {
            List<double[]> l = boites.ToList();
            double[] b = new double[6];
            for (int k = 0; k < 3; k++)
            {
                b[2 * k] = l.Min(x => x[2 * k]);
                b[2 * k + 1] = l.Max(x => x[2 * k + 1]);
            }
            return b;
        }
    }

    /// <summary>Préparation d'un colis en kit pour sa mise en plan : pièces en place, nomenclature, caractéristiques et étapes.</summary>
    public static class PreparationKit
    {
        private static CultureInfo Fr { get { return Langue.Culture; } }

        private static string Nb(double v)
        {
            return v.ToString("#,##0.#", Fr);
        }

        private static string Kg(double v)
        {
            return v <= 0 ? "" : v.ToString(v < 0.1 ? "0.000" : "0.00", Fr) + " kg";
        }

        public static string TitreParDefaut(KitSpec k, ResultatKit r)
        {
            string nom = string.IsNullOrWhiteSpace(k.Nom) ? Langue.T("meuble en kit") : k.Nom.Trim();
            return string.Format(Fr, Langue.T("Colisage en kit — {0} ({1} panneaux)"), nom, r.NombrePanneaux);
        }

        public static DossierKit Pour(KitSpec k, ResultatKit r, string titre)
        {
            if (k == null || r == null || !r.Valide)
                return null;
            DossierKit d = new DossierKit();
            d.Kit = k;
            d.Resultat = r;
            d.Titre = string.IsNullOrWhiteSpace(titre) ? TitreParDefaut(k, r) : titre.Trim();
            Pieces(d, k, r);
            Nomenclature(d, k, r);
            Caracteristiques(d, k, r);
            Etapes(d, k, r);
            Etiqueter(d);
            return d;
        }

        /// <summary>Étiquettes collées sur le carton, selon l'onglet Étiquettes du kit (numérotées « carton i / n » si le kit est partagé).</summary>
        public static void Etiqueter(DossierKit d)
        {
            KitSpec k = d.Kit;
            List<InfosColis> colis = CalculEtiquettes.Kit(k, d.Resultat);
            InfosColis c = colis.Count > 0 ? colis[0] : null;
            if (c != null && k.NombreCartons > 1)
            {
                c.Numero = k.NumeroCarton;
                c.Total = k.NombreCartons;
            }
            d.Etiquettes = CalculEtiquettes.SurColis(k.Etiquettes, c, d.Carton.Boite(0));
            d.Caracteristiques.RemoveAll(x => x.Length > 0 && x[0] == Langue.T("Étiquettes"));
            if (d.Etiquettes.Poses.Count > 0)
                d.Caracteristiques.Add(new[] { Langue.T("Étiquettes"), d.Etiquettes.Resume() });
        }

        // ------------------------------------------------------------------ Pièces en place

        private static void Pieces(DossierKit d, KitSpec k, ResultatKit r)
        {
            double c = r.MousseChants, ei = k.EpaisseurIntercalaireCouches, em = k.EpaisseurMousseCouches;
            bool cartonExt = k.IntercalairesDessusDessous && ei > 0, mousseExt = k.MousseDessusDessous && em > 0;
            List<PanneauKit> modeles = ModelesPoses(k, r);
            int niveau = 0;
            // Découpe des séparations que le sachet traverse (null = feuille entière).
            RectangleKit trou = null;
            Action<TypeElementKit, string, double, double> feuille = (type, cle, z, h) =>
            {
                foreach (RectangleKit m in ResultatKit.AutourDuTrou(r.Longueur, r.Largeur, trou))
                    d.Elements.Add(new ElementKit { Type = type, X = c + m.X, Y = c + m.Y, Z = z, L = m.Longueur, W = m.Largeur, H = h, Niveau = niveau, Cle = cle });
            };
            // Séparation posée à la hauteur z : mousse contre les panneaux, intercalaire en carton de l'autre côté.
            Func<double, bool, bool, bool, bool> separer = (z, mousse, carton, sousPanneaux) =>
            {
                if (!mousse && !carton)
                    return false;
                double zc = z;
                if (!sousPanneaux && mousse)
                {
                    feuille(TypeElementKit.Mousse, "M", zc, em);
                    zc += em;
                }
                if (carton)
                {
                    feuille(TypeElementKit.Intercalaire, "I", zc, ei);
                    zc += ei;
                }
                if (sousPanneaux && mousse)
                    feuille(TypeElementKit.Mousse, "M", zc, em);
                niveau++;
                return true;
            };
            separer(0, mousseExt, cartonExt, true);
            for (int i = 0; i < r.Couches.Count; i++)
            {
                CoucheKit couche = r.Couches[i];
                foreach (PanneauPlace p in couche.Panneaux)
                    d.Elements.Add(new ElementKit
                    {
                        Type = TypeElementKit.Panneau, X = c + p.Place.X, Y = c + p.Place.Y, Z = couche.Z, L = p.Place.Longueur, W = p.Place.Largeur,
                        H = p.Panneau.Epaisseur, Niveau = niveau, Couche = couche.Numero, Numero = p.Numero, Cle = "P" + modeles.IndexOf(p.Panneau)
                    });
                if (couche.Sachet != null && !couche.SachetSuite)
                    d.Elements.Add(new ElementKit
                    {
                        Type = TypeElementKit.Sachet, X = c + couche.Sachet.X, Y = c + couche.Sachet.Y, Z = couche.Z, L = couche.Sachet.Longueur,
                        W = couche.Sachet.Largeur, H = k.SachetEpaisseur, Niveau = niveau, Couche = couche.Numero, Cle = "S"
                    });
                foreach (CaleKit cale in r.Cales.Where(x => x.Couche == couche.Numero))
                    d.Elements.Add(Cale(cale, c, niveau, couche.Numero));
                niveau++;
                bool entreDeux = i < r.Couches.Count - 1 || r.SachetDessus;
                trou = r.TrouSeparation(i);
                separer(couche.Z + couche.Epaisseur, em > 0 && (entreDeux || mousseExt), ei > 0 && (entreDeux || cartonExt), false);
                trou = null;
            }
            if (r.SachetDessus)
            {
                double sl = Math.Max(k.SachetLongueur, k.SachetLargeur), sw = Math.Min(k.SachetLongueur, k.SachetLargeur);
                d.Elements.Add(new ElementKit
                {
                    Type = TypeElementKit.Sachet, X = c + (r.Longueur - sl) / 2, Y = c + (r.Largeur - sw) / 2, Z = r.ZSachet, L = sl, W = sw,
                    H = k.SachetEpaisseur, Niveau = niveau, Cle = "S"
                });
                foreach (CaleKit cale in r.Cales.Where(x => x.Couche == 0))
                    d.Elements.Add(Cale(cale, c, niveau, 0));
                niveau++;
                separer(r.ZSachet + k.SachetEpaisseur, mousseExt, cartonExt, false);
            }
            d.NombreNiveaux = niveau;

            if (c > 0)
            {
                double le = r.EncombrementLongueur, we = r.EncombrementLargeur, h = r.Hauteur;
                d.Elements.Add(Chant(0, 0, le, c, h));
                d.Elements.Add(Chant(0, we - c, le, c, h));
                d.Elements.Add(Chant(0, c, c, we - 2 * c, h));
                d.Elements.Add(Chant(le - c, c, c, we - 2 * c, h));
            }

            // Carton (cotes extérieures) et feuillards autour.
            CartonKit ct = r.Carton;
            double jl = k.JeuCarton + ct.ParoiLongueur, jw = k.JeuCarton + ct.ParoiLargeur, jh = k.JeuCarton + k.EpaisseurCarton;
            d.Carton = new ElementKit
            {
                Type = TypeElementKit.Carton, X = -jl, Y = -jw, Z = -jh, L = ct.ExterieurLongueur, W = ct.ExterieurLargeur, H = ct.ExterieurHauteur,
                Niveau = -1, Cle = "CT"
            };
            Feuillards(d, k, r);
            d.EcartEclate = Math.Max(40, Math.Min(200, Math.Round(0.18 * Math.Max(r.Largeur, 200) / 10) * 10));
        }

        /// <summary>Panneaux saisis effectivement posés, dans l'ordre de saisie (le résultat peut venir d'une autre copie des réglages).</summary>
        private static List<PanneauKit> ModelesPoses(KitSpec k, ResultatKit r)
        {
            List<PanneauKit> poses = r.Couches.SelectMany(c => c.Panneaux).Select(p => p.Panneau).Distinct().ToList();
            Func<PanneauKit, int> rang = p =>
            {
                int i = k.Panneaux.FindIndex(x => ReferenceEquals(x, p) || (x.Nom == p.Nom && x.Longueur == p.Longueur && x.Largeur == p.Largeur && x.Epaisseur == p.Epaisseur));
                return i < 0 ? int.MaxValue : i;
            };
            return poses.Select((p, i) => new { p, i }).OrderBy(x => rang(x.p)).ThenBy(x => x.i).Select(x => x.p).ToList();
        }


        /// <summary>« , dont 2 découpées pour le sachet » quand le sachet traverse plusieurs couches.</summary>
        private static string Decoupes(ResultatKit r)
        {
            return r.CouchesSachet > 1 ? string.Format(Fr, Langue.T(", dont {0} découpée(s) pour le sachet"), r.CouchesSachet - 1) : "";
        }

        private static ElementKit Cale(CaleKit cale, double c, int niveau, int couche)
        {
            return new ElementKit
            {
                Type = TypeElementKit.Cale, X = c + cale.Place.X, Y = c + cale.Place.Y, Z = cale.Z, L = cale.Place.Longueur, W = cale.Place.Largeur,
                H = cale.Hauteur, Niveau = niveau, Couche = couche, Cle = CleCale(cale)
            };
        }

        private static string CleCale(CaleKit c)
        {
            return string.Format(CultureInfo.InvariantCulture, "C{0:0.#}x{1:0.#}x{2:0.#}{3}", Math.Max(c.Place.Longueur, c.Place.Largeur),
                Math.Min(c.Place.Longueur, c.Place.Largeur), c.Hauteur, c.SurSachet ? "s" : "");
        }

        private static ElementKit Chant(double x, double y, double l, double w, double h)
        {
            return new ElementKit { Type = TypeElementKit.MousseChant, X = x, Y = y, Z = 0, L = l, W = w, H = h, Niveau = -1, Cle = "MC" };
        }

        /// <summary>Quatre brins par cercle (dessus, dessous, deux côtés), de l'épaisseur du feuillard, contre le carton.</summary>
        private static void Feuillards(DossierKit d, KitSpec k, ResultatKit r)
        {
            if (r.Cerclage == null)
                return;
            CerclageCartonSpec cs = k.Cerclage ?? new CerclageCartonSpec();
            double e = Math.Max(0.1, cs.Epaisseur), w = cs.Largeur;
            ElementKit ct = d.Carton;
            double x0 = ct.X, x1 = ct.X + ct.L, y0 = ct.Y, y1 = ct.Y + ct.W, z0 = ct.Z, z1 = ct.Z + ct.H;
            foreach (CercleCarton c in r.Cerclage.Cercles)
            {
                string cle = "F" + (int)c.Sens;
                if (c.Sens == SensCerclage.Largeur)
                {
                    double x = x0 + c.Position - w / 2;
                    Brin(d, cle, x, y0 - e, z1, w, y1 - y0 + 2 * e, e);
                    Brin(d, cle, x, y0 - e, z0 - e, w, y1 - y0 + 2 * e, e);
                    Brin(d, cle, x, y0 - e, z0, w, e, z1 - z0);
                    Brin(d, cle, x, y1, z0, w, e, z1 - z0);
                }
                else if (c.Sens == SensCerclage.Longueur)
                {
                    double y = y0 + c.Position - w / 2, ez = r.Cerclage.Cercles.Any(x => x.Sens == SensCerclage.Largeur) ? e : 0;
                    Brin(d, cle, x0 - e, y, z1 + ez, x1 - x0 + 2 * e, w, e);
                    Brin(d, cle, x0 - e, y, z0 - ez - e, x1 - x0 + 2 * e, w, e);
                    Brin(d, cle, x0 - e, y, z0 - ez, e, w, z1 - z0 + 2 * ez);
                    Brin(d, cle, x1, y, z0 - ez, e, w, z1 - z0 + 2 * ez);
                }
                else
                {
                    double z = z0 + c.Position - w / 2, ex = r.Cerclage.Cercles.Any(x => x.Sens == SensCerclage.Longueur) ? e : 0,
                        ey = r.Cerclage.Cercles.Any(x => x.Sens == SensCerclage.Largeur) ? e : 0;
                    Brin(d, cle, x0 - ex - e, y0 - ey - e, z, x1 - x0 + 2 * (ex + e), e, w);
                    Brin(d, cle, x0 - ex - e, y1 + ey, z, x1 - x0 + 2 * (ex + e), e, w);
                    Brin(d, cle, x0 - ex - e, y0 - ey, z, e, y1 - y0 + 2 * ey, w);
                    Brin(d, cle, x1 + ex, y0 - ey, z, e, y1 - y0 + 2 * ey, w);
                }
            }
        }

        private static void Brin(DossierKit d, string cle, double x, double y, double z, double l, double w, double h)
        {
            d.Feuillards.Add(new ElementKit { Type = TypeElementKit.Feuillard, X = x, Y = y, Z = z, L = l, W = w, H = h, Niveau = -1, Cle = cle });
        }

        // ------------------------------------------------------------------ Nomenclature

        private static void Nomenclature(DossierKit d, KitSpec k, ResultatKit r)
        {
            List<LigneKit> l = d.Nomenclature;
            List<PanneauKit> modeles = ModelesPoses(k, r);
            for (int i = 0; i < modeles.Count; i++)
            {
                PanneauKit p = modeles[i];
                List<ElementKit> poses = d.Elements.Where(e => e.Cle == "P" + i).ToList();
                if (poses.Count == 0)
                    continue;
                l.Add(new LigneKit
                {
                    Cle = "P" + i, Designation = TexteKit.NomPanneau(p), Quantite = poses.Count,
                    Dimensions = string.Format(Fr, "{0} × {1} × {2}", Nb(Math.Max(p.Longueur, p.Largeur)), Nb(Math.Min(p.Longueur, p.Largeur)), Nb(p.Epaisseur)),
                    Poids = Kg(p.Poids), Pose = Couches(poses)
                });
            }
            if (r.NombreIntercalaires > 0)
                l.Add(new LigneKit
                {
                    Cle = "I", Designation = Langue.T("Intercalaire en carton"), Quantite = r.NombreIntercalaires,
                    Dimensions = string.Format(Fr, "{0} × {1} × {2}", Nb(r.Longueur), Nb(r.Largeur), Nb(k.EpaisseurIntercalaire)),
                    Poids = Kg(r.PoidsIntercalaires / r.NombreIntercalaires),
                    Pose = (k.IntercalairesDessusDessous ? Langue.T("entre les couches, au fond et dessus") : Langue.T("entre les couches")) + Decoupes(r)
                });
            if (r.NombreMousses > 0)
                l.Add(new LigneKit
                {
                    Cle = "M", Designation = Langue.T("Feuille de mousse"), Quantite = r.NombreMousses,
                    Dimensions = string.Format(Fr, "{0} × {1} × {2}", Nb(r.Longueur), Nb(r.Largeur), Nb(k.EpaisseurMousseCouches)),
                    Poids = Kg(r.Longueur * r.Largeur * k.EpaisseurMousseCouches / 1e9 * k.MousseDensite),
                    Pose = (k.MousseDessusDessous ? Langue.T("sur chaque couche, au fond et dessus") : Langue.T("sur chaque couche, contre les panneaux")) + Decoupes(r)
                });
            if (r.MousseChants > 0)
            {
                double volume = r.Hauteur * (r.EncombrementLongueur * r.EncombrementLargeur - r.Longueur * r.Largeur) / 1e9;
                l.Add(new LigneKit
                {
                    Cle = "MC", Designation = Langue.T("Bande de mousse des chants"), Quantite = 4,
                    Dimensions = string.Format(Fr, Langue.T("2 × {0} et 2 × {1}, {2} × {3} de section"), Nb(r.EncombrementLongueur),
                        Nb(r.EncombrementLargeur - 2 * r.MousseChants), Nb(r.MousseChants), Nb(r.Hauteur)),
                    Poids = Kg(volume * k.MousseDensite / 4), Pose = Langue.T("autour de la pile, contre les chants")
                });
            }
            if (k.Sachet)
                l.Add(new LigneKit
                {
                    Cle = "S", Designation = Langue.T("Sachet de quincaillerie"), Quantite = 1,
                    Dimensions = string.Format(Fr, "{0} × {1} × {2}", Nb(k.SachetLongueur), Nb(k.SachetLargeur), Nb(k.SachetEpaisseur)),
                    Poids = Kg(k.SachetPoids), Pose = TexteKit.PoseSachet(r)
                });
            foreach (IGrouping<string, ElementKit> g in d.Elements.Where(e => e.Type == TypeElementKit.Cale).GroupBy(e => e.Cle))
            {
                ElementKit e = g.First();
                bool sur = g.Key.EndsWith("s");
                l.Add(new LigneKit
                {
                    Cle = g.Key, Designation = Langue.T("Cale en polystyrène"), Quantite = g.Count(),
                    Dimensions = string.Format(Fr, "{0} × {1} × {2}", Nb(Math.Max(e.L, e.W)), Nb(Math.Min(e.L, e.W)), Nb(e.H)),
                    Poids = Kg(e.L * e.W * e.H / 1e9 * k.CalesDensite), Pose = sur ? Langue.T("sur le sachet") : Langue.T("à côté du sachet")
                });
            }
            CartonKit ct = r.Carton;
            if (ct.Style == StyleCarton.Couvercle)
                // Boîte à couvercle : deux pièces de carton.
                foreach (PatronCarton p in ct.Patrons)
                    l.Add(new LigneKit
                    {
                        Cle = "CT", Designation = p.Nom + Langue.T(" de la boîte"), Quantite = 1,
                        Dimensions = string.Format(Fr, Langue.T("{0} × {1}, côtés de {2}"), Nb(p.CentreLongueur), Nb(p.CentreLargeur), Nb(p.Cotes)),
                        Poids = Kg(p.Surface * k.GrammageCarton),
                        Pose = string.Format(Fr, Langue.T("ondulé {0} mm, à plat {1} × {2}"), Nb(k.EpaisseurCarton), Nb(p.Longueur), Nb(p.Hauteur))
                    });
            else
                l.Add(new LigneKit
                {
                    Cle = "CT", Designation = Langue.T("Carton ") + TexteKit.NomStyle(k.Style), Quantite = 1,
                    Dimensions = string.Format(Fr, Langue.T("ext. {0} × {1} × {2}"), Nb(ct.ExterieurLongueur), Nb(ct.ExterieurLargeur), Nb(ct.ExterieurHauteur)),
                    Poids = Kg(ct.Poids),
                    Pose = string.Format(Fr, Langue.T("ondulé {0} mm, patron {1} × {2}"), Nb(k.EpaisseurCarton), Nb(ct.PatronLongueur), Nb(ct.PatronHauteur))
                });
            if (r.Cerclage != null)
            {
                CerclageCartonSpec cs = k.Cerclage ?? new CerclageCartonSpec();
                double kgParMm = cs.Largeur * cs.Epaisseur / 1e9 * CalculCerclageCarton.MasseVolumique(cs.Matiere);
                foreach (IGrouping<SensCerclage, CercleCarton> g in r.Cerclage.Cercles.GroupBy(c => c.Sens))
                    l.Add(new LigneKit
                    {
                        Cle = "F" + (int)g.Key, Designation = string.Format(Fr, Langue.T("Cercle {0}, {1}"), CalculCerclage.NomSens(g.Key), CalculCerclageCarton.NomMatiere(cs.Matiere)),
                        Quantite = g.Count(),
                        Dimensions = string.Format(Fr, Langue.T("{0} de long, {1} × {2}"), Nb(g.Max(c => c.Developpe)), Nb(cs.Largeur), cs.Epaisseur.ToString("0.##", Fr)),
                        Poids = Kg(g.Max(c => c.Developpe) * kgParMm),
                        Pose = string.Format(Fr, Langue.T("à {0} mm"), string.Join(" ; ", g.Select(c => Nb(c.Position))))
                    });
                if (r.Cerclage.ProtegeCoins > 0)
                    l.Add(new LigneKit
                    {
                        Cle = "PC", Designation = Langue.T("Protège-coins"), Quantite = r.Cerclage.ProtegeCoins, Dimensions = "", Poids = "",
                        Pose = Langue.T("sous le feuillard, à chaque arête")
                    });
            }
            for (int i = 0; i < l.Count; i++)
                l[i].Repere = i + 1;
        }

        private static string Couches(IEnumerable<ElementKit> poses)
        {
            List<int> c = poses.Select(e => e.Couche).Distinct().OrderBy(x => x).ToList();
            return (c.Count > 1 ? Langue.T("couches ") : Langue.T("couche ")) + string.Join(", ", c);
        }

        // ------------------------------------------------------------------ Caractéristiques

        private static void Caracteristiques(DossierKit d, KitSpec k, ResultatKit r)
        {
            CartonKit c = r.Carton;
            List<string[]> l = d.Caracteristiques;
            if (!string.IsNullOrWhiteSpace(k.Nom))
                l.Add(new[] { Langue.T("Meuble"), k.Nom.Trim() });
            l.Add(new[] { Langue.T("Panneaux"), string.Format(Fr, Langue.T("{0} en {1} couche(s)"), r.NombrePanneaux, r.Couches.Count) });
            l.Add(new[] { Langue.T("Pile"), string.Format(Fr, "{0} × {1} × {2} mm", Nb(r.EncombrementLongueur), Nb(r.EncombrementLargeur), Nb(r.Hauteur)) });
            l.Add(new[] { Langue.T("Carton"), TexteKit.NomStyle(k.Style) + string.Format(Fr, Langue.T(", ondulé {0} mm"), Nb(k.EpaisseurCarton)) });
            l.Add(new[] { Langue.T("Intérieur"), string.Format(Fr, "{0} × {1} × {2} mm", Nb(c.InterieurLongueur), Nb(c.InterieurLargeur), Nb(c.InterieurHauteur)) });
            l.Add(new[] { Langue.T("Extérieur"), string.Format(Fr, "{0} × {1} × {2} mm", Nb(c.ExterieurLongueur), Nb(c.ExterieurLargeur), Nb(c.ExterieurHauteur)) });
            if (r.Cerclage != null && r.Cerclage.Cercles.Count > 0)
            {
                l.Add(new[] { Langue.T("Colis cerclé"), string.Format(Fr, "{0} × {1} × {2} mm", Nb(r.Cerclage.ColisLongueur), Nb(r.Cerclage.ColisLargeur), Nb(r.Cerclage.ColisHauteur)) });
                l.Add(new[] { Langue.T("Cerclage"), TexteKit.CerclageCourt(r.Cerclage) + string.Format(Fr, Langue.T(", {0:0.0} m de feuillard"), r.Cerclage.LongueurTotale) });
            }
            l.Add(new[] { Langue.T("Patron à plat"), string.Join(" + ", c.Patrons.Select(p => string.Format(Fr, "{0} × {1}", Nb(p.Longueur), Nb(p.Hauteur))))
                + string.Format(Fr, " mm, {0:0.00} m²", c.Surface) });
            l.Add(new[] { Langue.T("Poids du colis"), string.Format(Fr, "{0:0.0} kg", r.PoidsTotal)
                + (k.PoidsMax > 0 ? string.Format(Fr, Langue.T(" (maximum {0:0.0} kg)"), k.PoidsMax) : "") + (r.PoidsPanneauxInconnu ? Langue.T(", sous-estimé") : "") });
        }

        // ------------------------------------------------------------------ Étapes

        private static void Etapes(DossierKit d, KitSpec k, ResultatKit r)
        {
            List<ElementKit> posees = new List<ElementKit>();
            double em = k.EpaisseurMousseCouches, ei = k.EpaisseurIntercalaireCouches;
            Func<int, List<ElementKit>> niveau = rang => d.Elements.Where(e => e.Niveau == rang).ToList();
            Func<string, EtapePreparation> nouvelle = titre =>
            {
                EtapePreparation e = new EtapePreparation { Numero = d.Etapes.Count + 1, Titre = titre };
                d.Etapes.Add(e);
                return e;
            };
            // Vignette : la pile avant l'étape en traits fins, les pièces de l'étape en traits épais.
            Action<EtapePreparation, List<ElementKit>> vignette = (e, nouveaux) =>
            {
                if (nouveaux.Count == 0)
                    return;
                VignetteKit v = new VignetteKit();
                v.Fins.AddRange(posees);
                v.Epais.AddRange(nouveaux);
                d.Vignettes[e] = v;
                e.Vignette = true;
                posees.AddRange(nouveaux);
            };
            CartonKit ct = r.Carton;
            int n = 0;

            // 1. Le carton, la mousse des chants et ce qui va au fond.
            EtapePreparation p = nouvelle(Langue.T("Préparer le carton"));
            p.Consignes.AddRange(TexteKit.MontageCarton(k, ct));
            List<ElementKit> fond = d.Elements.Where(e => e.Type == TypeElementKit.MousseChant).ToList();
            if (r.MousseChants > 0)
                p.Consignes.Add(string.Format(Fr, Langue.T("Garnir les quatre côtés de mousse de {0} mm, sur {1} mm de haut."), Nb(r.MousseChants), Nb(r.Hauteur)));
            List<ElementKit> premier = niveau(0);
            if (premier.Count > 0 && premier.All(e => e.Type != TypeElementKit.Panneau))
            {
                if (premier.Any(e => e.Type == TypeElementKit.Intercalaire))
                    p.Consignes.Add(string.Format(Fr, Langue.T("Poser un intercalaire en carton au fond ({0} mm)."), Nb(ei)));
                if (premier.Any(e => e.Type == TypeElementKit.Mousse))
                    p.Consignes.Add(string.Format(Fr, Langue.T("Poser une feuille de mousse au fond ({0} mm)."), Nb(em)));
                fond.AddRange(premier);
                n = 1;
            }
            vignette(p, fond);
            // La mousse des chants masquerait les couches dans les vignettes suivantes.
            posees.RemoveAll(x => x.Type == TypeElementKit.MousseChant);

            // 2. Une étape par couche, avec les séparations posées dessus.
            for (int i = 0; i < r.Couches.Count; i++)
            {
                CoucheKit c = r.Couches[i];
                List<ElementKit> pieces = niveau(n++), apres = new List<ElementKit>();
                EtapePreparation e = nouvelle(string.Format(Fr, Langue.T("Couche {0} — panneaux de {1} mm"), c.Numero, Nb(c.Epaisseur)));
                if (c.Panneaux.Count <= 8)
                    foreach (PanneauPlace pp in c.Panneaux)
                        e.Consignes.Add(string.Format(Fr, Langue.T("n° {0} {1} ({2} × {3} mm) : coin avant gauche à {4} ; {5} mm{6}."), pp.Numero, TexteKit.NomPanneau(pp.Panneau),
                            Nb(pp.Place.Longueur), Nb(pp.Place.Largeur), Nb(pp.Place.X), Nb(pp.Place.Y), pp.Tourne ? Langue.T(", tourné d'un quart de tour") : ""));
                else
                    e.Consignes.Add(string.Format(Fr, Langue.T("Poser les panneaux n° {0} à {1} : {2} (voir le plan de la couche)."),
                        c.Panneaux.Min(x => x.Numero), c.Panneaux.Max(x => x.Numero), TexteKit.ContenuCouche(c)));
                if (c.Sachet != null && c.SachetSuite)
                    e.Consignes.Add(string.Format(Fr, Langue.T("Laisser libre le passage du sachet ({0} × {1} mm à {2} ; {3} mm)."),
                        Nb(c.Sachet.Longueur), Nb(c.Sachet.Largeur), Nb(c.Sachet.X), Nb(c.Sachet.Y)));
                else if (c.Sachet != null && r.CouchesSachet > 1)
                    e.Consignes.Add(string.Format(Fr, Langue.T("Loger le sachet de quincaillerie à {0} ; {1} mm : il traverse les couches {2} à {3}."),
                        Nb(c.Sachet.X), Nb(c.Sachet.Y), c.Numero, c.Numero + r.CouchesSachet - 1));
                else if (c.Sachet != null)
                    e.Consignes.Add(string.Format(Fr, Langue.T("Loger le sachet de quincaillerie à {0} ; {1} mm."), Nb(c.Sachet.X), Nb(c.Sachet.Y)));
                int cales = r.Cales.Count(x => x.Couche == c.Numero);
                if (cales > 0)
                    e.Consignes.Add(string.Format(Fr, Langue.T("Caler le sachet avec {0} cale(s) en polystyrène."), cales));
                if (c.Libres.Count > 0)
                    e.Consignes.Add(string.Format(Fr, Langue.T("Caler {0} zone(s) libre(s) avec des chutes de carton."), c.Libres.Count));
                if (c.Panneaux.Any(x => x.Panneau.Epaisseur < c.Epaisseur - 1e-6))
                    e.Consignes.Add(Langue.T("Compléter l'épaisseur des panneaux moins épais avec du carton."));
                if (n < d.NombreNiveaux && niveau(n).All(x => x.Type == TypeElementKit.Mousse || x.Type == TypeElementKit.Intercalaire))
                {
                    List<ElementKit> sep = niveau(n++);
                    Separations(e, sep, r, em, ei);
                    string decoupe = TexteKit.DecoupeSeparation(k, r, i);
                    if (decoupe != null)
                        e.Consignes.Add(decoupe);
                    apres.AddRange(sep);
                }
                vignette(e, pieces);
                posees.AddRange(apres);
            }

            // 3. Le sachet sur la pile.
            if (r.SachetDessus)
            {
                List<ElementKit> pieces = niveau(n++), apres = new List<ElementKit>();
                EtapePreparation e = nouvelle(Langue.T("Sachet de quincaillerie sur la pile"));
                e.Consignes.Add(Langue.T("Poser le sachet au milieu de la pile."));
                int cales = r.Cales.Count(x => x.Couche == 0);
                if (cales > 0)
                    e.Consignes.Add(string.Format(Fr, Langue.T("Caler le sachet avec {0} cale(s) en polystyrène."), cales));
                if (n < d.NombreNiveaux)
                {
                    List<ElementKit> sep = niveau(n++);
                    Separations(e, sep, r, em, ei);
                    apres.AddRange(sep);
                }
                vignette(e, pieces);
                posees.AddRange(apres);
            }

            // 4. Fermer, 5. cercler, 6. contrôler.
            EtapePreparation fermer = nouvelle(Langue.T("Fermer le carton"));
            fermer.Consignes.AddRange(TexteKit.FermetureCarton(k, ct));
            fermer.Consignes.Add(string.Format(Fr, Langue.T("Étiqueter le colis : {0}, {1:0.0} kg."), string.IsNullOrWhiteSpace(k.Nom) ? Langue.T("meuble en kit") : k.Nom.Trim(), r.PoidsTotal));
            VignetteKit vf = new VignetteKit();
            vf.Epais.Add(d.Carton);
            d.Vignettes[fermer] = vf;
            fermer.Vignette = true;

            if (r.Cerclage != null && r.Cerclage.Cercles.Count > 0)
            {
                EtapePreparation cercler = nouvelle(Langue.T("Cercler le carton"));
                CerclageCartonSpec cs = k.Cerclage ?? new CerclageCartonSpec();
                foreach (IGrouping<SensCerclage, CercleCarton> g in r.Cerclage.Cercles.GroupBy(c => c.Sens))
                    cercler.Consignes.Add(string.Format(Fr, Langue.T("{0} cercle(s) {1} à {2} mm du bord gauche ou arrière ({3} mm de feuillard chacun)."),
                        g.Count(), CalculCerclage.NomSens(g.Key), string.Join(" ; ", g.Select(c => Nb(c.Position))), Nb(g.Max(c => c.Developpe))));
                cercler.Consignes.Add(string.Format(Fr, Langue.T("Feuillard {0} {1} × {2} mm ; tendre puis souder ou sertir chaque cercle."),
                    CalculCerclageCarton.NomMatiere(cs.Matiere), Nb(cs.Largeur), cs.Epaisseur.ToString("0.##", Fr)));
                if (r.Cerclage.ProtegeCoins > 0)
                    cercler.Consignes.Add(string.Format(Fr, Langue.T("Glisser un protège-coins sous le feuillard à chaque arête ({0} en tout)."), r.Cerclage.ProtegeCoins));
                VignetteKit vc = new VignetteKit();
                vc.Fins.Add(d.Carton);
                vc.Epais.AddRange(d.Feuillards);
                d.Vignettes[cercler] = vc;
                cercler.Vignette = true;
            }

            EtapePreparation controle = nouvelle(Langue.T("Contrôler le colis"));
            controle.Consignes.Add(string.Format(Fr, Langue.T("Poids : {0:0.0} kg{1}."), r.PoidsTotal,
                k.PoidsMax > 0 ? string.Format(Fr, Langue.T(" (maximum {0:0.0} kg)"), k.PoidsMax) : ""));
            double[] colis = r.Cerclage != null && r.Cerclage.Cercles.Count > 0
                ? new[] { r.Cerclage.ColisLongueur, r.Cerclage.ColisLargeur, r.Cerclage.ColisHauteur }
                : new[] { ct.ExterieurLongueur, ct.ExterieurLargeur, ct.ExterieurHauteur };
            controle.Consignes.Add(string.Format(Fr, Langue.T("Dimensions : {0} × {1} × {2} mm."), Nb(colis[0]), Nb(colis[1]), Nb(colis[2])));
            if (r.TropLourd)
                controle.Consignes.Add(Langue.T("Le colis dépasse le poids maximal : partager le kit en plusieurs cartons."));
            if (r.PoidsPanneauxInconnu)
                controle.Consignes.Add(Langue.T("Poids de certains panneaux inconnu : peser le colis."));
        }

        private static void Separations(EtapePreparation e, List<ElementKit> sep, ResultatKit r, double em, double ei)
        {
            if (sep.Any(x => x.Type == TypeElementKit.Mousse))
                e.Consignes.Add(string.Format(Fr, Langue.T("Poser une feuille de mousse de {0} × {1} mm ({2} mm)."), Nb(r.Longueur), Nb(r.Largeur), Nb(em)));
            if (sep.Any(x => x.Type == TypeElementKit.Intercalaire))
                e.Consignes.Add(string.Format(Fr, Langue.T("Poser un intercalaire en carton de {0} × {1} mm ({2} mm)."), Nb(r.Longueur), Nb(r.Largeur), Nb(ei)));
        }
    }
}
