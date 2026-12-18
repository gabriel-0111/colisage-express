using CalageMeubles.Core;

namespace CalageMeubles.Tests
{
    public static class TestsValidation
    {
        private static string Refus(string saisie)
        {
            int? valeur;
            string erreur;
            bool ok = ValidationMaximum.Analyser(saisie, ValidationMaximum.LibelleGlobal, out valeur, out erreur);
            Verif.Vrai(!ok, string.Format("« {0} » aurait dû être refusé", saisie));
            Verif.Egal(null, valeur, string.Format("« {0} » : aucune valeur", saisie));
            Verif.Contient(erreur, ValidationMaximum.LibelleGlobal, "le message nomme le champ");
            Verif.Contient(erreur, "Saisissez un nombre entier supérieur ou égal à 1", "le message dit quoi saisir");
            return erreur;
        }

        private static int? Accepte(string saisie)
        {
            int? valeur;
            string erreur;
            bool ok = ValidationMaximum.Analyser(saisie, ValidationMaximum.LibelleGlobal, out valeur, out erreur);
            Verif.Vrai(ok, string.Format("« {0} » aurait dû être accepté : {1}", saisie, erreur));
            return valeur;
        }

        [Test("0 est refusé avec un message clair")]
        public static void ZeroRefuse()
        {
            Verif.Contient(Refus("0"), "0 n'est pas accepté", "message");
            Verif.Contient(Refus("000"), "0 n'est pas accepté", "message");
        }

        [Test("Les nombres négatifs sont refusés avec un message clair")]
        public static void NegatifsRefuses()
        {
            Verif.Contient(Refus("-3"), "les nombres négatifs ne sont pas acceptés (« -3 »)", "message");
            Verif.Contient(Refus("-2,5"), "les nombres négatifs ne sont pas acceptés", "message");
        }

        [Test("Les décimales sont refusées avec un message clair")]
        public static void DecimalesRefusees()
        {
            Verif.Contient(Refus("8,5"), "les décimales ne sont pas acceptées (« 8,5 »)", "virgule");
            Verif.Contient(Refus("8.5"), "les décimales ne sont pas acceptées", "point");
            Verif.Contient(Refus("8,0"), "les décimales ne sont pas acceptées", "8,0");
            Verif.Contient(Refus(",5"), "les décimales ne sont pas acceptées", ",5");
        }

        [Test("Le texte et les valeurs trop grandes sont refusés")]
        public static void TexteRefuse()
        {
            Verif.Contient(Refus("abc"), "« abc » n'est pas un nombre", "abc");
            Verif.Contient(Refus("8 meubles"), "n'est pas un nombre", "8 meubles");
            Verif.Contient(Refus("1e3"), "n'est pas un nombre", "1e3");
            Verif.Contient(Refus("99999999999"), "est trop grand", "trop grand");
        }

        [Test("Les entiers positifs sont acceptés")]
        public static void EntiersAcceptes()
        {
            Verif.Egal(8, Accepte("8"), "8");
            Verif.Egal(12, Accepte(" 12 "), "espaces autour");
            Verif.Egal(3, Accepte("+3"), "+3");
            Verif.Egal(1, Accepte("1"), "1");
        }

        [Test("Le message nomme le modèle concerné pour la colonne Maximum par palette")]
        public static void MessageColonneModele()
        {
            int? valeur;
            string erreur;
            ValidationMaximum.Analyser("0", ValidationMaximum.LibelleModele("Buffet"), out valeur, out erreur);
            Verif.Contient(erreur, "Maximum par palette du modèle « Buffet »", "libellé");
        }

        [Test("Le calcul refuse un maximum à 0 ou négatif venant d'un profil ou du code")]
        public static void CalculRefuseMaximaInvalides()
        {
            ResultatColisage r = Jeu.CalculerTout(0, Jeu.Palette(), Jeu.Commode(5));
            Verif.Vrai(!r.Valide, "global 0 refusé");
            Verif.Contient(string.Join(" ", r.Erreurs), "0 n'est pas accepté", "global 0 : message");
            Verif.Egal(0, r.Modeles.Count, "aucun calcul fait");

            ResultatColisage s = Jeu.CalculerTout(null, Jeu.Palette(), Jeu.AvecMaximum(Jeu.Commode(5), -4));
            Verif.Vrai(!s.Valide, "modèle -4 refusé");
            Verif.Contient(string.Join(" ", s.Erreurs), "Maximum par palette du modèle « Commode »", "modèle -4 : message");
        }

        [Test("Les erreurs d'unités (mètres au lieu de mm) sont signalées")]
        public static void ErreurUnites()
        {
            ResultatColisage r = Jeu.CalculerTout(null, Jeu.Palette(), Jeu.Meuble("Table", 0.6, 0.4, 0.5, 30, 5));
            Verif.Vrai(!r.Valide, "dimensions en mètres refusées");
            Verif.Contient(string.Join(" ", r.Erreurs), "Vérifiez les unités", "message");
        }
    }
}
