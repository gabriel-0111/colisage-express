using System.Globalization;

namespace CalageMeubles.AddIn
{
    /// <summary>Lecture des nombres saisis dans le panneau (virgule ou point acceptés).</summary>
    internal static class Saisie
    {
        public static bool LireNombre(string texte, out double valeur)
        {
            valeur = 0;
            if (texte == null)
                return false;
            string t = texte.Trim().Replace(" ", "").Replace(" ", "").Replace(" ", "").Replace(',', '.');
            if (t.Length == 0)
                return false;
            return double.TryParse(t, NumberStyles.Float, CultureInfo.InvariantCulture, out valeur)
                && !double.IsNaN(valeur) && !double.IsInfinity(valeur);
        }

        public static bool LireEntier(string texte, out int valeur)
        {
            valeur = 0;
            return texte != null && int.TryParse(texte.Trim(), NumberStyles.AllowLeadingSign, CultureInfo.InvariantCulture, out valeur);
        }

        public static bool EstVide(string texte)
        {
            return texte == null || texte.Trim().Length == 0;
        }

        public static string Nombre(double valeur)
        {
            return valeur.ToString("0.####", CultureInfo.CurrentCulture);
        }

        public static string Entier(int? valeur)
        {
            return valeur.HasValue ? valeur.Value.ToString(CultureInfo.InvariantCulture) : "";
        }
    }
}
