using System;
using System.Reflection;
using System.Collections.Generic;
using System.Linq;

namespace CalageMeubles.Core
{
    /// <summary>Sorte de pièce d'une palette pleine (une ligne de nomenclature en regroupe une ou plusieurs).</summary>
    [Obfuscation(Exclude = true, ApplyToMembers = true)]
    public enum PieceNomenclature
    {
        Palette,
        Meuble,
        Corniere,
        Film,
        Cercle
    }

    /// <summary>Boîte d'une pièce (mm, repère de la palette) : Indice = rang dans sa liste (meubles, cornières, cercles).</summary>
    public class PiecePlan
    {
        public PieceNomenclature Type { get; set; }
        public int Indice { get; set; }
        /// <summary>{minX, maxX, minY, maxY, minZ, maxZ}.</summary>
        public double[] Boite { get; set; }
    }

    /// <summary>
    /// Vue éclatée d'une palette pleine : les pièces sont écartées dans l'ordre de montage, de bas en haut.
    ///  - la palette ne bouge pas ;
    ///  - chaque couche de meubles monte d'un écart de plus que la précédente ;
    ///  - chaque cornière s'éloigne de l'arête qu'elle protège (vers l'extérieur), à la hauteur de sa couche ;
    ///  - le film passe au-dessus de tout, puis les cercles au-dessus du film.
    /// Les pièces gardent leurs dimensions : l'assemblage éclaté réutilise les pièces de l'assemblage normal.
    /// </summary>
    public static class CalculEclate
    {
        /// <param name="ecart">Écart vertical entre deux couches (mm).</param>
        public static PalettePleine Pour(PalettePleine c, ModeleMeuble m, CornieresSpec cs, out double ecart)
        {
            cs = cs ?? new CornieresSpec();
            List<double[]> boites = c.Positions.Select(x => CalculCornieres.BoiteMeuble(m, x)).ToList();
            double hauteurCouche = boites.Count > 0 ? boites.Max(b => b[3] - b[2]) : 500;
            double g = Math.Max(150, Math.Min(400, Math.Round(0.4 * hauteurCouche / 10) * 10));
            double d = Math.Max(100, 3 * cs.Aile);
            ecart = g;
            Func<int, double> montee = k => (k + 1) * g;
            bool parMeuble = cs.ParMeuble && c.Cornieres.Count > 0;

            // Cornières de chaque meuble : les meubles d'une couche s'écartent aussi les uns des autres, pour laisser
            // la place aux cornières tirées vers l'extérieur de chacun (sinon celles d'entre deux meubles entreraient dans le voisin).
            double etalement = 1;
            if (parMeuble && boites.Count > 0)
                etalement = 1 + (d + 20) / boites.Min(b => Math.Min(b[1] - b[0], b[5] - b[4]));
            List<double[]> decalages = new List<double[]>();
            for (int i = 0; i < c.Positions.Count; i++)
            {
                PositionMeuble x = c.Positions[i];
                List<PositionMeuble> couche = c.Positions.Where(p => p.Couche == x.Couche).ToList();
                double cx = couche.Average(p => p.X), cz = couche.Average(p => p.Z);
                decalages.Add(new[] { (x.X - cx) * (etalement - 1), montee(x.Couche), (x.Z - cz) * (etalement - 1) });
            }

            PalettePleine e = new PalettePleine();
            e.Positions = c.Positions.Select((x, i) => new PositionMeuble
            {
                X = x.X + decalages[i][0],
                Y = x.Y + decalages[i][1],
                Z = x.Z + decalages[i][2],
                Couche = x.Couche,
                Pivote = x.Pivote,
                Orientation = x.Orientation
            }).ToList();

            int derniere = c.Positions.Count > 0 ? c.Positions.Max(x => x.Couche) : 0;
            e.Cornieres = new List<CorniereCalculee>();
            foreach (CorniereCalculee k in c.Cornieres)
            {
                // Déplacement de référence : celui du meuble protégé, ou celui de la première (dernière) couche pour la charge.
                double[] base_;
                if (parMeuble)
                {
                    int i = MeubleProtege(k, boites, cs.Epaisseur);
                    base_ = i >= 0 ? decalages[i] : new double[] { 0, montee(0), 0 };
                }
                else
                {
                    base_ = new double[] { 0, montee(k.Emplacement == EmplacementCorniere.Dessus ? derniere : 0), 0 };
                }
                double dy = k.Emplacement == EmplacementCorniere.Cote ? -g / 2 : k.Emplacement == EmplacementCorniere.Angle ? 0 : g / 2;
                double ecartement = parMeuble ? d / 2 : d;
                CorniereCalculee n = new CorniereCalculee();
                n.Emplacement = k.Emplacement;
                n.Longueur = k.Longueur;
                n.Normale1 = (double[])k.Normale1.Clone();
                n.Normale2 = (double[])k.Normale2.Clone();
                n.Talon = new[]
                {
                    k.Talon[0] + base_[0] + ecartement * (k.Normale1[0] + k.Normale2[0]),
                    k.Talon[1] + base_[1] + dy,
                    k.Talon[2] + base_[2] + ecartement * (k.Normale1[2] + k.Normale2[2])
                };
                e.Cornieres.Add(n);
            }

            // Haut de la pile éclatée : meubles et cornières.
            List<double[]> pile = e.Positions.Select(x => CalculCornieres.BoiteMeuble(m, x))
                .Concat(e.Cornieres.SelectMany(x => x.Ailes(cs.Aile, cs.Epaisseur))).ToList();
            double haut = pile.Count > 0 ? pile.Max(b => b[3]) : 0;

            if (c.Film != null)
            {
                double dy = haut + g - c.Film.Exterieur()[2];
                e.Film = c.Film.Copier();
                e.Film.Interieur[2] += dy;
                e.Film.Interieur[3] += dy;
                haut = e.Film.Exterieur()[3];
            }

            e.Cercles = new List<CerclageCalcule>();
            if (c.Cercles.Count > 0)
            {
                double bas = c.Cercles.SelectMany(x => x.Brins()).Min(b => b[2]);
                double dy = haut + g - bas;
                foreach (CerclageCalcule k in c.Cercles)
                {
                    CerclageCalcule n = new CerclageCalcule();
                    n.Sens = k.Sens;
                    n.Epaisseur = k.Epaisseur;
                    n.Interieur = (double[])k.Interieur.Clone();
                    n.Interieur[2] += dy;
                    n.Interieur[3] += dy;
                    e.Cercles.Add(n);
                }
            }
            return e;
        }

        /// <summary>Meuble que protège une cornière (cornières de chaque meuble) : celui dont la boîte contient l'arête protégée.</summary>
        internal static int MeubleProtege(CorniereCalculee k, List<double[]> boites, double epaisseur)
        {
            // Point juste à l'intérieur de l'arête protégée.
            double r = epaisseur + 1;
            double[] p =
            {
                k.Talon[0] - r * (k.Normale1[0] + k.Normale2[0]),
                k.Talon[1] - r * (k.Normale1[1] + k.Normale2[1]),
                k.Talon[2] - r * (k.Normale1[2] + k.Normale2[2])
            };
            for (int i = 0; i < boites.Count; i++)
            {
                double[] b = boites[i];
                if (p[0] >= b[0] && p[0] <= b[1] && p[1] >= b[2] && p[1] <= b[3] && p[2] >= b[4] && p[2] <= b[5])
                    return i;
            }
            // Repli : le meuble dont le centre est le plus proche.
            int meilleur = -1;
            double ecart = double.MaxValue;
            for (int i = 0; i < boites.Count; i++)
            {
                double[] b = boites[i];
                double dx = (b[0] + b[1]) / 2 - p[0], dy = (b[2] + b[3]) / 2 - p[1], dz = (b[4] + b[5]) / 2 - p[2];
                double dist = dx * dx + dy * dy + dz * dz;
                if (dist < ecart)
                {
                    ecart = dist;
                    meilleur = i;
                }
            }
            return meilleur;
        }

        /// <summary>Boîtes de toutes les pièces d'une palette pleine (éclatée ou non) : palette, meubles, ailes des cornières, film, brins des cercles.</summary>
        public static List<PiecePlan> Pieces(PalettePleine c, ModeleMeuble m, PaletteSpec p, CornieresSpec cs)
        {
            cs = cs ?? new CornieresSpec();
            List<PiecePlan> pieces = new List<PiecePlan>
            {
                new PiecePlan { Type = PieceNomenclature.Palette, Boite = new[] { -p.Longueur / 2, p.Longueur / 2, 0, p.HauteurPalette, -p.Largeur / 2, p.Largeur / 2 } }
            };
            for (int i = 0; i < c.Positions.Count; i++)
                pieces.Add(new PiecePlan { Type = PieceNomenclature.Meuble, Indice = i, Boite = CalculCornieres.BoiteMeuble(m, c.Positions[i]) });
            for (int i = 0; i < c.Cornieres.Count; i++)
                foreach (double[] aile in c.Cornieres[i].Ailes(cs.Aile, cs.Epaisseur))
                    pieces.Add(new PiecePlan { Type = PieceNomenclature.Corniere, Indice = i, Boite = aile });
            if (c.Film != null)
                pieces.Add(new PiecePlan { Type = PieceNomenclature.Film, Boite = c.Film.Exterieur() });
            for (int i = 0; i < c.Cercles.Count; i++)
                foreach (double[] brin in c.Cercles[i].Brins())
                    pieces.Add(new PiecePlan { Type = PieceNomenclature.Cercle, Indice = i, Boite = brin });
            return pieces;
        }

        /// <summary>Encombrement {minX, maxX, minY, maxY, minZ, maxZ} de toutes les pièces.</summary>
        public static double[] HorsTout(IList<PiecePlan> pieces)
        {
            double[] b = new double[6];
            for (int k = 0; k < 3; k++)
            {
                b[2 * k] = pieces.Min(x => x.Boite[2 * k]);
                b[2 * k + 1] = pieces.Max(x => x.Boite[2 * k + 1]);
            }
            return b;
        }
    }
}
