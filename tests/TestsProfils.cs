using System;
using System.IO;
using System.Text;
using CalageMeubles.Core;

namespace CalageMeubles.Tests
{
    /// <summary>Enregistrement des maxima dans les profils.</summary>
    public static class TestsProfils
    {
        private static string DossierTemporaire()
        {
            string dossier = Path.Combine(Path.GetTempPath(), "CalageMeublesTests_" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(dossier);
            return dossier;
        }

        private static void Nettoyer(string dossier)
        {
            try { Directory.Delete(dossier, true); }
            catch (IOException) { }
        }

        [Test("Les maxima global et par modèle sont enregistrés et relus")]
        public static void AllerRetour()
        {
            string dossier = DossierTemporaire();
            try
            {
                GestionnaireProfils g = new GestionnaireProfils(dossier);
                ProfilColisage profil = new ProfilColisage();
                profil.Nom = "Client A";
                profil.MaximumGlobalParPalette = 8;
                profil.JeuEmballage = 15;
                profil.Palette.HauteurMaxTotale = 2000;
                profil.Modeles.Add(Jeu.AvecMaximum(Jeu.Commode(20), 5));
                profil.Modeles.Add(Jeu.Meuble("Chevet", 450, 400, 500, 12, 10));
                g.Enregistrer(profil);

                Verif.Liste(new[] { "Client A" }, g.Lister(), "profils listés");
                ProfilColisage relu = g.Charger("Client A");
                Verif.Egal(8, relu.MaximumGlobalParPalette, "maximum global relu");
                Verif.Egal(5, relu.Modeles[0].MaximumParPalette, "maximum du modèle relu");
                Verif.Egal(null, relu.Modeles[1].MaximumParPalette, "maximum vide relu vide");
                Verif.Egal(15.0, relu.JeuEmballage, "jeu d'emballage");
                Verif.Egal(2000.0, relu.Palette.HauteurMaxTotale, "palette");
                Verif.Egal(ProfilColisage.VersionActuelle, relu.Version, "version");

                // Modification puis réenregistrement (remplacement du fichier).
                relu.MaximumGlobalParPalette = null;
                g.Enregistrer(relu);
                Verif.Egal(null, g.Charger("Client A").MaximumGlobalParPalette, "maximum global vidé");

                g.Supprimer("Client A");
                Verif.Egal(0, g.Lister().Count, "profil supprimé");
            }
            finally
            {
                Nettoyer(dossier);
            }
        }

        [Test("Un ancien profil sans maxima se charge sans limite")]
        public static void AncienProfil()
        {
            string dossier = DossierTemporaire();
            try
            {
                File.WriteAllText(Path.Combine(dossier, "Ancien.json"),
                    "{\"Nom\":\"Ancien\",\"Palette\":{\"Longueur\":1200,\"Largeur\":1000},"
                    + "\"Modeles\":[{\"Nom\":\"Table\",\"Longueur\":1000,\"Largeur\":600,\"Hauteur\":200,\"Poids\":20,\"Quantite\":3}]}",
                    Encoding.UTF8);
                ProfilColisage p = new GestionnaireProfils(dossier).Charger("Ancien");
                Verif.Egal(1, p.Version, "version d'origine");
                Verif.Egal(null, p.MaximumGlobalParPalette, "maximum global");
                Verif.Egal(null, p.Modeles[0].MaximumParPalette, "maximum du modèle");
                Verif.Egal(true, p.Modeles[0].RotationAutorisee, "valeur par défaut de la rotation");
                Verif.Egal(1800.0, p.Palette.HauteurMaxTotale, "valeur par défaut de la palette");
                Verif.Egal(1000.0, p.Palette.Largeur, "valeur lue de la palette");
            }
            finally
            {
                Nettoyer(dossier);
            }
        }

        [Test("Un profil contenant 0, un négatif ou une décimale est refusé avec un message clair")]
        public static void ProfilInvalide()
        {
            string dossier = DossierTemporaire();
            try
            {
                GestionnaireProfils g = new GestionnaireProfils(dossier);
                File.WriteAllText(Path.Combine(dossier, "Zero.json"), "{\"Nom\":\"Zero\",\"MaximumGlobalParPalette\":0}", Encoding.UTF8);
                ProfilInvalideException zero = Verif.Leve<ProfilInvalideException>(() => g.Charger("Zero"), "global 0");
                Verif.Contient(zero.Message, "0 n'est pas accepté", "global 0 : message");

                File.WriteAllText(Path.Combine(dossier, "Negatif.json"),
                    "{\"Nom\":\"Negatif\",\"Modeles\":[{\"Nom\":\"Buffet\",\"MaximumParPalette\":-2}]}", Encoding.UTF8);
                ProfilInvalideException negatif = Verif.Leve<ProfilInvalideException>(() => g.Charger("Negatif"), "modèle -2");
                Verif.Contient(negatif.Message, "Maximum par palette du modèle « Buffet »", "modèle -2 : message");
                Verif.Contient(negatif.Message, "négatifs", "modèle -2 : message");

                File.WriteAllText(Path.Combine(dossier, "Decimal.json"), "{\"Nom\":\"Decimal\",\"MaximumGlobalParPalette\":8.5}", Encoding.UTF8);
                ProfilInvalideException dec = Verif.Leve<ProfilInvalideException>(() => g.Charger("Decimal"), "global 8.5");
                Verif.Contient(dec.Message, "sans décimales", "global 8.5 : message");
            }
            finally
            {
                Nettoyer(dossier);
            }
        }

        [Test("Un profil avec un maximum invalide n'est pas enregistré")]
        public static void EnregistrementRefuse()
        {
            string dossier = DossierTemporaire();
            try
            {
                GestionnaireProfils g = new GestionnaireProfils(dossier);
                ProfilColisage profil = new ProfilColisage();
                profil.Nom = "Mauvais";
                profil.MaximumGlobalParPalette = 0;
                ProfilInvalideException ex = Verif.Leve<ProfilInvalideException>(() => g.Enregistrer(profil), "global 0");
                Verif.Contient(ex.Message, "n'a pas été enregistré", "message");
                Verif.Egal(false, g.Existe("Mauvais"), "aucun fichier créé");

                profil.MaximumGlobalParPalette = 8;
                profil.Nom = "a/b";
                Verif.Leve<ProfilInvalideException>(() => g.Enregistrer(profil), "nom invalide");
            }
            finally
            {
                Nettoyer(dossier);
            }
        }
    }
}
