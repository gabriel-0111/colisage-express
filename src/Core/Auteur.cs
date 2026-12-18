using System.Reflection;
using CalageMeubles.Core;

[assembly: AssemblyTitle("Colisage Express — calculs et mises en page")]
[assembly: AssemblyProduct("Colisage Express")]
[assembly: AssemblyCompany(Auteur.Nom)]
[assembly: AssemblyCopyright(Auteur.DroitsReservesFr)]

namespace CalageMeubles.Core
{
    /// <summary>
    /// Auteur et titulaire des droits de Colisage Express : inscrit dans les propriétés des fichiers, l'installateur, le panneau,
    /// le cartouche des mises en plan, les propriétés des documents SolidWorks et les classeurs Excel exportés.
    /// </summary>
    public static class Auteur
    {
        public const string Nom = "LENDOMER Gabriel";
        public const string Annee = "2026";
        /// <summary>« © 2026 LENDOMER Gabriel ».</summary>
        public const string Copyright = "© " + Annee + " " + Nom;
        public const string DroitsReservesFr = Copyright + ". Tous droits réservés.";

        /// <summary>« © 2026 LENDOMER Gabriel. Tous droits réservés. », dans la langue du panneau.</summary>
        public static string DroitsReserves
        {
            get { return Copyright + Langue.T(". Tous droits réservés."); }
        }

        /// <summary>« Colisage Express — © 2026 LENDOMER Gabriel » : ligne du cartouche et propriété « Créé avec » des documents.</summary>
        public static string Signature
        {
            get { return Langue.T("Colisage Express") + " — " + Copyright; }
        }
    }
}
