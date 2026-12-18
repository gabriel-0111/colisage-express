using System;
using System.Collections.Generic;
using System.Linq;
using CalageMeubles.Core;

namespace CalageMeubles.Tests
{
    /// <summary>Sachet de quincaillerie plus épais qu'une couche : il traverse plusieurs couches superposées.</summary>
    public static class TestsSachetCouches
    {
        /// <summary>Un plateau plein, puis deux couches de 600 × 500 qui laissent chacune 400 × 500 libres ; sachet de 30 mm, panneaux de 18 mm.</summary>
        private static KitSpec Kit(bool traversant)
        {
            KitSpec k = new KitSpec();
            k.Panneaux.Add(TestsKit.Panneau("Plateau", 1000, 500, 18, 1, 8));
            k.Panneaux.Add(TestsKit.Panneau("Côté", 600, 500, 18, 2, 5));
            k.Sachet = true;
            k.SachetLongueur = 200;
            k.SachetLargeur = 150;
            k.SachetEpaisseur = 30;
            k.SachetPlusieursCouches = traversant;
            return k;
        }

        private static bool SeChevauchent(double[] a, double[] b)
        {
            return a[0] < b[1] - 1e-6 && b[0] < a[1] - 1e-6 && a[2] < b[3] - 1e-6 && b[2] < a[3] - 1e-6 && a[4] < b[5] - 1e-6 && b[4] < a[5] - 1e-6;
        }

        [Test("Sachet : trop épais pour une couche, il traverse deux couches au lieu d'aller sur la pile")]
        public static void DeuxCouches()
        {
            ResultatKit r = CalculKit.Calculer(Kit(true));
            Verif.Vrai(r.Valide, "kit valide");
            Verif.Vrai(!r.SachetDessus, "pas sur la pile");
            Verif.Egal(2, r.CouchesSachet, "deux couches traversées");
            CoucheKit bas = r.Couches[r.CoucheSachet], haut = r.Couches[r.CoucheSachet + 1];
            Verif.Vrai(bas.Sachet != null && haut.Sachet != null && !bas.SachetSuite && haut.SachetSuite, "posé dans la première, passage dans la seconde");
            Verif.Egal(bas.Sachet.X, haut.Sachet.X, "même place");
            Verif.Vrai(bas.Sachet.X >= 600 - 1e-6, "dans le vide à côté des panneaux de 600");
            ResultatKit dessus = CalculKit.Calculer(Kit(false));
            Verif.Vrai(dessus.SachetDessus, "option décochée : sur la pile");
            Verif.Vrai(r.Hauteur < dessus.Hauteur - 1e-6, "la pile est moins haute");
            Verif.Vrai(r.SurfaceIntercalaires < r.NombreIntercalaires * r.Longueur * r.Largeur / 1e6, "intercalaire découpé : moins de carton");
            Verif.Contient(TexteKit.Rapport(Kit(true), r), "traverse les couches", "le rapport l'indique");
            Verif.Contient(TexteKit.Rapport(Kit(true), r), "Découper l'intercalaire", "et demande de découper l'intercalaire");
        }

        [Test("Sachet traversant : posé une seule fois, intercalaire découpé, aucune pièce ne se chevauche")]
        public static void SansChevauchement()
        {
            KitSpec k = Kit(true);
            k.CalesSachet = true;
            k.Mousse = true;
            ResultatKit r = CalculKit.Calculer(k);
            Verif.Egal(2, r.CouchesSachet, "deux couches traversées");
            DossierKit d = PreparationKit.Pour(k, r, null);
            Verif.Egal(1, d.Elements.Count(e => e.Type == TypeElementKit.Sachet), "un seul sachet");
            ElementKit sachet = d.Elements.Single(e => e.Type == TypeElementKit.Sachet);
            Verif.Egal(30.0, sachet.H, "de son épaisseur");
            List<ElementKit> l = d.Elements.Where(e => e.Type != TypeElementKit.MousseChant).ToList();
            for (int i = 0; i < l.Count; i++)
                for (int j = i + 1; j < l.Count; j++)
                    Verif.Vrai(!SeChevauchent(l[i].Boite(0), l[j].Boite(0)), "pas de chevauchement : " + l[i].Type + " et " + l[j].Type);
            Verif.Vrai(d.Elements.Count(e => e.Type == TypeElementKit.Intercalaire) > r.NombreIntercalaires, "l'intercalaire traversé est en morceaux autour du sachet");
            Verif.Vrai(r.Cales.Any(c => c.Couche == r.CoucheSachet + 2), "cales aussi dans la seconde couche");
            Verif.Vrai(d.Etapes.Any(e => e.Consignes.Any(c => c.Contains("Laisser libre le passage du sachet"))), "étape : laisser le passage libre");
        }

        [Test("Sachet : une couche assez épaisse reste préférée, et le réglage est gardé dans le profil")]
        public static void UneCoucheEtProfil()
        {
            KitSpec k = Kit(true);
            k.SachetEpaisseur = 15;
            ResultatKit r = CalculKit.Calculer(k);
            Verif.Egal(1, r.CouchesSachet, "une seule couche suffit");
            ProfilColisage p = new ProfilColisage();
            p.Kit.SachetPlusieursCouches = false;
            Verif.Egal(false, GestionnaireProfils.Deserialiser(GestionnaireProfils.Serialiser(p)).Kit.SachetPlusieursCouches, "réglage relu");
            Verif.Egal(true, new KitSpec().SachetPlusieursCouches, "permis par défaut");
        }
    }
}
