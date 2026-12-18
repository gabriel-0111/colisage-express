using System;
using System.Reflection;
using System.Globalization;
using System.IO;
using System.Runtime.Serialization;
using System.Runtime.Serialization.Json;
using System.Text;

namespace CalageMeubles.Core
{
    [Obfuscation(Exclude = true, ApplyToMembers = true)]
    public enum ThemeAffichage
    {
        Clair,
        Sombre,
        ContrasteEleve
    }

    [Obfuscation(Exclude = true, ApplyToMembers = true)]

    public enum TailleTexte
    {
        Normale,
        Grande,
        TresGrande
    }

    [Obfuscation(Exclude = true, ApplyToMembers = true)]

    public enum UniteLongueur
    {
        Millimetre,
        Centimetre,
        Metre,
        Pouce
    }

    [Obfuscation(Exclude = true, ApplyToMembers = true)]

    public enum UniteMasse
    {
        Kilogramme,
        Livre
    }

    /// <summary>
    /// Paramètres de l'utilisateur, communs à tous les profils : apparence du panneau et unités de saisie.
    /// Les calculs, les profils, le rapport et la mise en plan restent en mm et en kg : seule la saisie est convertie.
    /// </summary>
    // Noms enregistrés dans les profils et parametres.json : jamais obscurcis.
    [Obfuscation(Exclude = true, ApplyToMembers = true)]
    [DataContract(Name = "ParametresAffichage", Namespace = "")]
    public class ParametresAffichage
    {
        [DataMember(Order = 1)] public ThemeAffichage Theme { get; set; }
        [DataMember(Order = 2)] public TailleTexte Taille { get; set; }
        [DataMember(Order = 3)] public UniteLongueur Longueur { get; set; }
        [DataMember(Order = 4)] public UniteMasse Masse { get; set; }
        [DataMember(Order = 5)] public LangueAffichage LangueInterface { get; set; }
        /// <summary>Assemblages générés sans les configurations « voir l'intérieur » (génération plus rapide). Faux par défaut.</summary>
        [DataMember(Order = 6)] public bool SansConfigurations { get; set; }

        /// <summary>Taille du texte courant du panneau, en points.</summary>
        public float Points
        {
            get { return Taille == TailleTexte.TresGrande ? 11f : Taille == TailleTexte.Grande ? 10f : 9f; }
        }

        public static string FichierParDefaut
        {
            get { return Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "CalageMeubles", "parametres.json"); }
        }

        public ParametresAffichage Copie()
        {
            return (ParametresAffichage)MemberwiseClone();
        }

        /// <summary>Paramètres enregistrés ; ceux par défaut si le fichier manque ou est illisible.</summary>
        public static ParametresAffichage Charger(string fichier)
        {
            try
            {
                if (!File.Exists(fichier))
                    return new ParametresAffichage();
                DataContractJsonSerializer s = new DataContractJsonSerializer(typeof(ParametresAffichage));
                using (MemoryStream flux = new MemoryStream(File.ReadAllBytes(fichier)))
                {
                    ParametresAffichage p = (ParametresAffichage)s.ReadObject(flux);
                    if (p == null)
                        return new ParametresAffichage();
                    // Valeurs inconnues (fichier modifié à la main) : valeurs par défaut.
                    if (!Enum.IsDefined(typeof(ThemeAffichage), p.Theme)) p.Theme = ThemeAffichage.Clair;
                    if (!Enum.IsDefined(typeof(TailleTexte), p.Taille)) p.Taille = TailleTexte.Normale;
                    if (!Enum.IsDefined(typeof(UniteLongueur), p.Longueur)) p.Longueur = UniteLongueur.Millimetre;
                    if (!Enum.IsDefined(typeof(UniteMasse), p.Masse)) p.Masse = UniteMasse.Kilogramme;
                    if (!Enum.IsDefined(typeof(LangueAffichage), p.LangueInterface)) p.LangueInterface = LangueAffichage.Francais;
                    return p;
                }
            }
            catch (Exception)
            {
                return new ParametresAffichage();
            }
        }

        public void Enregistrer(string fichier)
        {
            Directory.CreateDirectory(Path.GetDirectoryName(fichier));
            DataContractJsonSerializer s = new DataContractJsonSerializer(typeof(ParametresAffichage));
            using (MemoryStream flux = new MemoryStream())
            {
                s.WriteObject(flux, this);
                File.WriteAllBytes(fichier, flux.ToArray());
            }
        }
    }

    /// <summary>Conversions entre les unités de saisie et les unités de calcul (mm, kg).</summary>
    public static class Unites
    {
        /// <summary>Nombre de mm dans une unité.</summary>
        public static double Facteur(UniteLongueur u)
        {
            switch (u)
            {
                case UniteLongueur.Centimetre: return 10;
                case UniteLongueur.Metre: return 1000;
                case UniteLongueur.Pouce: return 25.4;
                default: return 1;
            }
        }

        /// <summary>Nombre de kg dans une unité.</summary>
        public static double Facteur(UniteMasse u)
        {
            return u == UniteMasse.Livre ? 0.45359237 : 1;
        }

        public static string Symbole(UniteLongueur u)
        {
            switch (u)
            {
                case UniteLongueur.Centimetre: return "cm";
                case UniteLongueur.Metre: return "m";
                case UniteLongueur.Pouce: return Langue.T("po");
                default: return "mm";
            }
        }

        public static string Symbole(UniteMasse u)
        {
            return u == UniteMasse.Livre ? "lb" : "kg";
        }

        public static string Nom(UniteLongueur u)
        {
            switch (u)
            {
                case UniteLongueur.Centimetre: return Langue.T("Centimètres (cm)");
                case UniteLongueur.Metre: return Langue.T("Mètres (m)");
                case UniteLongueur.Pouce: return Langue.T("Pouces (po)");
                default: return Langue.T("Millimètres (mm)");
            }
        }

        public static string Nom(UniteMasse u)
        {
            return u == UniteMasse.Livre ? Langue.T("Livres (lb)") : Langue.T("Kilogrammes (kg)");
        }

        /// <summary>Décimales affichées : assez pour retrouver la valeur au centième de mm (ou de kg) près.</summary>
        public static int Decimales(UniteLongueur u)
        {
            switch (u)
            {
                case UniteLongueur.Centimetre: return 3;
                case UniteLongueur.Metre: return 5;
                case UniteLongueur.Pouce: return 4;
                default: return 1;
            }
        }

        public static int Decimales(UniteMasse u)
        {
            return 2;
        }

        public static double VersSaisie(double mm, UniteLongueur u)
        {
            return mm / Facteur(u);
        }

        /// <summary>Valeur saisie ramenée en mm, au centième de mm (une saisie en mm est gardée telle quelle).</summary>
        public static double DepuisSaisie(double valeur, UniteLongueur u)
        {
            return u == UniteLongueur.Millimetre ? valeur : Math.Round(valeur * Facteur(u), 2, MidpointRounding.AwayFromZero);
        }

        public static double VersSaisie(double kg, UniteMasse u)
        {
            return kg / Facteur(u);
        }

        /// <summary>Valeur saisie ramenée en kg, au centième de kg (une saisie en kg est gardée telle quelle).</summary>
        public static double DepuisSaisie(double valeur, UniteMasse u)
        {
            return u == UniteMasse.Kilogramme ? valeur : Math.Round(valeur * Facteur(u), 2, MidpointRounding.AwayFromZero);
        }

        /// <summary>Remplace « (mm) » et « (kg) » d'un libellé par les unités choisies (« Longueur (mm) » → « Longueur (po) »).</summary>
        public static string Libelle(string libelle, UniteLongueur l, UniteMasse m)
        {
            if (libelle == null)
                return null;
            return libelle.Replace(Langue.T("(mm)"), "(" + Symbole(l) + ")").Replace("(mm ", "(" + Symbole(l) + " ").Replace("(kg)", "(" + Symbole(m) + ")")
                .Replace(Langue.T(", en mm."), Langue.T(", en ") + Symbole(l) + ".");
        }

        /// <summary>Valeur arrondie aux décimales de l'unité, pour l'affichage d'une cellule.</summary>
        public static double Arrondi(double valeur, int decimales)
        {
            return Math.Round(valeur, decimales, MidpointRounding.AwayFromZero);
        }
    }
}
