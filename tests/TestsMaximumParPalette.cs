using System.Linq;
using CalageMeubles.Core;

namespace CalageMeubles.Tests
{
    /// <summary>Les cinq tests demandés pour le « Nombre maximum de meubles par palette ».</summary>
    public static class TestsMaximumParPalette
    {
        [Test("Champ vide : pas de limite, l'add-in cherche le maximum possible")]
        public static void ChampVide()
        {
            int? valeur;
            string erreur;
            Verif.Vrai(ValidationMaximum.Analyser("", ValidationMaximum.LibelleGlobal, out valeur, out erreur), "champ vide accepté");
            Verif.Egal(null, valeur, "champ vide = pas de limite");
            Verif.Vrai(ValidationMaximum.Analyser("   ", ValidationMaximum.LibelleGlobal, out valeur, out erreur), "espaces acceptés");
            Verif.Egal(null, valeur, "espaces = pas de limite");

            ResultatModele r = Jeu.Calculer(Jeu.Commode(12), null);
            Verif.Egal(null, r.MaximumDemande, "maximum demandé");
            Verif.Egal(SourceMaximum.Aucun, r.SourceMaximum, "source du maximum");
            Verif.Egal(12, r.MaximumPossible, "maximum possible");
            Verif.Egal(12, r.RetenuParPalette, "retenu par palette");
            Verif.Liste(new[] { Contrainte.Hauteur }, r.ContraintesLimitantes, "contraintes");
            Verif.Egal("Maximum demandé : aucun. Possible : 12. Limité par la hauteur maximale.", r.Synthese, "synthèse");
            Verif.Liste(new[] { 12 }, Jeu.Repartition(r), "palettes");
        }

        [Test("Maximum inférieur à la capacité réelle : le maximum saisi est retenu")]
        public static void MaximumInferieurALaCapacite()
        {
            ResultatModele r = Jeu.Calculer(Jeu.Commode(8), 8);
            Verif.Egal(8, r.MaximumDemande, "maximum demandé");
            Verif.Egal(12, r.MaximumPossible, "maximum possible");
            Verif.Egal(8, r.RetenuParPalette, "retenu par palette");
            Verif.Liste(new[] { Contrainte.MaximumSaisi }, r.ContraintesLimitantes, "contraintes");
            Verif.Egal("Maximum demandé : 8. Possible : 12. Limité par le maximum saisi.", r.Synthese, "synthèse");
            Verif.Liste(new[] { 8 }, Jeu.Repartition(r), "palettes");
        }

        [Test("Maximum supérieur à la capacité réelle : on en met moins, la contrainte physique est affichée")]
        public static void MaximumSuperieurALaCapacite()
        {
            ResultatModele r = Jeu.Calculer(Jeu.Buffet(6), 8);
            Verif.Egal(8, r.MaximumDemande, "maximum demandé");
            Verif.Egal(6, r.MaximumPossible, "maximum possible");
            Verif.Egal(6, r.RetenuParPalette, "retenu par palette");
            Verif.Liste(new[] { Contrainte.Charge }, r.ContraintesLimitantes, "contraintes");
            Verif.Egal("Maximum demandé : 8. Possible : 6. Limité par la charge de la palette.", r.Synthese, "synthèse (exemple du cahier des charges)");

            ResultatModele haut = Jeu.Calculer(Jeu.Commode(12), 50);
            Verif.Egal(12, haut.RetenuParPalette, "commode, maximum 50 : retenu");
            Verif.Egal("Maximum demandé : 50. Possible : 12. Limité par la hauteur maximale.", haut.Synthese, "commode, maximum 50 : synthèse");
        }

        [Test("Maximum égal à la capacité réelle : les deux limites sont affichées")]
        public static void MaximumEgalALaCapacite()
        {
            ResultatModele r = Jeu.Calculer(Jeu.Buffet(6), 6);
            Verif.Egal(6, r.RetenuParPalette, "retenu par palette");
            Verif.Liste(new[] { Contrainte.MaximumSaisi, Contrainte.Charge }, r.ContraintesLimitantes, "contraintes");
            Verif.Egal("Maximum demandé : 6. Possible : 6. Limité par le maximum saisi et la charge de la palette.", r.Synthese, "synthèse");
        }

        [Test("Quantité supérieure au maximum : le reste est réparti sur d'autres palettes")]
        public static void QuantiteSuperieureAuMaximum()
        {
            ResultatModele r = Jeu.Calculer(Jeu.Commode(20), 8);
            Verif.Liste(new[] { 8, 8, 4 }, Jeu.Repartition(r), "20 commodes, maximum 8");
            Verif.Egal(3, r.NombrePalettes, "nombre de palettes");
            Verif.Egal(20, r.Palettes.Sum(p => p.NombreMeubles), "aucun meuble oublié");

            Verif.Liste(new[] { 8, 8 }, Jeu.Repartition(Jeu.Calculer(Jeu.Commode(16), 8)), "16 commodes, maximum 8");

            // La capacité réelle (6) passe avant le maximum saisi (8).
            Verif.Liste(new[] { 6, 6, 6, 2 }, Jeu.Repartition(Jeu.Calculer(Jeu.Buffet(20), 8)), "20 buffets, maximum 8 mais 6 possibles");

            // Sans maximum : palettes pleines.
            Verif.Liste(new[] { 12, 8 }, Jeu.Repartition(Jeu.Calculer(Jeu.Commode(20), null)), "20 commodes, sans maximum");

            ResultatModele pal = Jeu.Calculer(Jeu.Commode(20), 8);
            Verif.Liste(new[] { 1, 2, 3 }, pal.Palettes.Select(p => p.Numero), "numérotation des palettes");
        }

        [Test("Maximum par modèle combiné au maximum global : le plus petit s'applique")]
        public static void MaximumParModeleCombineAuGlobal()
        {
            ResultatModele a = Jeu.Calculer(Jeu.AvecMaximum(Jeu.Commode(20), 5), 8);
            Verif.Egal(5, a.MaximumDemande, "global 8, modèle 5 : maximum demandé");
            Verif.Egal(SourceMaximum.Modele, a.SourceMaximum, "global 8, modèle 5 : source");
            Verif.Liste(new[] { 5, 5, 5, 5 }, Jeu.Repartition(a), "global 8, modèle 5 : palettes");
            Verif.Egal("Maximum demandé : 5. Possible : 12. Limité par le maximum saisi pour ce modèle.", a.Synthese, "global 8, modèle 5 : synthèse");

            ResultatModele b = Jeu.Calculer(Jeu.AvecMaximum(Jeu.Commode(10), 6), 4);
            Verif.Egal(4, b.MaximumDemande, "global 4, modèle 6 : maximum demandé");
            Verif.Egal(SourceMaximum.Global, b.SourceMaximum, "global 4, modèle 6 : source");
            Verif.Liste(new[] { 4, 4, 2 }, Jeu.Repartition(b), "global 4, modèle 6 : palettes");
            Verif.Egal("Maximum demandé : 4. Possible : 12. Limité par le maximum saisi.", b.Synthese, "global 4, modèle 6 : synthèse");

            ResultatModele c = Jeu.Calculer(Jeu.AvecMaximum(Jeu.Commode(10), 5), 5);
            Verif.Egal(SourceMaximum.GlobalEtModele, c.SourceMaximum, "global 5, modèle 5 : source");

            ResultatModele d = Jeu.Calculer(Jeu.AvecMaximum(Jeu.Commode(10), 7), null);
            Verif.Egal(7, d.MaximumDemande, "global vide, modèle 7 : maximum demandé");
            Verif.Egal(SourceMaximum.Modele, d.SourceMaximum, "global vide, modèle 7 : source");

            // Les maxima saisis ne dépassent jamais la capacité réelle.
            ResultatModele e = Jeu.Calculer(Jeu.AvecMaximum(Jeu.Buffet(10), 20), 8);
            Verif.Egal(6, e.RetenuParPalette, "global 8, modèle 20, capacité 6 : retenu");
            Verif.Liste(new[] { Contrainte.Charge }, e.ContraintesLimitantes, "global 8, modèle 20, capacité 6 : contraintes");

            // Plusieurs modèles dans le même calcul.
            ModeleMeuble chevet = Jeu.Meuble("Chevet", 600, 400, 500, 30, 20);
            ResultatColisage tout = Jeu.CalculerTout(8, Jeu.Palette(),
                Jeu.AvecMaximum(Jeu.Commode(20), 5), chevet, Jeu.AvecMaximum(Jeu.Buffet(10), 10));
            Verif.Vrai(tout.Valide, "calcul multi-modèles valide");
            Verif.Liste(new[] { 5, 5, 5, 5 }, Jeu.Repartition(tout.Modeles[0]), "commode (modèle 5, global 8)");
            Verif.Liste(new[] { 8, 8, 4 }, Jeu.Repartition(tout.Modeles[1]), "chevet (modèle vide, global 8)");
            Verif.Liste(new[] { 6, 4 }, Jeu.Repartition(tout.Modeles[2]), "buffet (modèle 10, global 8, capacité 6)");
            Verif.Egal(9, tout.NombreTotalPalettes, "total des palettes");
            Verif.Liste(Enumerable.Range(1, 9), tout.Modeles.SelectMany(m => m.Palettes).Select(p => p.Numero), "numérotation continue");
        }

        [Test("Le maximum saisi ne permet jamais de dépasser une autre contrainte")]
        public static void JamaisAuDelaDesContraintes()
        {
            PaletteSpec p = Jeu.Palette();
            foreach (ModeleMeuble modele in new[] { Jeu.Commode(37), Jeu.Buffet(37) })
            {
                for (int max = 1; max <= 30; max++)
                {
                    ResultatModele r = Jeu.Calculer(modele.Copier(), max, p);
                    Verif.Vrai(r.RetenuParPalette <= max, modele.Nom + " : retenu ≤ maximum saisi " + max);
                    Verif.Vrai(r.RetenuParPalette <= r.MaximumPossible, modele.Nom + " : retenu ≤ possible");
                    Verif.Egal(37, r.Palettes.Sum(x => x.NombreMeubles), modele.Nom + " : quantité complète");
                    foreach (PaletteCalculee pal in r.Palettes)
                    {
                        Verif.Vrai(pal.NombreMeubles <= max, modele.Nom + " : palette ≤ maximum");
                        Verif.Vrai(pal.HauteurTotale <= p.HauteurMaxTotale, modele.Nom + " : hauteur respectée");
                        Verif.Vrai(pal.PoidsTotal - p.PoidsPalette <= p.ChargeMax, modele.Nom + " : charge respectée");
                    }
                }
            }
        }
    }
}
