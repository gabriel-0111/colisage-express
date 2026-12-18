using System;
using System.Collections.Generic;
using System.Linq;
using CalageMeubles.Core;

namespace CalageMeubles.Tests
{
    public static class TestsMiseEnPlanKit
    {
        /// <summary>Armoire en kit : 3 sortes de panneaux, sachet et cales, mousse, chants, cerclage.</summary>
        private static KitSpec Armoire()
        {
            KitSpec k = new KitSpec();
            k.Nom = "Armoire";
            k.Panneaux.Add(TestsKit.Panneau("Côté", 1800, 500, 18, 2, 6));
            k.Panneaux.Add(TestsKit.Panneau("Étagère", 764, 480, 18, 3, 1.7));
            k.Panneaux.Add(TestsKit.Panneau("Dos", 1790, 790, 3, 1, 3.5));
            k.Mousse = true;
            k.MousseChants = 10;
            k.CalesSachet = true;
            k.Cerclage.NombreLargeur = 2;
            k.Cerclage.NombreLongueur = 1;
            k.Cerclage.ProtegeCoins = true;
            return k;
        }

        private static List<FeuillePlan> Feuilles(KitSpec k, MiseEnPlanSpec s, double w = 420, double h = 297)
        {
            ResultatKit r = CalculKit.Calculer(k);
            Verif.Vrai(r.Valide, "kit valide");
            return MiseEnPage.FeuillesKit(PreparationKit.Pour(k, r, s.Titre), s, w, h, new DateTime(2026, 12, 18));
        }

        [Test("Mise en plan du kit : ensemble, éclaté, une feuille par couche, étapes")]
        public static void FeuillesCreees()
        {
            KitSpec k = Armoire();
            ResultatKit r = CalculKit.Calculer(k);
            List<FeuillePlan> f = Feuilles(k, new MiseEnPlanSpec());
            List<string> noms = f.Select(x => x.Nom).ToList();
            Verif.Egal("Ensemble", noms[0], "première feuille");
            Verif.Egal("Éclaté", noms[1], "deuxième feuille");
            for (int i = 1; i <= r.Couches.Count; i++)
                Verif.Vrai(noms.Contains("Couche " + i), "feuille de la couche " + i);
            Verif.Vrai(noms.Any(n => n.StartsWith("Étapes")), "feuille des étapes");
            Verif.Egal(noms.Count, noms.Distinct().Count(), "noms uniques");
            foreach (FeuillePlan x in f)
            {
                Verif.Egal(0, x.Vues.Count, x.Nom + " : tout est dessiné, pas de vue de modèle");
                Verif.Vrai(x.Dessin.Traits.Count > 0, x.Nom + " : dessin non vide");
                Verif.Vrai(x.Cadre.Textes.Any(t => t.Texte == "Colisage en kit — Armoire (6 panneaux)"), x.Nom + " : titre dans le cartouche");
            }
            // La nomenclature est sur l'éclaté, avec une ligne par sorte de panneau.
            List<string> eclate = f[1].TousLesTextes.Select(t => t.Texte).ToList();
            foreach (string p in new[] { "Côté", "Étagère", "Dos", "Sachet de quincaillerie", "Cale en polystyrène", "Feuille de mousse", "Protège-coins" })
                Verif.Vrai(eclate.Any(t => t.StartsWith(p)), "nomenclature : " + p);
        }

        [Test("Mise en plan du kit : le contenu décoché n'est pas dessiné")]
        public static void Contenu()
        {
            KitSpec k = Armoire();
            MiseEnPlanSpec s = new MiseEnPlanSpec();
            s.VuesEnsemble = false;
            s.VueEclatee = false;
            s.PlanCouches = false;
            s.Etapes = false;
            List<FeuillePlan> f = Feuilles(k, s);
            Verif.Vrai(f.Count >= 1 && f.All(x => x.Nom == "Ensemble" || x.Nom == "Nomenclature"), "nomenclature seule (sur une feuille de plus si elle est longue)");
            Verif.Vrai(f.Any(x => x.TousLesTextes.Any(t => t.Texte == "Nomenclature" || t.Texte == "Nomenclature du colis en kit")), "la nomenclature est sur la feuille d'ensemble, ou à part si elle est longue");

            s.Nomenclature = false;
            Verif.Egal(0, Feuilles(k, s).Count, "rien de coché : aucune feuille");

            s.Etapes = true;
            f = Feuilles(k, s, 297, 210);
            Verif.Vrai(f.Count >= 1 && f.All(x => x.Nom.StartsWith("Étapes")), "étapes seules, en A4");
            s.Titre = "Mon colis";
            f = Feuilles(k, s);
            Verif.Vrai(f[0].TousLesTextes.Any(t => t.Texte == "Mon colis"), "titre saisi");
        }

        [Test("Mise en plan du kit : pièces en place, éclaté et nomenclature cohérents")]
        public static void Pieces()
        {
            KitSpec k = Armoire();
            ResultatKit r = CalculKit.Calculer(k);
            // Le résultat peut venir d'une autre copie des réglages (comme dans la fenêtre) : les panneaux sont quand même reconnus.
            DossierKit d = PreparationKit.Pour(k.Copier(), r, null);
            Verif.Egal(r.NombrePanneaux, d.Elements.Count(e => e.Type == TypeElementKit.Panneau), "un élément par panneau posé");
            Verif.Egal(r.NombreMousses, d.Elements.Where(e => e.Type == TypeElementKit.Mousse).Select(e => Math.Round(e.Z, 3)).Distinct().Count(), "feuilles de mousse (une découpée en morceaux compte pour une)");
            Verif.Egal(r.NombreIntercalaires, d.Elements.Where(e => e.Type == TypeElementKit.Intercalaire).Select(e => Math.Round(e.Z, 3)).Distinct().Count(), "intercalaires");
            Verif.Egal(r.Cales.Count, d.Elements.Count(e => e.Type == TypeElementKit.Cale), "cales");
            Verif.Egal(4, d.Elements.Count(e => e.Type == TypeElementKit.MousseChant), "4 bandes de mousse des chants");
            Verif.Egal(4 * r.Cerclage.Cercles.Count, d.Feuillards.Count, "4 brins par cercle");
            int qPanneaux = d.Nomenclature.Where(l => l.Cle.StartsWith("P") && l.Cle != "PC").Sum(l => l.Quantite);
            Verif.Egal(r.NombrePanneaux, qPanneaux, "la nomenclature compte tous les panneaux");
            Verif.Liste(new[] { "Côté", "Étagère", "Dos" }, d.Nomenclature.Where(l => l.Cle.StartsWith("P") && l.Cle != "PC").Select(l => l.Designation).ToList(), "ordre de saisie");
            Verif.Egal(r.Cerclage.ProtegeCoins, d.Nomenclature.Single(l => l.Cle == "PC").Quantite, "protège-coins");
            // Rien ne dépasse du carton, et les pièces ne se chevauchent pas.
            double[] ct = d.Carton.Boite(0);
            foreach (ElementKit e in d.Elements)
            {
                double[] b = e.Boite(0);
                Verif.Vrai(b[0] >= ct[0] - 1e-6 && b[1] <= ct[1] + 1e-6 && b[2] >= ct[2] - 1e-6 && b[3] <= ct[3] + 1e-6 && b[4] >= ct[4] - 1e-6 && b[5] <= ct[5] + 1e-6,
                    e.Type + " dans le carton");
            }
            for (int i = 0; i < d.Elements.Count; i++)
                for (int j = i + 1; j < d.Elements.Count; j++)
                {
                    double[] a = d.Elements[i].Boite(0), b = d.Elements[j].Boite(0);
                    bool chevauche = a[0] < b[1] - 1e-6 && b[0] < a[1] - 1e-6 && a[2] < b[3] - 1e-6 && b[2] < a[3] - 1e-6 && a[4] < b[5] - 1e-6 && b[4] < a[5] - 1e-6;
                    Verif.Vrai(!chevauche, d.Elements[i].Type + " et " + d.Elements[j].Type + " ne se chevauchent pas");
                }
            // Étapes : carton, une par couche, fermer, cercler, contrôler.
            Verif.Egal(r.Couches.Count + (r.SachetDessus ? 1 : 0) + 4, d.Etapes.Count, "nombre d'étapes");
            Verif.Egal("Cercler le carton", d.Etapes[d.Etapes.Count - 2].Titre, "avant-dernière étape");
        }

        [Test("Mise en plan du kit : réglages enregistrés dans le profil")]
        public static void Profil()
        {
            KitSpec k = Armoire();
            k.MiseEnPlan.Etapes = false;
            k.MiseEnPlan.Format = FormatFeuille.A4Paysage;
            k.MiseEnPlan.Titre = "Kit armoire";
            k.MiseEnPlan.FondDePlan = @"C:\fonds\a4.slddrt";
            k.MiseEnPlan.LargeurCartouche = 180;
            ProfilColisage p = new ProfilColisage();
            p.Kit = k;
            KitSpec relu = GestionnaireProfils.Deserialiser(GestionnaireProfils.Serialiser(p)).Kit;
            Verif.Vrai(!relu.MiseEnPlan.Etapes, "étapes décochées");
            Verif.Egal(FormatFeuille.A4Paysage, relu.MiseEnPlan.Format, "format");
            Verif.Egal("Kit armoire", relu.MiseEnPlan.Titre, "titre");
            Verif.Egal(@"C:\fonds\a4.slddrt", relu.MiseEnPlan.FondDePlan, "fond de plan");
            Verif.Egal(180.0, relu.MiseEnPlan.LargeurCartouche, "cartouche");
            KitSpec copie = k.Copier();
            copie.MiseEnPlan.Titre = "Autre";
            Verif.Egal("Kit armoire", k.MiseEnPlan.Titre, "copie indépendante");
            Verif.Vrai(new KitSpec().MiseEnPlan.Actif, "par défaut, tout le contenu est coché");
        }
    }
}
