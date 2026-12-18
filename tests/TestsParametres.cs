using System;
using System.IO;
using CalageMeubles.Core;

namespace CalageMeubles.Tests
{
    public static class TestsParametres
    {
        [Test("Unités : conversions aller-retour, symboles et libellés")]
        public static void Conversions()
        {
            Verif.Egal(120.0, Unites.VersSaisie(1200, UniteLongueur.Centimetre), "1 200 mm = 120 cm");
            Verif.Egal(1.2, Unites.VersSaisie(1200, UniteLongueur.Metre), "1 200 mm = 1,2 m");
            Verif.Vrai(Math.Abs(Unites.VersSaisie(25.4, UniteLongueur.Pouce) - 1) < 1e-12, "25,4 mm = 1 po");
            Verif.Vrai(Math.Abs(Unites.VersSaisie(0.45359237, UniteMasse.Livre) - 1) < 1e-12, "1 lb = 0,453 592 37 kg");
            foreach (UniteLongueur u in Enum.GetValues(typeof(UniteLongueur)))
                Verif.Vrai(Math.Abs(Unites.DepuisSaisie(Unites.VersSaisie(1234.5, u), u) - 1234.5) < 1e-9, "aller-retour en " + Unites.Symbole(u));
            foreach (UniteMasse u in Enum.GetValues(typeof(UniteMasse)))
                Verif.Vrai(Math.Abs(Unites.DepuisSaisie(Unites.VersSaisie(25, u), u) - 25) < 1e-9, "aller-retour en " + Unites.Symbole(u));
            // Arrondi aux décimales de l'unité : au plus un dixième de millimètre perdu.
            foreach (UniteLongueur u in Enum.GetValues(typeof(UniteLongueur)))
            {
                double affiche = Unites.Arrondi(Unites.VersSaisie(1234.56, u), Unites.Decimales(u));
                Verif.Vrai(Math.Abs(Unites.DepuisSaisie(affiche, u) - 1234.56) <= 0.06, "précision en " + Unites.Symbole(u));
            }
            // Valeurs courantes retrouvées exactement après affichage puis relecture (feuillard 1 mm, cornière 5 mm, 30 kg).
            foreach (UniteLongueur u in Enum.GetValues(typeof(UniteLongueur)))
                foreach (double mm in new[] { 1, 5, 16, 144, 1200, 1234.5, 810.1 })
                    Verif.Egal(mm, Unites.DepuisSaisie(Unites.Arrondi(Unites.VersSaisie(mm, u), Unites.Decimales(u)), u), mm + " mm via " + Unites.Symbole(u));
            foreach (double kg in new[] { 12, 30, 25.5, 1000 })
                Verif.Egal(kg, Unites.DepuisSaisie(Unites.Arrondi(Unites.VersSaisie(kg, UniteMasse.Livre), Unites.Decimales(UniteMasse.Livre)), UniteMasse.Livre), kg + " kg via lb");
            Verif.Egal("Longueur (po)", Unites.Libelle("Longueur (mm)", UniteLongueur.Pouce, UniteMasse.Kilogramme), "libellé en pouces");
            Verif.Egal("Charge max (lb)", Unites.Libelle("Charge max (kg)", UniteLongueur.Millimetre, UniteMasse.Livre), "libellé en livres");
            Verif.Egal("Jeu d'emballage (cm par côté)", Unites.Libelle("Jeu d'emballage (mm par côté)", UniteLongueur.Centimetre, UniteMasse.Kilogramme), "libellé du jeu");
            Verif.Egal("Épaisseur (µm)", Unites.Libelle("Épaisseur (µm)", UniteLongueur.Metre, UniteMasse.Livre), "le film reste en µm");
        }

        [Test("Paramètres : enregistrés puis relus ; fichier absent ou illisible → valeurs par défaut")]
        public static void Enregistrement()
        {
            string dossier = Path.Combine(Path.GetTempPath(), "CalageMeubles-tests-" + Guid.NewGuid().ToString("N"));
            try
            {
                string fichier = Path.Combine(dossier, "parametres.json");
                ParametresAffichage defaut = ParametresAffichage.Charger(fichier);
                Verif.Vrai(defaut.Theme == ThemeAffichage.Clair && defaut.Taille == TailleTexte.Normale
                    && defaut.Longueur == UniteLongueur.Millimetre && defaut.Masse == UniteMasse.Kilogramme, "par défaut : clair, normal, mm, kg");
                Verif.Egal(9f, defaut.Points, "texte normal : 9 points");

                ParametresAffichage p = new ParametresAffichage { Theme = ThemeAffichage.Sombre, Taille = TailleTexte.Grande, Longueur = UniteLongueur.Pouce, Masse = UniteMasse.Livre };
                p.Enregistrer(fichier);
                ParametresAffichage relu = ParametresAffichage.Charger(fichier);
                Verif.Vrai(relu.Theme == ThemeAffichage.Sombre && relu.Taille == TailleTexte.Grande
                    && relu.Longueur == UniteLongueur.Pouce && relu.Masse == UniteMasse.Livre, "relu à l'identique");
                Verif.Egal(10f, relu.Points, "texte grand : 10 points");

                Verif.Vrai(!defaut.SansConfigurations && !relu.SansConfigurations, "configurations ajoutées par défaut");
                File.WriteAllText(fichier, "{\"Theme\":0,\"Taille\":0,\"Longueur\":0,\"Masse\":0}");
                Verif.Vrai(!ParametresAffichage.Charger(fichier).SansConfigurations, "ancien fichier (sans le réglage) : configurations ajoutées");
                new ParametresAffichage { SansConfigurations = true }.Enregistrer(fichier);
                Verif.Vrai(ParametresAffichage.Charger(fichier).SansConfigurations, "sans configurations : relu");

                File.WriteAllText(fichier, "{ pas du json");
                Verif.Egal(UniteLongueur.Millimetre, ParametresAffichage.Charger(fichier).Longueur, "fichier illisible");
                File.WriteAllText(fichier, "{\"Theme\":7,\"Taille\":1,\"Longueur\":42,\"Masse\":1}");
                ParametresAffichage bizarre = ParametresAffichage.Charger(fichier);
                Verif.Vrai(bizarre.Theme == ThemeAffichage.Clair && bizarre.Longueur == UniteLongueur.Millimetre && bizarre.Masse == UniteMasse.Livre,
                    "valeurs inconnues remplacées par défaut, les autres gardées");
            }
            finally
            {
                if (Directory.Exists(dossier))
                    Directory.Delete(dossier, true);
            }
        }
    }
}
