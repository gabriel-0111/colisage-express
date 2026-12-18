using System;
using System.Collections.Generic;
using System.Linq;
using CalageMeubles.Core;

namespace CalageMeubles.Tests
{
    /// <summary>Cornières de protection : géométrie, effet sur le calcul, profils.</summary>
    public static class TestsCornieres
    {
        private static CornieresSpec Spec(bool angles, bool cotes, bool dessus, bool parMeuble)
        {
            CornieresSpec c = new CornieresSpec();
            c.Angles = angles;
            c.Cotes = cotes;
            c.Dessus = dessus;
            c.ParMeuble = parMeuble;
            c.Aile = 50;
            c.Epaisseur = 5;
            return c;
        }

        private static ModeleMeuble Table(double hauteur)
        {
            ModeleMeuble m = Jeu.Meuble("Table", 500, 300, hauteur, 20, 4);
            m.RotationAutorisee = false;
            return m;
        }

        private static double Recouvrement(double[] a, double[] b)
        {
            double v = 1;
            for (int i = 0; i < 3; i++)
                v *= Math.Max(0, Math.Min(a[2 * i + 1], b[2 * i + 1]) - Math.Max(a[2 * i], b[2 * i]));
            return v;
        }

        /// <summary>Aucune cornière ne chevauche une autre ni la boîte protégée, et toutes la touchent.</summary>
        private static void VerifierAucunChevauchement(List<CorniereCalculee> cornieres, double[] boite, CornieresSpec c)
        {
            List<double[]> ailes = cornieres.SelectMany(x => x.Ailes(c.Aile, c.Epaisseur)).ToList();
            for (int i = 0; i < ailes.Count; i++)
            {
                Verif.Vrai(Recouvrement(ailes[i], boite) < 1e-6, "une aile entre dans la boîte protégée");
                for (int j = i + 1; j < ailes.Count; j++)
                    if (j / 2 != i / 2)
                        Verif.Vrai(Recouvrement(ailes[i], ailes[j]) < 1e-6, string.Format("les ailes {0} et {1} se chevauchent", i, j));
            }
            double[] autour = { boite[0] - c.Epaisseur, boite[1] + c.Epaisseur, boite[2] - c.Epaisseur, boite[3] + c.Epaisseur, boite[4] - c.Epaisseur, boite[5] + c.Epaisseur };
            foreach (double[] aile in ailes)
                for (int k = 0; k < 3; k++)
                    Verif.Vrai(aile[2 * k] >= autour[2 * k] - 1e-6 && aile[2 * k + 1] <= autour[2 * k + 1] + 1e-6, "une aile sort de l'enveloppe (boîte + épaisseur)");
            foreach (CorniereCalculee x in cornieres)
            {
                double[][] deux = x.Ailes(c.Aile, c.Epaisseur);
                bool touche = deux.All(aile => Enumerable.Range(0, 3).Any(k =>
                    Math.Abs(aile[2 * k + 1] - boite[2 * k]) < 1e-6 || Math.Abs(aile[2 * k] - boite[2 * k + 1]) < 1e-6));
                Verif.Vrai(touche, "une aile ne touche pas la boîte");
            }
        }

        [Test("Cornières angle + côté + dessus : 12 cornières aux bonnes longueurs, sans chevauchement")]
        public static void GeometrieComplete()
        {
            CornieresSpec c = Spec(true, true, true, false);
            double[] boite = { -500, 500, 144, 1644, -300, 300 };
            List<CorniereCalculee> l = CalculCornieres.PourBoite(boite[0], boite[1], boite[2], boite[3], boite[4], boite[5], c);
            Verif.Egal(12, l.Count, "nombre de cornières");
            Verif.Liste(new double[] { 1500, 1500, 1500, 1500 }, l.Where(x => x.Emplacement == EmplacementCorniere.Angle).Select(x => x.Longueur), "angle : hauteur de la charge");
            // Le long de X : 1000 + 2 × 5 − 2 × 50 = 910 ; le long de Z : 600 + 10 − 100 = 510 (elles s'arrêtent contre les cornières d'angle).
            Verif.Liste(new double[] { 910, 910, 510, 510 }, l.Where(x => x.Emplacement == EmplacementCorniere.Dessus).Select(x => x.Longueur), "dessus");
            Verif.Liste(new double[] { 910, 910, 510, 510 }, l.Where(x => x.Emplacement == EmplacementCorniere.Cote).Select(x => x.Longueur), "côté");
            VerifierAucunChevauchement(l, boite, c);
        }

        [Test("Sans cornières d'angle, celles du dessus couvrent les coins sans se chevaucher")]
        public static void GeometrieSansAngles()
        {
            CornieresSpec c = Spec(false, true, true, false);
            double[] boite = { -500, 500, 144, 1644, -300, 300 };
            List<CorniereCalculee> l = CalculCornieres.PourBoite(boite[0], boite[1], boite[2], boite[3], boite[4], boite[5], c);
            Verif.Egal(8, l.Count, "nombre de cornières");
            Verif.Liste(new double[] { 1010, 1010, 510, 510 }, l.Where(x => x.Emplacement == EmplacementCorniere.Dessus).Select(x => x.Longueur), "dessus");
            VerifierAucunChevauchement(l, boite, c);
        }

        [Test("Charge entière : les cornières du dessus réduisent la hauteur disponible")]
        public static void ChargeEntiereHauteur()
        {
            // Table de 414 mm : (1800 − 144) / 414 = 4 couches ; avec 5 mm de cornières dessus : 1651 / 414 = 3,99 → 3 couches.
            ResultatModele sans = Jeu.Calculer(Table(414), null);
            Verif.Egal(4, sans.NiveauxHauteur, "sans cornières");
            ResultatColisage avec = CalculerAvec(Table(414), Spec(true, false, true, false), Jeu.Palette());
            Verif.Egal(3, avec.Modeles[0].NiveauxHauteur, "avec cornières du dessus");
            Verif.Liste(new[] { Contrainte.Hauteur }, avec.Modeles[0].ContraintesLimitantes, "contrainte");
            PaletteCalculee pal = avec.Modeles[0].Palettes[0];
            Verif.Vrai(Math.Abs(pal.HauteurTotale - (144 + pal.Couches * 414 + 5)) < 1e-6, "hauteur totale avec les cornières du dessus : " + pal.HauteurTotale);
        }

        [Test("Charge entière : la place des cornières est retirée de la surface de la palette")]
        public static void ChargeEntiereSurface()
        {
            // Commode 600 × 400 : 2 × 2 remplit exactement 1200 × 800. Avec 5 mm de cornières de chaque côté, plus que 2 par couche…
            CornieresSpec c = Spec(true, false, false, false);
            ResultatColisage r = CalculerAvec(Jeu.Commode(4), c, Jeu.Palette());
            Verif.Egal(2, r.Modeles[0].ParCouche, "sans débord");
            // … sauf avec un débord de 5 mm qui rend la place.
            PaletteSpec p = Jeu.Palette();
            p.DebordMax = 5;
            Verif.Egal(4, CalculerAvec(Jeu.Commode(4), c, p).Modeles[0].ParCouche, "avec 5 mm de débord");
        }

        [Test("Charge entière avec côté : la charge est rehaussée de l'épaisseur, les cornières sont dans le coin")]
        public static void ChargeEntiereCoin()
        {
            CornieresSpec c = Spec(true, true, true, false);
            PaletteSpec p = Jeu.Palette();
            ModeleMeuble m = Table(400);
            List<PositionMeuble> positions = MoteurColisage.CalculerPositions(m, p, 8, c);
            Verif.Vrai(Math.Abs(positions.Min(x => x.Y) - (144 + 5)) < 1e-6, "première couche posée sur les cornières du bas");

            List<CorniereCalculee> l = CalculCornieres.PourPalette(m, positions, c);
            List<double[]> ailes = l.SelectMany(x => x.Ailes(c.Aile, c.Epaisseur)).ToList();
            Verif.Vrai(Math.Abs(ailes.Min(a => a[0]) - (-600)) < 1e-6, "coin avant gauche : cornières contre le bord gauche de la palette");
            Verif.Vrai(Math.Abs(ailes.Max(a => a[5]) - 400) < 1e-6, "coin avant gauche : cornières contre le bord avant de la palette");
            Verif.Vrai(Math.Abs(ailes.Min(a => a[2]) - 144) < 1e-6, "les cornières du bas reposent sur la palette");
            double[] charge = { positions.Min(x => x.X - 250), positions.Max(x => x.X + 250), 149, 149 + 2 * 400, positions.Min(x => x.Z - 150), positions.Max(x => x.Z + 150) };
            VerifierAucunChevauchement(l, charge, c);
        }

        [Test("Chaque meuble : le colis grandit de l'épaisseur des cornières, 12 cornières par meuble")]
        public static void ChaqueMeuble()
        {
            CornieresSpec c = Spec(true, true, true, true);
            ResultatColisage r = CalculerAvec(Table(400), c, Jeu.Palette());
            ResultatModele rm = r.Modeles[0];
            // 510 × 310 : 2 × 2 = 1020 × 620 ; hauteur 410 : (1800 − 144) / 410 = 4 couches.
            Verif.Egal(4, rm.ParCouche, "par couche");
            Verif.Egal(4, rm.NiveauxHauteur, "couches");
            Verif.Egal(16 * 12, rm.Cornieres.Count, "cornières d'une palette pleine");

            List<PositionMeuble> positions = MoteurColisage.CalculerPositions(Table(400), Jeu.Palette(), 4, c);
            Verif.Vrai(positions.All(x => Math.Abs(x.Y - (144 + 5)) < 1e-6), "meubles rehaussés de l'épaisseur dans leur enveloppe");
            List<double> xs = positions.Select(x => Math.Round(x.X, 6)).Distinct().OrderBy(x => x).ToList();
            List<double> zs = positions.Select(x => Math.Round(x.Z, 6)).Distinct().OrderBy(x => x).ToList();
            Verif.Vrai(xs.Count == 2 && Math.Abs(xs[1] - xs[0] - 510) < 1e-6, "entraxe en X = 500 + 2 × 5");
            Verif.Vrai(zs.Count == 2 && Math.Abs(zs[1] - zs[0] - 310) < 1e-6, "entraxe en Z = 300 + 2 × 5");
            foreach (PositionMeuble pos in positions)
            {
                double[] b = CalculCornieres.BoiteMeuble(Table(400), pos);
                VerifierAucunChevauchement(CalculCornieres.PourBoite(b[0], b[1], b[2], b[3], b[4], b[5], c), b, c);
            }
        }

        [Test("Pose dans SolidWorks : la pièce de cornière tombe exactement sur ses ailes, pour les 12 arêtes")]
        public static void PoseDesPieces()
        {
            CornieresSpec c = Spec(true, true, true, false);
            double a = c.Aile / 1000, t = c.Epaisseur / 1000;
            List<CorniereCalculee> l = CalculCornieres.PourBoite(-500, 500, 144, 1644, -300, 300, c);
            foreach (bool versLeMoins in new[] { false, true })
            {
                foreach (CorniereCalculee x in l)
                {
                    // Pièce générée : talon à l'origine, ailes vers +X et +Y, extrudée selon +Z (ou −Z).
                    double longueur = x.Longueur / 1000, z0 = versLeMoins ? -longueur : 0, z1 = versLeMoins ? 0 : longueur;
                    double[] boitePiece = { 0, 0, z0, a, a, z1 };
                    double[] d = CalculCornieres.Transformation(x, boitePiece, 0, false);

                    double det = d[0] * (d[4] * d[8] - d[5] * d[7]) - d[1] * (d[3] * d[8] - d[5] * d[6]) + d[2] * (d[3] * d[7] - d[4] * d[6]);
                    Verif.Vrai(Math.Abs(det - 1) < 1e-9, "rotation directe (pas de symétrie)");

                    List<double[]> posees = new List<double[]>
                    {
                        Transformer(new[] { 0, 0, z0, a, t, z1 }, d),
                        Transformer(new[] { 0, 0, z0, t, a, z1 }, d)
                    };
                    double[][] attendues = x.Ailes(c.Aile, c.Epaisseur);
                    foreach (double[] attendue in attendues)
                    {
                        double[] enMetres = attendue.Select(v => v / 1000).ToArray();
                        Verif.Vrai(posees.Any(p => Enumerable.Range(0, 6).All(k => Math.Abs(p[k] - enMetres[k]) < 1e-9)),
                            string.Format("{0} de {1} mm : une aile de la pièce posée n'est pas à sa place", CalculCornieres.NomEmplacement(x.Emplacement), x.Longueur));
                    }
                }
            }
        }

        /// <summary>Boîte {minX, minY, minZ, maxX, maxY, maxZ} transformée, rendue au format {minX, maxX, minY, maxY, minZ, maxZ}.</summary>
        private static double[] Transformer(double[] boite, double[] d)
        {
            double[] b = CalculCornieres.BoiteTransformee(boite, d);
            return new[] { b[0], b[3], b[1], b[4], b[2], b[5] };
        }

        [Test("Cornières : réglages enregistrés dans les profils et contrôlés")]
        public static void ProfilsEtValidation()
        {
            ProfilColisage profil = new ProfilColisage();
            profil.Nom = "Cornières";
            profil.Cornieres = Spec(true, false, true, true);
            profil.Cornieres.Aile = 35;
            profil.Cornieres.Epaisseur = 3;
            profil.Cornieres.Dossier = @"C:\Cornieres";
            ProfilColisage relu = GestionnaireProfils.Deserialiser(GestionnaireProfils.Serialiser(profil));
            Verif.Egal(true, relu.Cornieres.Angles, "angle");
            Verif.Egal(false, relu.Cornieres.Cotes, "côté");
            Verif.Egal(true, relu.Cornieres.Dessus, "dessus");
            Verif.Egal(true, relu.Cornieres.ParMeuble, "chaque meuble");
            Verif.Egal(35.0, relu.Cornieres.Aile, "aile");
            Verif.Egal(3.0, relu.Cornieres.Epaisseur, "épaisseur");
            Verif.Egal(@"C:\Cornieres", relu.Cornieres.Dossier, "dossier");

            ProfilColisage ancien = GestionnaireProfils.Deserialiser("{\"Nom\":\"Ancien\"}");
            Verif.Egal(false, ancien.Cornieres.Actives, "ancien profil : aucune cornière");

            CornieresSpec mauvais = Spec(true, false, false, false);
            mauvais.Epaisseur = 60;
            Verif.Contient(string.Join(" ", ValidationDonnees.VerifierCornieres(mauvais)), "plus petite que la largeur d'aile", "épaisseur ≥ aile refusée");
            Verif.Egal(0, ValidationDonnees.VerifierCornieres(Spec(false, false, false, false)).Count, "aucune cornière : rien à contrôler");
        }

        private static ResultatColisage CalculerAvec(ModeleMeuble m, CornieresSpec c, PaletteSpec p)
        {
            DonneesColisage d = new DonneesColisage();
            d.Palette = p;
            d.Cornieres = c;
            d.Modeles.Add(m);
            ResultatColisage r = MoteurColisage.Calculer(d);
            Verif.Vrai(r.Valide, "données refusées : " + string.Join(" | ", r.Erreurs));
            return r;
        }
    }
}
