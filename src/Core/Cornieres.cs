using System;
using System.Reflection;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;

namespace CalageMeubles.Core
{
    [Obfuscation(Exclude = true, ApplyToMembers = true)]
    public enum EmplacementCorniere
    {
        Angle,
        Cote,
        Dessus
    }

    /// <summary>
    /// Une cornière en L posée sur une arête. Repère de la palette, en mm : X = longueur, Y = vertical depuis le sol,
    /// Z = largeur, origine au centre de la palette.
    ///
    /// Le L entoure l'arête par l'extérieur : ses faces intérieures touchent les deux faces de la boîte protégée.
    /// Talon = milieu de l'arête extérieure du L, c'est-à-dire l'arête de la boîte décalée de l'épaisseur
    /// selon les deux normales. Normale1 et Normale2 = normales extérieures des deux faces couvertes ;
    /// la cornière s'étend le long de Normale1 × Normale2.
    /// </summary>
    public class CorniereCalculee
    {
        public EmplacementCorniere Emplacement { get; set; }
        public double Longueur { get; set; }
        public double[] Talon { get; set; }
        public double[] Normale1 { get; set; }
        public double[] Normale2 { get; set; }

        public double[] Axe
        {
            get { return CalculCornieres.Vectoriel(Normale1, Normale2); }
        }

        /// <summary>Boîtes englobantes des deux ailes : {minX, maxX, minY, maxY, minZ, maxZ}.</summary>
        public double[][] Ailes(double aile, double epaisseur)
        {
            double[] moinsN1 = CalculCornieres.Oppose(Normale1), moinsN2 = CalculCornieres.Oppose(Normale2), axe = Axe;
            return new[]
            {
                CalculCornieres.Boite(Talon, moinsN1, 0, epaisseur, moinsN2, 0, aile, axe, -Longueur / 2, Longueur / 2),
                CalculCornieres.Boite(Talon, moinsN2, 0, epaisseur, moinsN1, 0, aile, axe, -Longueur / 2, Longueur / 2)
            };
        }
    }

    /// <summary>Position des cornières autour de la charge ou de chaque meuble.</summary>
    public static class CalculCornieres
    {
        private const double Eps = 1e-6;

        /// <summary>
        /// Cornières d'une boîte [x0, x1] × [y0, y1] × [z0, z1].
        /// Les cornières horizontales s'arrêtent contre les cornières verticales ; sans cornières verticales,
        /// celles qui suivent X couvrent les coins et celles qui suivent Z s'arrêtent contre elles. Aucune ne se chevauche.
        /// </summary>
        public static List<CorniereCalculee> PourBoite(double x0, double x1, double y0, double y1, double z0, double z1, CornieresSpec c)
        {
            List<CorniereCalculee> liste = new List<CorniereCalculee>();
            if (c == null || !c.Actives)
                return liste;
            double t = c.Epaisseur, a = c.Aile;
            int[] signes = { -1, 1 };

            if (c.Angles)
            {
                foreach (int sx in signes)
                    foreach (int sz in signes)
                    {
                        double xe = sx < 0 ? x0 : x1, ze = sz < 0 ? z0 : z1;
                        Ajouter(liste, EmplacementCorniere.Angle, y1 - y0,
                            new[] { xe + sx * t, (y0 + y1) / 2, ze + sz * t }, new double[] { sx, 0, 0 }, new double[] { 0, 0, sz });
                    }
            }

            List<Tuple<EmplacementCorniere, double, int>> niveaux = new List<Tuple<EmplacementCorniere, double, int>>();
            if (c.Cotes)
                niveaux.Add(Tuple.Create(EmplacementCorniere.Cote, y0, -1));
            if (c.Dessus)
                niveaux.Add(Tuple.Create(EmplacementCorniere.Dessus, y1, 1));

            foreach (Tuple<EmplacementCorniere, double, int> niveau in niveaux)
            {
                double ye = niveau.Item2;
                int ny = niveau.Item3;

                double xa = c.Angles ? x0 - t + a : x0 - t, xb = c.Angles ? x1 + t - a : x1 + t;
                foreach (int sz in signes)
                {
                    double ze = sz < 0 ? z0 : z1;
                    Ajouter(liste, niveau.Item1, xb - xa,
                        new[] { (xa + xb) / 2, ye + ny * t, ze + sz * t }, new double[] { 0, ny, 0 }, new double[] { 0, 0, sz });
                }

                double za = z0 - t + a, zb = z1 + t - a;
                foreach (int sx in signes)
                {
                    double xe = sx < 0 ? x0 : x1;
                    Ajouter(liste, niveau.Item1, zb - za,
                        new[] { xe + sx * t, ye + ny * t, (za + zb) / 2 }, new double[] { 0, ny, 0 }, new double[] { sx, 0, 0 });
                }
            }
            return liste;
        }

        /// <summary>Cornières d'une palette : autour de la charge entière, ou autour de chaque meuble.</summary>
        public static List<CorniereCalculee> PourPalette(ModeleMeuble m, IList<PositionMeuble> positions, CornieresSpec c)
        {
            List<CorniereCalculee> liste = new List<CorniereCalculee>();
            if (c == null || !c.Actives || positions == null || positions.Count == 0)
                return liste;

            List<double[]> boites = positions.Select(pos => BoiteMeuble(m, pos)).ToList();
            if (c.ParMeuble)
            {
                foreach (double[] b in boites)
                    liste.AddRange(PourBoite(b[0], b[1], b[2], b[3], b[4], b[5], c));
            }
            else
            {
                liste.AddRange(PourBoite(boites.Min(b => b[0]), boites.Max(b => b[1]), boites.Min(b => b[2]), boites.Max(b => b[3]),
                    boites.Min(b => b[4]), boites.Max(b => b[5]), c));
            }
            return liste;
        }

        /// <summary>
        /// Enveloppe de la charge d'une palette : meubles et ailes des cornières, {minX, maxX, minY, maxY, minZ, maxZ} (mm).
        /// Retourne null s'il n'y a aucun meuble.
        /// </summary>
        public static double[] Enveloppe(ModeleMeuble m, IList<PositionMeuble> positions, IList<CorniereCalculee> cornieres, CornieresSpec reglages)
        {
            if (positions == null || positions.Count == 0)
                return null;
            List<double[]> boites = positions.Select(p => BoiteMeuble(m, p)).ToList();
            if (cornieres != null && reglages != null)
                boites.AddRange(cornieres.SelectMany(x => x.Ailes(reglages.Aile, reglages.Epaisseur)));
            double[] env = new double[6];
            for (int k = 0; k < 3; k++)
            {
                env[2 * k] = boites.Min(b => b[2 * k]);
                env[2 * k + 1] = boites.Max(b => b[2 * k + 1]);
            }
            return env;
        }

        /// <summary>Boîte d'un meuble posé (face de pose et pivot compris) : {minX, maxX, minY, maxY, minZ, maxZ}.</summary>
        public static double[] BoiteMeuble(ModeleMeuble m, PositionMeuble pos)
        {
            double[] d = Orientations.Dimensions(m, pos.Orientation);
            double dx = pos.Pivote ? d[1] : d[0], dz = pos.Pivote ? d[0] : d[1];
            return new[] { pos.X - dx / 2, pos.X + dx / 2, pos.Y, pos.Y + d[2], pos.Z - dz / 2, pos.Z + dz / 2 };
        }

        /// <summary>Exemple : « Angle : 4 × 1 644 mm · Dessus : 2 × 1 190 mm + 2 × 690 mm (12,8 m au total) ».</summary>
        public static string Resume(IList<CorniereCalculee> cornieres)
        {
            if (cornieres == null || cornieres.Count == 0)
                return Langue.T("aucune");
            CultureInfo fr = Langue.Culture;
            IEnumerable<string> parties = cornieres.GroupBy(c => c.Emplacement).OrderBy(g => g.Key).Select(g =>
                NomEmplacement(g.Key) + Langue.T(" : ") + string.Join(" + ", g.GroupBy(c => Math.Round(c.Longueur)).OrderByDescending(x => x.Key)
                    .Select(x => string.Format(fr, "{0} × {1:#,##0} mm", x.Count(), x.Key))));
            return string.Join(" · ", parties) + string.Format(fr, Langue.T(" ({0:0.0} m au total)"), cornieres.Sum(c => c.Longueur) / 1000);
        }

        /// <summary>
        /// Transformation SolidWorks (16 réels, en m) qui pose une pièce de cornière sur son arête.
        /// La pièce a son talon en (min X, min Y) de sa boîte, ses ailes vers +X et +Y, sa longueur selon Z.
        /// La rotation envoie X de la pièce sur −Normale1, Y sur −Normale2 et Z sur l'axe de l'arête ;
        /// la translation amène le talon de la pièce (milieu de son arête extérieure) sur le talon calculé.
        /// Convention SolidWorks : p' = p·R + T, R rangée par lignes. transposer = convention inverse (garde-fou).
        /// </summary>
        /// <param name="boitePiece">Boîte de la pièce, format SolidWorks {minX, minY, minZ, maxX, maxY, maxZ} en m.</param>
        /// <param name="decalageY">Décalage vertical en mm (dessus réel de la palette − hauteur prévue).</param>
        public static double[] Transformation(CorniereCalculee c, double[] boitePiece, double decalageY, bool transposer)
        {
            double[] axe = c.Axe;
            double[] r =
            {
                -c.Normale1[0], -c.Normale1[1], -c.Normale1[2],
                -c.Normale2[0], -c.Normale2[1], -c.Normale2[2],
                axe[0], axe[1], axe[2]
            };
            double[] talonCible = { c.Talon[0] / 1000, (c.Talon[1] + decalageY) / 1000, c.Talon[2] / 1000 };
            double[] talonPiece = { boitePiece[0], boitePiece[1], (boitePiece[2] + boitePiece[5]) / 2 };

            double[] d = new double[16];
            for (int j = 0; j < 3; j++)
                d[9 + j] = talonCible[j] - (talonPiece[0] * r[j] + talonPiece[1] * r[3 + j] + talonPiece[2] * r[6 + j]);
            for (int i = 0; i < 3; i++)
                for (int j = 0; j < 3; j++)
                    d[3 * i + j] = transposer ? r[3 * j + i] : r[3 * i + j];
            d[12] = 1;
            return d;
        }

        /// <summary>Boîte d'une pièce après transformation (p' = p·R + T) : {minX, minY, minZ, maxX, maxY, maxZ}.</summary>
        public static double[] BoiteTransformee(double[] boitePiece, double[] d)
        {
            double[] b = { double.MaxValue, double.MaxValue, double.MaxValue, double.MinValue, double.MinValue, double.MinValue };
            for (int k = 0; k < 8; k++)
            {
                double[] p = { (k & 1) == 0 ? boitePiece[0] : boitePiece[3], (k & 2) == 0 ? boitePiece[1] : boitePiece[4], (k & 4) == 0 ? boitePiece[2] : boitePiece[5] };
                for (int j = 0; j < 3; j++)
                {
                    double v = p[0] * d[j] + p[1] * d[3 + j] + p[2] * d[6 + j] + d[9 + j];
                    b[j] = Math.Min(b[j], v);
                    b[3 + j] = Math.Max(b[3 + j], v);
                }
            }
            return b;
        }

        /// <summary>Transforme un point (m) : p' = p·R + T.</summary>
        public static double[] TransformerPoint(double[] p, double[] d)
        {
            double[] q = new double[3];
            for (int j = 0; j < 3; j++)
                q[j] = p[0] * d[j] + p[1] * d[3 + j] + p[2] * d[6 + j] + d[9 + j];
            return q;
        }

        public static string NomEmplacement(EmplacementCorniere e)
        {
            switch (e)
            {
                case EmplacementCorniere.Angle: return Langue.T("Angle");
                case EmplacementCorniere.Cote: return Langue.T("Côté");
                default: return Langue.T("Dessus");
            }
        }

        private static void Ajouter(List<CorniereCalculee> liste, EmplacementCorniere emplacement, double longueur, double[] talon, double[] n1, double[] n2)
        {
            if (longueur <= Eps)
                return;
            CorniereCalculee c = new CorniereCalculee();
            c.Emplacement = emplacement;
            c.Longueur = longueur;
            c.Talon = talon;
            c.Normale1 = n1;
            c.Normale2 = n2;
            liste.Add(c);
        }

        internal static double[] Vectoriel(double[] u, double[] v)
        {
            return new[] { u[1] * v[2] - u[2] * v[1], u[2] * v[0] - u[0] * v[2], u[0] * v[1] - u[1] * v[0] };
        }

        internal static double[] Oppose(double[] u)
        {
            return new[] { -u[0], -u[1], -u[2] };
        }

        /// <summary>Boîte de l'ensemble P + s·u + r·v + q·w (s, r, q dans leurs intervalles) : {minX, maxX, minY, maxY, minZ, maxZ}.</summary>
        internal static double[] Boite(double[] p, double[] u, double s0, double s1, double[] v, double r0, double r1, double[] w, double q0, double q1)
        {
            double[] b = new double[6];
            for (int i = 0; i < 3; i++)
            {
                double min = p[i], max = p[i];
                min += Math.Min(u[i] * s0, u[i] * s1); max += Math.Max(u[i] * s0, u[i] * s1);
                min += Math.Min(v[i] * r0, v[i] * r1); max += Math.Max(v[i] * r0, v[i] * r1);
                min += Math.Min(w[i] * q0, w[i] * q1); max += Math.Max(w[i] * q0, w[i] * q1);
                b[2 * i] = min;
                b[2 * i + 1] = max;
            }
            return b;
        }
    }
}
