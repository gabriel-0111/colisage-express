using System;
using System.Reflection;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Runtime.Serialization;

namespace CalageMeubles.Core
{
    /// <summary>Matière du feuillard.</summary>
    [Obfuscation(Exclude = true, ApplyToMembers = true)]
    public enum MatiereFeuillard
    {
        /// <summary>Polypropylène (PP) : léger, pour les colis courants.</summary>
        Polypropylene,
        /// <summary>Polyester (PET) : plus résistant, pour les colis lourds.</summary>
        Polyester
    }

    /// <summary>Réglages du cerclage d'un carton (fenêtre Cerclage de l'espace Colisage carton).</summary>
    // Noms enregistrés dans les profils et parametres.json : jamais obscurcis.
    [Obfuscation(Exclude = true, ApplyToMembers = true)]
    [DataContract(Name = "CerclageCarton", Namespace = "")]
    public class CerclageCartonSpec
    {
        public CerclageCartonSpec()
        {
            AppliquerValeursParDefaut();
        }

        /// <summary>Cercles qui font le tour du carton dans le sens de la longueur (dessus, deux bouts, dessous), répartis sur la largeur.</summary>
        [DataMember(Order = 1)] public int NombreLongueur { get; set; }
        /// <summary>Cercles qui font le tour du carton dans le sens de la largeur (dessus, deux côtés, dessous), répartis sur la longueur.</summary>
        [DataMember(Order = 2)] public int NombreLargeur { get; set; }
        /// <summary>Ceintures horizontales autour du carton, réparties sur la hauteur.</summary>
        [DataMember(Order = 3)] public int NombreHorizontal { get; set; }
        /// <summary>Largeur du feuillard (mm).</summary>
        [DataMember(Order = 4)] public double Largeur { get; set; }
        /// <summary>Épaisseur du feuillard (mm).</summary>
        [DataMember(Order = 5)] public double Epaisseur { get; set; }
        [DataMember(Order = 6)] public MatiereFeuillard Matiere { get; set; }
        /// <summary>Longueur de recouvrement à la soudure ou sous la chape (mm), ajoutée à chaque cercle.</summary>
        [DataMember(Order = 7)] public double Recouvrement { get; set; }
        /// <summary>Protège-coins en plastique sous le feuillard, à chaque arête du carton qu'il franchit.</summary>
        [DataMember(Order = 8)] public bool ProtegeCoins { get; set; }

        public bool Actif
        {
            get { return NombreLongueur > 0 || NombreLargeur > 0 || NombreHorizontal > 0; }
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
            Largeur = 12;
            Epaisseur = 0.55;
            Matiere = MatiereFeuillard.Polypropylene;
            Recouvrement = 50;
            ProtegeCoins = false;
        }

        public CerclageCartonSpec Copier()
        {
            return (CerclageCartonSpec)MemberwiseClone();
        }
    }

    /// <summary>
    /// Un cercle autour du carton. Repère du carton : X le long de la longueur, Y le long de la largeur (avant à Y = largeur),
    /// Z vers le haut ; origine au coin arrière gauche du dessous, cotes extérieures du carton.
    /// </summary>
    public class CercleCarton
    {
        public SensCerclage Sens { get; set; }
        /// <summary>Position du milieu du feuillard : X pour le sens de la largeur, Y pour le sens de la longueur, Z pour une ceinture (mm).</summary>
        public double Position { get; set; }
        /// <summary>Longueur de feuillard du cercle, recouvrement compris (mm).</summary>
        public double Developpe { get; set; }
    }

    public class ResultatCerclageCarton
    {
        public ResultatCerclageCarton()
        {
            Cercles = new List<CercleCarton>();
            Conseils = new List<string>();
        }

        public List<CercleCarton> Cercles { get; private set; }
        /// <summary>Feuillard total (m).</summary>
        public double LongueurTotale { get; set; }
        public double Poids { get; set; }
        public int ProtegeCoins { get; set; }
        /// <summary>Colis cerclé, feuillard compris (mm).</summary>
        public double ColisLongueur { get; set; }
        public double ColisLargeur { get; set; }
        public double ColisHauteur { get; set; }
        /// <summary>Nombre de cercles conseillé dans chaque sens, d'après la taille et le poids du colis.</summary>
        public int ConseilLargeur { get; set; }
        public int ConseilLongueur { get; set; }
        public List<string> Conseils { get; private set; }
    }

    /// <summary>
    /// Cerclage d'un carton. Les cercles sont répartis régulièrement (position (i + ½) / n) ; ceux du sens de la longueur
    /// passent par-dessus ceux du sens de la largeur, les ceintures à l'extérieur des cercles verticaux.
    /// </summary>
    public static class CalculCerclageCarton
    {
        public const int MaxCercles = 10;
        /// <summary>Un cercle dans le sens de la largeur tous les 600 mm de longueur environ.</summary>
        public const double PasConseille = 600;
        /// <summary>Au-delà de ce poids, un cercle dans le sens de la longueur est conseillé (kg).</summary>
        public const double PoidsCercleLongueur = 25;
        /// <summary>Au-delà de ce poids, le polyester est conseillé plutôt que le polypropylène (kg).</summary>
        public const double PoidsPolyester = 40;

        public static double MasseVolumique(MatiereFeuillard m)
        {
            return m == MatiereFeuillard.Polyester ? 1380 : 910;
        }

        public static List<string> Verifier(CerclageCartonSpec c)
        {
            List<string> e = new List<string>();
            if (c == null)
                return e;
            if (c.NombreLongueur < 0 || c.NombreLargeur < 0 || c.NombreHorizontal < 0
                || c.NombreLongueur > MaxCercles || c.NombreLargeur > MaxCercles || c.NombreHorizontal > MaxCercles)
                e.Add(string.Format(Langue.T("Cerclage : le nombre de cercles doit être compris entre 0 et {0} dans chaque sens."), MaxCercles));
            if (c.Actif && (!(c.Largeur > 0) || !(c.Epaisseur > 0)))
                e.Add(Langue.T("Cerclage : la largeur et l'épaisseur du feuillard doivent être supérieures à 0."));
            if (c.Largeur > 50 || c.Epaisseur > 5)
                e.Add(Langue.T("Cerclage : feuillard trop large ou trop épais (au plus 50 × 5 mm)."));
            if (c.Recouvrement < 0 || c.Recouvrement > 500)
                e.Add(Langue.T("Cerclage : le recouvrement doit être compris entre 0 et 500 mm."));
            return e;
        }

        /// <param name="poidsColis">Poids du colis sans le cerclage (kg), pour les conseils.</param>
        public static ResultatCerclageCarton Calculer(CerclageCartonSpec c, CartonKit carton, double poidsColis)
        {
            ResultatCerclageCarton r = new ResultatCerclageCarton();
            c = c ?? new CerclageCartonSpec();
            double l = carton.ExterieurLongueur, w = carton.ExterieurLargeur, h = carton.ExterieurHauteur;
            double e = c.Epaisseur, rec = c.Recouvrement;
            bool largeur = c.NombreLargeur > 0, longueur = c.NombreLongueur > 0, ceinture = c.NombreHorizontal > 0;

            // Sens de la largeur : tour par le dessus, les deux côtés et le dessous, réparti sur la longueur.
            foreach (double x in Repartir(l, c.NombreLargeur))
                r.Cercles.Add(new CercleCarton { Sens = SensCerclage.Largeur, Position = x, Developpe = 2 * (w + h) + 4 * e + rec });
            // Sens de la longueur : par-dessus les précédents (dessus et dessous), réparti sur la largeur.
            double hl = h + (largeur ? 2 * e : 0);
            foreach (double y in Repartir(w, c.NombreLongueur))
                r.Cercles.Add(new CercleCarton { Sens = SensCerclage.Longueur, Position = y, Developpe = 2 * (l + hl) + 4 * e + rec });
            // Ceintures : à l'extérieur des brins verticaux qu'elles croisent.
            double lc = l + (longueur ? 2 * e : 0), wc = w + (largeur ? 2 * e : 0);
            foreach (double z in Repartir(h, c.NombreHorizontal))
                r.Cercles.Add(new CercleCarton { Sens = SensCerclage.Horizontal, Position = z, Developpe = 2 * (lc + wc) + 4 * e + rec });

            r.LongueurTotale = r.Cercles.Sum(x => x.Developpe) / 1000;
            r.Poids = r.LongueurTotale * (c.Largeur / 1000) * (e / 1000) * MasseVolumique(c.Matiere);
            r.ProtegeCoins = c.ProtegeCoins ? 4 * r.Cercles.Count : 0;
            r.ColisLongueur = l + (longueur ? 2 * e : 0) + (ceinture ? 2 * e : 0);
            r.ColisLargeur = w + (largeur ? 2 * e : 0) + (ceinture ? 2 * e : 0);
            r.ColisHauteur = h + (largeur ? 2 * e : 0) + (longueur ? 2 * e : 0);

            // Conseils : un cercle dans le sens de la largeur tous les 60 cm environ, un dans le sens de la longueur au-delà de 25 kg.
            r.ConseilLargeur = Math.Max(1, Math.Min(4, (int)Math.Round(l / PasConseille, MidpointRounding.AwayFromZero)));
            r.ConseilLongueur = poidsColis > PoidsCercleLongueur ? 1 : 0;
            CultureInfo fr = Langue.Culture;
            string conseil = r.ConseilLongueur > 0
                ? string.Format(fr, Langue.T("Conseillé : {0} cercle(s) dans le sens de la largeur et 1 dans le sens de la longueur (colis de plus de {1:0} kg)."),
                    r.ConseilLargeur, PoidsCercleLongueur)
                : string.Format(fr, Langue.T("Conseillé : {0} cercle(s) dans le sens de la largeur (un tous les {1:0} cm environ sur {2} mm de long)."),
                    r.ConseilLargeur, PasConseille / 10, Nb(l));
            r.Conseils.Add(conseil);
            if (c.Actif && c.NombreLargeur < r.ConseilLargeur)
                r.Conseils.Add(Langue.T("Moins de cercles que conseillé dans le sens de la largeur : le carton peut s'ouvrir ou se déformer à la manutention."));
            if (c.Actif && c.Matiere == MatiereFeuillard.Polypropylene && poidsColis > PoidsPolyester)
                r.Conseils.Add(string.Format(fr, Langue.T("Colis de plus de {0:0} kg : préférez un feuillard polyester (PET), plus résistant."), PoidsPolyester));
            if (c.Actif && !c.ProtegeCoins)
                r.Conseils.Add(Langue.T("Sans protège-coins, le feuillard peut marquer ou couper les arêtes du carton s'il est très serré."));
            return r;
        }

        private static IEnumerable<double> Repartir(double etendue, int nombre)
        {
            for (int i = 0; i < nombre; i++)
                yield return (i + 0.5) * etendue / nombre;
        }

        private static string Nb(double v)
        {
            return v.ToString("#,##0.#", Langue.Culture);
        }

        public static string NomMatiere(MatiereFeuillard m)
        {
            return m == MatiereFeuillard.Polyester ? Langue.T("Polyester (PET)") : Langue.T("Polypropylène (PP)");
        }

        /// <summary>« 2 sens de la largeur (1 652 mm) · 1 sens de la longueur (3 902 mm) — 7,2 m de feuillard ».</summary>
        public static string Resume(ResultatCerclageCarton r)
        {
            if (r == null || r.Cercles.Count == 0)
                return Langue.T("Aucun cerclage.");
            CultureInfo fr = Langue.Culture;
            IEnumerable<string> parties = r.Cercles.GroupBy(c => c.Sens).OrderBy(g => g.Key == SensCerclage.Largeur ? 0 : g.Key == SensCerclage.Longueur ? 1 : 2)
                .Select(g => string.Format(fr, Langue.T("{0} {1} ({2:#,##0} mm)"), g.Count(), CalculCerclage.NomSens(g.Key), g.Max(c => c.Developpe)));
            return string.Join(" · ", parties) + string.Format(fr, Langue.T(" — {0:0.0} m de feuillard, {1:0.000} kg"), r.LongueurTotale, r.Poids);
        }
    }
}
