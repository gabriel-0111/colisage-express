using System;
using System.Collections.Generic;
using System.Linq;
using CalageMeubles.Core;

namespace CalageMeubles.Tests
{
    public static class TestsKit
    {
        public static PanneauKit Panneau(string nom, double l, double w, double t, int q, double poids = 0)
        {
            return new PanneauKit { Nom = nom, Longueur = l, Largeur = w, Epaisseur = t, Quantite = q, Poids = poids };
        }

        private static KitSpec Kit(params PanneauKit[] panneaux)
        {
            KitSpec k = new KitSpec();
            k.Sachet = false;
            k.Panneaux.AddRange(panneaux);
            return k;
        }

        /// <summary>Armoire démontée : 2 côtés, dessus, fond, dos fin, 3 étagères, 2 portes.</summary>
        public static KitSpec Armoire()
        {
            KitSpec k = new KitSpec();
            k.Nom = "Armoire";
            k.Panneaux.Add(Panneau("Côté", 1800, 500, 18, 2, 12));
            k.Panneaux.Add(Panneau("Porte", 1780, 395, 18, 2, 9));
            k.Panneaux.Add(Panneau("Dessus", 800, 500, 18, 2, 5.5));
            k.Panneaux.Add(Panneau("Étagère", 764, 480, 18, 3, 5));
            k.Panneaux.Add(Panneau("Dos", 1790, 790, 3, 1, 3.5));
            k.Panneaux.Add(Panneau("Socle", 764, 80, 18, 2, 0.8));
            return k;
        }

        [Test("Kit : un panneau seul, le carton l'entoure avec le jeu demandé")]
        public static void PanneauSeul()
        {
            ResultatKit r = CalculKit.Calculer(Kit(Panneau("Plateau", 400, 1200, 25, 1, 8)));
            Verif.Vrai(r.Valide, "valide");
            Verif.Egal(1, r.Couches.Count, "une couche");
            Verif.Egal(1200.0, r.Longueur, "le côté le plus long en longueur");
            Verif.Egal(400.0, r.Largeur, "largeur");
            Verif.Egal(25.0, r.Hauteur, "hauteur");
            Verif.Egal(0, r.NombreIntercalaires, "pas d'intercalaire pour un seul panneau");
            Verif.Vrai(r.Couches[0].Panneaux[0].Tourne, "saisi 400 × 1200 : posé tourné");
            Verif.Egal(1210.0, r.Carton.InterieurLongueur, "intérieur = pile + 2 × 5 mm");
            Verif.Egal(35.0, r.Carton.InterieurHauteur, "hauteur intérieure");
        }

        [Test("Kit : un intercalaire en carton entre deux couches, et dessus/dessous si demandé")]
        public static void Intercalaires()
        {
            KitSpec k = Kit(Panneau("Étagère", 800, 400, 18, 3));
            ResultatKit r = CalculKit.Calculer(k);
            Verif.Egal(3, r.Couches.Count, "3 couches");
            Verif.Egal(2, r.NombreIntercalaires, "2 intercalaires");
            Verif.Vrai(Math.Abs(r.Hauteur - (3 * 18 + 2 * 3)) < 1e-9, "hauteur 3 × 18 + 2 × 3 : " + r.Hauteur);
            Verif.Vrai(Math.Abs(r.Couches[1].Z - 21) < 1e-9, "la couche 2 commence au-dessus de l'intercalaire");
            Verif.Vrai(Math.Abs(r.SurfaceIntercalaires - 2 * 0.32) < 1e-9, "surface : 2 × 0,8 × 0,4 m²");
            k.IntercalairesDessusDessous = true;
            r = CalculKit.Calculer(k);
            Verif.Egal(4, r.NombreIntercalaires, "+ dessous et dessus");
            Verif.Vrai(Math.Abs(r.Hauteur - 66) < 1e-9, "hauteur 66 : " + r.Hauteur);
            Verif.Vrai(Math.Abs(r.Couches[0].Z - 3) < 1e-9, "la première couche est posée sur l'intercalaire du fond");
        }

        [Test("Kit : les petits panneaux se rangent côte à côte dans une même couche")]
        public static void CoteACote()
        {
            ResultatKit r = CalculKit.Calculer(Kit(Panneau("Fond", 800, 400, 18, 1), Panneau("Tiroir", 400, 390, 18, 2)));
            Verif.Egal(2, r.Couches.Count, "le fond, puis les 2 tiroirs côte à côte");
            Verif.Egal(2, r.Couches[1].Panneaux.Count, "2 tiroirs dans la couche 2");
            Verif.Vrai(Math.Abs(r.Hauteur - 39) < 1e-9, "hauteur 18 + 3 + 18 : " + r.Hauteur);
            Verif.Vrai(Math.Abs(r.Couches[1].Libres.Sum(l => l.Surface) - 800 * 10) < 1e-6, "reste une bande de 800 × 10 mm à caler");
        }

        [Test("Kit : aucun chevauchement, tout dans le fond, chaque panneau posé une fois")]
        public static void SansChevauchement()
        {
            KitSpec k = Armoire();
            k.Sachet = true;
            ResultatKit r = CalculKit.Calculer(k);
            Verif.Vrai(r.Valide, "valide");
            Verif.Egal(k.Panneaux.Sum(p => p.Quantite), r.Couches.Sum(c => c.Panneaux.Count), "tous les panneaux");
            Verif.Liste(Enumerable.Range(1, r.NombrePanneaux), r.Couches.SelectMany(c => c.Panneaux).Select(p => p.Numero), "numéros 1 à n, de bas en haut");
            foreach (CoucheKit c in r.Couches)
            {
                List<RectangleKit> rects = c.Panneaux.Select(p => p.Place).ToList();
                if (c.Sachet != null)
                    rects.Add(c.Sachet);
                foreach (RectangleKit a in rects)
                    Verif.Vrai(a.X >= -1e-6 && a.Y >= -1e-6 && a.X + a.Longueur <= r.Longueur + 1e-6 && a.Y + a.Largeur <= r.Largeur + 1e-6,
                        "couche " + c.Numero + " : dans le fond");
                for (int i = 0; i < rects.Count; i++)
                    for (int j = i + 1; j < rects.Count; j++)
                    {
                        RectangleKit a = rects[i], b = rects[j];
                        bool separes = a.X + a.Longueur <= b.X + 1e-6 || b.X + b.Longueur <= a.X + 1e-6 || a.Y + a.Largeur <= b.Y + 1e-6 || b.Y + b.Largeur <= a.Y + 1e-6;
                        Verif.Vrai(separes, "couche " + c.Numero + " : pas de chevauchement");
                    }
                foreach (PanneauPlace p in c.Panneaux)
                    Verif.Vrai(p.Panneau.Epaisseur <= c.Epaisseur + 1e-9, "épaisseur de couche");
            }
            Verif.Vrai(r.Couches.Zip(r.Couches.Skip(1), (a, b) => b.Z >= a.Z + a.Epaisseur - 1e-9).All(x => x), "couches empilées sans se croiser");
            // Les 2 côtés et le dos font le fond : le dos (1790 × 790) donne la largeur.
            Verif.Egal(1800.0, r.Longueur, "longueur du plus grand panneau");
            Verif.Egal(790.0, r.Largeur, "largeur du plus large");
        }

        [Test("Kit : le sachet de quincaillerie va dans une zone libre assez épaisse, sinon sur la pile")]
        public static void Sachet()
        {
            KitSpec k = Kit(Panneau("Fond", 800, 400, 18, 1), Panneau("Pied", 400, 400, 36, 1));
            k.Sachet = true;
            k.SachetLongueur = 200;
            k.SachetLargeur = 150;
            k.SachetEpaisseur = 30;
            ResultatKit sans = CalculKit.Calculer(Kit(Panneau("Fond", 800, 400, 18, 1), Panneau("Pied", 400, 400, 36, 1)));
            ResultatKit r = CalculKit.Calculer(k);
            Verif.Vrai(!r.SachetDessus, "dans la couche du pied (36 mm), à côté de lui");
            Verif.Egal(1, r.CoucheSachet, "couche 2");
            Verif.Vrai(Math.Abs(r.Hauteur - sans.Hauteur) < 1e-9, "la pile ne monte pas");

            k.SachetEpaisseur = 40;
            r = CalculKit.Calculer(k);
            Verif.Vrai(r.SachetDessus, "trop épais pour la zone libre : sur la pile");
            Verif.Vrai(Math.Abs(r.Hauteur - (sans.Hauteur + 3 + 40)) < 1e-9, "intercalaire puis sachet sur la pile : " + r.Hauteur);
            Verif.Egal(sans.NombreIntercalaires + 1, r.NombreIntercalaires, "un intercalaire sous le sachet");
        }

        [Test("Kit : carton FEFCO 0201 et 0203, patron à plat, surface et poids")]
        public static void Carton()
        {
            KitSpec k = new KitSpec();
            k.JeuCarton = 5;
            k.EpaisseurCarton = 4;
            k.PatteCollage = 35;
            k.GrammageCarton = 0.5;
            CartonKit c = CalculKit.Carton(k, 1000, 500, 100);
            Verif.Egal(1010.0, c.InterieurLongueur, "intérieur L");
            Verif.Egal(510.0, c.InterieurLargeur, "intérieur l");
            Verif.Egal(110.0, c.InterieurHauteur, "intérieur h");
            Verif.Egal(1018.0, c.ExterieurLongueur, "extérieur L");
            Verif.Egal(118.0, c.ExterieurHauteur, "extérieur h");
            Verif.Egal(3091.0, c.PatronLongueur, "patron : 2 × (1010 + 510) + 4 × 4 + 35");
            Verif.Egal(259.0, c.Rabat, "0201 : rabat = moitié de la largeur + épaisseur");
            Verif.Egal(636.0, c.PatronHauteur, "patron : 110 + 8 + 2 × 259");
            Verif.Vrai(Math.Abs(c.Poids - 3.091 * 0.636 * 0.5) < 1e-9, "poids = surface × grammage");
            k.Style = StyleCarton.RabatsRecouvrants;
            c = CalculKit.Carton(k, 1000, 500, 100);
            Verif.Egal(514.0, c.Rabat, "0203 : rabat = toute la largeur + épaisseur");
            Verif.Egal(1146.0, c.PatronHauteur, "patron 0203");
        }

        [Test("Kit : poids total du colis et carton trop lourd")]
        public static void Poids()
        {
            KitSpec k = Armoire();
            k.Sachet = true;
            k.SachetPoids = 0.6;
            ResultatKit r = CalculKit.Calculer(k);
            double panneaux = k.Panneaux.Sum(p => p.Poids * p.Quantite);
            Verif.Vrai(Math.Abs(r.PoidsPanneaux - panneaux) < 1e-9, "poids des panneaux");
            Verif.Vrai(Math.Abs(r.PoidsTotal - (panneaux + r.PoidsIntercalaires + 0.6 + r.Carton.Poids)) < 1e-9, "somme");
            Verif.Vrai(r.TropLourd, "plus de 30 kg : signalé");
            Verif.Vrai(r.Remarques.Any(x => x.Contains("plusieurs cartons")), "conseil de partager le kit");
            k.PoidsMax = 0;
            Verif.Vrai(!CalculKit.Calculer(k).TropLourd, "0 = non vérifié");
        }

        [Test("Kit : saisies refusées avec un message clair")]
        public static void Refus()
        {
            Verif.Vrai(!CalculKit.Calculer(new KitSpec()).Valide, "aucun panneau");
            ResultatKit r = CalculKit.Calculer(Kit(Panneau("Côté", 0, 500, 18, 2)));
            Verif.Vrai(r.Erreurs.Any(e => e.Contains("« Côté »")), "dimension nulle : " + string.Join(" | ", r.Erreurs));
            Verif.Vrai(!CalculKit.Calculer(Kit(Panneau("Côté", 800, 500, 18, 0))).Valide, "toutes les quantités à 0");
            Verif.Contient(TexteKit.Rapport(new KitSpec(), CalculKit.Calculer(new KitSpec())), "Calcul impossible", "rapport");
        }

        [Test("Kit : le rapport donne les couches, les intercalaires, le sachet et le carton")]
        public static void Rapport()
        {
            KitSpec k = Armoire();
            ResultatKit r = CalculKit.Calculer(k);
            string t = TexteKit.Rapport(k, r);
            Verif.Contient(t, "Couche 1", "couches");
            Verif.Contient(t, "intercalaire", "intercalaires");
            Verif.Contient(t, "Sachet de quincaillerie", "sachet");
            Verif.Contient(t, "Patron à plat", "patron");
            Verif.Contient(t, "FEFCO 0201", "style");
        }
    }
}
