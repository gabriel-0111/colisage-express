using System.Globalization;
using System.Text.RegularExpressions;

namespace CalageMeubles.Core
{
    /// <summary>
    /// Validation du « Nombre maximum de meubles par palette » (champ global et colonne par modèle).
    /// Vide = pas de limite. Sinon : nombre entier supérieur ou égal à 1.
    /// 0, les nombres négatifs et les décimales sont refusés avec un message clair.
    /// </summary>
    public static class ValidationMaximum
    {
        public static string LibelleGlobal { get { return Langue.T("Nombre maximum de meubles par palette"); } }

        private static string Conseil { get { return
            Langue.T("Saisissez un nombre entier supérieur ou égal à 1 (par exemple 8), ou laissez le champ vide pour ne pas fixer de limite."); } }

        private static readonly Regex Entier = new Regex(@"^\d+$");
        private static readonly Regex Decimal = new Regex(@"^(\d+[.,]\d*|[.,]\d+)$");

        public static string LibelleModele(string nomModele)
        {
            if (string.IsNullOrWhiteSpace(nomModele))
                return Langue.T("Maximum par palette");
            return string.Format(Langue.T("Maximum par palette du modèle « {0} »"), nomModele.Trim());
        }

        /// <summary>
        /// Analyse une saisie. Retourne true si elle est acceptée (valeur = null si le champ est vide).
        /// </summary>
        public static bool Analyser(string saisie, string libelle, out int? valeur, out string erreur)
        {
            valeur = null;
            erreur = null;

            if (saisie == null || saisie.Trim().Length == 0)
                return true;

            string texte = saisie.Trim();
            bool negatif = texte.StartsWith("-");
            string corps = (negatif || texte.StartsWith("+")) ? texte.Substring(1).Trim() : texte;

            bool estEntier = Entier.IsMatch(corps);
            bool estDecimal = Decimal.IsMatch(corps);

            if (!estEntier && !estDecimal)
            {
                erreur = Message(libelle, string.Format(Langue.T("« {0} » n'est pas un nombre"), texte));
                return false;
            }
            if (negatif)
            {
                erreur = Message(libelle, string.Format(Langue.T("les nombres négatifs ne sont pas acceptés (« {0} »)"), texte));
                return false;
            }
            if (estDecimal)
            {
                erreur = Message(libelle, string.Format(Langue.T("les décimales ne sont pas acceptées (« {0} »)"), texte));
                return false;
            }

            long nombre;
            if (!long.TryParse(corps, NumberStyles.None, CultureInfo.InvariantCulture, out nombre) || nombre > int.MaxValue)
            {
                erreur = Message(libelle, string.Format(Langue.T("« {0} » est trop grand"), texte));
                return false;
            }
            if (nombre == 0)
            {
                erreur = Message(libelle, Langue.T("0 n'est pas accepté, il faut au moins 1 meuble par palette"));
                return false;
            }

            valeur = (int)nombre;
            return true;
        }

        /// <summary>
        /// Vérifie une valeur déjà convertie (profil, code). Retourne null si elle est valide, sinon le message d'erreur.
        /// </summary>
        public static string Verifier(int? valeur, string libelle)
        {
            if (!valeur.HasValue)
                return null;
            if (valeur.Value == 0)
                return Message(libelle, Langue.T("0 n'est pas accepté, il faut au moins 1 meuble par palette"));
            if (valeur.Value < 0)
                return Message(libelle, string.Format(Langue.T("les nombres négatifs ne sont pas acceptés (« {0} »)"), valeur.Value));
            return null;
        }

        private static string Message(string libelle, string probleme)
        {
            return string.Format(Langue.T("{0} : {1}. {2}"), libelle, probleme, Conseil);
        }
    }
}
