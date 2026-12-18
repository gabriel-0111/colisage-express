using System.Collections.Generic;
using System.Linq;
using CalageMeubles.Core;

namespace CalageMeubles.Tests
{
    public static class TestsExtractionKit
    {
        /// <summary>Pièces lues dans un assemblage d'armoire : cotes dans le désordre, comme le repère des pièces.</summary>
        public static List<PieceExtraite> Assemblage()
        {
            return new List<PieceExtraite>
            {
                new PieceExtraite("P1", 18, 1800, 500, 12, false),
                new PieceExtraite("P1", 500, 18, 1800, 12, false),
                new PieceExtraite("P2", 790, 1790, 3, 3.5, false),
                new PieceExtraite("P3", 480, 764, 18, 0, false),
                new PieceExtraite("P3", 480, 764, 18, 0, false),
                new PieceExtraite("P3", 480, 764, 18, 0, false),
                new PieceExtraite("V1", 4, 4, 16, 0.002, true),
                new PieceExtraite("V1", 4, 4, 16, 0.002, true),
                new PieceExtraite("T1", 8, 8, 30, 0.001, false),
                new PieceExtraite("H1", 110, 50, 15, 0, false),
                new PieceExtraite("F1", 80, 80, 700, 2.4, false)
            };
        }

        [Test("Extraction : panneaux regroupés avec leur quantité, cotes remises en longueur × largeur × épaisseur")]
        public static void Panneaux()
        {
            ResultatExtraction r = ExtractionKit.Classer(Assemblage(), 50, 150);
            Verif.Egal(11, r.NombrePieces, "pièces lues");
            Verif.Egal(6, r.NombrePanneaux, "panneaux");
            Verif.Egal(3, r.Panneaux.Count, "lignes");
            PanneauKit p1 = r.Panneaux[0];
            Verif.Egal("P1", p1.Nom, "nom");
            Verif.Egal(2, p1.Quantite, "deux côtés identiques en une ligne");
            Verif.Egal(1800.0, p1.Longueur, "longueur");
            Verif.Egal(500.0, p1.Largeur, "largeur");
            Verif.Egal(18.0, p1.Epaisseur, "épaisseur");
            Verif.Egal(12.0, p1.Poids, "poids");
            Verif.Egal(3.0, r.Panneaux[1].Epaisseur, "le dos fin est un panneau");
            Verif.Egal(3, r.Panneaux[2].Quantite, "trois étagères");
        }

        [Test("Extraction : Toolbox et petites pièces dans le sachet, pièces épaisses à part")]
        public static void Tri()
        {
            ResultatExtraction r = ExtractionKit.Classer(Assemblage(), 50, 150);
            Verif.Egal(4, r.NombreQuincaillerie, "2 vis, 1 tourillon, 1 charnière");
            Verif.Egal(0.005, System.Math.Round(r.MasseQuincaillerie, 3), "masse de la quincaillerie");
            Verif.Vrai(r.MasseQuincaillerieIncomplete, "la charnière n'a pas de masse");
            Verif.Egal("2 × V1", r.Quincaillerie[0], "vis regroupées");
            Verif.Egal(1, r.NombreAutres, "le pied massif");
            Verif.Vrai(r.Autres[0].StartsWith("1 × F1"), "pied listé");

            // Seuil à 0 : seule la Toolbox va au sachet ; la charnière (15 mm) devient un panneau.
            ResultatExtraction t = ExtractionKit.Classer(Assemblage(), 50, 0);
            Verif.Egal(2, t.NombreQuincaillerie, "seulement les vis");
            Verif.Vrai(t.Panneaux.Any(p => p.Nom == "H1"), "charnière classée panneau");
            // Épaisseur max relevée : le pied devient un panneau.
            Verif.Egal(0, ExtractionKit.Classer(Assemblage(), 100, 150).NombreAutres, "pied accepté à 100 mm");
            Verif.Egal(NaturePiece.Panneau, ExtractionKit.Nature(new PieceExtraite("x", 800, 400, 50, 1, false), 50, 150), "épaisseur max incluse");
        }

        [Test("Extraction : nom du composant sans numéro d'instance ni sous-assemblage")]
        public static void Noms()
        {
            Verif.Egal("Côté gauche", ExtractionKit.NomComposant("Caisson-1/Côté gauche-2"), "sous-assemblage");
            Verif.Egal("Étagère", ExtractionKit.NomComposant("Étagère-12"), "instance");
            Verif.Egal("Dos", ExtractionKit.NomComposant("Dos^Armoire-1"), "pièce virtuelle");
            Verif.Egal("Plan 2-1 bis", ExtractionKit.NomComposant("Plan 2-1 bis"), "tiret au milieu gardé");
            Verif.Egal("", ExtractionKit.NomComposant(null), "vide");
        }

        [Test("Extraction : réglages enregistrés dans les profils")]
        public static void Profil()
        {
            ProfilColisage p = new ProfilColisage();
            p.Nom = "Kit";
            p.Kit.ExtractionEpaisseurMax = 40;
            p.Kit.ExtractionQuincaillerieMax = 0;
            p.Kit.ExtractionSachet = false;
            ProfilColisage relu = GestionnaireProfils.Deserialiser(GestionnaireProfils.Serialiser(p));
            Verif.Egal(40.0, relu.Kit.ExtractionEpaisseurMax, "épaisseur max");
            Verif.Egal(0.0, relu.Kit.ExtractionQuincaillerieMax, "seuil quincaillerie");
            Verif.Vrai(!relu.Kit.ExtractionSachet, "sachet");
            Verif.Egal(50.0, new KitSpec().ExtractionEpaisseurMax, "valeur par défaut");
            Verif.Egal(250.0, GestionnaireProfils.Deserialiser("{\"Nom\":\"Ancien\",\"Kit\":{\"Nom\":\"A\"}}").Kit.ExtractionQuincaillerieMax, "ancien profil");
        }
    }
}
