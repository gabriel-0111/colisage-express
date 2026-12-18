using System;
using System.Collections.Generic;
using System.Linq;
using CalageMeubles.Core;

namespace CalageMeubles.Tests
{
    public static class TestsFilmage
    {
        private static FilmageSpec Film(bool cotes, bool dessus)
        {
            FilmageSpec f = new FilmageSpec();
            f.Cotes = cotes;
            f.Dessus = dessus;
            return f;
        }

        private static CornieresSpec AngleEtDessus()
        {
            CornieresSpec c = new CornieresSpec();
            c.Angles = true;
            c.Dessus = true;
            return c;
        }

        private static ModeleMeuble Table(double hauteur)
        {
            ModeleMeuble m = Jeu.Meuble("Table", 500, 300, hauteur, 20, 8);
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

        /// <summary>Palette chargée avec cornières et film ; retourne le film, ce qu'il ne doit pas traverser et l'enveloppe de la charge.</summary>
        private static FilmCalcule Charger(FilmageSpec f, DepartPose depart, out List<double[]> obstacles, out double[] charge)
        {
            PaletteSpec p = Jeu.Palette();
            p.Depart = depart;
            ModeleMeuble m = Table(400);
            CornieresSpec cs = AngleEtDessus();
            List<PositionMeuble> positions = MoteurColisage.CalculerPositions(m, p, 8, cs);
            List<CorniereCalculee> cornieres = CalculCornieres.PourPalette(m, positions, cs);
            obstacles = positions.Select(x => CalculCornieres.BoiteMeuble(m, x)).ToList();
            obstacles.AddRange(cornieres.SelectMany(x => x.Ailes(cs.Aile, cs.Epaisseur)));
            obstacles.Add(new[] { -600.0, 600, 0, 144, -400, 400 });
            charge = CalculCornieres.Enveloppe(m, positions, cornieres, cs);
            return CalculFilmage.PourPalette(m, positions, cornieres, cs, f);
        }

        private static void SansChevauchement(List<double[]> plaques, List<double[]> obstacles, string quoi)
        {
            for (int i = 0; i < plaques.Count; i++)
            {
                foreach (double[] o in obstacles)
                    Verif.Vrai(Recouvrement(plaques[i], o) < 1e-9, quoi + "le film traverse un meuble, une cornière ou la palette");
                for (int j = i + 1; j < plaques.Count; j++)
                    Verif.Vrai(Recouvrement(plaques[i], plaques[j]) < 1e-9, quoi + "deux pans de film se chevauchent");
            }
        }

        [Test("Filmage : le film entoure la charge et ses cornières sur les côtés et le dessus, sans rien traverser")]
        public static void Geometrie()
        {
            foreach (DepartPose depart in new[] { DepartPose.CoinAvantGauche, DepartPose.Centre })
            {
                string quoi = TexteResultats.NomDepart(depart) + " : ";
                List<double[]> obstacles;
                double[] charge;
                FilmCalcule film = Charger(Film(true, true), depart, out obstacles, out charge);
                List<double[]> plaques = film.Plaques();
                Verif.Egal(5, plaques.Count, quoi + "coiffe et quatre côtés");
                SansChevauchement(plaques, obstacles, quoi);

                double[] i = film.Interieur;
                for (int k = 0; k < 3; k++)
                {
                    Verif.Vrai(i[2 * k] <= charge[2 * k] + 1e-9 && i[2 * k + 1] >= charge[2 * k + 1] - 1e-9, quoi + "la charge tient dans le film");
                    Verif.Vrai((i[2 * k + 1] - i[2 * k]) - (charge[2 * k + 1] - charge[2 * k]) < 0.1 + 1e-9, quoi + "le film est ajusté à la charge (au dixième de mm)");
                }
                Verif.Vrai(Math.Abs(i[2] - 144) < 1e-9, quoi + "le film part du dessus de la palette");

                double t = 3 * 0.023, d = 0.023;
                double[] e = film.Exterieur();
                Verif.Vrai(Math.Abs(e[0] - (i[0] - t)) < 1e-9 && Math.Abs(e[5] - (i[5] + t)) < 1e-9, quoi + "épaisseur sur les côtés : 3 couches de 23 µm");
                Verif.Vrai(Math.Abs(e[3] - (i[3] + d)) < 1e-9, quoi + "épaisseur sur le dessus : 1 couche de 23 µm");
                Verif.Vrai(Math.Abs(e[2] - i[2]) < 1e-9, quoi + "le film est ouvert en dessous");
            }
        }

        [Test("Filmage : côtés seuls ou dessus seul")]
        public static void CotesOuDessus()
        {
            List<double[]> obstacles;
            double[] charge;
            FilmCalcule cotes = Charger(Film(true, false), DepartPose.Centre, out obstacles, out charge);
            Verif.Egal(4, cotes.Plaques().Count, "côtés seuls : quatre pans");
            Verif.Vrai(Math.Abs(cotes.Exterieur()[3] - cotes.Interieur[3]) < 1e-9, "côtés seuls : rien sur le dessus");
            SansChevauchement(cotes.Plaques(), obstacles, "côtés seuls : ");

            FilmCalcule dessus = Charger(Film(false, true), DepartPose.Centre, out obstacles, out charge);
            Verif.Egal(1, dessus.Plaques().Count, "dessus seul : une coiffe");
            double[] e = dessus.Exterieur(), i = dessus.Interieur;
            Verif.Vrai(Math.Abs(e[0] - i[0]) < 1e-9 && Math.Abs(e[2] - i[3]) < 1e-9, "dessus seul : la coiffe couvre juste le dessus");

            Verif.Vrai(Charger(Film(false, false), DepartPose.Centre, out obstacles, out charge) == null, "sans filmage : pas de film");
        }

        [Test("Filmage : la coiffe compte dans la hauteur, le film des côtés non")]
        public static void Hauteur()
        {
            // Table de 414 mm : 4 couches sans film ; avec une coiffe de 23 µm : (1800 − 0,023 − 144) / 414 = 3,9999 → 3.
            DonneesColisage d = new DonneesColisage();
            d.Modeles.Add(Table(414));
            Verif.Egal(4, MoteurColisage.Calculer(d).Modeles[0].NiveauxHauteur, "sans film");

            d.Filmage = Film(true, false);
            ResultatModele cotes = MoteurColisage.Calculer(d).Modeles[0];
            Verif.Egal(4, cotes.NiveauxHauteur, "film sur les côtés seulement");
            Verif.Vrai(cotes.Film != null, "film d'une palette pleine calculé");

            d.Filmage = Film(true, true);
            ResultatModele r = MoteurColisage.Calculer(d).Modeles[0];
            Verif.Egal(3, r.NiveauxHauteur, "avec la coiffe");
            PaletteCalculee pal = r.Palettes[0];
            Verif.Vrai(Math.Abs(pal.HauteurTotale - (144 + pal.Couches * 414 + 0.023)) < 1e-9, "hauteur totale avec la coiffe : " + pal.HauteurTotale);
            string rapport = TexteResultats.Rapport(MoteurColisage.Calculer(d), d);
            Verif.Contient(rapport, "m² de film", "rapport, palette pleine");
            Verif.Contient(rapport, "Filmage : côtés (3 couche(s)) et dessus", "rapport, en-tête");
        }

        [Test("Filmage et cerclage : les cercles passent par-dessus le film, sans le traverser")]
        public static void CerclageParDessus()
        {
            DonneesColisage d = new DonneesColisage();
            d.Modeles.Add(Table(400));
            d.Cornieres = AngleEtDessus();
            d.Filmage = Film(true, true);
            d.Cerclage.NombreLongueur = 2;
            d.Cerclage.NombreLargeur = 2;
            d.Cerclage.NombreHorizontal = 1;
            ResultatModele r = MoteurColisage.Calculer(d).Modeles[0];
            Verif.Vrai(r.Film != null && r.Cerclages.Count == 5, "film et cercles calculés");

            List<double[]> plaques = r.Film.Plaques();
            foreach (CerclageCalcule c in r.Cerclages)
                foreach (double[] brin in c.Brins())
                    foreach (double[] p in plaques)
                        Verif.Vrai(Recouvrement(brin, p) < 1e-9, CalculCerclage.NomSens(c.Sens) + " : un cercle traverse le film");

            double dessusFilm = r.Film.Exterieur()[3];
            CerclageCalcule premier = r.Cerclages.First(c => c.Sens == SensCerclage.Longueur);
            Verif.Vrai(Math.Abs(premier.Brins()[1][2] - dessusFilm) < 1e-9, "le cercle repose sur la coiffe");
            CerclageCalcule ceinture = r.Cerclages.First(c => c.Sens == SensCerclage.Horizontal);
            Verif.Vrai(ceinture.Interieur[0] <= r.Film.Exterieur()[0] - 1e-9 || Math.Abs(ceinture.Interieur[0] - r.Film.Exterieur()[0]) < 1e-9,
                "la ceinture entoure le film");
        }

        [Test("Filmage : surface et poids de film d'une palette")]
        public static void SurfaceEtMasse()
        {
            FilmCalcule f = new FilmCalcule();
            f.Interieur = new double[] { 0, 1000, 0, 1000, 0, 500 };
            f.EpaisseurCouche = 23;
            f.CouchesCotes = 3;
            f.CouchesDessus = 1;
            f.EpaisseurCotes = 0.069;
            f.EpaisseurDessus = 0.023;
            // Côtés : 2 × (1 + 0,5) × 1 m × 3 couches = 9 m² ; dessus : 1,000138 × 0,500138 m ≈ 0,5002 m².
            double attendue = 9 + 1.000138 * 0.500138;
            Verif.Vrai(Math.Abs(f.Surface - attendue) < 1e-9, "surface : " + f.Surface);
            Verif.Vrai(Math.Abs(f.Masse - attendue * 23e-6 * 920) < 1e-9, "masse : " + f.Masse);
            Verif.Contient(CalculFilmage.Resume(f), "9,5 m² de film (0,20 kg)", "résumé");
        }

        [Test("Pose dans SolidWorks : la pièce de film tombe exactement sur la charge, et suit le vrai dessus de la palette")]
        public static void PoseDeLaPiece()
        {
            List<double[]> obstacles;
            double[] charge;
            foreach (bool[] options in new[] { new[] { true, true }, new[] { true, false }, new[] { false, true } })
            {
                FilmCalcule film = Charger(Film(options[0], options[1]), DepartPose.CoinArriereDroit, out obstacles, out charge);
                foreach (double decalage in new[] { 0.0, 6.0 })
                {
                    FilmCalcule f = decalage == 0 ? film : CalculFilmage.Recaler(film, decalage);
                    double[][] piece = CalculFilmage.PlaquesPiece(f);
                    double[] boitePiece =
                    {
                        piece.Min(p => p[0]), piece.Min(p => p[2]), piece.Min(p => p[4]),
                        piece.Max(p => p[1]), piece.Max(p => p[3]), piece.Max(p => p[5])
                    };
                    double[] d = CalculFilmage.Transformation(f, boitePiece);
                    List<double[]> attendues = f.Plaques();
                    for (int k = 0; k < piece.Length; k++)
                    {
                        double[] t = CalculCornieres.BoiteTransformee(new[] { piece[k][0], piece[k][2], piece[k][4], piece[k][1], piece[k][3], piece[k][5] }, d);
                        double[] posee = { t[0], t[3], t[1], t[4], t[2], t[5] };
                        Verif.Vrai(Enumerable.Range(0, 6).All(j => Math.Abs(posee[j] * 1000 - attendues[k][j]) < 1e-6),
                            "un pan de film posé n'est pas à sa place");
                    }
                    Verif.Vrai(Math.Abs(f.Interieur[2] - (144 + decalage)) < 1e-9, "le film part du dessus réel de la palette");
                }
            }
            Verif.Vrai(Math.Abs(Charger(Film(true, true), DepartPose.Centre, out obstacles, out charge).Interieur[2] - 144) < 1e-9, "film d'origine inchangé");
        }

        [Test("Filmage : réglages enregistrés dans les profils et contrôlés")]
        public static void ProfilsEtValidation()
        {
            ProfilColisage profil = new ProfilColisage();
            profil.Nom = "Film";
            profil.Filmage.Cotes = true;
            profil.Filmage.Dessus = false;
            profil.Filmage.Epaisseur = 17;
            profil.Filmage.CouchesCotes = 4;
            profil.Filmage.CouchesDessus = 2;
            profil.Filmage.Dossier = @"C:\Film";
            ProfilColisage relu = GestionnaireProfils.Deserialiser(GestionnaireProfils.Serialiser(profil));
            Verif.Egal(true, relu.Filmage.Cotes, "côtés");
            Verif.Egal(false, relu.Filmage.Dessus, "dessus");
            Verif.Egal(17.0, relu.Filmage.Epaisseur, "épaisseur");
            Verif.Egal(4, relu.Filmage.CouchesCotes, "couches sur les côtés");
            Verif.Egal(2, relu.Filmage.CouchesDessus, "couches sur le dessus");
            Verif.Egal(@"C:\Film", relu.Filmage.Dossier, "dossier");
            Verif.Egal(true, relu.VersDonnees().Filmage.Cotes, "vers les données du calcul");

            FilmageSpec ancien = GestionnaireProfils.Deserialiser("{\"Nom\":\"Ancien\"}").Filmage;
            Verif.Egal(false, ancien.Actif, "ancien profil : pas de filmage");
            Verif.Egal(23.0, ancien.Epaisseur, "ancien profil : 23 µm par défaut");

            Verif.Egal(0, ValidationDonnees.VerifierFilmage(new FilmageSpec()).Count, "aucun filmage : rien à contrôler");
            FilmageSpec f = Film(true, true);
            f.Epaisseur = 0;
            Verif.Contient(string.Join(" ", ValidationDonnees.VerifierFilmage(f)), "l'épaisseur du film", "épaisseur nulle");
            f.Epaisseur = 2300;
            Verif.Contient(string.Join(" ", ValidationDonnees.VerifierFilmage(f)), "en µm", "épaisseur saisie en mm au lieu de µm ?");
            f.Epaisseur = 23;
            f.CouchesCotes = 0;
            Verif.Contient(string.Join(" ", ValidationDonnees.VerifierFilmage(f)), "couches sur les côtés", "aucune couche");
            f.Cotes = false;
            Verif.Egal(0, ValidationDonnees.VerifierFilmage(f).Count, "sans film sur les côtés, leurs couches ne comptent pas");

            DonneesColisage d = new DonneesColisage();
            d.Modeles.Add(Table(400));
            d.Filmage = Film(true, true);
            d.Filmage.CouchesDessus = 0;
            Verif.Contient(string.Join(" ", MoteurColisage.Calculer(d).Erreurs), "couches sur le dessus", "le calcul refuse un réglage invalide");
        }
    }
}
