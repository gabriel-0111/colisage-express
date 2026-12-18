using System;
using System.Collections.Generic;
using System.Linq;
using CalageMeubles.Core;

namespace CalageMeubles.Tests
{
    /// <summary>Mise en plan des colis d'un kit : ensemble des colis, nomenclature de toutes les pièces, une feuille par colis.</summary>
    public static class TestsMiseEnPlanColisKit
    {
        private static MiseEnPlanSpec Spec(bool eclate)
        {
            MiseEnPlanSpec s = new MiseEnPlanSpec();
            s.VuesEnsemble = true;
            s.Nomenclature = true;
            s.VueEclatee = eclate;
            s.PlanCouches = false;
            s.Etapes = false;
            return s;
        }

        private static PlanColisKit Partage(out ResultatPartage p)
        {
            KitSpec k = TestsKit.Armoire();
            k.PoidsMax = 30;
            k.Etiquettes.SurColis = false;
            p = PartageKit.Calculer(k);
            Verif.Vrai(p.Nombre >= 2, "kit partagé");
            return PlanColisKit.Pour(p.Cartons, k, null);
        }

        private static void DansLaFeuille(List<FeuillePlan> feuilles, double W, double H)
        {
            foreach (FeuillePlan f in feuilles)
                foreach (TextePlan t in f.TousLesTextes.Concat(f.Cadre.Textes))
                    Verif.Vrai(t.X >= 0 && t.X <= W && t.Y >= 0 && t.Y <= H, f.Nom + " : « " + t.Texte + " » dans la feuille");
        }

        [Test("Mise en plan de plusieurs colis : ensemble, nomenclature de toutes les pièces, puis une feuille par colis dans l'ordre")]
        public static void PlusieursColis()
        {
            ResultatPartage p;
            PlanColisKit plan = Partage(out p);
            List<FeuillePlan> f = MiseEnPage.FeuillesColisKit(plan, Spec(true), 420, 297, new DateTime(2026, 12, 18));
            Verif.Egal("Ensemble des colis", f[0].Nom, "feuille 1");
            Verif.Egal("Nomenclature", f[1].Nom, "feuille 2");
            int precedent = 1;
            for (int i = 1; i <= p.Nombre; i++)
            {
                int k = f.FindIndex(x => x.Nom == "Colis " + i);
                Verif.Vrai(k > precedent, "feuille du colis " + i + " après la précédente");
                precedent = k;
                Verif.Vrai(f[k].TousLesTextes.Any(t => t.Texte.StartsWith("Vue éclatée 1:")), "colis " + i + " : vue éclatée");
                Verif.Contient(f[k].TousLesTextes.First().Texte, "colis " + i + " / " + p.Nombre, "titre du colis " + i);
            }
            // Ensemble : une bulle par colis, le tableau des colis et la vue 3D.
            for (int i = 1; i <= p.Nombre; i++)
                Verif.Vrai(f[0].Dessin.Textes.Any(t => t.Texte == i.ToString()), "bulle du colis " + i);
            Verif.Vrai(f[0].Dessin.Textes.Any(t => t.Texte.StartsWith("Vue 3D des colis 1:")), "vue 3D des colis");
            Verif.Vrai(f[0].Cadre.Textes.Any(t => t.Texte == p.Nombre + " colis"), "cartouche : nombre de colis");
            DansLaFeuille(f, 420, 297);
        }

        [Test("Nomenclature de toutes les pièces : pièces identiques réunies, quantités additionnées, colis indiqués")]
        public static void NomenclatureGlobale()
        {
            ResultatPartage p;
            PlanColisKit plan = Partage(out p);
            List<string[]> lignes = MiseEnPage.LignesTousColis(plan);
            int total = plan.Colis.Sum(d => d.Nomenclature.Sum(l => l.Quantite));
            Verif.Egal(total, lignes.Sum(l => int.Parse(l[2])), "toutes les pièces comptées");
            Verif.Vrai(lignes.Count < plan.Colis.Sum(d => d.Nomenclature.Count), "pièces communes réunies (le carton, l'intercalaire…)");
            Verif.Vrai(lignes.All(l => l[5].Contains("colis ")), "dernière colonne : les colis");
            Verif.Vrai(lignes.Any(l => l[5].Contains(" ; ")), "une pièce dans plusieurs colis");
            Verif.Liste(Enumerable.Range(1, lignes.Count).Select(i => i.ToString()).ToArray(), lignes.Select(l => l[0]).ToArray(), "repères 1 à n");
        }

        [Test("Vue d'ensemble des colis : rangés comme dans l'assemblage, avec l'espacement choisi")]
        public static void PlacesDesColis()
        {
            ResultatPartage p;
            PlanColisKit plan = Partage(out p);
            plan.Espacement = 150;
            foreach (DispositionCartons d in new[] { DispositionCartons.CoteACote, DispositionCartons.BoutABout, DispositionCartons.Empiles })
            {
                plan.Disposition = d;
                List<double[]> o = MiseEnPage.PlacesColis(plan);
                int axe = d == DispositionCartons.BoutABout ? 0 : d == DispositionCartons.Empiles ? 1 : 2;
                for (int i = 1; i < plan.Colis.Count; i++)
                {
                    double[] a = plan.Colis[i - 1].HorsTout, b = plan.Colis[i].HorsTout;
                    double ecart = axe == 2
                        ? (a[4] + o[i - 1][2]) - (b[5] + o[i][2])
                        : (b[2 * axe] + o[i][axe]) - (a[2 * axe + 1] + o[i - 1][axe]);
                    Verif.Egal(150.0, Math.Round(ecart, 6), AssemblageKit.NomDisposition(d) + " : 150 mm entre les colis " + i + " et " + (i + 1));
                }
            }
        }

        [Test("Colis identiques : une seule feuille « Colis 1 à 3 », une seule feuille d'étiquettes")]
        public static void ColisIdentiques()
        {
            KitSpec k = new KitSpec();
            k.Nom = "Étagère";
            k.Panneaux.Add(TestsKit.Panneau("Tablette", 1200, 400, 18, 6, 9));
            k.PoidsMax = 20;
            ResultatPartage p = PartageKit.Calculer(k);
            Verif.Vrai(p.Nombre >= 3, "kit partagé en au moins 3 colis");
            PlanColisKit plan = PlanColisKit.Pour(p.Cartons, k, null);
            Verif.Vrai(plan.Groupes.Count < plan.Colis.Count, "des colis identiques réunis");
            Verif.Egal(plan.Colis.Count, plan.Groupes.Sum(g => g.Count), "chaque colis dans un groupe");
            List<FeuillePlan> f = MiseEnPage.FeuillesColisKit(plan, Spec(true), 420, 297);
            List<int> premier = plan.Groupes.First(g => g.Count > 1);
            string nom = "Colis " + PlanColisKit.Numeros(premier);
            Verif.Vrai(f.Any(x => x.Nom == nom), "feuille « " + nom + " »");
            Verif.Contient(f.First(x => x.Nom == nom).TousLesTextes.First().Texte, "(identiques)", "titre des colis identiques");
            Verif.Egal(1, f.Count(x => x.Nom.EndsWith("Étiquettes")), "une seule feuille d'étiquettes");
            Verif.Egal(2 + plan.Groupes.Count + 1, f.Count, "ensemble, nomenclature, une feuille par groupe, étiquettes");
            Verif.Egal("2 à 5", PlanColisKit.Numeros(new[] { 1, 2, 3, 4 }), "suite");
            Verif.Egal("1, 3 et 4", PlanColisKit.Numeros(new[] { 0, 2, 3 }), "liste");
            Verif.Egal("2 et 3", PlanColisKit.Numeros(new[] { 1, 2 }), "deux");
        }

        [Test("Traits simplifiés pour SolidWorks : doublons et traits alignés réunis, fin sous un épais ôté, même dessin")]
        public static void TraitsSimplifies()
        {
            DessinPlan d = new DessinPlan();
            d.Rectangle(0, 0, 100, 50, true);
            d.Rectangle(0, 0, 100, 50, true);              // en double
            d.Trait(0, 0, 100, 0);                          // fin sous l'épais
            d.Trait(0, 20, 40, 20);
            d.Trait(30, 20, 80, 20);                         // chevauche le précédent
            d.Trait(80, 20, 90, 20);                         // le prolonge
            d.Trait(10, 10, 10, 10);                         // longueur nulle
            d.Trait(0, 0, 30, 30);
            d.Trait(30, 30, 60, 60);                         // oblique, dans le prolongement
            int otes = d.Simplifier();
            Verif.Egal(4, d.TraitsEpais.Count, "le rectangle épais, une fois");
            Verif.Egal(2, d.Traits.Count, "un trait horizontal et un oblique");
            Verif.Egal(15 - 6, otes, "traits ôtés");
            double[] h = d.Traits.First(t => Math.Abs(t[1] - t[3]) < 1e-9);
            Verif.Egal(0.0, Math.Round(Math.Min(h[0], h[2]), 3), "horizontal : début");
            Verif.Egal(90.0, Math.Round(Math.Max(h[0], h[2]), 3), "horizontal : fin");
            Verif.Egal(20.0, Math.Round(h[1], 3), "horizontal : hauteur");
            double[] o = d.Traits.First(t => Math.Abs(t[1] - t[3]) > 1);
            Verif.Egal(60.0, Math.Round(Math.Max(o[2], o[0]), 2), "oblique jusqu'à 60");

            // Sur les vraies feuilles : moins de traits, aucun n'est perdu (chaque ancien trait est recouvert).
            ResultatPartage p;
            PlanColisKit plan = Partage(out p);
            MiseEnPlanSpec s = Spec(true);
            s.PlanCouches = true;
            foreach (FeuillePlan f in MiseEnPage.FeuillesColisKit(plan, s, 420, 297))
            {
                List<double[]> avant = f.Dessin.Traits.Concat(f.Dessin.TraitsEpais).Select(t => (double[])t.Clone()).ToList();
                f.Dessin.Simplifier();
                List<double[]> apres = f.Dessin.Traits.Concat(f.Dessin.TraitsEpais).ToList();
                Verif.Vrai(apres.Count <= avant.Count, f.Nom + " : pas plus de traits");
                foreach (double[] t in avant.Where(t => Math.Abs(t[2] - t[0]) + Math.Abs(t[3] - t[1]) > 0.2))
                {
                    double mx = (t[0] + t[2]) / 2, my = (t[1] + t[3]) / 2;
                    Verif.Vrai(apres.Any(a => Distance(a, mx, my) < 0.05), f.Nom + " : le milieu de chaque trait reste dessiné");
                }
            }
        }

        private static double Distance(double[] s, double x, double y)
        {
            double dx = s[2] - s[0], dy = s[3] - s[1], l2 = dx * dx + dy * dy;
            double u = l2 < 1e-12 ? 0 : Math.Max(0, Math.Min(1, ((x - s[0]) * dx + (y - s[1]) * dy) / l2));
            double px = s[0] + u * dx - x, py = s[1] + u * dy - y;
            return Math.Sqrt(px * px + py * py);
        }

        [Test("Mise en plan d'un seul colis : ensemble puis éclaté avec sa nomenclature ; sans éclaté, la nomenclature a sa feuille")]
        public static void UnSeulColis()
        {
            KitSpec k = TestsKit.Armoire();
            ResultatKit r = CalculKit.Calculer(k);
            PlanColisKit plan = PlanColisKit.Pour(new List<CartonDuKit> { new CartonDuKit { Numero = 1, Spec = k, Resultat = r } }, k, "Armoire démo");
            Verif.Egal("Armoire démo", plan.Titre, "titre saisi");
            List<FeuillePlan> f = MiseEnPage.FeuillesColisKit(plan, Spec(true), 420, 297);
            Verif.Egal("Ensemble", f[0].Nom, "ensemble");
            Verif.Egal("Éclaté", f[1].Nom, "éclaté du colis (avec sa nomenclature)");
            Verif.Vrai(f.All(x => x.Nom != "Nomenclature"), "pas de nomenclature répétée");
            f = MiseEnPage.FeuillesColisKit(plan, Spec(false), 297, 210);
            Verif.Liste(new[] { "Ensemble", "Nomenclature" }, f.Select(x => x.Nom).Take(2).ToArray(), "sans éclaté : la nomenclature en feuille 2");
            DansLaFeuille(f, 297, 210);
            Verif.Vrai(PlanColisKit.Pour(new List<CartonDuKit>(), k, null) == null, "aucun colis");
        }
    }
}
