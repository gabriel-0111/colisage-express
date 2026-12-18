using System;
using System.Reflection;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text;

namespace CalageMeubles.Core
{
    /// <summary>Face du colis où coller les étiquettes. Avant = face vue de face (Z+), gauche = côté X−, dessus = Y+.</summary>
    [Obfuscation(Exclude = true, ApplyToMembers = true)]
    public enum FaceEtiquette
    {
        Avant = 0,
        Arriere = 1,
        Gauche = 2,
        Droite = 3,
        Dessus = 4
    }

    [Obfuscation(Exclude = true, ApplyToMembers = true)]

    public enum NatureEtiquette
    {
        Manutention,
        Expedition
    }

    /// <summary>Une étiquette collée sur une face du colis (mm, repère SolidWorks : X longueur, Y vertical, Z vers l'avant).</summary>
    public class PoseEtiquette
    {
        public NatureEtiquette Nature { get; set; }
        public FaceEtiquette Face { get; set; }
        /// <summary>Largeur et hauteur de l'étiquette posée, vue en face de sa face (mm).</summary>
        public double Largeur { get; set; }
        public double Hauteur { get; set; }
        /// <summary>Étiquette couchée (tournée d'un quart de tour) parce que la face est trop basse pour la poser debout.</summary>
        public bool Paysage { get; set; }
        /// <summary>Plaque de l'étiquette {x0, x1, y0, y1, z0, z1}, collée contre la face, à l'extérieur.</summary>
        public double[] Boite { get; set; }

        /// <summary>« M » pour la manutention, « E » pour l'expédition : repère sur les vues de la mise en plan.</summary>
        public string Repere
        {
            get { return Nature == NatureEtiquette.Manutention ? "M" : "E"; }
        }

        /// <summary>Normale extérieure de la face.</summary>
        public double[] Normale
        {
            get { return CalculEtiquettes.Normale(Face); }
        }

        /// <summary>Les quatre coins de l'étiquette sur sa face extérieure, dans l'ordre du contour.</summary>
        public double[][] Coins()
        {
            double[] b = Boite;
            switch (Face)
            {
                case FaceEtiquette.Avant:
                    return new[] { new[] { b[0], b[2], b[5] }, new[] { b[1], b[2], b[5] }, new[] { b[1], b[3], b[5] }, new[] { b[0], b[3], b[5] } };
                case FaceEtiquette.Arriere:
                    return new[] { new[] { b[0], b[2], b[4] }, new[] { b[1], b[2], b[4] }, new[] { b[1], b[3], b[4] }, new[] { b[0], b[3], b[4] } };
                case FaceEtiquette.Gauche:
                    return new[] { new[] { b[0], b[2], b[4] }, new[] { b[0], b[2], b[5] }, new[] { b[0], b[3], b[5] }, new[] { b[0], b[3], b[4] } };
                case FaceEtiquette.Droite:
                    return new[] { new[] { b[1], b[2], b[4] }, new[] { b[1], b[2], b[5] }, new[] { b[1], b[3], b[5] }, new[] { b[1], b[3], b[4] } };
                default:
                    return new[] { new[] { b[0], b[3], b[4] }, new[] { b[1], b[3], b[4] }, new[] { b[1], b[3], b[5] }, new[] { b[0], b[3], b[5] } };
            }
        }
    }

    /// <summary>Les étiquettes d'un colis posées sur ses faces, avec ce qu'il faut pour les dessiner.</summary>
    public class EtiquettesColis
    {
        public EtiquettesColis()
        {
            Poses = new List<PoseEtiquette>();
            Remarques = new List<string>();
        }

        public EtiquettesSpec Spec { get; set; }
        /// <summary>Le colis étiqueté (numéro et total pour l'étiquette d'expédition), ou null.</summary>
        public InfosColis Colis { get; set; }
        /// <summary>Encombrement de la face étiquetée du colis {x0, x1, y0, y1, z0, z1} (mm).</summary>
        public double[] Boite { get; set; }
        public List<PoseEtiquette> Poses { get; private set; }
        public List<string> Remarques { get; private set; }

        /// <summary>Faces réellement étiquetées, dans l'ordre.</summary>
        public List<FaceEtiquette> Faces
        {
            get { return Poses.Select(p => p.Face).Distinct().ToList(); }
        }

        /// <summary>Dessin de l'étiquette (le même que celui imprimé).</summary>
        public EtiquettePlan Plan(NatureEtiquette nature)
        {
            return CalculEtiquettes.Plan(Spec, nature, Colis);
        }

        /// <summary>Exemple : « 2 par face (manutention, expédition) sur les faces avant et arrière, 100 × 150 mm ».</summary>
        public string Resume()
        {
            if (Poses.Count == 0)
                return "";
            double[] t = Spec.Taille;
            List<string> natures = Poses.Select(p => p.Nature).Distinct().Select(n => n == NatureEtiquette.Manutention ? Langue.T("manutention (M)") : Langue.T("expédition (E)")).ToList();
            List<FaceEtiquette> faces = Faces;
            return string.Format(Langue.Culture, Langue.T("{0} par face ({1}), {2} : {3} × {4} mm"),
                natures.Count, string.Join(", ", natures), CalculEtiquettes.NomFaces(faces),
                t[0].ToString("#,##0.#", Langue.Culture), t[1].ToString("#,##0.#", Langue.Culture));
        }
    }

    public static partial class CalculEtiquettes
    {
        /// <summary>Épaisseur de la plaque qui figure l'étiquette dans l'assemblage (mm).</summary>
        public const double EpaisseurPlaque = 0.5;

        public static readonly FaceEtiquette[] ToutesLesFaces = { FaceEtiquette.Avant, FaceEtiquette.Arriere, FaceEtiquette.Gauche, FaceEtiquette.Droite, FaceEtiquette.Dessus };

        public static string NomFace(FaceEtiquette f)
        {
            switch (f)
            {
                case FaceEtiquette.Arriere: return Langue.T("arrière");
                case FaceEtiquette.Gauche: return Langue.T("gauche");
                case FaceEtiquette.Droite: return Langue.T("droite");
                case FaceEtiquette.Dessus: return Langue.T("dessus");
                default: return Langue.T("avant");
            }
        }

        /// <summary>Libellé de la liste des faces, par exemple « faces avant et arrière » ou « face dessus ».</summary>
        public static string NomFaces(IList<FaceEtiquette> faces)
        {
            if (faces.Count == 0)
                return "—";
            List<string> noms = faces.Select(NomFace).ToList();
            string liste = noms.Count == 1 ? noms[0] : string.Join(", ", noms.Take(noms.Count - 1)) + Langue.T(" et ") + noms[noms.Count - 1];
            return (faces.Count == 1 ? Langue.T("face ") : Langue.T("faces ")) + liste;
        }

        /// <summary>Choix de la liste « Face » de l'onglet Étiquettes.</summary>
        public static string NomChoixFace(FaceEtiquette f)
        {
            switch (f)
            {
                case FaceEtiquette.Arriere: return Langue.T("Arrière");
                case FaceEtiquette.Gauche: return Langue.T("Gauche (côté X−)");
                case FaceEtiquette.Droite: return Langue.T("Droite (côté X+)");
                case FaceEtiquette.Dessus: return Langue.T("Dessus");
                default: return Langue.T("Avant (vue de face)");
            }
        }

        public static double[] Normale(FaceEtiquette f)
        {
            switch (f)
            {
                case FaceEtiquette.Arriere: return new double[] { 0, 0, -1 };
                case FaceEtiquette.Gauche: return new double[] { -1, 0, 0 };
                case FaceEtiquette.Droite: return new double[] { 1, 0, 0 };
                case FaceEtiquette.Dessus: return new double[] { 0, 1, 0 };
                default: return new double[] { 0, 0, 1 };
            }
        }

        public static FaceEtiquette Opposee(FaceEtiquette f)
        {
            switch (f)
            {
                case FaceEtiquette.Avant: return FaceEtiquette.Arriere;
                case FaceEtiquette.Arriere: return FaceEtiquette.Avant;
                case FaceEtiquette.Gauche: return FaceEtiquette.Droite;
                case FaceEtiquette.Droite: return FaceEtiquette.Gauche;
                default: return FaceEtiquette.Avant;
            }
        }

        /// <summary>
        /// Faces étiquetées, une par exemplaire : la face choisie, puis la face opposée, puis les deux autres côtés.
        /// Depuis le dessus : le dessus, puis l'avant, l'arrière et la droite.
        /// </summary>
        public static List<FaceEtiquette> Faces(EtiquettesSpec s)
        {
            FaceEtiquette f = s.Face;
            List<FaceEtiquette> ordre;
            switch (f)
            {
                case FaceEtiquette.Avant: ordre = new List<FaceEtiquette> { FaceEtiquette.Avant, FaceEtiquette.Arriere, FaceEtiquette.Droite, FaceEtiquette.Gauche }; break;
                case FaceEtiquette.Arriere: ordre = new List<FaceEtiquette> { FaceEtiquette.Arriere, FaceEtiquette.Avant, FaceEtiquette.Gauche, FaceEtiquette.Droite }; break;
                case FaceEtiquette.Gauche: ordre = new List<FaceEtiquette> { FaceEtiquette.Gauche, FaceEtiquette.Droite, FaceEtiquette.Avant, FaceEtiquette.Arriere }; break;
                case FaceEtiquette.Droite: ordre = new List<FaceEtiquette> { FaceEtiquette.Droite, FaceEtiquette.Gauche, FaceEtiquette.Arriere, FaceEtiquette.Avant }; break;
                default: ordre = new List<FaceEtiquette> { FaceEtiquette.Dessus, FaceEtiquette.Avant, FaceEtiquette.Arriere, FaceEtiquette.Droite }; break;
            }
            int n = Math.Max(1, Math.Min(EtiquettesSpec.MaxExemplaires, s.Exemplaires));
            return ordre.Take(n).ToList();
        }

        /// <summary>Le dessin d'une étiquette : manutention, ou expédition du colis donné.</summary>
        public static EtiquettePlan Plan(EtiquettesSpec s, NatureEtiquette nature, InfosColis colis)
        {
            double[] t = s.Taille;
            if (nature == NatureEtiquette.Manutention)
                return Manutention(s, t[0], t[1]);
            return Expedition(s, colis ?? new InfosColis { Numero = 1, Total = 1 }, t[0], t[1]);
        }

        /// <summary>Taille (horizontale, verticale) d'une face de la boîte, vue en face.</summary>
        public static double[] TailleFace(FaceEtiquette f, double[] b)
        {
            switch (f)
            {
                case FaceEtiquette.Gauche:
                case FaceEtiquette.Droite: return new[] { b[5] - b[4], b[3] - b[2] };
                case FaceEtiquette.Dessus: return new[] { b[1] - b[0], b[5] - b[4] };
                default: return new[] { b[1] - b[0], b[3] - b[2] };
            }
        }

        /// <summary>
        /// Rectangle (u0, v0)-(u1, v1) d'une face, vu en face (u vers la droite, v vers le haut ; sur le dessus, v vers l'arrière),
        /// en plaque collée contre la face, à l'extérieur.
        /// </summary>
        public static double[] PlaqueSurFace(FaceEtiquette f, double[] b, double u0, double v0, double u1, double v1)
        {
            double e = EpaisseurPlaque;
            switch (f)
            {
                case FaceEtiquette.Arriere: return new[] { b[1] - u1, b[1] - u0, b[2] + v0, b[2] + v1, b[4] - e, b[4] };
                case FaceEtiquette.Gauche: return new[] { b[0] - e, b[0], b[2] + v0, b[2] + v1, b[4] + u0, b[4] + u1 };
                case FaceEtiquette.Droite: return new[] { b[1], b[1] + e, b[2] + v0, b[2] + v1, b[5] - u1, b[5] - u0 };
                case FaceEtiquette.Dessus: return new[] { b[0] + u0, b[0] + u1, b[3], b[3] + e, b[5] - v1, b[5] - v0 };
                default: return new[] { b[0] + u0, b[0] + u1, b[2] + v0, b[2] + v1, b[5], b[5] + e };
            }
        }

        /// <summary>
        /// Rectangles {u0, v0, u1, v1} de n étiquettes sur une face U × V, ou null si elles n'y tiennent pas : côte à côte debout,
        /// côte à côte couchées, puis l'une au-dessus de l'autre. Sur un côté, le groupe est un peu au-dessus du milieu.
        /// </summary>
        public static List<double[]> Disposer(double U, double V, int n, double w, double h, bool dessus, out bool paysage)
        {
            paysage = false;
            if (n <= 0 || U <= 0 || V <= 0)
                return null;
            double marge = Math.Min(30, Math.Max(5, 0.06 * Math.Min(U, V)));
            double ecart = Math.Min(20, Math.Max(5, 0.04 * U));
            // {en ligne, couchée}
            bool[][] essais = { new[] { true, false }, new[] { true, true }, new[] { false, false }, new[] { false, true } };
            foreach (bool[] essai in essais)
            {
                bool ligne = essai[0], couche = essai[1];
                double lw = couche ? h : w, lh = couche ? w : h;
                double tw = ligne ? n * lw + (n - 1) * ecart : lw;
                double th = ligne ? lh : n * lh + (n - 1) * ecart;
                if (tw > U - 2 * marge + 1e-9 || th > V - 2 * marge + 1e-9)
                    continue;
                paysage = couche;
                double u0 = (U - tw) / 2;
                double vc = dessus ? V / 2 : Math.Max(marge + th / 2, Math.Min(V - marge - th / 2, 0.62 * V));
                double vHaut = vc + th / 2;
                List<double[]> r = new List<double[]>();
                for (int i = 0; i < n; i++)
                {
                    if (ligne)
                        r.Add(new[] { u0 + i * (lw + ecart), vHaut - lh, u0 + i * (lw + ecart) + lw, vHaut });
                    else
                        r.Add(new[] { u0, vHaut - (i + 1) * lh - i * ecart, u0 + lw, vHaut - i * lh - i * ecart });
                }
                return r;
            }
            return null;
        }

        /// <summary>
        /// Étiquettes collées sur le colis de boîte « boite » : manutention puis expédition, côte à côte, sur chaque face de
        /// Faces(s). Une face trop petite renvoie ses étiquettes sur le dessus (s'il n'est pas déjà étiqueté), avec une remarque.
        /// </summary>
        public static EtiquettesColis SurColis(EtiquettesSpec s, InfosColis colis, double[] boite)
        {
            EtiquettesColis r = new EtiquettesColis { Spec = s, Colis = colis, Boite = boite };
            if (s == null || !s.SurColis || !s.Actif || boite == null || Verifier(s).Count > 0)
                return r;
            List<NatureEtiquette> natures = new List<NatureEtiquette>();
            if (s.AvecPictogrammes)
                natures.Add(NatureEtiquette.Manutention);
            if (s.Expedition)
                natures.Add(NatureEtiquette.Expedition);
            double[] t = s.Taille;
            List<FaceEtiquette> voulues = Faces(s);
            HashSet<FaceEtiquette> prises = new HashSet<FaceEtiquette>();
            foreach (FaceEtiquette voulue in voulues)
            {
                FaceEtiquette f = voulue;
                bool paysage = false;
                double[] taille = TailleFace(f, boite);
                List<double[]> rect = prises.Contains(f) ? null : Disposer(taille[0], taille[1], natures.Count, t[0], t[1], f == FaceEtiquette.Dessus, out paysage);
                if (rect == null && f != FaceEtiquette.Dessus && !voulues.Contains(FaceEtiquette.Dessus) && !prises.Contains(FaceEtiquette.Dessus))
                {
                    double[] td = TailleFace(FaceEtiquette.Dessus, boite);
                    rect = Disposer(td[0], td[1], natures.Count, t[0], t[1], true, out paysage);
                    if (rect != null)
                    {
                        r.Remarques.Add(string.Format(Langue.T("Étiquettes : la face {0} est trop petite pour des étiquettes de {1} × {2} mm ; elles sont posées sur le dessus."),
                            NomFace(f), Nb(t[0]), Nb(t[1])));
                        f = FaceEtiquette.Dessus;
                    }
                }
                if (rect == null)
                {
                    if (!prises.Contains(f))
                        r.Remarques.Add(string.Format(Langue.T("Étiquettes : la face {0} est trop petite pour des étiquettes de {1} × {2} mm ; rien n'y est posé."),
                            NomFace(f), Nb(t[0]), Nb(t[1])));
                    continue;
                }
                prises.Add(f);
                for (int i = 0; i < natures.Count; i++)
                {
                    double[] q = rect[i];
                    r.Poses.Add(new PoseEtiquette
                    {
                        Nature = natures[i],
                        Face = f,
                        Largeur = q[2] - q[0],
                        Hauteur = q[3] - q[1],
                        Paysage = paysage,
                        Boite = PlaqueSurFace(f, boite, q[0], q[1], q[2], q[3])
                    });
                }
            }
            return r;
        }

        /// <summary>Encombrement de la charge d'une palette pleine (meubles et film, sans la palette ni les cornières) : là où l'on colle les étiquettes.</summary>
        public static double[] Charge(PalettePleine c, ModeleMeuble m, PaletteSpec p, CornieresSpec cs)
        {
            List<double[]> boites = CalculEclate.Pieces(c, m, p, cs)
                .Where(x => x.Type == PieceNomenclature.Meuble || x.Type == PieceNomenclature.Film).Select(x => x.Boite).ToList();
            return boites.Count == 0 ? null : DossierKit.Englober(boites);
        }

        // ------------------------------------------------------------------ Pièces de l'assemblage

        private static readonly double[] CouleurExpedition = { 0.97, 0.97, 0.95, 1, 1, 0.3, 0.3, 0, 0 };
        private static readonly double[] CouleurManutention = { 0.98, 0.62, 0.25, 1, 1, 0.3, 0.3, 0, 0 };

        /// <summary>
        /// Une pièce SolidWorks par étiquette et par sens de face (plaque de 0,5 mm, avec l'image de l'étiquette en décalque).
        /// Le nom du fichier porte une empreinte du contenu : une étiquette modifiée donne un nouveau fichier.
        /// </summary>
        public static List<PieceKit> Pieces(EtiquettesColis e)
        {
            List<PieceKit> pieces = new List<PieceKit>();
            if (e == null || e.Poses.Count == 0)
                return pieces;
            Dictionary<NatureEtiquette, EtiquettePlan> plans = new Dictionary<NatureEtiquette, EtiquettePlan>();
            CultureInfo ci = CultureInfo.InvariantCulture;
            foreach (PoseEtiquette p in e.Poses)
            {
                EtiquettePlan plan;
                if (!plans.TryGetValue(p.Nature, out plan))
                    plans[p.Nature] = plan = e.Plan(p.Nature);
                double[] b = p.Boite;
                double dx = b[1] - b[0], dy = b[3] - b[2], dz = b[5] - b[4];
                string nom = p.Nature == NatureEtiquette.Manutention ? "Etiquette manutention"
                    : string.Format(ci, "Etiquette expedition {0}-{1}", e.Colis == null ? 1 : e.Colis.Numero, e.Colis == null ? 1 : e.Colis.Total);
                string fichier = AssemblageKit.NomFichier(string.Format(ci, "{0} {1} {2}x{3}{4} {5}", nom, p.Face.ToString().ToLowerInvariant(),
                    Math.Round(p.Largeur).ToString(ci), Math.Round(p.Hauteur).ToString(ci), p.Paysage ? " couchee" : "", Empreinte(plan)));
                PieceKit piece = pieces.FirstOrDefault(x => string.Equals(x.Fichier, fichier, StringComparison.OrdinalIgnoreCase));
                if (piece == null)
                {
                    piece = new PieceKit
                    {
                        Type = TypeElementKit.Etiquette,
                        Fichier = fichier,
                        Couleur = p.Nature == NatureEtiquette.Manutention ? CouleurManutention : CouleurExpedition,
                        Description = string.Format(ci, "{0}, {1} x {2} mm, face {3}", nom, Math.Round(p.Largeur), Math.Round(p.Hauteur), p.Face.ToString().ToLowerInvariant()),
                        Etiquette = p,
                        Image = plan
                    };
                    piece.Plaques.Add(new[] { 0, dx, 0, dy, 0, dz });
                    pieces.Add(piece);
                }
                piece.Poses.Add(new PoseKit { Boite = b });
            }
            return pieces;
        }

        /// <summary>Empreinte courte (8 caractères hexadécimaux) du contenu d'une étiquette.</summary>
        public static string Empreinte(EtiquettePlan e)
        {
            StringBuilder sb = new StringBuilder();
            sb.Append(e.Largeur.ToString("R", CultureInfo.InvariantCulture)).Append('|').Append(e.Hauteur.ToString("R", CultureInfo.InvariantCulture));
            foreach (TextePlan t in e.Dessin.Textes)
                sb.Append('|').Append(t.Texte);
            sb.Append('|').Append(e.Pleins.Count).Append('|').Append(e.Dessin.Traits.Count);
            uint h = 2166136261;
            foreach (char c in sb.ToString())
            {
                h ^= c;
                h *= 16777619;
            }
            return h.ToString("x8", CultureInfo.InvariantCulture);
        }

        // ------------------------------------------------------------------ Mise en plan

        /// <summary>Faces vues de face par une vue standard (la vue 3D isométrique voit l'avant, la droite et le dessus).</summary>
        public static bool Visible(VueStandard v, FaceEtiquette f)
        {
            switch (v)
            {
                case VueStandard.Face: return f == FaceEtiquette.Avant;
                case VueStandard.Gauche: return f == FaceEtiquette.Gauche;
                case VueStandard.Dessus: return f == FaceEtiquette.Dessus;
                default: return f == FaceEtiquette.Avant || f == FaceEtiquette.Droite || f == FaceEtiquette.Dessus;
            }
        }

        /// <summary>
        /// Contour de chaque étiquette visible dans la vue, avec son repère (M ou E) au centre s'il y tient.
        /// « versFeuille » donne la place sur la feuille d'un point du modèle (mm).
        /// </summary>
        public static DessinPlan DessinerSurVue(EtiquettesColis e, VueStandard v, Func<double, double, double, double[]> versFeuille)
        {
            DessinPlan d = new DessinPlan();
            if (e == null)
                return d;
            foreach (PoseEtiquette p in e.Poses.Where(x => Visible(v, x.Face)))
            {
                double[][] coins = p.Coins().Select(c => versFeuille(c[0], c[1], c[2])).ToArray();
                for (int i = 0; i < 4; i++)
                    d.Trait(coins[i][0], coins[i][1], coins[(i + 1) % 4][0], coins[(i + 1) % 4][1], true);
                double x0 = coins.Min(c => c[0]), x1 = coins.Max(c => c[0]), y0 = coins.Min(c => c[1]), y1 = coins.Max(c => c[1]);
                double h = Math.Min(3, Math.Min(y1 - y0, x1 - x0) * 0.6);
                if (h >= 1.2)
                    d.Texte((x0 + x1) / 2, (y0 + y1) / 2, p.Repere, h, Alignement.Centre, true);
            }
            return d;
        }

        /// <summary>Légende des repères posés sur les vues.</summary>
        public static string Legende(EtiquettesColis e)
        {
            if (e == null || e.Poses.Count == 0)
                return "";
            List<string> l = new List<string>();
            if (e.Poses.Any(p => p.Nature == NatureEtiquette.Manutention))
                l.Add(Langue.T("M = étiquette de manutention"));
            if (e.Poses.Any(p => p.Nature == NatureEtiquette.Expedition))
                l.Add(Langue.T("E = étiquette d'expédition"));
            return Langue.T("Étiquettes : ") + string.Join(", ", l) + " (" + NomFaces(e.Faces) + ")";
        }
    }
}
