using System;
using System.Collections.Generic;
using System.Linq;
using CalageMeubles.Core;

namespace CalageMeubles.Tests
{
    /// <summary>Cerclage : position des cercles, effet sur la hauteur, pose des pièces, profils.</summary>
    public static class TestsCerclage
    {
        private static CerclageSpec Spec(int longueur, int largeur, int horizontal)
        {
            CerclageSpec c = new CerclageSpec();
            c.NombreLongueur = longueur;
            c.NombreLargeur = largeur;
            c.NombreHorizontal = horizontal;
            return c;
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

        /// <summary>Palette chargée avec cornières et cercles ; retourne les cercles et tout ce qu'ils ne doivent pas traverser.</summary>
        private static List<CerclageCalcule> Charger(CerclageSpec c, DepartPose depart, out List<double[]> obstacles, out double[] charge)
        {
            PaletteSpec p = Jeu.Palette();
            p.Depart = depart;
            ModeleMeuble m = Table(400);
            CornieresSpec cs = AngleEtDessus();
            List<PositionMeuble> positions = MoteurColisage.CalculerPositions(m, p, 8, cs);
            List<CorniereCalculee> cornieres = CalculCornieres.PourPalette(m, positions, cs);
            obstacles = positions.Select(x => CalculCornieres.BoiteMeuble(m, x)).ToList();
            obstacles.AddRange(cornieres.SelectMany(x => x.Ailes(cs.Aile, cs.Epaisseur)));
            List<double[]> tous = obstacles;
            charge = Enumerable.Range(0, 6).Select(k => k % 2 == 0 ? tous.Min(b => b[k]) : tous.Max(b => b[k])).ToArray();
            return CalculCerclage.PourPalette(m, positions, cornieres, cs, p, c);
        }

        /// <summary>Boîte de la palette Europe de Jeu.Palette() : 1200 × 800 × 144 mm.</summary>
        private static readonly double[] BoitePalette = { -600.0, 600, 0, 144, -400, 400 };

        [Test("Cerclage sous toute la palette : 2 + 3 cercles et 2 ceintures, sans chevauchement ni avec la charge, les cornières ou la palette")]
        public static void GeometrieSousLaPalette()
        {
            foreach (DepartPose depart in new[] { DepartPose.CoinAvantGauche, DepartPose.Centre })
            {
                CerclageSpec c = Spec(2, 3, 2);
                c.PassageSousPlateau = false;
                List<double[]> obstacles;
                double[] charge;
                List<CerclageCalcule> l = Charger(c, depart, out obstacles, out charge);
                string quoi = TexteResultats.NomDepart(depart) + " : ";
                Verif.Egal(2, l.Count(x => x.Sens == SensCerclage.Longueur), quoi + "sens de la longueur");
                Verif.Egal(3, l.Count(x => x.Sens == SensCerclage.Largeur), quoi + "sens de la largeur");
                Verif.Egal(2, l.Count(x => x.Sens == SensCerclage.Horizontal), quoi + "horizontaux");
                obstacles.Add(BoitePalette);
                VerifierBrins(l, obstacles, quoi);

                foreach (CerclageCalcule x in l.Where(x => x.Sens == SensCerclage.Longueur))
                {
                    double[][] b = x.Brins();
                    Verif.Vrai(Math.Abs(b[1][2] - charge[3]) < 1e-9, quoi + "le brin du dessus repose sur la charge");
                    Verif.Vrai(Math.Abs(b[0][3]) < 1e-9, quoi + "le brin du dessous passe sous la palette");
                }
            }
        }

        [Test("Cerclage dans la palette : le brin du dessous passe sous les planches du dessus, à la profondeur réglée")]
        public static void GeometrieSousLePlateau()
        {
            foreach (DepartPose depart in new[] { DepartPose.CoinAvantGauche, DepartPose.Centre })
            {
                CerclageSpec c = Spec(2, 3, 2);
                Verif.Egal(true, c.PassageSousPlateau, "réglage par défaut : dans la palette");
                List<double[]> obstacles;
                double[] charge;
                List<CerclageCalcule> l = Charger(c, depart, out obstacles, out charge);
                string quoi = TexteResultats.NomDepart(depart) + " : ";
                VerifierBrins(l, obstacles, quoi);

                foreach (CerclageCalcule x in l.Where(x => x.Sens != SensCerclage.Horizontal))
                {
                    double[][] b = x.Brins();
                    // Palette Europe : 44 mm sous le dessus pour le sens de la longueur (sous les traverses), 22 mm pour la largeur.
                    double attendu = x.Sens == SensCerclage.Longueur ? 144 - 44 : 144 - 22;
                    string sens = CalculCerclage.NomSens(x.Sens) + " : ";
                    Verif.Vrai(Math.Abs(b[0][3] - attendu) < 1e-9, quoi + sens + "dessus du brin du dessous à " + attendu + " mm (obtenu " + b[0][3] + ")");
                    Verif.Vrai(Recouvrement(b[0], BoitePalette) > 0, quoi + sens + "le brin du dessous passe dans la palette");
                    Verif.Vrai(Recouvrement(b[2], BoitePalette) < 1e-9 && Recouvrement(b[3], BoitePalette) < 1e-9,
                        quoi + sens + "les brins verticaux descendent à l'extérieur de la palette");
                    Verif.Vrai(b[2][2] < 144 && b[3][2] < 144, quoi + sens + "les brins verticaux descendent jusque dans la palette");
                }
            }

            // Mêmes profondeurs dans les deux sens : ceux du sens de la largeur passent en dessous, sans se toucher.
            CerclageSpec meme = Spec(2, 2, 0);
            meme.ProfondeurLongueur = 22;
            meme.ProfondeurLargeur = 22;
            List<double[]> o;
            double[] ch;
            VerifierBrins(Charger(meme, DepartPose.Centre, out o, out ch), o, "mêmes profondeurs : ");
        }

        [Test("Cerclage : recalé sur une palette réelle plus haute, il suit son dessus (dans la palette) ou reste au sol (dessous)")]
        public static void Recalage()
        {
            List<double[]> o;
            double[] ch;
            List<CerclageCalcule> l = Charger(Spec(1, 1, 1), DepartPose.Centre, out o, out ch);
            foreach (bool sousPlateau in new[] { true, false })
            {
                List<CerclageCalcule> r = CalculCerclage.Recaler(l, 6, sousPlateau);
                for (int i = 0; i < l.Count; i++)
                {
                    string quoi = CalculCerclage.NomSens(l[i].Sens) + (sousPlateau ? ", dans la palette : " : ", sous la palette : ");
                    bool fixeAuSol = !sousPlateau && l[i].Sens != SensCerclage.Horizontal;
                    Verif.Vrai(Math.Abs(r[i].Interieur[3] - (l[i].Interieur[3] + 6)) < 1e-9, quoi + "le haut monte avec la charge");
                    Verif.Vrai(Math.Abs(r[i].Interieur[2] - (l[i].Interieur[2] + (fixeAuSol ? 0 : 6))) < 1e-9, quoi + "le bas");
                    Verif.Vrai(r[i].Interieur[0] == l[i].Interieur[0] && r[i].Interieur[5] == l[i].Interieur[5], quoi + "à plat, rien ne bouge");
                }
            }
            Verif.Vrai(l[0].Interieur[3] == ch[3], "les cercles d'origine ne sont pas modifiés");
        }

        private static void VerifierBrins(List<CerclageCalcule> l, List<double[]> obstacles, string quoi)
        {
            List<double[]> brins = l.SelectMany(x => x.Brins()).ToList();
            for (int i = 0; i < brins.Count; i++)
            {
                foreach (double[] o in obstacles)
                    Verif.Vrai(Recouvrement(brins[i], o) < 1e-9, quoi + "un brin traverse la charge, une cornière ou la palette");
                for (int j = i + 1; j < brins.Count; j++)
                    Verif.Vrai(Recouvrement(brins[i], brins[j]) < 1e-9, quoi + "deux brins se chevauchent");
            }
        }

        [Test("Cerclage : les cercles sont répartis régulièrement sur la charge")]
        public static void Repartition()
        {
            List<double[]> obstacles;
            double[] charge;
            List<CerclageCalcule> l = Charger(Spec(2, 0, 0), DepartPose.Centre, out obstacles, out charge);
            List<double> centres = l.Select(x => (x.Interieur[4] + x.Interieur[5]) / 2).OrderBy(z => z).ToList();
            double largeur = charge[5] - charge[4];
            Verif.Vrai(Math.Abs(centres[0] - (charge[4] + largeur / 4)) < 1e-9, "premier cercle au quart");
            Verif.Vrai(Math.Abs(centres[1] - (charge[4] + 3 * largeur / 4)) < 1e-9, "second cercle aux trois quarts");
        }

        [Test("Cerclage : l'épaisseur du feuillard sur le dessus est comptée dans la hauteur")]
        public static void Hauteur()
        {
            // Table de 414 mm : 4 couches sans cerclage ; avec deux sens de cercles (2 × 1 mm) : (1800 − 2 − 144) / 414 = 3,99 → 3.
            DonneesColisage d = new DonneesColisage();
            d.Modeles.Add(Table(414));
            Verif.Egal(4, MoteurColisage.Calculer(d).Modeles[0].NiveauxHauteur, "sans cerclage");

            d.Cerclage = Spec(2, 2, 0);
            ResultatModele r = MoteurColisage.Calculer(d).Modeles[0];
            Verif.Egal(3, r.NiveauxHauteur, "avec cerclage dans les deux sens");
            PaletteCalculee pal = r.Palettes[0];
            Verif.Vrai(Math.Abs(pal.HauteurTotale - (144 + pal.Couches * 414 + 2)) < 1e-9, "hauteur totale avec le feuillard : " + pal.HauteurTotale);
            Verif.Egal(4, r.Cerclages.Count, "cercles d'une palette pleine");
            Verif.Contient(TexteResultats.Rapport(MoteurColisage.Calculer(d), d), "m de feuillard", "rapport");
        }

        [Test("Pose dans SolidWorks : la pièce de cercle tombe exactement sur ses quatre brins, dans les trois sens")]
        public static void PoseDesPieces()
        {
            List<double[]> obstacles;
            double[] charge;
            List<CerclageCalcule> l = Charger(Spec(1, 1, 1), DepartPose.CoinArriereDroit, out obstacles, out charge);
            foreach (bool versLeMoins in new[] { false, true })
                foreach (CerclageCalcule x in l)
                {
                    double e = x.Epaisseur / 1000, U = x.LongueurU / 1000 + 2 * e, V = x.LongueurV / 1000 + 2 * e;
                    double w = (x.Interieur[2 * x.AxeN + 1] - x.Interieur[2 * x.AxeN]) / 1000;
                    double z0 = versLeMoins ? -w : 0, z1 = versLeMoins ? 0 : w;
                    double[] boitePiece = { 0, 0, z0, U, V, z1 };
                    double[] d = CalculCerclage.Transformation(x, boitePiece);
                    double det = d[0] * (d[4] * d[8] - d[5] * d[7]) - d[1] * (d[3] * d[8] - d[5] * d[6]) + d[2] * (d[3] * d[7] - d[4] * d[6]);
                    Verif.Vrai(Math.Abs(det - 1) < 1e-9, "rotation directe");

                    double[][] brinsPiece =
                    {
                        new[] { 0, 0, z0, U, e, z1 }, new[] { 0, V - e, z0, U, V, z1 },
                        new[] { 0, e, z0, e, V - e, z1 }, new[] { U - e, e, z0, U, V - e, z1 }
                    };
                    List<double[]> poses = brinsPiece.Select(b =>
                    {
                        double[] t = CalculCornieres.BoiteTransformee(b, d);
                        return new[] { t[0], t[3], t[1], t[4], t[2], t[5] };
                    }).ToList();
                    foreach (double[] attendu in x.Brins())
                    {
                        double[] m = attendu.Select(v => v / 1000).ToArray();
                        Verif.Vrai(poses.Any(p => Enumerable.Range(0, 6).All(k => Math.Abs(p[k] - m[k]) < 1e-9)),
                            CalculCerclage.NomSens(x.Sens) + " : un brin de la pièce posée n'est pas à sa place");
                    }
                }
        }

        [Test("Cerclage : réglages enregistrés dans les profils et contrôlés")]
        public static void ProfilsEtValidation()
        {
            ProfilColisage profil = new ProfilColisage();
            profil.Nom = "Cerclage";
            profil.Cerclage = Spec(1, 2, 3);
            profil.Cerclage.Largeur = 12;
            profil.Cerclage.Epaisseur = 0.6;
            profil.Cerclage.Dossier = @"C:\Cerclage";
            profil.Cerclage.PassageSousPlateau = false;
            profil.Cerclage.ProfondeurLongueur = 40;
            profil.Cerclage.ProfondeurLargeur = 18;
            ProfilColisage relu = GestionnaireProfils.Deserialiser(GestionnaireProfils.Serialiser(profil));
            Verif.Egal(1, relu.Cerclage.NombreLongueur, "longueur");
            Verif.Egal(2, relu.Cerclage.NombreLargeur, "largeur");
            Verif.Egal(3, relu.Cerclage.NombreHorizontal, "horizontal");
            Verif.Egal(12.0, relu.Cerclage.Largeur, "largeur du feuillard");
            Verif.Egal(0.6, relu.Cerclage.Epaisseur, "épaisseur du feuillard");
            Verif.Egal(@"C:\Cerclage", relu.Cerclage.Dossier, "dossier");
            Verif.Egal(false, relu.Cerclage.PassageSousPlateau, "passage sous la palette");
            Verif.Egal(40.0, relu.Cerclage.ProfondeurLongueur, "profondeur, sens de la longueur");
            Verif.Egal(18.0, relu.Cerclage.ProfondeurLargeur, "profondeur, sens de la largeur");
            CerclageSpec ancien = GestionnaireProfils.Deserialiser("{\"Nom\":\"Ancien\",\"Cerclage\":{\"NombreLargeur\":2}}").Cerclage;
            Verif.Egal(true, ancien.PassageSousPlateau, "ancien profil : passage dans la palette par défaut");
            Verif.Egal(44.0, ancien.ProfondeurLongueur, "ancien profil : 44 mm");
            Verif.Egal(22.0, ancien.ProfondeurLargeur, "ancien profil : 22 mm");
            Verif.Egal(false, GestionnaireProfils.Deserialiser("{\"Nom\":\"Ancien\"}").Cerclage.Actif, "ancien profil : pas de cerclage");

            Verif.Contient(string.Join(" ", ValidationDonnees.VerifierCerclage(Spec(25, 0, 0))), "entre 0 et 20", "trop de cercles");
            CerclageSpec mince = Spec(1, 0, 0);
            mince.Epaisseur = 0;
            Verif.Contient(string.Join(" ", ValidationDonnees.VerifierCerclage(mince)), "l'épaisseur du feuillard", "épaisseur nulle");
            Verif.Egal(0, ValidationDonnees.VerifierCerclage(new CerclageSpec()).Count, "aucun cerclage : rien à contrôler");

            // Profondeur plus grande que la palette : refusée avec un message clair.
            DonneesColisage d = new DonneesColisage();
            d.Modeles.Add(Table(400));
            d.Cerclage = Spec(2, 0, 0);
            d.Cerclage.ProfondeurLongueur = 150;
            Verif.Contient(string.Join(" ", ValidationDonnees.Verifier(d)), "ne tient pas dans la palette", "profondeur trop grande");
            d.Cerclage.PassageSousPlateau = false;
            Verif.Egal(0, ValidationDonnees.Verifier(d).Count, "sous la palette : la profondeur ne compte pas");
        }
    }
}
