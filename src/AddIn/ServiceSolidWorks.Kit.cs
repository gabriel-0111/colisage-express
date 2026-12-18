using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using CalageMeubles.Core;
using SolidWorks.Interop.sldworks;
using SolidWorks.Interop.swconst;

namespace CalageMeubles.AddIn
{
    /// <summary>
    /// Extraction des panneaux d'un meuble en kit. Lecture seule : rien n'est sélectionné, modifié ni enregistré
    /// (seuls les composants allégés sont résolus, sinon leur géométrie est inaccessible).
    /// Chaque corps est mesuré dans son propre repère : la normale de sa plus grande face plane donne l'épaisseur,
    /// la plus longue arête droite de cette face donne la longueur. Un panneau modélisé de biais est donc bien mesuré.
    /// </summary>
    public partial class ServiceSolidWorks
    {
        public bool LirePiecesKit(out string document, out List<PieceExtraite> pieces, out string remarque, out string erreur)
        {
            document = null;
            pieces = new List<PieceExtraite>();
            remarque = null;
            erreur = null;

            ModelDoc2 doc = _app.ActiveDoc as ModelDoc2;
            if (doc == null)
            {
                erreur = Langue.T("Aucun document actif. Ouvrez l'assemblage du meuble en kit dans SolidWorks, puis recommencez.");
                return false;
            }
            int type = doc.GetType();
            if (type != (int)swDocumentTypes_e.swDocPART && type != (int)swDocumentTypes_e.swDocASSEMBLY)
            {
                erreur = Langue.T("Le document actif n'est ni une pièce ni un assemblage. Activez la fenêtre du meuble.");
                return false;
            }
            string chemin = doc.GetPathName();
            document = string.IsNullOrEmpty(chemin) ? doc.GetTitle() : Path.GetFileNameWithoutExtension(chemin);

            bool enCours = _app.CommandInProgress;
            _app.CommandInProgress = true;
            try
            {
                int ignorees = 0;
                if (type == (int)swDocumentTypes_e.swDocASSEMBLY)
                    LireAssemblage((AssemblyDoc)doc, pieces, out ignorees);
                else
                    LireCorpsPiece((PartDoc)doc, document, pieces);

                List<string> remarques = new List<string>();
                if (ignorees > 0)
                    remarques.Add(string.Format(Langue.T("{0} composant(s) supprimé(s), caché(s) ou exclu(s) de la nomenclature ignoré(s)."), ignorees));
                remarque = remarques.Count == 0 ? null : string.Join(" ", remarques);
                Journal.Ecrire(string.Format("Extraction kit : « {0} », {1} corps lu(s), {2} composant(s) ignoré(s)", document, pieces.Count, ignorees));
            }
            catch (COMException ex)
            {
                Journal.Erreur("extraction des panneaux", ex);
                erreur = string.Format(Langue.T("Lecture du modèle impossible : {0}"), ex.Message);
                return false;
            }
            finally
            {
                _app.CommandInProgress = enCours;
            }

            if (pieces.Count == 0)
            {
                erreur = Langue.T("Aucun corps solide trouvé dans le document actif.");
                return false;
            }
            return true;
        }

        private void LireAssemblage(AssemblyDoc assemblage, List<PieceExtraite> pieces, out int ignorees)
        {
            ignorees = 0;
            // Un composant allégé n'expose pas sa géométrie.
            if (assemblage.GetLightWeightComponentCount() > 0)
                assemblage.ResolveAllLightWeightComponents(false);

            object[] composants = assemblage.GetComponents(false) as object[];
            if (composants == null)
                return;
            // Masse et matériau ne dépendent que du fichier et de sa configuration : lus une fois.
            Dictionary<string, Tuple<double, bool>> masses = new Dictionary<string, Tuple<double, bool>>(StringComparer.OrdinalIgnoreCase);

            foreach (Component2 c in composants.OfType<Component2>())
            {
                if (c.IsSuppressed() || EstMasque(c))
                {
                    if (!(c.GetModelDoc2() is AssemblyDoc))
                        ignorees++;
                    continue;
                }
                ModelDoc2 modele = c.GetModelDoc2() as ModelDoc2;
                PartDoc piece = modele as PartDoc;
                if (piece == null)
                    continue; // sous-assemblage : ses pièces sont dans la liste
                object info;
                object[] corps = c.GetBodies3((int)swBodyType_e.swSolidBody, out info) as object[];
                if (corps == null || corps.Length == 0)
                    continue;

                string config = c.ReferencedConfiguration ?? "";
                string cle = modele.GetPathName() + "|" + config;
                Tuple<double, bool> masse;
                if (!masses.TryGetValue(cle, out masse))
                {
                    masse = MasseEtToolbox(modele, piece, config);
                    masses.Add(cle, masse);
                }

                string nom = ExtractionKit.NomComposant(c.Name2);
                if (string.IsNullOrEmpty(nom))
                    nom = Path.GetFileNameWithoutExtension(c.GetPathName());
                AjouterCorps(corps.OfType<Body2>().ToList(), nom, masse.Item1, masse.Item2, pieces);
            }
        }

        private static bool EstMasque(Component2 c)
        {
            try
            {
                return c.Visible == (int)swComponentVisibilityState_e.swComponentHidden || c.ExcludeFromBOM || c.IsEnvelope();
            }
            catch (COMException)
            {
                return false;
            }
        }

        private void LireCorpsPiece(PartDoc piece, string nom, List<PieceExtraite> pieces)
        {
            ModelDoc2 modele = (ModelDoc2)piece;
            object[] corps = piece.GetBodies2((int)swBodyType_e.swSolidBody, true) as object[];
            if (corps == null)
                return;
            Configuration active = modele.GetActiveConfiguration() as Configuration;
            Tuple<double, bool> masse = MasseEtToolbox(modele, piece, active == null ? "" : active.Name);
            List<Body2> liste = corps.OfType<Body2>().ToList();
            // Pièce multicorps : chaque corps est un panneau, nommé d'après le corps.
            if (liste.Count == 1)
                AjouterCorps(liste, nom, masse.Item1, masse.Item2, pieces);
            else
                foreach (Body2 b in liste)
                    AjouterCorps(new List<Body2> { b }, string.IsNullOrEmpty(b.Name) ? nom : b.Name, masse.Item1 * Volume(b) / Math.Max(1e-12, liste.Sum(x => Volume(x))), masse.Item2, pieces);
        }

        /// <summary>Masse de la pièce (0 sans matériau) et appartenance à la Toolbox.</summary>
        private static Tuple<double, bool> MasseEtToolbox(ModelDoc2 modele, PartDoc piece, string config)
        {
            double masse = 0;
            bool toolbox = false;
            try
            {
                toolbox = modele.Extension.ToolboxPartType != 0;
                string base_;
                string materiau = piece.GetMaterialPropertyName2(config, out base_);
                if (!string.IsNullOrEmpty(materiau))
                {
                    MassProperty mp = modele.Extension.CreateMassProperty();
                    if (mp != null)
                        masse = mp.Mass;
                }
            }
            catch (COMException ex)
            {
                Journal.Erreur("masse d'une pièce du kit", ex);
            }
            return Tuple.Create(masse, toolbox);
        }

        /// <summary>Un corps par entrée ; la masse de la pièce est partagée entre ses corps au prorata du volume.</summary>
        private static void AjouterCorps(List<Body2> corps, string nom, double massePiece, bool toolbox, List<PieceExtraite> pieces)
        {
            double volumeTotal = corps.Sum(b => Volume(b));
            int n = 0;
            foreach (Body2 b in corps)
            {
                double[] d = Cotes(b);
                if (d == null)
                    continue;
                double masse = volumeTotal > 0 ? massePiece * Volume(b) / volumeTotal : massePiece / corps.Count;
                string nomCorps = corps.Count > 1 ? nom + " (" + (++n) + ")" : nom;
                pieces.Add(new PieceExtraite(nomCorps, d[0], d[1], d[2], masse, toolbox));
            }
        }

        private static double Volume(Body2 b)
        {
            try
            {
                double[] mp = b.GetMassProperties(1.0) as double[];
                return mp != null && mp.Length > 3 ? Math.Abs(mp[3]) : 0;
            }
            catch (COMException)
            {
                return 0;
            }
        }

        /// <summary>Trois cotes du corps en mm, mesurées dans le repère du panneau (sinon dans les axes du modèle).</summary>
        private static double[] Cotes(Body2 b)
        {
            double[] n = null, u = null;
            double meilleureAire = 0;
            object[] faces = b.GetFaces() as object[];
            if (faces != null)
                foreach (Face2 f in faces.OfType<Face2>())
                {
                    Surface s = f.GetSurface() as Surface;
                    if (s == null || !s.IsPlane())
                        continue;
                    double aire = f.GetArea();
                    if (aire <= meilleureAire)
                        continue;
                    double[] p = s.PlaneParams as double[];
                    if (p == null || p.Length < 3)
                        continue;
                    meilleureAire = aire;
                    n = Normer(new[] { p[0], p[1], p[2] });
                    u = PlusLongueArete(f, n);
                }

            if (n != null)
            {
                if (u == null)
                    u = Normer(Perpendiculaire(n));
                double[] v = Normer(Vectoriel(n, u));
                double a = Etendue(b, u), c = Etendue(b, v), e = Etendue(b, n);
                if (a > 0 && c > 0 && e > 0)
                    return new[] { a * 1000, c * 1000, e * 1000 };
            }
            // Repli : boîte dans les axes du modèle.
            double[] boite = b.GetBodyBox() as double[];
            if (boite == null || boite.Length < 6)
                return null;
            return new[] { (boite[3] - boite[0]) * 1000, (boite[4] - boite[1]) * 1000, (boite[5] - boite[2]) * 1000 };
        }

        /// <summary>Direction de la plus longue arête droite de la face (perpendiculaire à la normale), ou null.</summary>
        private static double[] PlusLongueArete(Face2 f, double[] n)
        {
            double[] meilleure = null;
            double longueur = 0;
            object[] aretes = f.GetEdges() as object[];
            if (aretes == null)
                return null;
            foreach (Edge a in aretes.OfType<Edge>())
            {
                Curve courbe = a.GetCurve() as Curve;
                if (courbe == null || !courbe.IsLine())
                    continue;
                Vertex debut = a.GetStartVertex() as Vertex, fin = a.GetEndVertex() as Vertex;
                if (debut == null || fin == null)
                    continue;
                double[] p = debut.GetPoint() as double[], q = fin.GetPoint() as double[];
                if (p == null || q == null)
                    continue;
                double[] d = { q[0] - p[0], q[1] - p[1], q[2] - p[2] };
                double l = Math.Sqrt(d[0] * d[0] + d[1] * d[1] + d[2] * d[2]);
                if (l <= longueur)
                    continue;
                // On retire la composante normale (arrondis numériques).
                double k = d[0] * n[0] + d[1] * n[1] + d[2] * n[2];
                double[] dp = { d[0] - k * n[0], d[1] - k * n[1], d[2] - k * n[2] };
                if (Math.Sqrt(dp[0] * dp[0] + dp[1] * dp[1] + dp[2] * dp[2]) < 1e-9)
                    continue;
                longueur = l;
                meilleure = Normer(dp);
            }
            return meilleure;
        }

        private static double Etendue(Body2 b, double[] d)
        {
            double x1, y1, z1, x2, y2, z2;
            if (!b.GetExtremePoint(d[0], d[1], d[2], out x1, out y1, out z1) || !b.GetExtremePoint(-d[0], -d[1], -d[2], out x2, out y2, out z2))
                return 0;
            return Math.Abs((x1 - x2) * d[0] + (y1 - y2) * d[1] + (z1 - z2) * d[2]);
        }

        private static double[] Normer(double[] v)
        {
            double l = Math.Sqrt(v[0] * v[0] + v[1] * v[1] + v[2] * v[2]);
            return l < 1e-12 ? new double[] { 1, 0, 0 } : new[] { v[0] / l, v[1] / l, v[2] / l };
        }

        private static double[] Vectoriel(double[] a, double[] b)
        {
            return new[] { a[1] * b[2] - a[2] * b[1], a[2] * b[0] - a[0] * b[2], a[0] * b[1] - a[1] * b[0] };
        }

        private static double[] Perpendiculaire(double[] n)
        {
            return Math.Abs(n[0]) < 0.9 ? Vectoriel(n, new double[] { 1, 0, 0 }) : Vectoriel(n, new double[] { 0, 1, 0 });
        }
    }
}
