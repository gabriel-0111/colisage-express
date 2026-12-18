using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;

namespace CalageMeubles.Core
{
    /// <summary>Une place d'une pièce dans l'assemblage du colis en kit.</summary>
    public class PoseKit
    {
        /// <summary>Boîte visée {x0, x1, y0, y1, z0, z1} en mm, repère SolidWorks : X longueur, Y vertical, Z vers l'avant.</summary>
        public double[] Boite { get; set; }
        /// <summary>Pièce tournée d'un quart de tour autour de la verticale (sa longueur va selon Z).</summary>
        public bool Tourne { get; set; }
        /// <summary>Numéro du carton dans un assemblage de plusieurs cartons (0 pour le premier).</summary>
        public int Colis { get; set; }
    }

    /// <summary>Une pièce SolidWorks à créer (ou à réutiliser) pour l'assemblage du colis en kit.</summary>
    public class PieceKit
    {
        public PieceKit()
        {
            Plaques = new List<double[]>();
            Poses = new List<PoseKit>();
        }

        public TypeElementKit Type { get; set; }
        /// <summary>Nom du fichier .SLDPRT, sans dossier.</summary>
        public string Fichier { get; set; }
        public string Description { get; set; }
        /// <summary>Couleur SolidWorks : rouge, vert, bleu, ambiante, diffuse, spéculaire, brillance, transparence, émission.</summary>
        public double[] Couleur { get; set; }
        /// <summary>Volumes réunis pour faire la pièce {x0, x1, y0, y1, z0, z1} (mm), coin à l'origine ; chacun touche les précédents.</summary>
        public List<double[]> Plaques { get; private set; }
        public List<PoseKit> Poses { get; private set; }
        /// <summary>Étiquette figurée par la pièce (type Etiquette), et son dessin à appliquer en décalque.</summary>
        public PoseEtiquette Etiquette { get; set; }
        public EtiquettePlan Image { get; set; }

        /// <summary>Dimensions de la pièce selon X, Y, Z (mm).</summary>
        public double[] Dimensions
        {
            get
            {
                double[] b = DossierKit.Englober(Plaques);
                return new[] { b[1] - b[0], b[3] - b[2], b[5] - b[4] };
            }
        }
    }

    /// <summary>
    /// Assemblage SolidWorks du colis en kit, comme celui de la palette : chaque pièce (panneaux, intercalaires, mousse, sachet,
    /// cales, carton, feuillards) devient une pièce SolidWorks en volume, placée là où le calcul l'a posée. Calcul sans SolidWorks.
    /// </summary>
    public static class AssemblageKit
    {
        private static readonly CultureInfo Ci = CultureInfo.InvariantCulture;

        private static readonly double[] CouleurPanneau = { 0.89, 0.77, 0.59, 1, 1, 0.3, 0.3, 0, 0 };
        private static readonly double[] CouleurIntercalaire = { 0.69, 0.59, 0.44, 1, 1, 0.2, 0.2, 0, 0 };
        private static readonly double[] CouleurMousse = { 0.69, 0.84, 0.63, 1, 1, 0.2, 0.2, 0, 0 };
        private static readonly double[] CouleurSachet = { 0.27, 0.55, 0.84, 1, 1, 0.5, 0.4, 0.2, 0 };
        private static readonly double[] CouleurCale = { 0.93, 0.93, 0.89, 1, 1, 0.2, 0.2, 0, 0 };
        private static readonly double[] CouleurCarton = { 0.77, 0.59, 0.35, 1, 1, 0.2, 0.2, 0.55, 0 };
        private static readonly double[] CouleurPP = { 0.16, 0.37, 0.75, 1, 1, 0.5, 0.4, 0, 0 };
        private static readonly double[] CouleurPET = { 0.16, 0.55, 0.31, 1, 1, 0.5, 0.4, 0, 0 };

        /// <summary>Rotation d'un quart de tour autour de la verticale (convention SolidWorks p' = p·R), ou l'identité.</summary>
        public static double[] Rotation(bool tourne)
        {
            return tourne ? new double[] { 0, 0, -1, 0, 1, 0, 1, 0, 0 } : new double[] { 1, 0, 0, 0, 1, 0, 0, 0, 1 };
        }

        /// <summary>Nom de fichier sûr : caractères interdits remplacés, longueur limitée.</summary>
        public static string NomFichier(string nom)
        {
            string s = string.IsNullOrWhiteSpace(nom) ? "Piece" : nom.Trim();
            foreach (char c in Path.GetInvalidFileNameChars())
                s = s.Replace(c, '-');
            s = s.Replace('.', '-');
            if (s.Length > 90)
                s = s.Substring(0, 90).Trim();
            return s + ".SLDPRT";
        }

        private static string Mm(double v)
        {
            return Math.Round(v, 1).ToString("0.#", Ci);
        }

        public static List<PieceKit> Pieces(DossierKit d)
        {
            List<PieceKit> pieces = new List<PieceKit>();
            if (d == null)
                return pieces;
            Dictionary<string, PieceKit> parFichier = new Dictionary<string, PieceKit>(StringComparer.OrdinalIgnoreCase);
            Dictionary<string, string> noms = d.Nomenclature.GroupBy(l => l.Cle).ToDictionary(g => g.Key, g => g.First().Designation);

            foreach (ElementKit e in d.Elements)
            {
                // Pièce dessinée la longueur selon X : un élément plus large que long est posé tourné.
                bool tourne = e.W > e.L + 1e-6;
                double lx = Math.Max(e.L, e.W), wz = Math.Min(e.L, e.W);
                string nom;
                double[] couleur;
                switch (e.Type)
                {
                    case TypeElementKit.Panneau:
                        string designation;
                        nom = (noms.TryGetValue(e.Cle ?? "", out designation) && !string.IsNullOrWhiteSpace(designation) ? designation.Trim() : "Panneau");
                        nom = "Panneau " + nom;
                        couleur = CouleurPanneau;
                        break;
                    case TypeElementKit.Intercalaire: nom = "Intercalaire carton"; couleur = CouleurIntercalaire; break;
                    case TypeElementKit.Mousse: nom = "Mousse"; couleur = CouleurMousse; break;
                    case TypeElementKit.MousseChant: nom = "Mousse chant"; couleur = CouleurMousse; break;
                    case TypeElementKit.Sachet: nom = "Sachet quincaillerie"; couleur = CouleurSachet; break;
                    case TypeElementKit.Cale: nom = "Cale polystyrene"; couleur = CouleurCale; break;
                    default: nom = e.Type.ToString(); couleur = CouleurPanneau; break;
                }
                string fichier = NomFichier(string.Format(Ci, "{0} {1}x{2}x{3}", nom, Mm(lx), Mm(wz), Mm(e.H)));
                PieceKit p;
                if (!parFichier.TryGetValue(fichier, out p))
                {
                    p = new PieceKit { Type = e.Type, Fichier = fichier, Couleur = couleur, Description = string.Format(Ci, "{0}, {1} x {2} x {3} mm", nom, Mm(lx), Mm(wz), Mm(e.H)) };
                    p.Plaques.Add(new[] { 0, lx, 0, e.H, 0, wz });
                    parFichier[fichier] = p;
                    pieces.Add(p);
                }
                p.Poses.Add(new PoseKit { Boite = e.Boite(0), Tourne = tourne });
            }

            Carton(d, pieces);
            Feuillards(d, pieces);
            pieces.AddRange(CalculEtiquettes.Pieces(d.Etiquettes));
            return pieces;
        }

        /// <summary>
        /// Plusieurs cartons dans le même assemblage : chaque colis (carton, contenu et feuillards) est décalé pour laisser
        /// « espacement » mm avec le précédent, côte à côte (vers l'arrière), bout à bout (vers la droite) ou empilés.
        /// Les pièces identiques d'un carton à l'autre ne font qu'un fichier.
        /// </summary>
        public static List<PieceKit> Pieces(IList<DossierKit> dossiers, double espacement, DispositionCartons disposition)
        {
            List<PieceKit> toutes = new List<PieceKit>();
            Dictionary<string, PieceKit> parFichier = new Dictionary<string, PieceKit>(StringComparer.OrdinalIgnoreCase);
            // Axe de rangement dans la boîte {x0, x1, y0, y1, z0, z1} : X longueur, Y vertical, Z vers l'avant.
            int axe = disposition == DispositionCartons.BoutABout ? 0 : disposition == DispositionCartons.Empiles ? 1 : 2;
            // Côte à côte : le carton suivant va derrière (Z décroissant) ; sinon vers +X ou vers le haut.
            int sens = axe == 2 ? -1 : 1;
            double curseur = 0;
            bool premier = true;
            int numero = -1;
            foreach (DossierKit d in dossiers.Where(x => x != null))
            {
                List<PieceKit> pieces = Pieces(d);
                List<double[]> poses = pieces.SelectMany(p => p.Poses.Select(x => x.Boite)).ToList();
                if (poses.Count == 0)
                    continue;
                numero++;
                double[] b = DossierKit.Englober(poses);
                double min = b[2 * axe], max = b[2 * axe + 1];
                double decalage = premier ? 0 : sens > 0 ? curseur - min : curseur - max;
                curseur = sens > 0 ? max + decalage + espacement : min + decalage - espacement;
                premier = false;
                foreach (PieceKit p in pieces)
                {
                    PieceKit cible;
                    if (!parFichier.TryGetValue(p.Fichier, out cible))
                    {
                        cible = new PieceKit { Type = p.Type, Fichier = p.Fichier, Couleur = p.Couleur, Description = p.Description, Etiquette = p.Etiquette, Image = p.Image };
                        cible.Plaques.AddRange(p.Plaques);
                        parFichier[p.Fichier] = cible;
                        toutes.Add(cible);
                    }
                    foreach (PoseKit pose in p.Poses)
                    {
                        double[] bo = (double[])pose.Boite.Clone();
                        bo[2 * axe] += decalage;
                        bo[2 * axe + 1] += decalage;
                        cible.Poses.Add(new PoseKit { Boite = bo, Tourne = pose.Tourne, Colis = numero });
                    }
                }
            }
            return toutes;
        }

        public static string NomDisposition(DispositionCartons d)
        {
            switch (d)
            {
                case DispositionCartons.BoutABout: return Langue.T("Bout à bout (selon la longueur)");
                case DispositionCartons.Empiles: return Langue.T("Empilés");
                default: return Langue.T("Côte à côte (l'un derrière l'autre)");
            }
        }

        /// <summary>Carton selon son style : une boîte fermée (caisse, portefeuille), ou un fond et un couvercle.</summary>
        private static void Carton(DossierKit d, List<PieceKit> pieces)
        {
            CartonKit ct = d.Resultat.Carton;
            ElementKit e = d.Carton;
            double ep = Math.Max(0.5, d.Kit.EpaisseurCarton);
            double[] b = e.Boite(0);
            string ext = string.Format(Ci, "{0}x{1}x{2}", Mm(e.L), Mm(e.W), Mm(e.H));
            string style = ct.Style == StyleCarton.RabatsRecouvrants ? "FEFCO 0203" : ct.Style == StyleCarton.Livre ? "portefeuille" : "FEFCO 0201";
            if (ct.Style == StyleCarton.Couvercle)
            {
                // Fond : plateau ouvert en haut, sous le couvercle.
                double lf = e.L - 2 * ep, wf = e.W - 2 * ep, hf = e.H - ep;
                PieceKit fond = new PieceKit { Type = TypeElementKit.Carton, Couleur = CouleurCarton };
                fond.Fichier = NomFichier(string.Format(Ci, "Carton fond {0}x{1}x{2} ep{3}", Mm(lf), Mm(wf), Mm(hf), Mm(ep)));
                fond.Description = string.Format(Ci, "Fond de boite a couvercle, {0} x {1} x {2} mm, carton {3} mm", Mm(lf), Mm(wf), Mm(hf), Mm(ep));
                Bac(fond.Plaques, lf, hf, wf, ep, false);
                fond.Poses.Add(new PoseKit { Boite = new[] { b[0] + ep, b[1] - ep, b[2], b[2] + hf, b[4] + ep, b[5] - ep } });
                pieces.Add(fond);
                // Couvercle : plateau retourné, emboîté par-dessus le fond.
                double hc = Math.Max(Math.Min(2 * ep, e.H), Math.Min(e.H, ct.HauteurCouvercle));
                PieceKit couvercle = new PieceKit { Type = TypeElementKit.Carton, Couleur = CouleurCarton };
                couvercle.Fichier = NomFichier(string.Format(Ci, "Carton couvercle {0}x{1}x{2} ep{3}", Mm(e.L), Mm(e.W), Mm(hc), Mm(ep)));
                couvercle.Description = string.Format(Ci, "Couvercle de boite, {0} x {1} x {2} mm, carton {3} mm", Mm(e.L), Mm(e.W), Mm(hc), Mm(ep));
                Bac(couvercle.Plaques, e.L, hc, e.W, ep, true);
                couvercle.Poses.Add(new PoseKit { Boite = new[] { b[0], b[1], b[3] - hc, b[3], b[4], b[5] } });
                pieces.Add(couvercle);
                return;
            }
            // Caisse ou portefeuille : boîte fermée, parois doublées là où le carton se recouvre.
            double pl = ct.ParoiLongueur > 0 ? ct.ParoiLongueur : ep, pw = ct.ParoiLargeur > 0 ? ct.ParoiLargeur : ep;
            PieceKit boite = new PieceKit { Type = TypeElementKit.Carton, Couleur = CouleurCarton };
            boite.Fichier = NomFichier(string.Format(Ci, "Carton {0} {1} ep{2}", style, ext, Mm(ep)));
            boite.Description = string.Format(Ci, "Carton {0}, exterieur {1} x {2} x {3} mm, carton {4} mm", style, Mm(e.L), Mm(e.W), Mm(e.H), Mm(ep));
            double l = e.L, h = e.H, w = e.W;
            boite.Plaques.Add(new[] { 0, l, 0, ep, 0, w });
            boite.Plaques.Add(new[] { 0, pl, ep, h - ep, 0, w });
            boite.Plaques.Add(new[] { l - pl, l, ep, h - ep, 0, w });
            boite.Plaques.Add(new[] { pl, l - pl, ep, h - ep, 0, pw });
            boite.Plaques.Add(new[] { pl, l - pl, ep, h - ep, w - pw, w });
            boite.Plaques.Add(new[] { 0, l, h - ep, h, 0, w });
            boite.Poses.Add(new PoseKit { Boite = b });
            pieces.Add(boite);
        }

        /// <summary>Plateau aux côtés relevés (l × h × w), ouvert en haut, ou en bas s'il est retourné (couvercle).</summary>
        private static void Bac(List<double[]> plaques, double l, double h, double w, double ep, bool retourne)
        {
            double y0 = retourne ? 0 : ep, y1 = retourne ? h - ep : h;
            plaques.Add(retourne ? new[] { 0, l, h - ep, h, 0, w } : new[] { 0, l, 0, ep, 0, w });
            plaques.Add(new[] { 0, ep, y0, y1, 0, w });
            plaques.Add(new[] { l - ep, l, y0, y1, 0, w });
            plaques.Add(new[] { ep, l - ep, y0, y1, 0, ep });
            plaques.Add(new[] { ep, l - ep, y0, y1, w - ep, w });
        }

        /// <summary>Un cercle de feuillard par pièce (ses quatre brins réunis en cadre), une pièce par taille.</summary>
        private static void Feuillards(DossierKit d, List<PieceKit> pieces)
        {
            CerclageCartonSpec cs = d.Kit.Cerclage ?? new CerclageCartonSpec();
            double[] couleur = cs.Matiere == MatiereFeuillard.Polyester ? CouleurPET : CouleurPP;
            for (int i = 0; i + 3 < d.Feuillards.Count; i += 4)
            {
                // Ordre des brins : dessus, côté, dessous, côté, pour que chacun touche les précédents.
                List<double[]> brins = new[] { 0, 2, 1, 3 }.Select(j => d.Feuillards[i + j].Boite(0)).ToList();
                double[] b = DossierKit.Englober(brins);
                string taille = string.Format(Ci, "{0}x{1}x{2}", Mm(b[1] - b[0]), Mm(b[3] - b[2]), Mm(b[5] - b[4]));
                string fichier = NomFichier(string.Format(Ci, "Feuillard {0}x{1} cercle {2}", Mm(cs.Largeur), cs.Epaisseur.ToString("0.##", Ci), taille));
                PieceKit p = pieces.FirstOrDefault(x => string.Equals(x.Fichier, fichier, StringComparison.OrdinalIgnoreCase));
                if (p == null)
                {
                    p = new PieceKit { Type = TypeElementKit.Feuillard, Fichier = fichier, Couleur = couleur };
                    p.Description = string.Format(Ci, "Cercle de feuillard {0} x {1} mm autour du carton, {2} mm", Mm(cs.Largeur), cs.Epaisseur.ToString("0.##", Ci), taille.Replace("x", " x "));
                    foreach (double[] r in brins)
                        p.Plaques.Add(new[] { r[0] - b[0], r[1] - b[0], r[2] - b[2], r[3] - b[2], r[4] - b[4], r[5] - b[4] });
                    pieces.Add(p);
                }
                p.Poses.Add(new PoseKit { Boite = b });
            }
        }

        /// <summary>Dimensions de la pièce une fois posée (selon X, Y, Z) : longueur et largeur échangées si elle est tournée.</summary>
        public static double[] DimensionsPosees(PieceKit p, PoseKit pose)
        {
            double[] dim = p.Dimensions;
            return pose.Tourne ? new[] { dim[2], dim[1], dim[0] } : dim;
        }

        public static int NombreComposants(List<PieceKit> pieces)
        {
            return pieces.Sum(p => p.Poses.Count);
        }
    }
}
