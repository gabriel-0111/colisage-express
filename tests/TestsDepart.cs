using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using CalageMeubles.Core;

namespace CalageMeubles.Tests
{
    /// <summary>
    /// Point de départ de la pose (coin de palette ou centre).
    /// Table 500 × 300 × 400 mm, sans rotation : 2 × 2 par couche, soit une charge de 1000 × 600 mm
    /// sur une palette de 1200 × 800 mm : il reste 200 mm de jeu en X et en Z.
    /// </summary>
    public static class TestsDepart
    {
        private static ModeleMeuble Table()
        {
            ModeleMeuble m = Jeu.Meuble("Table", 500, 300, 400, 20, 4);
            m.RotationAutorisee = false;
            return m;
        }

        private static PaletteSpec Palette(DepartPose depart)
        {
            PaletteSpec p = Jeu.Palette();
            p.Depart = depart;
            return p;
        }

        /// <summary>Bords de la charge : min X, max X, min Z, max Z (mm).</summary>
        private static double[] Bords(ModeleMeuble m, PaletteSpec p, int nombre)
        {
            List<PositionMeuble> positions = MoteurColisage.CalculerPositions(m, p, nombre);
            double l = m.Longueur / 2, w = m.Largeur / 2;
            return new[]
            {
                positions.Min(x => x.X - (x.Pivote ? w : l)), positions.Max(x => x.X + (x.Pivote ? w : l)),
                positions.Min(x => x.Z - (x.Pivote ? l : w)), positions.Max(x => x.Z + (x.Pivote ? l : w))
            };
        }

        private static void Proche(double attendu, double obtenu, string quoi)
        {
            Verif.Vrai(Math.Abs(attendu - obtenu) < 1e-6, string.Format("{0} : attendu {1}, obtenu {2}", quoi, attendu, obtenu));
        }

        [Test("Coin de départ : la charge est poussée contre le coin choisi")]
        public static void CoinsDeDepart()
        {
            ModeleMeuble m = Table();
            double[] b = Bords(m, Palette(DepartPose.CoinAvantGauche), 4);
            Proche(-600, b[0], "avant gauche : bord gauche (X−) sur le bord de la palette");
            Proche(400, b[3], "avant gauche : bord avant (Z+) sur le bord de la palette");

            b = Bords(m, Palette(DepartPose.CoinAvantDroit), 4);
            Proche(600, b[1], "avant droit : bord droit (X+)");
            Proche(400, b[3], "avant droit : bord avant (Z+)");

            b = Bords(m, Palette(DepartPose.CoinArriereGauche), 4);
            Proche(-600, b[0], "arrière gauche : bord gauche (X−)");
            Proche(-400, b[2], "arrière gauche : bord arrière (Z−)");

            b = Bords(m, Palette(DepartPose.CoinArriereDroit), 4);
            Proche(600, b[1], "arrière droit : bord droit (X+)");
            Proche(-400, b[2], "arrière droit : bord arrière (Z−)");

            b = Bords(m, Palette(DepartPose.Centre), 4);
            Proche(-500, b[0], "centrée : 100 mm de jeu à gauche");
            Proche(500, b[1], "centrée : 100 mm de jeu à droite");
        }

        [Test("Coin de départ : une couche incomplète reste dans l'emprise de la couche du dessous")]
        public static void CoucheIncompleteDansLEmprise()
        {
            ModeleMeuble m = Table();
            PaletteSpec p = Palette(DepartPose.CoinAvantGauche);
            List<PositionMeuble> positions = MoteurColisage.CalculerPositions(m, p, 5);
            PositionMeuble haut = positions.Single(x => x.Couche == 1);
            Verif.Vrai(haut.X - 250 >= -600 - 1e-6 && haut.X + 250 <= 400 + 1e-6, "le meuble du dessus est porté en X");
            Verif.Vrai(haut.Z - 150 >= -200 - 1e-6 && haut.Z + 150 <= 400 + 1e-6, "le meuble du dessus est porté en Z");
        }

        [Test("Coin de départ avec débord : le débord passe du côté opposé, sans dépasser la limite")]
        public static void CoinAvecDebord()
        {
            // 650 × 420 sans rotation, débord 50 mm : 2 × 2 = 1300 × 840 mm sur 1200 × 800 mm.
            ModeleMeuble m = Jeu.Meuble("Plateau", 650, 420, 300, 20, 4);
            m.RotationAutorisee = false;
            PaletteSpec p = Palette(DepartPose.CoinArriereDroit);
            p.DebordMax = 50;
            double[] b = Bords(m, p, 4);
            Proche(650, b[1], "X : 100 mm de trop, 50 de chaque côté (le maximum)");
            Proche(-650, b[0], "X : bord opposé");
            Proche(-400, b[2], "Z : départ sur le bord arrière, sans débord");
            Proche(440, b[3], "Z : les 40 mm de trop débordent à l'avant");
        }

        [Test("Coin de départ : le centre de gravité tient compte du décalage de la charge")]
        public static void CentreDeGraviteDecale()
        {
            ModeleMeuble m = Table();
            PaletteSpec centre = Palette(DepartPose.Centre);
            PaletteSpec coin = Palette(DepartPose.CoinAvantGauche);

            ResultatModele rc = Jeu.Calculer(m.Copier(), null, centre);
            ResultatModele rk = Jeu.Calculer(m.Copier(), null, coin);
            Verif.Vrai(rc.Palettes[0].ExcentrationCdg < 0.01, "centrée : centre de gravité au milieu");
            // Charge 80 kg décalée de (−100 ; +100) mm, palette 25 kg au centre : 80 × 141,4 / 105 = 107,7 mm.
            Verif.Vrai(Math.Abs(rk.Palettes[0].ExcentrationCdg - 80 * Math.Sqrt(20000) / 105) < 0.01,
                "coin : décalage du centre de gravité calculé " + rk.Palettes[0].ExcentrationCdg);

            centre.ExcentrationMaxCdg = 100;
            coin.ExcentrationMaxCdg = 100;
            ResultatModele lc = Jeu.Calculer(m.Copier(), null, centre);
            ResultatModele lk = Jeu.Calculer(m.Copier(), null, coin);
            Verif.Egal(16, lc.MaximumPossible, "centrée : 16 possibles");
            Verif.Vrai(lk.MaximumPossible < lc.MaximumPossible, "coin : moins de meubles possibles (" + lk.MaximumPossible + ")");
            Verif.Vrai(lk.ContraintesLimitantes.Contains(Contrainte.CentreGravite), "coin : limité par le centre de gravité");
        }

        [Test("Le point de départ est enregistré dans les profils (coin avant gauche par défaut)")]
        public static void DepartDansLesProfils()
        {
            Verif.Egal(DepartPose.CoinAvantGauche, new PaletteSpec().Depart, "valeur par défaut");

            ProfilColisage profil = new ProfilColisage();
            profil.Nom = "Coin";
            profil.Palette.Depart = DepartPose.CoinArriereDroit;
            ProfilColisage relu = GestionnaireProfils.Deserialiser(GestionnaireProfils.Serialiser(profil));
            Verif.Egal(DepartPose.CoinArriereDroit, relu.Palette.Depart, "relu");

            ProfilColisage ancien = GestionnaireProfils.Deserialiser("{\"Nom\":\"Ancien\",\"Palette\":{\"Longueur\":1200,\"Largeur\":800}}");
            Verif.Egal(DepartPose.CoinAvantGauche, ancien.Palette.Depart, "ancien profil : valeur par défaut");
        }
    }
}
