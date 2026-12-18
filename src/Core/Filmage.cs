using System;
using System.Reflection;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Runtime.Serialization;

namespace CalageMeubles.Core
{
    /// <summary>
    /// Réglages de l'onglet Filmage : film plastique transparent autour de la charge (côtés) et sur le dessus (coiffe).
    /// Le film entoure la charge et ses cornières ; le cerclage passe par-dessus.
    /// </summary>
    // Noms enregistrés dans les profils et parametres.json : jamais obscurcis.
    [Obfuscation(Exclude = true, ApplyToMembers = true)]
    [DataContract(Name = "Filmage", Namespace = "")]
    public class FilmageSpec
    {
        /// <summary>Masse volumique du film polyéthylène (kg/m³).</summary>
        public const double MasseVolumique = 920;

        public FilmageSpec()
        {
            AppliquerValeursParDefaut();
        }

        /// <summary>Film autour des côtés de la charge.</summary>
        [DataMember(Order = 1)] public bool Cotes { get; set; }
        /// <summary>Film sur le dessus de la charge (coiffe).</summary>
        [DataMember(Order = 2)] public bool Dessus { get; set; }
        /// <summary>Épaisseur d'une couche de film (µm).</summary>
        [DataMember(Order = 3)] public double Epaisseur { get; set; }
        /// <summary>Nombre de couches (tours) sur les côtés.</summary>
        [DataMember(Order = 4)] public int CouchesCotes { get; set; }
        /// <summary>Nombre de couches sur le dessus.</summary>
        [DataMember(Order = 5)] public int CouchesDessus { get; set; }
        /// <summary>Dossier où les pièces de film générées sont enregistrées.</summary>
        [DataMember(Order = 6)] public string Dossier { get; set; }

        public bool Actif
        {
            get { return Cotes || Dessus; }
        }

        /// <summary>Épaisseur totale du film sur les côtés (mm), 0 sans film sur les côtés.</summary>
        public double EpaisseurCotes
        {
            get { return Cotes ? Epaisseur / 1000 * CouchesCotes : 0; }
        }

        /// <summary>Épaisseur totale du film sur le dessus (mm), comptée dans la hauteur ; 0 sans coiffe.</summary>
        public double EpaisseurDessus
        {
            get { return Dessus ? Epaisseur / 1000 * CouchesDessus : 0; }
        }

        [OnDeserializing]
        private void AvantLecture(StreamingContext contexte)
        {
            AppliquerValeursParDefaut();
        }

        private void AppliquerValeursParDefaut()
        {
            Cotes = false;
            Dessus = false;
            Epaisseur = 23;
            CouchesCotes = 3;
            CouchesDessus = 1;
            Dossier = null;
        }

        public FilmageSpec Copier()
        {
            return (FilmageSpec)MemberwiseClone();
        }
    }

    /// <summary>
    /// Film d'une palette : une enveloppe ouverte en dessous autour d'une « boîte intérieure » (mm, repère de la palette),
    /// c'est-à-dire la charge et ses cornières. Les côtés vont du dessus de la palette au dessus de la charge ;
    /// la coiffe couvre le dessus et le haut des côtés.
    /// </summary>
    public class FilmCalcule
    {
        /// <summary>{minX, maxX, minY, maxY, minZ, maxZ}.</summary>
        public double[] Interieur { get; set; }
        /// <summary>Épaisseur totale sur les côtés (mm), 0 sans film sur les côtés.</summary>
        public double EpaisseurCotes { get; set; }
        /// <summary>Épaisseur totale sur le dessus (mm), 0 sans coiffe.</summary>
        public double EpaisseurDessus { get; set; }
        /// <summary>Épaisseur d'une couche (µm).</summary>
        public double EpaisseurCouche { get; set; }
        public int CouchesCotes { get; set; }
        public int CouchesDessus { get; set; }

        public bool Cotes
        {
            get { return EpaisseurCotes > 0; }
        }

        public bool Dessus
        {
            get { return EpaisseurDessus > 0; }
        }

        public double Longueur
        {
            get { return Interieur[1] - Interieur[0]; }
        }

        public double Hauteur
        {
            get { return Interieur[3] - Interieur[2]; }
        }

        public double Largeur
        {
            get { return Interieur[5] - Interieur[4]; }
        }

        /// <summary>
        /// Plaques du film {minX, maxX, minY, maxY, minZ, maxZ} (mm), dans un ordre où chacune touche les précédentes :
        /// coiffe, puis côtés X−, Z−, X+, Z+. Les côtés X couvrent les coins ; les côtés Z s'arrêtent contre eux.
        /// </summary>
        public List<double[]> Plaques()
        {
            double[] i = Interieur;
            double t = EpaisseurCotes, d = EpaisseurDessus;
            List<double[]> plaques = new List<double[]>();
            if (Dessus)
                plaques.Add(new[] { i[0] - t, i[1] + t, i[3], i[3] + d, i[4] - t, i[5] + t });
            if (Cotes)
            {
                plaques.Add(new[] { i[0] - t, i[0], i[2], i[3], i[4] - t, i[5] + t });
                plaques.Add(new[] { i[0], i[1], i[2], i[3], i[4] - t, i[4] });
                plaques.Add(new[] { i[1], i[1] + t, i[2], i[3], i[4] - t, i[5] + t });
                plaques.Add(new[] { i[0], i[1], i[2], i[3], i[5], i[5] + t });
            }
            return plaques;
        }

        /// <summary>Boîte extérieure du film {minX, maxX, minY, maxY, minZ, maxZ} (mm).</summary>
        public double[] Exterieur()
        {
            List<double[]> plaques = Plaques();
            double[] b = new double[6];
            for (int k = 0; k < 3; k++)
            {
                b[2 * k] = plaques.Min(p => p[2 * k]);
                b[2 * k + 1] = plaques.Max(p => p[2 * k + 1]);
            }
            return b;
        }

        /// <summary>Surface de film posée (m²), toutes couches comprises.</summary>
        public double Surface
        {
            get
            {
                double t = EpaisseurCotes;
                double cotes = Cotes ? 2 * (Longueur + Largeur) * Hauteur * CouchesCotes : 0;
                double dessus = Dessus ? (Longueur + 2 * t) * (Largeur + 2 * t) * CouchesDessus : 0;
                return (cotes + dessus) / 1e6;
            }
        }

        /// <summary>Masse de film posée (kg).</summary>
        public double Masse
        {
            get { return Surface * EpaisseurCouche / 1e6 * FilmageSpec.MasseVolumique; }
        }

        public FilmCalcule Copier()
        {
            FilmCalcule f = (FilmCalcule)MemberwiseClone();
            f.Interieur = (double[])Interieur.Clone();
            return f;
        }
    }

    /// <summary>Film autour d'une palette chargée.</summary>
    public static class CalculFilmage
    {
        /// <summary>
        /// Film d'une palette, ou null sans filmage. La boîte intérieure est l'enveloppe de la charge et de ses cornières,
        /// arrondie au dixième de mm supérieur (la pièce SolidWorks peut ainsi resservir) : centrée sur la charge,
        /// posée sur son dessous.
        /// </summary>
        public static FilmCalcule PourPalette(ModeleMeuble m, IList<PositionMeuble> positions,
            IList<CorniereCalculee> cornieres, CornieresSpec reglagesCornieres, FilmageSpec f)
        {
            if (f == null || !f.Actif)
                return null;
            double[] env = CalculCornieres.Enveloppe(m, positions, cornieres, reglagesCornieres);
            if (env == null)
                return null;

            double longueur = Arrondir(env[1] - env[0]), hauteur = Arrondir(env[3] - env[2]), largeur = Arrondir(env[5] - env[4]);
            double cx = (env[0] + env[1]) / 2, cz = (env[4] + env[5]) / 2;
            FilmCalcule film = new FilmCalcule();
            film.Interieur = new[] { cx - longueur / 2, cx + longueur / 2, env[2], env[2] + hauteur, cz - largeur / 2, cz + largeur / 2 };
            film.EpaisseurCotes = f.EpaisseurCotes;
            film.EpaisseurDessus = f.EpaisseurDessus;
            film.EpaisseurCouche = f.Epaisseur;
            film.CouchesCotes = f.Cotes ? f.CouchesCotes : 0;
            film.CouchesDessus = f.Dessus ? f.CouchesDessus : 0;
            return film;
        }

        /// <summary>Arrondi au dixième de mm supérieur.</summary>
        private static double Arrondir(double v)
        {
            return Math.Ceiling(v * 10 - 1e-6) / 10;
        }

        /// <summary>Film recalé sur une palette réelle plus haute (ou plus basse) de « decalageY » mm : il monte avec la charge.</summary>
        public static FilmCalcule Recaler(FilmCalcule film, double decalageY)
        {
            FilmCalcule f = film.Copier();
            f.Interieur[2] += decalageY;
            f.Interieur[3] += decalageY;
            return f;
        }

        /// <summary>
        /// Plaques de la pièce SolidWorks (m), dans le repère de la pièce : origine au centre du dessous de la boîte intérieure.
        /// </summary>
        public static double[][] PlaquesPiece(FilmCalcule film)
        {
            double cx = (film.Interieur[0] + film.Interieur[1]) / 2, y0 = film.Interieur[2], cz = (film.Interieur[4] + film.Interieur[5]) / 2;
            return film.Plaques().Select(p => new[]
            {
                (p[0] - cx) / 1000, (p[1] - cx) / 1000, (p[2] - y0) / 1000, (p[3] - y0) / 1000, (p[4] - cz) / 1000, (p[5] - cz) / 1000
            }).ToArray();
        }

        /// <summary>
        /// Transformation SolidWorks (16 réels, m) qui pose la pièce de film sur la charge : sans rotation,
        /// la boîte de la pièce est centrée sur la boîte extérieure du film. p' = p·R + T.
        /// </summary>
        /// <param name="boitePiece">Boîte de la pièce, format SolidWorks {minX, minY, minZ, maxX, maxY, maxZ} en m.</param>
        public static double[] Transformation(FilmCalcule film, double[] boitePiece)
        {
            double[] e = film.Exterieur();
            double[] d = new double[16];
            d[0] = 1;
            d[4] = 1;
            d[8] = 1;
            for (int j = 0; j < 3; j++)
                d[9 + j] = (e[2 * j] + e[2 * j + 1]) / 2000 - (boitePiece[j] + boitePiece[3 + j]) / 2;
            d[12] = 1;
            return d;
        }

        /// <summary>Exemple : « côtés 3 couches, dessus 1 couche — autour de 1 210 × 810 × 1 650 mm — 12,4 m² de film (0,26 kg) ».</summary>
        public static string Resume(FilmCalcule film)
        {
            if (film == null)
                return Langue.T("aucun");
            CultureInfo fr = Langue.Culture;
            List<string> ou = new List<string>();
            if (film.Cotes) ou.Add(string.Format(fr, Langue.T("côtés {0} couche(s)"), film.CouchesCotes));
            if (film.Dessus) ou.Add(string.Format(fr, Langue.T("dessus {0} couche(s)"), film.CouchesDessus));
            return string.Format(fr, Langue.T("{0} — autour de {1:#,##0.#} × {2:#,##0.#} × {3:#,##0.#} mm — {4:0.0} m² de film ({5:0.00} kg)"),
                string.Join(", ", ou), film.Longueur, film.Largeur, film.Hauteur, film.Surface, film.Masse);
        }

        /// <summary>Exemple : « côtés (3 couches) et dessus (1 couche) — film 23 µm, par-dessus les cornières, sous le cerclage ».</summary>
        public static string Texte(FilmageSpec f)
        {
            if (f == null || !f.Actif)
                return Langue.T("aucun");
            CultureInfo fr = Langue.Culture;
            List<string> ou = new List<string>();
            if (f.Cotes) ou.Add(string.Format(fr, Langue.T("côtés ({0} couche(s))"), f.CouchesCotes));
            if (f.Dessus) ou.Add(string.Format(fr, Langue.T("dessus ({0} couche(s), {1:0.###} mm comptés dans la hauteur)"), f.CouchesDessus, f.EpaisseurDessus));
            return string.Join(Langue.T(" et "), ou) + string.Format(fr, Langue.T(" — film {0:0.#} µm, par-dessus les cornières, sous le cerclage"), f.Epaisseur);
        }
    }
}
