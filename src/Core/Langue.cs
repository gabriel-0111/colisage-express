using System;
using System.Reflection;
using System.Collections.Generic;
using System.Globalization;

namespace CalageMeubles.Core
{
    [Obfuscation(Exclude = true, ApplyToMembers = true)]
    public enum LangueAffichage
    {
        Francais,
        Anglais
    }

    /// <summary>
    /// Langue de l'interface, du rapport et de la mise en plan. Les textes sont écrits en français dans le code ;
    /// Langue.T donne leur traduction (table de Traductions.cs), ou le texte tel quel s'il n'y en a pas.
    /// Les nombres suivent la langue : « 1 200,5 » en français, « 1,200.5 » en anglais.
    /// </summary>
    public static partial class Langue
    {
        private static readonly CultureInfo CultureFr = CultureInfo.GetCultureInfo("fr-FR");
        private static readonly CultureInfo CultureEn = CultureInfo.GetCultureInfo("en-GB");
        private static Dictionary<string, string> _anglais;

        public static LangueAffichage Courante { get; set; }

        public static CultureInfo Culture
        {
            get { return Courante == LangueAffichage.Anglais ? CultureEn : CultureFr; }
        }

        /// <summary>Traduction d'un texte écrit en français (format compris, avec ses {0}, {1}…).</summary>
        public static string T(string francais)
        {
            if (Courante == LangueAffichage.Francais || francais == null)
                return francais;
            string traduit;
            return Anglais.TryGetValue(francais, out traduit) ? traduit : francais;
        }

        /// <summary>Table français → anglais.</summary>
        public static Dictionary<string, string> Anglais
        {
            get
            {
                if (_anglais == null)
                {
                    Dictionary<string, string> d = new Dictionary<string, string>(StringComparer.Ordinal);
                    for (int i = 0; i + 1 < Paires.Length; i += 2)
                        d[Paires[i]] = Paires[i + 1];
                    _anglais = d;
                }
                return _anglais;
            }
        }

        /// <summary>Nombre de paires de la table (contrôle : les doublons y seraient perdus).</summary>
        public static int NombrePaires
        {
            get { return Paires.Length / 2; }
        }

        public static string Nom(LangueAffichage l)
        {
            return l == LangueAffichage.Anglais ? "English" : "Français";
        }
    }
}
