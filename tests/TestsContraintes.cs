using System;
using System.Collections.Generic;
using System.Linq;
using CalageMeubles.Core;

namespace CalageMeubles.Tests
{
    /// <summary>Identification de la contrainte qui limite le résultat.</summary>
    public static class TestsContraintes
    {
        [Test("Surface : un meuble trop grand pour la palette est signalé")]
        public static void Surface()
        {
            ResultatModele r = Jeu.Calculer(Jeu.Meuble("Armoire", 1300, 900, 600, 80, 2), 4);
            Verif.Egal(0, r.MaximumPossible, "possible");
            Verif.Liste(new[] { Contrainte.Surface }, r.ContraintesLimitantes, "contraintes");
            Verif.Contient(r.Erreur, "ne tient pas sur la palette", "explication");
            Verif.Egal(0, r.NombrePalettes, "aucune palette");
            Verif.Egal("Maximum demandé : 4. Possible : 0. Limité par la surface de la palette.", r.Synthese, "synthèse");
        }

        [Test("Surface et gerbage : meuble non gerbable, une seule couche")]
        public static void SurfaceEtGerbage()
        {
            ModeleMeuble m = Jeu.Commode(4);
            m.NiveauxMax = 1;
            ResultatModele r = Jeu.Calculer(m, null);
            Verif.Egal(4, r.MaximumPossible, "possible");
            Verif.Liste(new[] { Contrainte.Surface, Contrainte.Gerbage }, r.ContraintesLimitantes, "contraintes");
            Verif.Egal("Maximum demandé : aucun. Possible : 4. Limité par la surface de la palette et le gerbage.", r.Synthese, "synthèse");
        }

        [Test("Gerbage : deux niveaux au plus")]
        public static void Gerbage()
        {
            ModeleMeuble m = Jeu.Commode(8);
            m.NiveauxMax = 2;
            ResultatModele r = Jeu.Calculer(m, 10);
            Verif.Egal(8, r.MaximumPossible, "possible");
            Verif.Liste(new[] { Contrainte.Gerbage }, r.ContraintesLimitantes, "contraintes");
            Verif.Egal("Maximum demandé : 10. Possible : 8. Limité par le gerbage.", r.Synthese, "synthèse");
        }

        [Test("Hauteur : un meuble plus haut que la hauteur disponible est signalé")]
        public static void HauteurTropGrande()
        {
            ResultatModele r = Jeu.Calculer(Jeu.Meuble("Colonne", 600, 400, 1700, 40, 1), null);
            Verif.Egal(0, r.MaximumPossible, "possible");
            Verif.Liste(new[] { Contrainte.Hauteur }, r.ContraintesLimitantes, "contraintes");
            Verif.Contient(r.Erreur, "dépasse la hauteur disponible", "explication");
        }

        [Test("Charge : un meuble plus lourd que la charge maximale est signalé")]
        public static void ChargeTropLourde()
        {
            ResultatModele r = Jeu.Calculer(Jeu.Meuble("Coffre-fort", 600, 400, 500, 1200, 1), null);
            Verif.Egal(0, r.MaximumPossible, "possible");
            Verif.Liste(new[] { Contrainte.Charge }, r.ContraintesLimitantes, "contraintes");
            Verif.Contient(r.Erreur, "dépasse la charge maximale", "explication");
        }

        [Test("Centre de gravité (hauteur) : limite le nombre de meubles")]
        public static void CentreDeGraviteHauteur()
        {
            // Palette 25 kg dont le CdG est à 72 mm ; commodes de 30 kg centrées à 394, 894 puis 1394 mm.
            // 9 meubles : (1800 + 4×30×394 + 4×30×894 + 30×1394) / 295 = 671,8 mm ≤ 700
            // 10 meubles : 240000 / 325 = 738,5 mm > 700
            PaletteSpec p = Jeu.Palette();
            p.HauteurMaxCdg = 700;
            ResultatModele r = Jeu.Calculer(Jeu.Commode(9), 12, p);
            Verif.Egal(9, r.MaximumPossible, "possible");
            Verif.Egal(9, r.RetenuParPalette, "retenu");
            Verif.Liste(new[] { Contrainte.CentreGravite }, r.ContraintesLimitantes, "contraintes");
            Verif.Egal("Maximum demandé : 12. Possible : 9. Limité par le centre de gravité.", r.Synthese, "synthèse");
            Verif.Vrai(Math.Abs(r.Palettes[0].HauteurCdg - 198180.0 / 295.0) < 0.01, "hauteur du CdG calculée : " + r.Palettes[0].HauteurCdg);
            Verif.Vrai(r.Palettes[0].ExcentrationCdg < 0.01, "le meuble seul en haut est recentré");
        }

        [Test("Centre de gravité (décalage) : un maximum qui déséquilibre la palette est réduit")]
        public static void CentreDeGraviteDecalage()
        {
            // 7 commodes = 4 + 3 en haut : impossible à centrer (décalage ≈ 46 mm). 6 = 4 + 2 opposées : centré.
            PaletteSpec p = Jeu.Palette();
            p.ExcentrationMaxCdg = 10;
            ResultatModele r = Jeu.Calculer(Jeu.Commode(14), 7, p);
            Verif.Egal(12, r.MaximumPossible, "possible (12 est équilibré)");
            Verif.Egal(6, r.RetenuParPalette, "retenu");
            Verif.Liste(new[] { Contrainte.CentreGravite }, r.ContraintesLimitantes, "contraintes");
            Verif.Contient(string.Join(" ", r.Avertissements), "7 meubles donneraient une palette déséquilibrée", "avertissement");
            Verif.Vrai(r.Palettes.All(x => x.CdgConforme), "toutes les palettes sont conformes");
            Verif.Liste(new[] { 6, 6, 2 }, Jeu.Repartition(r), "répartition");
        }

        [Test("Plan de couche : pose mixte quand elle loge plus de colis")]
        public static void PlanMixte()
        {
            // 500 × 300 sur 1200 × 800 : 4 en grille simple, 6 en mixte (2 en long + 4 pivotés).
            PlanCouche mixte = PlanCouche.Calculer(1200, 800, 500, 300, true);
            Verif.Egal(6, mixte.Nombre, "pose mixte");
            VerifierSansChevauchement(mixte, 1200, 800);

            PlanCouche simple = PlanCouche.Calculer(1200, 800, 500, 300, false);
            Verif.Egal(4, simple.Nombre, "sans rotation");
            VerifierSansChevauchement(simple, 1200, 800);

            PlanCouche pivote = PlanCouche.Calculer(1200, 800, 800, 300, true);
            Verif.Egal(4, pivote.Nombre, "pivoté (4 × 1)");
            VerifierSansChevauchement(pivote, 1200, 800);
        }

        [Test("Débord autorisé : élargit la surface utile")]
        public static void Debord()
        {
            PaletteSpec p = Jeu.Palette();
            ModeleMeuble m = Jeu.Meuble("Table", 650, 420, 300, 20, 4);
            m.RotationAutorisee = false;
            Verif.Egal(1, Jeu.Calculer(m.Copier(), null, p).ParCouche, "sans débord : 1 × 1");
            p.DebordMax = 50;
            Verif.Egal(4, Jeu.Calculer(m.Copier(), null, p).ParCouche, "débord 50 mm : 2 × 2 sur 1300 × 900");
        }

        private static void VerifierSansChevauchement(PlanCouche plan, double longueur, double largeur)
        {
            List<double[]> rects = new List<double[]>();
            foreach (Emplacement e in plan.Emplacements)
            {
                double dx, dz;
                plan.Encombrement(e, out dx, out dz);
                double[] r = { e.X - dx / 2, e.X + dx / 2, e.Z - dz / 2, e.Z + dz / 2 };
                Verif.Vrai(r[0] >= -longueur / 2 - 1e-6 && r[1] <= longueur / 2 + 1e-6 && r[2] >= -largeur / 2 - 1e-6 && r[3] <= largeur / 2 + 1e-6,
                    "colis hors de la palette");
                rects.Add(r);
            }
            for (int i = 0; i < rects.Count; i++)
                for (int j = i + 1; j < rects.Count; j++)
                {
                    double recouvrementX = Math.Min(rects[i][1], rects[j][1]) - Math.Max(rects[i][0], rects[j][0]);
                    double recouvrementZ = Math.Min(rects[i][3], rects[j][3]) - Math.Max(rects[i][2], rects[j][2]);
                    Verif.Vrai(recouvrementX <= 1e-6 || recouvrementZ <= 1e-6, "deux colis se chevauchent");
                }
        }
    }
}
