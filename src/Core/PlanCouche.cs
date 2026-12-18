using System;
using System.Collections.Generic;
using System.Linq;

namespace CalageMeubles.Core
{
    /// <summary>
    /// Position d'un colis dans une couche. X et Z sont les coordonnées du centre du colis
    /// par rapport au centre de la palette (mm). Pivote = colis tourné de 90° (sa longueur suit la largeur de la palette).
    /// </summary>
    public class Emplacement
    {
        public double X { get; set; }
        public double Z { get; set; }
        public bool Pivote { get; set; }
    }

    /// <summary>
    /// Plan de pose d'une couche : combien de colis tiennent sur la surface de la palette, et où.
    ///
    /// Recherche « guillotine » : la surface est découpée récursivement en deux, en long ou en travers,
    /// et chaque morceau reçoit le meilleur rangement (grille dans un sens ou dans l'autre, ou nouveau découpage).
    /// Toutes les dispositions en blocs sont ainsi essayées, pas seulement deux blocs.
    /// Les découpes ne sont essayées qu'aux abscisses atteignables par des sommes de longueurs de colis
    /// (« points normaux »), ce qui ne fait perdre aucune solution.
    /// </summary>
    public class PlanCouche
    {
        internal const double Eps = 1e-6;

        /// <summary>Calcul en dixièmes de mm.</summary>
        private const double Echelle = 10;

        private PlanCouche()
        {
            Emplacements = new List<Emplacement>();
            Description = Langue.T("aucun");
        }

        public List<Emplacement> Emplacements { get; private set; }

        public int Nombre
        {
            get { return Emplacements.Count; }
        }

        /// <summary>Exemple : « 2 × 2 », « 3 × 1 pivoté », « mixte, 3 blocs (4 + 2 + 1) ».</summary>
        public string Description { get; private set; }

        /// <summary>Longueur du colis selon X (mm), en sens normal.</summary>
        public double LongueurColis { get; private set; }

        /// <summary>Largeur du colis selon Z (mm), en sens normal.</summary>
        public double LargeurColis { get; private set; }

        internal static int Combien(double disponible, double taille)
        {
            if (taille <= 0 || disponible <= 0)
                return 0;
            double n = Math.Floor(disponible / taille + Eps);
            return n >= int.MaxValue ? int.MaxValue : (int)n;
        }

        /// <summary>
        /// Calcule le meilleur plan de couche.
        /// </summary>
        /// <param name="longueurDispo">Longueur utilisable de la palette (débords compris), selon X.</param>
        /// <param name="largeurDispo">Largeur utilisable de la palette (débords compris), selon Z.</param>
        /// <param name="longueurColis">Longueur du colis.</param>
        /// <param name="largeurColis">Largeur du colis.</param>
        /// <param name="rotationAutorisee">Le colis peut-il être tourné de 90° ?</param>
        public static PlanCouche Calculer(double longueurDispo, double largeurDispo, double longueurColis, double largeurColis, bool rotationAutorisee)
        {
            PlanCouche plan = new PlanCouche();
            plan.LongueurColis = longueurColis;
            plan.LargeurColis = largeurColis;
            if (longueurColis <= 0 || largeurColis <= 0 || longueurDispo <= 0 || largeurDispo <= 0)
                return plan;

            // Place disponible arrondie vers le bas, colis arrondis vers le haut : jamais de chevauchement.
            int W = (int)Math.Floor(longueurDispo * Echelle + Eps), H = (int)Math.Floor(largeurDispo * Echelle + Eps);
            int a = Math.Max(1, (int)Math.Ceiling(longueurColis * Echelle - Eps)), b = Math.Max(1, (int)Math.Ceiling(largeurColis * Echelle - Eps));

            Decoupe decoupe = new Decoupe(a, b, rotationAutorisee, W, H);
            int largeurUtile = decoupe.RasterX(W), profondeurUtile = decoupe.RasterZ(H);
            if (decoupe.Meilleur(largeurUtile, profondeurUtile) <= 0)
                return plan;

            List<Bloc> blocs = new List<Bloc>();
            decoupe.Construire(largeurUtile, profondeurUtile, 0, 0, blocs);

            List<Rect> rects = new List<Rect>();
            foreach (Bloc bl in blocs)
            {
                double dx = bl.Pivote ? largeurColis : longueurColis, dz = bl.Pivote ? longueurColis : largeurColis;
                int px = bl.Pivote ? b : a, pz = bl.Pivote ? a : b;
                for (int ix = 0; ix < bl.Nx; ix++)
                    for (int iz = 0; iz < bl.Nz; iz++)
                        rects.Add(new Rect((bl.X0 + ix * px) / Echelle, (bl.Z0 + iz * pz) / Echelle, dx, dz, bl.Pivote));
            }

            if (blocs.Count == 1)
                plan.Description = string.Format("{0} × {1}{2}", blocs[0].Nx, blocs[0].Nz, blocs[0].Pivote ? Langue.T(" pivoté") : "");
            else
                plan.Description = string.Format(Langue.T("mixte, {0} blocs ({1})"), blocs.Count, string.Join(" + ", blocs.Select(x => x.Nx * x.Nz)));

            // Centre la surface occupée sur la palette.
            double minX = rects.Min(r => r.X0), maxX = rects.Max(r => r.X0 + r.DX);
            double minZ = rects.Min(r => r.Z0), maxZ = rects.Max(r => r.Z0 + r.DZ);
            double cx = (minX + maxX) / 2, cz = (minZ + maxZ) / 2;
            foreach (Rect r in rects)
            {
                Emplacement e = new Emplacement();
                e.X = r.X0 + r.DX / 2 - cx;
                e.Z = r.Z0 + r.DZ / 2 - cz;
                e.Pivote = r.Pivote;
                plan.Emplacements.Add(e);
            }
            return plan;
        }

        /// <summary>Encombrement au sol d'un colis posé à cet emplacement : (selon X, selon Z).</summary>
        public void Encombrement(Emplacement e, out double dx, out double dz)
        {
            dx = e.Pivote ? LargeurColis : LongueurColis;
            dz = e.Pivote ? LongueurColis : LargeurColis;
        }

        private struct Rect
        {
            public readonly double X0, Z0, DX, DZ;
            public readonly bool Pivote;

            public Rect(double x0, double z0, double dx, double dz, bool pivote)
            {
                X0 = x0; Z0 = z0; DX = dx; DZ = dz; Pivote = pivote;
            }
        }

        private sealed class Bloc
        {
            public int X0, Z0, Nx, Nz;
            public bool Pivote;
        }

        /// <summary>Recherche guillotine mémorisée, en unités entières (dixièmes de mm).</summary>
        private sealed class Decoupe
        {
            private const int LimiteEtats = 300000;
            private const byte Vide = 0, GrilleNormale = 1, GrillePivotee = 2, CoupeX = 3, CoupeZ = 4;

            private readonly int _a, _b;
            private readonly bool _rotation;
            private readonly int[] _normalesX, _normalesZ;
            private readonly Dictionary<long, Noeud> _memo = new Dictionary<long, Noeud>();

            private struct Noeud
            {
                public int Nombre;
                public byte Type;
                public int Coupe;
            }

            public Decoupe(int a, int b, bool rotation, int W, int H)
            {
                _a = a;
                _b = b;
                _rotation = rotation;
                // Selon X : longueurs (sens normal) et, si on peut tourner, largeurs. Selon Z : l'inverse.
                _normalesX = Normales(W, rotation ? new[] { a, b } : new[] { a });
                _normalesZ = Normales(H, rotation ? new[] { a, b } : new[] { b });
            }

            private static int[] Normales(int max, int[] tailles)
            {
                if (max < 0)
                    return new[] { 0 };
                bool[] atteint = new bool[max + 1];
                atteint[0] = true;
                List<int> liste = new List<int>();
                for (int v = 0; v <= max; v++)
                {
                    if (!atteint[v])
                        continue;
                    liste.Add(v);
                    foreach (int t in tailles)
                        if (v + t <= max)
                            atteint[v + t] = true;
                }
                return liste.ToArray();
            }

            private static int Raster(int[] normales, int v)
            {
                int i = Array.BinarySearch(normales, v);
                if (i >= 0)
                    return normales[i];
                i = ~i - 1;
                return i >= 0 ? normales[i] : 0;
            }

            public int RasterX(int v) { return Raster(_normalesX, v); }
            public int RasterZ(int v) { return Raster(_normalesZ, v); }

            private static long Cle(int W, int H)
            {
                return ((long)W << 32) | (uint)H;
            }

            /// <summary>Plus grand nombre de colis dans un rectangle W × H (dimensions déjà ramenées à des points normaux).</summary>
            public int Meilleur(int W, int H)
            {
                long cle = Cle(W, H);
                Noeud n;
                if (_memo.TryGetValue(cle, out n))
                    return n.Nombre;

                Noeud meilleur = new Noeud();
                meilleur.Type = Vide;
                int g = (W / _a) * (H / _b);
                if (g > meilleur.Nombre) { meilleur.Nombre = g; meilleur.Type = GrilleNormale; }
                if (_rotation)
                {
                    g = (W / _b) * (H / _a);
                    if (g > meilleur.Nombre) { meilleur.Nombre = g; meilleur.Type = GrillePivotee; }
                }

                // Borne : on ne peut pas faire mieux que la surface divisée par celle d'un colis.
                int borne = (int)((long)W * H / ((long)_a * _b));
                if (meilleur.Nombre < borne && _memo.Count < LimiteEtats)
                {
                    foreach (int x in _normalesX)
                    {
                        if (x == 0)
                            continue;
                        if (x > W / 2)
                            break;
                        int total = Meilleur(x, H) + Meilleur(RasterX(W - x), H);
                        if (total > meilleur.Nombre) { meilleur.Nombre = total; meilleur.Type = CoupeX; meilleur.Coupe = x; }
                        if (meilleur.Nombre >= borne)
                            break;
                    }
                    if (meilleur.Nombre < borne)
                    {
                        foreach (int z in _normalesZ)
                        {
                            if (z == 0)
                                continue;
                            if (z > H / 2)
                                break;
                            int total = Meilleur(W, z) + Meilleur(W, RasterZ(H - z));
                            if (total > meilleur.Nombre) { meilleur.Nombre = total; meilleur.Type = CoupeZ; meilleur.Coupe = z; }
                            if (meilleur.Nombre >= borne)
                                break;
                        }
                    }
                }

                _memo[cle] = meilleur;
                return meilleur.Nombre;
            }

            /// <summary>Reconstitue les blocs (grilles) de la meilleure solution, à partir du coin (x0, z0).</summary>
            public void Construire(int W, int H, int x0, int z0, List<Bloc> blocs)
            {
                Meilleur(W, H);
                Noeud n = _memo[Cle(W, H)];
                switch (n.Type)
                {
                    case GrilleNormale:
                        blocs.Add(new Bloc { X0 = x0, Z0 = z0, Nx = W / _a, Nz = H / _b, Pivote = false });
                        break;
                    case GrillePivotee:
                        blocs.Add(new Bloc { X0 = x0, Z0 = z0, Nx = W / _b, Nz = H / _a, Pivote = true });
                        break;
                    case CoupeX:
                        Construire(n.Coupe, H, x0, z0, blocs);
                        Construire(RasterX(W - n.Coupe), H, x0 + n.Coupe, z0, blocs);
                        break;
                    case CoupeZ:
                        Construire(W, n.Coupe, x0, z0, blocs);
                        Construire(W, RasterZ(H - n.Coupe), x0, z0 + n.Coupe, blocs);
                        break;
                }
            }
        }
    }
}
