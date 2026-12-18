using System;
using System.Reflection;
using System.Collections.Generic;
using System.Linq;

namespace CalageMeubles.Core
{
    /// <summary>Sorte de composant d'un assemblage de colis, pour savoir quoi retirer dans chaque configuration.</summary>
    [Obfuscation(Exclude = true, ApplyToMembers = true)]
    public enum FamilleComposant
    {
        Palette,
        Meuble,
        Corniere,
        Film,
        Cerclage,
        Etiquette,
        Panneau,
        Intercalaire,
        Mousse,
        MousseChant,
        Sachet,
        Cale,
        Carton,
        Feuillard
    }

    /// <summary>Un composant de l'assemblage, dans l'ordre d'insertion. Cotes en mm, repère SolidWorks (Y vertical, Z vers l'avant).</summary>
    public class ComposantColis
    {
        public ComposantColis(FamilleComposant famille, double bas, double haut, double centreZ, int colis)
        {
            Famille = famille;
            Bas = bas;
            Haut = haut;
            CentreZ = centreZ;
            Colis = colis;
        }

        public FamilleComposant Famille { get; private set; }
        /// <summary>Dessous du composant.</summary>
        public double Bas { get; private set; }
        /// <summary>Dessus du composant.</summary>
        public double Haut { get; private set; }
        public double CentreZ { get; private set; }
        /// <summary>Numéro du carton (0 pour le premier, ou pour une palette).</summary>
        public int Colis { get; private set; }
    }

    /// <summary>Une configuration de l'assemblage : les composants supprimés pour voir l'intérieur du colis.</summary>
    public class ConfigurationColis
    {
        public ConfigurationColis(string nom, string description, IEnumerable<int> supprimes)
        {
            Nom = nom;
            Description = description;
            Supprimes = supprimes.Distinct().OrderBy(i => i).ToList();
        }

        public string Nom { get; private set; }
        public string Description { get; private set; }
        /// <summary>Indices (ordre d'insertion) des composants supprimés.</summary>
        public List<int> Supprimes { get; private set; }
    }

    /// <summary>
    /// Configurations ajoutées aux assemblages générés, pour voir l'intérieur des colis : on retire d'abord l'emballage,
    /// puis le calage, puis on montre la pile couche par couche (et, pour une palette, la moitié arrière seule).
    /// La configuration d'origine reste le colis complet. Calcul pur, testé sans SolidWorks.
    /// </summary>
    public static class ConfigurationsColis
    {
        /// <summary>Au-delà, pas de configuration par couche (l'arbre deviendrait illisible).</summary>
        public const int CouchesMax = 20;
        private const double Tolerance = 0.5;

        private static readonly FamilleComposant[] EmballagePalette = { FamilleComposant.Film, FamilleComposant.Cerclage, FamilleComposant.Etiquette, FamilleComposant.Corniere };
        private static readonly FamilleComposant[] EmballageKit = { FamilleComposant.Carton, FamilleComposant.Feuillard, FamilleComposant.Etiquette };
        private static readonly FamilleComposant[] CalageKit = { FamilleComposant.Mousse, FamilleComposant.MousseChant, FamilleComposant.Intercalaire, FamilleComposant.Cale };
        private static readonly FamilleComposant[] ContenuKit =
        {
            FamilleComposant.Panneau, FamilleComposant.Intercalaire, FamilleComposant.Mousse, FamilleComposant.Sachet, FamilleComposant.Cale
        };

        /// <summary>Palette pleine : sans film, sans emballage, couche par couche, puis coupe (rangées avant retirées).</summary>
        public static List<ConfigurationColis> Palette(IList<ComposantColis> composants)
        {
            List<ConfigurationColis> liste = new List<ConfigurationColis>();
            if (composants == null || composants.Count == 0)
                return liste;
            Ajouter(liste, composants, Langue.T("Sans film"), Langue.T("Le film est retiré : cornières, cerclage et meubles visibles."),
                Indices(composants, FamilleComposant.Film));
            List<int> emballage = Indices(composants, EmballagePalette);
            Ajouter(liste, composants, Langue.T("Charge nue"), Langue.T("Film, cerclage, cornières et étiquettes retirés : les meubles sur la palette."), emballage);
            Couches(liste, composants, emballage, new[] { FamilleComposant.Meuble }, new[] { FamilleComposant.Meuble });

            // Coupe : les meubles dont le centre est dans la moitié avant (Z+) sont retirés.
            List<int> meubles = Indices(composants, FamilleComposant.Meuble);
            if (meubles.Count > 1)
            {
                double min = meubles.Min(i => composants[i].CentreZ), max = meubles.Max(i => composants[i].CentreZ);
                double milieu = (min + max) / 2;
                List<int> avant = meubles.Where(i => composants[i].CentreZ > milieu + Tolerance).ToList();
                if (avant.Count > 0 && avant.Count < meubles.Count)
                    Ajouter(liste, composants, Langue.T("Coupe, avant retiré"),
                        Langue.T("Emballage et rangées avant retirés : on voit l'intérieur de la charge."), emballage.Concat(avant));
            }
            return liste;
        }

        /// <summary>Colis en kit (un ou plusieurs cartons) : sans cerclage, carton retiré, calage retiré, puis couche par couche.</summary>
        public static List<ConfigurationColis> Kit(IList<ComposantColis> composants)
        {
            List<ConfigurationColis> liste = new List<ConfigurationColis>();
            if (composants == null || composants.Count == 0)
                return liste;
            if (Indices(composants, FamilleComposant.Feuillard).Count > 0)
                Ajouter(liste, composants, Langue.T("Sans cerclage"), Langue.T("Feuillards et étiquettes retirés."),
                    Indices(composants, FamilleComposant.Feuillard, FamilleComposant.Etiquette));
            List<int> emballage = Indices(composants, EmballageKit);
            Ajouter(liste, composants, Langue.T("Carton retiré"), Langue.T("Carton, feuillards et étiquettes retirés : panneaux et calage visibles."), emballage);
            Ajouter(liste, composants, Langue.T("Panneaux et sachet"), Langue.T("Carton et calage retirés : les panneaux et la quincaillerie seuls."),
                emballage.Concat(Indices(composants, CalageKit)));
            List<int> base_ = emballage.Concat(Indices(composants, FamilleComposant.MousseChant)).ToList();
            Couches(liste, composants, base_, new[] { FamilleComposant.Panneau }, ContenuKit);
            return liste;
        }

        /// <summary>
        /// Une configuration par couche : « Couche 1 », « Couches 1 à 2 »… Les couches sont les niveaux distincts du dessous
        /// des composants « reperes », pour chaque colis ; tout le contenu posé au-dessus de la dernière couche gardée est retiré.
        /// </summary>
        private static void Couches(List<ConfigurationColis> liste, IList<ComposantColis> composants, List<int> base_,
            FamilleComposant[] reperes, FamilleComposant[] contenu)
        {
            Dictionary<int, List<double>> niveaux = new Dictionary<int, List<double>>();
            foreach (IGrouping<int, int> g in Indices(composants, reperes).GroupBy(i => composants[i].Colis))
            {
                List<double> n = new List<double>();
                foreach (double bas in g.Select(i => composants[i].Bas).OrderBy(b => b))
                    if (n.Count == 0 || bas > n[n.Count - 1] + Tolerance)
                        n.Add(bas);
                niveaux[g.Key] = n;
            }
            int plus = niveaux.Count == 0 ? 0 : niveaux.Values.Max(n => n.Count);
            if (plus < 2 || plus > CouchesMax)
                return;
            List<int> contenus = Indices(composants, contenu);
            for (int k = 1; k < plus; k++)
            {
                List<int> retires = new List<int>(base_);
                foreach (KeyValuePair<int, List<double>> colis in niveaux)
                {
                    if (colis.Value.Count <= k)
                        continue;
                    // Dessus de la couche k : le plus haut des repères posés sur un des k premiers niveaux.
                    double limite = colis.Value[k - 1];
                    double dessus = Indices(composants, reperes)
                        .Where(i => composants[i].Colis == colis.Key && composants[i].Bas <= limite + Tolerance)
                        .Max(i => composants[i].Haut);
                    retires.AddRange(contenus.Where(i => composants[i].Colis == colis.Key && composants[i].Bas >= dessus - Tolerance));
                }
                string nom = k == 1 ? Langue.T("Couche 1") : string.Format(Langue.T("Couches 1 à {0}"), k);
                string description = k == 1 ? Langue.T("Emballage retiré, seule la première couche reste.")
                    : string.Format(Langue.T("Emballage retiré, les {0} premières couches restent."), k);
                Ajouter(liste, composants, nom, description, retires);
            }
        }

        /// <summary>Ajoute la configuration si elle retire quelque chose et diffère de la précédente ; numérotée pour garder l'ordre dans l'arbre.</summary>
        private static void Ajouter(List<ConfigurationColis> liste, IList<ComposantColis> composants, string nom, string description, IEnumerable<int> supprimes)
        {
            ConfigurationColis c = new ConfigurationColis(nom, description, supprimes);
            if (c.Supprimes.Count == 0 || c.Supprimes.Count >= composants.Count)
                return;
            if (liste.Count > 0 && liste[liste.Count - 1].Supprimes.SequenceEqual(c.Supprimes))
                return;
            liste.Add(new ConfigurationColis(string.Format("{0:00} {1}", liste.Count + 1, nom), description, c.Supprimes));
        }

        private static List<int> Indices(IList<ComposantColis> composants, params FamilleComposant[] familles)
        {
            List<int> r = new List<int>();
            for (int i = 0; i < composants.Count; i++)
                if (familles.Contains(composants[i].Famille))
                    r.Add(i);
            return r;
        }

        /// <summary>Famille d'une pièce du kit.</summary>
        public static FamilleComposant Famille(TypeElementKit t)
        {
            switch (t)
            {
                case TypeElementKit.Panneau: return FamilleComposant.Panneau;
                case TypeElementKit.Intercalaire: return FamilleComposant.Intercalaire;
                case TypeElementKit.Mousse: return FamilleComposant.Mousse;
                case TypeElementKit.MousseChant: return FamilleComposant.MousseChant;
                case TypeElementKit.Sachet: return FamilleComposant.Sachet;
                case TypeElementKit.Cale: return FamilleComposant.Cale;
                case TypeElementKit.Carton: return FamilleComposant.Carton;
                case TypeElementKit.Feuillard: return FamilleComposant.Feuillard;
                default: return FamilleComposant.Etiquette;
            }
        }

        /// <summary>Composants d'un assemblage de kit, dans l'ordre où ServiceSolidWorks les insère (pièce par pièce, pose par pose).</summary>
        public static List<ComposantColis> DuKit(IList<PieceKit> pieces)
        {
            List<ComposantColis> r = new List<ComposantColis>();
            foreach (PieceKit p in pieces)
                foreach (PoseKit pose in p.Poses)
                {
                    double[] b = pose.Boite;
                    r.Add(new ComposantColis(Famille(p.Type), b[2], b[3], (b[4] + b[5]) / 2, pose.Colis));
                }
            return r;
        }
    }
}
