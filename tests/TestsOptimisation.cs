using System;
using System.Collections.Generic;
using System.Linq;
using CalageMeubles.Core;

namespace CalageMeubles.Tests
{
    /// <summary>Optimisation de la pose : découpe en plusieurs blocs et choix de la face de pose (couchage).</summary>
    public static class TestsOptimisation
    {
        /// <summary>Ancienne méthode (sens normal, pivoté, ou deux blocs), pour comparer.</summary>
        private static int DeuxBlocs(double A, double B, double a, double b)
        {
            Func<double, double, int> n = (d, t) => (int)Math.Floor(d / t + 1e-6);
            int m = Math.Max(n(A, a) * n(B, b), n(A, b) * n(B, a));
            for (int i = 1; i < n(A, a); i++)
                m = Math.Max(m, i * n(B, b) + n(A - i * a, b) * n(B, a));
            for (int j = 1; j < n(B, b); j++)
                m = Math.Max(m, j * n(A, a) + n(A, b) * n(B - j * b, a));
            return m;
        }

        private static void VerifierPlan(PlanCouche plan, double A, double B, string quoi)
        {
            List<double[]> r = new List<double[]>();
            foreach (Emplacement e in plan.Emplacements)
            {
                double dx, dz;
                plan.Encombrement(e, out dx, out dz);
                double[] b = { e.X - dx / 2, e.X + dx / 2, e.Z - dz / 2, e.Z + dz / 2 };
                Verif.Vrai(b[0] >= -A / 2 - 1e-6 && b[1] <= A / 2 + 1e-6 && b[2] >= -B / 2 - 1e-6 && b[3] <= B / 2 + 1e-6, quoi + " : colis hors de la palette");
                r.Add(b);
            }
            for (int i = 0; i < r.Count; i++)
                for (int j = i + 1; j < r.Count; j++)
                {
                    double ox = Math.Min(r[i][1], r[j][1]) - Math.Max(r[i][0], r[j][0]);
                    double oz = Math.Min(r[i][3], r[j][3]) - Math.Max(r[i][2], r[j][2]);
                    Verif.Vrai(ox <= 1e-6 || oz <= 1e-6, quoi + " : deux colis se chevauchent");
                }
        }

        [Test("Découpe en plusieurs blocs : 250 × 150 sur 1200 × 800 donne 25 colis (24 avec deux blocs)")]
        public static void PlusieursBlocs()
        {
            Verif.Egal(24, DeuxBlocs(1200, 800, 250, 150), "ancienne méthode");
            PlanCouche plan = PlanCouche.Calculer(1200, 800, 250, 150, true);
            Verif.Egal(25, plan.Nombre, "nouvelle méthode (25 = maximum, 960 000 / 37 500 = 25,6)");
            VerifierPlan(plan, 1200, 800, "250 × 150");
            Verif.Contient(plan.Description, "mixte", "description");
        }

        [Test("Découpe en plusieurs blocs : jamais moins bonne, sans chevauchement, sur 600 tailles de colis")]
        public static void JamaisMoinsBon()
        {
            int gagnes = 0;
            foreach (double[] pal in new[] { new double[] { 1200, 800 }, new double[] { 1190, 790 }, new double[] { 1200, 1000 } })
                for (double a = 130; a <= 720; a += 29)
                    for (double b = 110; b <= a; b += 23)
                    {
                        PlanCouche plan = PlanCouche.Calculer(pal[0], pal[1], a, b, true);
                        int ancien = DeuxBlocs(pal[0], pal[1], a, b);
                        string quoi = string.Format("{0} × {1} sur {2} × {3}", a, b, pal[0], pal[1]);
                        Verif.Vrai(plan.Nombre >= ancien, quoi + " : moins bon qu'avant (" + plan.Nombre + " < " + ancien + ")");
                        Verif.Vrai(plan.Nombre <= (int)(pal[0] * pal[1] / (a * b)), quoi + " : plus de colis que la surface ne le permet");
                        VerifierPlan(plan, pal[0], pal[1], quoi);
                        if (plan.Nombre > ancien)
                            gagnes++;
                    }
            Verif.Vrai(gagnes > 0, "la nouvelle méthode devrait gagner au moins un cas");
        }

        private static ModeleMeuble MeubleMonte(bool couchage)
        {
            // Le meuble de l'utilisateur : 400 × 600 × 300 mm, 14,7 kg.
            ModeleMeuble m = Jeu.Meuble("meuble monter", 400, 600, 300, 14.7, 12);
            m.CouchageAutorise = couchage;
            return m;
        }

        private static CornieresSpec AngleEtDessus()
        {
            CornieresSpec c = new CornieresSpec();
            c.Angles = true;
            c.Dessus = true;
            return c;
        }

        private static ResultatModele Calculer(ModeleMeuble m, CornieresSpec c)
        {
            DonneesColisage d = new DonneesColisage();
            d.Cornieres = c;
            d.Modeles.Add(m);
            ResultatColisage r = MoteurColisage.Calculer(d);
            Verif.Vrai(r.Valide, string.Join(" | ", r.Erreurs));
            return r.Modeles[0];
        }

        [Test("Couchage : avec cornières, le meuble 400 × 600 × 300 couché en met plus que debout")]
        public static void CouchageGagne()
        {
            ResultatModele debout = Calculer(MeubleMonte(false), AngleEtDessus());
            Verif.Egal(OrientationMeuble.Debout, debout.Orientation, "sans couchage : debout");
            Verif.Egal(10, debout.MaximumPossible, "debout : 2 par couche × 5 couches");
            Verif.Egal(0, debout.OrientationsEssayees.Count, "sans couchage, un seul sens essayé");

            ResultatModele couche = Calculer(MeubleMonte(true), AngleEtDessus());
            Verif.Vrai(couche.RetenuParPalette >= 12, "couché : au moins 12 (obtenu " + couche.RetenuParPalette + ")");
            Verif.Vrai(couche.Orientation != OrientationMeuble.Debout, "le sens retenu n'est pas debout");
            Verif.Egal(3, couche.OrientationsEssayees.Count, "trois sens essayés");
            Verif.Egal(10, couche.OrientationsEssayees.Single(e => e.Key == OrientationMeuble.Debout).Value, "debout essayé : 10");
            Verif.Vrai(couche.OrientationsEssayees.Max(e => e.Value) == couche.MaximumPossible, "le meilleur sens est retenu");
            Verif.Contient(TexteResultats.Rapport(new ResultatColisageTest(couche).Resultat, new DonneesColisage()), "essayés :", "rapport");
        }

        [Test("Couchage : à égalité, le meuble reste debout")]
        public static void EgaliteDebout()
        {
            ModeleMeuble cube = Jeu.Meuble("Cube", 400, 400, 400, 10, 5);
            cube.CouchageAutorise = true;
            ResultatModele r = Calculer(cube, null);
            Verif.Egal(OrientationMeuble.Debout, r.Orientation, "cube : debout");
        }

        [Test("Couchage : positions couchées sans chevauchement, sur la palette, couches à la bonne hauteur")]
        public static void PositionsCouchees()
        {
            ModeleMeuble m = MeubleMonte(true);
            CornieresSpec c = AngleEtDessus();
            foreach (OrientationMeuble o in Orientations.Toutes)
            {
                List<PositionMeuble> positions = MoteurColisage.CalculerPositions(m, Jeu.Palette(), 12, c, o);
                double hauteur = Orientations.Dimensions(m, o)[2];
                List<double[]> boites = positions.Select(p => CalculCornieres.BoiteMeuble(m, p)).ToList();
                for (int i = 0; i < boites.Count; i++)
                {
                    Verif.Egal(o, positions[i].Orientation, "sens porté par la position");
                    Verif.Vrai(boites[i][0] >= -595 - 1e-6 && boites[i][1] <= 595 + 1e-6 && boites[i][4] >= -395 - 1e-6 && boites[i][5] <= 395 + 1e-6,
                        Orientations.Nom(o) + " : meuble hors de la place laissée par les cornières");
                    double niveau = (boites[i][2] - 144) / hauteur;
                    Verif.Vrai(Math.Abs(niveau - Math.Round(niveau)) < 1e-6, Orientations.Nom(o) + " : meuble entre deux couches");
                    for (int j = i + 1; j < boites.Count; j++)
                    {
                        double v = 1;
                        for (int k = 0; k < 3; k++)
                            v *= Math.Max(0, Math.Min(boites[i][2 * k + 1], boites[j][2 * k + 1]) - Math.Max(boites[i][2 * k], boites[j][2 * k]));
                        Verif.Vrai(v < 1e-6, Orientations.Nom(o) + " : deux meubles se chevauchent");
                    }
                }
            }
        }

        [Test("Rotations SolidWorks : chaque sens de pose donne les bonnes dimensions au sol et en hauteur")]
        public static void Rotations()
        {
            ModeleMeuble m = Jeu.Meuble("Test", 400, 600, 300, 10, 1);
            foreach (OrientationMeuble o in Orientations.Toutes)
                foreach (bool pivote in new[] { false, true })
                {
                    double[] r = Orientations.Rotation(o, pivote);
                    double det = r[0] * (r[4] * r[8] - r[5] * r[7]) - r[1] * (r[3] * r[8] - r[5] * r[6]) + r[2] * (r[3] * r[7] - r[4] * r[6]);
                    Verif.Vrai(Math.Abs(det - 1) < 1e-9, "rotation directe");
                    // Modèle : X = longueur 400, Y = hauteur 300, Z = largeur 600.
                    double[] modele = { 0, 0, 0, 400, 300, 600 };
                    double[] t = new double[16];
                    Array.Copy(r, t, 9);
                    t[12] = 1;
                    double[] b = CalculCornieres.BoiteTransformee(modele, t);
                    double[] d = Orientations.Dimensions(m, o);
                    string quoi = Orientations.Nom(o) + (pivote ? " pivoté" : "");
                    Verif.Vrai(Math.Abs((b[3] - b[0]) - (pivote ? d[1] : d[0])) < 1e-9, quoi + " : dimension selon X");
                    Verif.Vrai(Math.Abs((b[4] - b[1]) - d[2]) < 1e-9, quoi + " : hauteur");
                    Verif.Vrai(Math.Abs((b[5] - b[2]) - (pivote ? d[0] : d[1])) < 1e-9, quoi + " : dimension selon Z");
                }
        }

        [Test("Couchage : l'autorisation est enregistrée dans les profils")]
        public static void CouchageDansLesProfils()
        {
            ProfilColisage profil = new ProfilColisage();
            profil.Nom = "Couchage";
            profil.Modeles.Add(MeubleMonte(true));
            profil.Modeles.Add(MeubleMonte(false));
            ProfilColisage relu = GestionnaireProfils.Deserialiser(GestionnaireProfils.Serialiser(profil));
            Verif.Egal(true, relu.Modeles[0].CouchageAutorise, "autorisé");
            Verif.Egal(false, relu.Modeles[1].CouchageAutorise, "non autorisé");
            ProfilColisage ancien = GestionnaireProfils.Deserialiser("{\"Nom\":\"A\",\"Modeles\":[{\"Nom\":\"T\",\"Longueur\":500,\"Largeur\":300,\"Hauteur\":400}]}");
            Verif.Egal(false, ancien.Modeles[0].CouchageAutorise, "ancien profil : debout seulement");
        }

        /// <summary>Petit adaptateur pour produire un rapport à partir d'un seul résultat de modèle.</summary>
        private sealed class ResultatColisageTest
        {
            public ResultatColisageTest(ResultatModele r)
            {
                Resultat = new ResultatColisage();
                Resultat.Modeles.Add(r);
            }

            public ResultatColisage Resultat { get; private set; }
        }
    }
}
