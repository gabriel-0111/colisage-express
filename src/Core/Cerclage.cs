using System;
using System.Reflection;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Runtime.Serialization;

namespace CalageMeubles.Core
{
    /// <summary>
    /// Sens d'un cercle de cerclage.
    /// Longueur = dans le plan vertical qui suit la longueur de la palette (passe par les deux bouts) ;
    /// Largeur = dans le plan vertical qui suit la largeur (passe par les deux côtés) ;
    /// Horizontal = ceinture autour de la charge.
    /// </summary>
    [Obfuscation(Exclude = true, ApplyToMembers = true)]
    public enum SensCerclage
    {
        Longueur,
        Largeur,
        Horizontal
    }

    /// <summary>Réglages de l'onglet Cerclage.</summary>
    // Noms enregistrés dans les profils et parametres.json : jamais obscurcis.
    [Obfuscation(Exclude = true, ApplyToMembers = true)]
    [DataContract(Name = "Cerclage", Namespace = "")]
    public class CerclageSpec
    {
        public CerclageSpec()
        {
            AppliquerValeursParDefaut();
        }

        /// <summary>Cercles dans le sens de la longueur, répartis sur la largeur de la charge.</summary>
        [DataMember(Order = 1)] public int NombreLongueur { get; set; }
        /// <summary>Cercles dans le sens de la largeur, répartis sur la longueur de la charge.</summary>
        [DataMember(Order = 2)] public int NombreLargeur { get; set; }
        /// <summary>Ceintures horizontales, réparties sur la hauteur de la charge.</summary>
        [DataMember(Order = 3)] public int NombreHorizontal { get; set; }
        /// <summary>Largeur du feuillard (mm).</summary>
        [DataMember(Order = 4)] public double Largeur { get; set; }
        /// <summary>Épaisseur du feuillard (mm).</summary>
        [DataMember(Order = 5)] public double Epaisseur { get; set; }
        /// <summary>Dossier où les pièces de cerclage générées sont enregistrées.</summary>
        [DataMember(Order = 6)] public string Dossier { get; set; }
        /// <summary>
        /// true : les cercles verticaux passent dans la palette, sous les planches du dessus (par les ouvertures) ;
        /// false : ils passent sous toute la palette.
        /// </summary>
        [DataMember(Order = 7)] public bool PassageSousPlateau { get; set; }
        /// <summary>Cercles du sens de la longueur : profondeur de passage sous le dessus de la palette (mm).
        /// Palette Europe : 44 mm, pour passer aussi sous les traverses, par les ouvertures des fourches.</summary>
        [DataMember(Order = 8)] public double ProfondeurLongueur { get; set; }
        /// <summary>Cercles du sens de la largeur : profondeur de passage sous le dessus de la palette (mm).
        /// Palette Europe : 22 mm, juste sous les planches du dessus, entre les traverses.</summary>
        [DataMember(Order = 9)] public double ProfondeurLargeur { get; set; }

        public bool Actif
        {
            get { return NombreLongueur > 0 || NombreLargeur > 0 || NombreHorizontal > 0; }
        }

        /// <summary>Épaisseur ajoutée au-dessus de la charge : une épaisseur par sens de cercles verticaux (ils se croisent dessus).</summary>
        public double EpaisseurDessus
        {
            get { return ((NombreLongueur > 0 ? 1 : 0) + (NombreLargeur > 0 ? 1 : 0)) * Epaisseur; }
        }

        [OnDeserializing]
        private void AvantLecture(StreamingContext contexte)
        {
            AppliquerValeursParDefaut();
        }

        private void AppliquerValeursParDefaut()
        {
            NombreLongueur = 0;
            NombreLargeur = 0;
            NombreHorizontal = 0;
            Largeur = 16;
            Epaisseur = 1;
            Dossier = null;
            PassageSousPlateau = true;
            ProfondeurLongueur = 44;
            ProfondeurLargeur = 22;
        }

        public CerclageSpec Copier()
        {
            return (CerclageSpec)MemberwiseClone();
        }
    }

    /// <summary>
    /// Un cercle : un feuillard fermé en rectangle autour d'une « boîte intérieure » (mm, repère de la palette).
    /// Dans le plan du cercle, la boîte intérieure est la place entourée ; selon la largeur du feuillard, c'est la bande occupée.
    /// </summary>
    public class CerclageCalcule
    {
        public SensCerclage Sens { get; set; }
        /// <summary>{minX, maxX, minY, maxY, minZ, maxZ}.</summary>
        public double[] Interieur { get; set; }
        public double Epaisseur { get; set; }

        /// <summary>Axe suivi par le cercle (0 = X, 1 = Y, 2 = Z).</summary>
        public int AxeU
        {
            get { return Sens == SensCerclage.Largeur ? 2 : 0; }
        }

        /// <summary>Second axe du plan du cercle.</summary>
        public int AxeV
        {
            get { return Sens == SensCerclage.Horizontal ? 2 : 1; }
        }

        /// <summary>Axe de la largeur du feuillard.</summary>
        public int AxeN
        {
            get { return 3 - AxeU - AxeV; }
        }

        public double LongueurU
        {
            get { return Interieur[2 * AxeU + 1] - Interieur[2 * AxeU]; }
        }

        public double LongueurV
        {
            get { return Interieur[2 * AxeV + 1] - Interieur[2 * AxeV]; }
        }

        /// <summary>Longueur de feuillard (mm), à mi-épaisseur.</summary>
        public double Developpe
        {
            get { return 2 * (LongueurU + LongueurV) + 4 * Epaisseur; }
        }

        /// <summary>Les quatre brins du cercle (dessous, dessus, deux côtés) : {minX, maxX, minY, maxY, minZ, maxZ}.</summary>
        public double[][] Brins()
        {
            int u = AxeU, v = AxeV;
            double e = Epaisseur, u0 = Interieur[2 * u], u1 = Interieur[2 * u + 1], v0 = Interieur[2 * v], v1 = Interieur[2 * v + 1];
            return new[]
            {
                Brin(u, u0 - e, u1 + e, v, v0 - e, v0),
                Brin(u, u0 - e, u1 + e, v, v1, v1 + e),
                Brin(u, u0 - e, u0, v, v0, v1),
                Brin(u, u1, u1 + e, v, v0, v1)
            };
        }

        private double[] Brin(int u, double a0, double a1, int v, double b0, double b1)
        {
            double[] b = (double[])Interieur.Clone();
            b[2 * u] = a0;
            b[2 * u + 1] = a1;
            b[2 * v] = b0;
            b[2 * v + 1] = b1;
            return b;
        }
    }

    /// <summary>Position des cercles autour d'une palette chargée.</summary>
    public static class CalculCerclage
    {
        /// <summary>
        /// Cercles d'une palette. L'enveloppe de la charge comprend les meubles, les cornières et le film.
        /// Les cercles verticaux passent par-dessus la charge, puis dans la palette sous les planches du dessus
        /// (ou sous toute la palette, selon le réglage) ; dans le sens où la palette dépasse de la charge, ils
        /// descendent au bord de la palette. Sur le dessus, ceux du second sens passent par-dessus ceux du premier.
        /// Les ceintures horizontales passent à l'extérieur des cercles verticaux.
        /// Les cercles sont répartis régulièrement : position (i + ½) / n sur l'étendue de la charge.
        /// </summary>
        /// <param name="film">Film de la palette (ou null) : les cercles passent par-dessus.</param>
        public static List<CerclageCalcule> PourPalette(ModeleMeuble m, IList<PositionMeuble> positions,
            IList<CorniereCalculee> cornieres, CornieresSpec reglagesCornieres, PaletteSpec palette, CerclageSpec c,
            FilmCalcule film = null)
        {
            List<CerclageCalcule> liste = new List<CerclageCalcule>();
            if (c == null || !c.Actif || positions == null || positions.Count == 0)
                return liste;

            double[] env = CalculCornieres.Enveloppe(m, positions, cornieres, reglagesCornieres);
            if (film != null)
            {
                double[] f = film.Exterieur();
                for (int k = 0; k < 3; k++)
                {
                    env[2 * k] = Math.Min(env[2 * k], f[2 * k]);
                    env[2 * k + 1] = Math.Max(env[2 * k + 1], f[2 * k + 1]);
                }
            }

            double e = c.Epaisseur, w = c.Largeur;
            double xa = Math.Min(env[0], -palette.Longueur / 2), xb = Math.Max(env[1], palette.Longueur / 2);
            double za = Math.Min(env[4], -palette.Largeur / 2), zb = Math.Max(env[5], palette.Largeur / 2);
            double haut = env[3];

            // Brin du dessous (niveau de sa face supérieure) : sous toute la palette (y = 0), ou dans la palette,
            // juste sous les planches du dessus, à la profondeur réglée pour chaque sens.
            double basLongueur = c.PassageSousPlateau ? palette.HauteurPalette - c.ProfondeurLongueur : 0;
            double basLargeur = c.PassageSousPlateau ? palette.HauteurPalette - c.ProfondeurLargeur : 0;
            // Brins du dessous des deux sens au même niveau : ceux du sens de la largeur passent en dessous.
            if (c.NombreLongueur > 0 && Math.Abs(basLargeur - basLongueur) < e)
                basLargeur = basLongueur - e;

            // Sens de la longueur : plan XY, répartis selon Z sur la largeur de la charge.
            double ecart = 0;
            if (c.NombreLongueur > 0)
            {
                foreach (double z in Repartir(env[4], env[5], c.NombreLongueur))
                    liste.Add(Cercle(SensCerclage.Longueur, new[] { xa, xb, basLongueur, haut, z - w / 2, z + w / 2 }, e));
                ecart = e;
            }
            // Sens de la largeur : plan ZY, répartis selon X ; sur le dessus, ils passent par-dessus les précédents.
            if (c.NombreLargeur > 0)
            {
                foreach (double x in Repartir(env[0], env[1], c.NombreLargeur))
                    liste.Add(Cercle(SensCerclage.Largeur, new[] { x - w / 2, x + w / 2, basLargeur, haut + ecart, za, zb }, e));
            }
            // Ceintures : plan XZ, réparties sur la hauteur, à l'extérieur des brins verticaux.
            if (c.NombreHorizontal > 0)
            {
                double dx = c.NombreLongueur > 0 ? e : 0, dz = c.NombreLargeur > 0 ? e : 0;
                foreach (double y in Repartir(env[2], env[3], c.NombreHorizontal))
                    liste.Add(Cercle(SensCerclage.Horizontal, new[] { env[0] - dx, env[1] + dx, y - w / 2, y + w / 2, env[4] - dz, env[5] + dz }, e));
            }
            return liste;
        }

        /// <summary>
        /// Cercles recalés sur une palette réelle plus haute (ou plus basse) de « decalageY » mm que celle du calcul :
        /// la charge et le dessus de la palette montent d'autant, le dessous de la palette reste à y = 0.
        /// Les brins passés dans la palette suivent son dessus ; ceux passés sous la palette restent au sol.
        /// </summary>
        public static List<CerclageCalcule> Recaler(IEnumerable<CerclageCalcule> cercles, double decalageY, bool passageSousPlateau)
        {
            List<CerclageCalcule> liste = new List<CerclageCalcule>();
            foreach (CerclageCalcule c in cercles)
            {
                double[] i = (double[])c.Interieur.Clone();
                bool vertical = c.Sens != SensCerclage.Horizontal;
                if (!vertical || passageSousPlateau)
                    i[2] += decalageY;
                i[3] += decalageY;
                liste.Add(Cercle(c.Sens, i, c.Epaisseur));
            }
            return liste;
        }

        private static IEnumerable<double> Repartir(double debut, double fin, int nombre)
        {
            for (int i = 0; i < nombre; i++)
                yield return debut + (i + 0.5) * (fin - debut) / nombre;
        }

        private static CerclageCalcule Cercle(SensCerclage sens, double[] interieur, double epaisseur)
        {
            CerclageCalcule c = new CerclageCalcule();
            c.Sens = sens;
            c.Interieur = interieur;
            c.Epaisseur = epaisseur;
            return c;
        }

        /// <summary>
        /// Rotation SolidWorks (lignes = images des axes de la pièce) : la pièce de cercle est un cadre dans son plan XY,
        /// extrudé selon Z. X de la pièce va sur l'axe suivi, Y sur le second axe du plan, Z sur la largeur du feuillard.
        /// </summary>
        public static double[] Rotation(SensCerclage sens)
        {
            switch (sens)
            {
                case SensCerclage.Largeur: return new double[] { 0, 0, 1, 0, 1, 0, -1, 0, 0 };
                case SensCerclage.Horizontal: return new double[] { 1, 0, 0, 0, 0, 1, 0, -1, 0 };
                default: return new double[] { 1, 0, 0, 0, 1, 0, 0, 0, 1 };
            }
        }

        /// <summary>Transformation SolidWorks (16 réels, m) qui centre la pièce de cercle sur sa boîte intérieure. p' = p·R + T.</summary>
        /// <param name="boitePiece">Boîte de la pièce, format SolidWorks {minX, minY, minZ, maxX, maxY, maxZ} en m.</param>
        public static double[] Transformation(CerclageCalcule c, double[] boitePiece)
        {
            double[] r = Rotation(c.Sens);
            double[] centrePiece = { (boitePiece[0] + boitePiece[3]) / 2, (boitePiece[1] + boitePiece[4]) / 2, (boitePiece[2] + boitePiece[5]) / 2 };
            double[] cible = { (c.Interieur[0] + c.Interieur[1]) / 2000, (c.Interieur[2] + c.Interieur[3]) / 2000, (c.Interieur[4] + c.Interieur[5]) / 2000 };
            double[] d = new double[16];
            Array.Copy(r, d, 9);
            for (int j = 0; j < 3; j++)
                d[9 + j] = cible[j] - (centrePiece[0] * r[j] + centrePiece[1] * r[3 + j] + centrePiece[2] * r[6 + j]);
            d[12] = 1;
            return d;
        }

        public static string NomSens(SensCerclage s)
        {
            switch (s)
            {
                case SensCerclage.Largeur: return Langue.T("sens de la largeur");
                case SensCerclage.Horizontal: return Langue.T("horizontal");
                default: return Langue.T("sens de la longueur");
            }
        }

        /// <summary>Exemple : « 2 sens de la largeur (4 386 mm) · 1 horizontal (2 820 mm) — 11,6 m de feuillard ».</summary>
        public static string Resume(IList<CerclageCalcule> cercles)
        {
            if (cercles == null || cercles.Count == 0)
                return Langue.T("aucun");
            CultureInfo fr = Langue.Culture;
            IEnumerable<string> parties = cercles.GroupBy(c => c.Sens).OrderBy(g => g.Key).Select(g =>
                string.Format(fr, Langue.T("{0} {1} ({2:#,##0} mm)"), g.Count(), NomSens(g.Key), g.Max(c => c.Developpe)));
            return string.Join(" · ", parties) + string.Format(fr, Langue.T(" — {0:0.0} m de feuillard"), cercles.Sum(c => c.Developpe) / 1000);
        }

        public static string Texte(CerclageSpec c)
        {
            if (c == null || !c.Actif)
                return Langue.T("aucun");
            CultureInfo fr = Langue.Culture;
            List<string> parties = new List<string>();
            if (c.NombreLongueur > 0) parties.Add(c.NombreLongueur + " " + NomSens(SensCerclage.Longueur));
            if (c.NombreLargeur > 0) parties.Add(c.NombreLargeur + " " + NomSens(SensCerclage.Largeur));
            if (c.NombreHorizontal > 0) parties.Add(c.NombreHorizontal + " " + NomSens(SensCerclage.Horizontal));
            string passage = "";
            if (c.NombreLongueur > 0 || c.NombreLargeur > 0)
                passage = c.PassageSousPlateau
                    ? string.Format(fr, Langue.T(" — passage dans la palette, sous le plateau ({0})"), string.Join(", ",
                        (c.NombreLongueur > 0 ? new[] { string.Format(fr, Langue.T("longueur à {0:0.#} mm"), c.ProfondeurLongueur) } : new string[0])
                        .Concat(c.NombreLargeur > 0 ? new[] { string.Format(fr, Langue.T("largeur à {0:0.#} mm"), c.ProfondeurLargeur) } : new string[0])))
                    : Langue.T(" — passage sous la palette");
            return string.Join(", ", parties) + passage
                + string.Format(fr, Langue.T(" — feuillard {0:0.##} × {1:0.##} mm (compté dans la hauteur)"), c.Largeur, c.Epaisseur);
        }
    }
}
