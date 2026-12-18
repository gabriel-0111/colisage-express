using System;
using System.Linq;
using CalageMeubles.Core;

namespace CalageMeubles.Tests
{
    public static class TestsKitProtection
    {
        private static KitSpec Etageres()
        {
            KitSpec k = new KitSpec();
            k.Sachet = false;
            k.Panneaux.Add(TestsKit.Panneau("Étagère", 800, 400, 18, 3, 4));
            return k;
        }

        [Test("Mousse : une feuille entre deux couches, la pile monte d'autant")]
        public static void MousseEntreCouches()
        {
            KitSpec k = Etageres();
            k.Mousse = true;
            k.MousseEpaisseur = 5;
            k.MousseDensite = 25;
            ResultatKit r = CalculKit.Calculer(k);
            Verif.Vrai(r.Valide, "valide");
            Verif.Egal(2, r.NombreMousses, "2 feuilles pour 3 couches");
            Verif.Egal(2, r.NombreIntercalaires, "les intercalaires en carton restent");
            Verif.Vrai(Math.Abs(r.Hauteur - (3 * 18 + 2 * (3 + 5))) < 1e-9, "hauteur 3 × 18 + 2 × (3 + 5) : " + r.Hauteur);
            Verif.Vrai(Math.Abs(r.Couches[1].Z - 26) < 1e-9, "la couche 2 est au-dessus de la mousse et de l'intercalaire");
            Verif.Vrai(Math.Abs(r.SurfaceMousses - 2 * 0.32) < 1e-9, "surface : 2 × 0,8 × 0,4 m²");
            double volume = 2 * 0.32 * 0.005;
            Verif.Vrai(Math.Abs(r.VolumeMousse - volume) < 1e-12, "volume");
            Verif.Vrai(Math.Abs(r.PoidsMousse - volume * 25) < 1e-12, "poids = volume × masse volumique");
            Verif.Vrai(Math.Abs(r.PoidsTotal - (12 + r.PoidsIntercalaires + r.PoidsMousse + r.Carton.Poids + r.PoidsCerclage)) < 1e-9, "poids total");

            k.MousseDessusDessous = true;
            k.EpaisseurIntercalaire = 0;
            r = CalculKit.Calculer(k);
            Verif.Egal(4, r.NombreMousses, "+ dessous et dessus");
            Verif.Egal(0, r.NombreIntercalaires, "intercalaire à 0 : mousse seule");
            Verif.Vrai(Math.Abs(r.Hauteur - (3 * 18 + 4 * 5)) < 1e-9, "hauteur 74 : " + r.Hauteur);
            Verif.Vrai(Math.Abs(r.Couches[0].Z - 5) < 1e-9, "la première couche est posée sur la mousse du fond");

            k.Mousse = false;
            r = CalculKit.Calculer(k);
            Verif.Egal(0, r.NombreMousses, "mousse décochée : aucune feuille");
            Verif.Vrai(Math.Abs(r.Hauteur - 54) < 1e-9, "hauteur sans rien entre les couches");
        }

        [Test("Mousse des chants : le carton est agrandi, la mousse est comptée")]
        public static void MousseChants()
        {
            KitSpec k = Etageres();
            ResultatKit sans = CalculKit.Calculer(k);
            k.MousseChants = 20;
            k.MousseDensite = 25;
            ResultatKit r = CalculKit.Calculer(k);
            Verif.Egal(800.0, r.Longueur, "la pile elle-même ne change pas");
            Verif.Egal(840.0, r.EncombrementLongueur, "800 + 2 × 20");
            Verif.Egal(440.0, r.EncombrementLargeur, "400 + 2 × 20");
            Verif.Vrai(Math.Abs(r.Carton.InterieurLongueur - (sans.Carton.InterieurLongueur + 40)) < 1e-9, "carton plus long de 40 mm");
            Verif.Vrai(Math.Abs(r.Carton.InterieurHauteur - sans.Carton.InterieurHauteur) < 1e-9, "même hauteur");
            double volume = r.Hauteur * (840 * 440 - 800 * 400) / 1e9;
            Verif.Vrai(Math.Abs(r.VolumeMousse - volume) < 1e-12, "volume de la bande autour de la pile");
            Verif.Contient(TexteKit.Rapport(k, r), "Garnir les quatre côtés", "consigne dans le rapport");
        }

        [Test("Mousse : saisies refusées et réglages relus dans un profil")]
        public static void MousseProfil()
        {
            KitSpec k = Etageres();
            k.Mousse = true;
            k.MousseEpaisseur = 0;
            Verif.Vrai(!CalculKit.Calculer(k).Valide, "épaisseur 0 refusée quand la mousse est cochée");
            k.MousseEpaisseur = 10;
            k.MousseChants = -1;
            Verif.Vrai(CalculKit.Calculer(k).Erreurs.Any(e => e.Contains("chants")), "chants négatifs refusés");
            k.MousseChants = 15;
            k.MousseDessusDessous = true;
            k.Cerclage.NombreLargeur = 2;
            k.Cerclage.Matiere = MatiereFeuillard.Polyester;
            k.Cerclage.ProtegeCoins = true;

            ProfilColisage p = new ProfilColisage();
            p.Kit = k;
            KitSpec relu = GestionnaireProfils.Deserialiser(GestionnaireProfils.Serialiser(p)).Kit;
            Verif.Vrai(relu.Mousse && relu.MousseDessusDessous, "mousse");
            Verif.Egal(10.0, relu.MousseEpaisseur, "épaisseur");
            Verif.Egal(15.0, relu.MousseChants, "chants");
            Verif.Egal(2, relu.Cerclage.NombreLargeur, "cercles");
            Verif.Vrai(relu.Cerclage.Matiere == MatiereFeuillard.Polyester && relu.Cerclage.ProtegeCoins, "feuillard");

            KitSpec copie = k.Copier();
            copie.Cerclage.NombreLargeur = 5;
            Verif.Egal(2, k.Cerclage.NombreLargeur, "copie indépendante du cerclage");
        }

        private static KitSpec FondEtPied(double epaisseurSachet)
        {
            KitSpec k = new KitSpec();
            k.Panneaux.Add(TestsKit.Panneau("Fond", 800, 400, 18, 1));
            k.Panneaux.Add(TestsKit.Panneau("Pied", 400, 400, 36, 1));
            k.Sachet = true;
            k.SachetLongueur = 200;
            k.SachetLargeur = 150;
            k.SachetEpaisseur = epaisseurSachet;
            k.CalesSachet = true;
            k.CalesDensite = 20;
            return k;
        }

        [Test("Cales en polystyrène : le vide autour du sachet dans sa couche est rempli, et au-dessus s'il est moins épais")]
        public static void CalesDansCouche()
        {
            KitSpec k = FondEtPied(30);
            ResultatKit r = CalculKit.Calculer(k);
            Verif.Vrai(r.Valide && !r.SachetDessus, "sachet dans la couche du pied (36 mm)");
            CoucheKit c = r.Couches[r.CoucheSachet];
            Verif.Vrai(r.Cales.All(x => x.Couche == c.Numero), "cales dans la couche du sachet");
            double cotes = r.Cales.Where(x => !x.SurSachet).Sum(x => x.Place.Surface);
            Verif.Vrai(Math.Abs(cotes + c.Sachet.Surface - 400 * 400) < 1e-6, "sachet et cales remplissent la zone de 400 × 400 : " + cotes);
            Verif.Vrai(r.Cales.Where(x => !x.SurSachet).All(x => Math.Abs(x.Hauteur - 36) < 1e-9 && Math.Abs(x.Z - c.Z) < 1e-9), "cales de l'épaisseur de la couche");
            Verif.Egal(0, c.Libres.Count, "plus de zone à caler en carton");
            CaleKit dessus = r.Cales.Single(x => x.SurSachet);
            Verif.Vrai(Math.Abs(dessus.Hauteur - 6) < 1e-9 && Math.Abs(dessus.Z - (c.Z + 30)) < 1e-9, "cale de 6 mm posée sur le sachet de 30 mm");
            Verif.Vrai(Math.Abs(r.PoidsCales - r.VolumeCales * 20) < 1e-12 && r.PoidsCales > 0, "poids = volume × masse volumique");
            k.CalesSachet = false;
            ResultatKit sans = CalculKit.Calculer(k);
            Verif.Egal(0, sans.Cales.Count, "sans cales");
            Verif.Vrai(Math.Abs(sans.Hauteur - r.Hauteur) < 1e-9, "les cales ne changent pas la hauteur");
            Verif.Vrai(Math.Abs(r.PoidsTotal - sans.PoidsTotal - r.PoidsCales) < 1e-9, "poids des cales dans le colis");
            Verif.Contient(TexteKit.Rapport(FondEtPied(30), r), "cale(s) en polystyrène", "rapport");
        }

        [Test("Cales en polystyrène : sachet sur la pile, un cadre de cales l'entoure ; vide trop étroit ignoré")]
        public static void CalesSurPile()
        {
            KitSpec k = FondEtPied(40);
            ResultatKit r = CalculKit.Calculer(k);
            Verif.Vrai(r.SachetDessus, "sachet trop épais : sur la pile");
            Verif.Egal(4, r.Cales.Count, "4 cales autour");
            Verif.Vrai(r.Cales.All(x => x.Couche == 0 && Math.Abs(x.Z - r.ZSachet) < 1e-9 && Math.Abs(x.Hauteur - 40) < 1e-9), "au niveau du sachet, de son épaisseur");
            Verif.Vrai(Math.Abs(r.VolumeCales - (800 * 400 - 200 * 150) * 40 / 1e9) < 1e-12, "tout le dessus sauf le sachet");
            k.CaleMin = 200;
            r = CalculKit.Calculer(k);
            Verif.Egal(0, r.Cales.Count, "vides de 125 et 150 mm plus étroits que 200 mm : pas de cale");
            Verif.Contient(TexteKit.ResumeCales(k, r), "aucun vide", "message");
            k.CaleMin = -1;
            Verif.Vrai(!CalculKit.Calculer(k).Valide, "vide minimal négatif refusé");
            ProfilColisage p = new ProfilColisage();
            p.Kit = FondEtPied(30);
            p.Kit.CaleMin = 25;
            KitSpec relu = GestionnaireProfils.Deserialiser(GestionnaireProfils.Serialiser(p)).Kit;
            Verif.Vrai(relu.CalesSachet && Math.Abs(relu.CaleMin - 25) < 1e-9 && Math.Abs(relu.CalesDensite - 20) < 1e-9, "relu du profil");
        }

        [Test("Cerclage carton : longueurs de feuillard, positions, poids et colis cerclé")]
        public static void Cerclage()
        {
            KitSpec k = new KitSpec();
            CartonKit carton = new CartonKit { ExterieurLongueur = 1200, ExterieurLargeur = 500, ExterieurHauteur = 100 };
            CerclageCartonSpec c = new CerclageCartonSpec();
            c.NombreLargeur = 2;
            c.NombreLongueur = 1;
            c.Largeur = 12;
            c.Epaisseur = 0.5;
            c.Recouvrement = 50;
            c.ProtegeCoins = true;
            ResultatCerclageCarton r = CalculCerclageCarton.Calculer(c, carton, 10);
            Verif.Egal(3, r.Cercles.Count, "3 cercles");
            CercleCarton[] largeur = r.Cercles.Where(x => x.Sens == SensCerclage.Largeur).ToArray();
            Verif.Egal(300.0, largeur[0].Position, "2 cercles répartis : à 1/4");
            Verif.Egal(900.0, largeur[1].Position, "et à 3/4 de la longueur");
            Verif.Vrai(Math.Abs(largeur[0].Developpe - (2 * (500 + 100) + 4 * 0.5 + 50)) < 1e-9, "tour du sens de la largeur : " + largeur[0].Developpe);
            CercleCarton longueur = r.Cercles.Single(x => x.Sens == SensCerclage.Longueur);
            Verif.Egal(250.0, longueur.Position, "au milieu de la largeur");
            Verif.Vrai(Math.Abs(longueur.Developpe - (2 * (1200 + 101) + 2 + 50)) < 1e-9, "par-dessus les autres : " + longueur.Developpe);
            double total = (2 * largeur[0].Developpe + longueur.Developpe) / 1000;
            Verif.Vrai(Math.Abs(r.LongueurTotale - total) < 1e-9, "longueur totale en m");
            Verif.Vrai(Math.Abs(r.Poids - total * 0.012 * 0.0005 * 910) < 1e-12, "poids : polypropylène 910 kg/m³");
            Verif.Egal(12, r.ProtegeCoins, "4 protège-coins par cercle");
            Verif.Vrai(Math.Abs(r.ColisHauteur - 102) < 1e-9, "colis cerclé : 100 + 2 épaisseurs de chaque sens vertical");
            Verif.Egal(2, r.ConseilLargeur, "1,2 m de long : 2 cercles conseillés");
            Verif.Egal(0, r.ConseilLongueur, "10 kg : pas de cercle en longueur");
            Verif.Egal(1, CalculCerclageCarton.Calculer(c, carton, 30).ConseilLongueur, "30 kg : un cercle en longueur conseillé");
            Verif.Vrai(CalculCerclageCarton.Calculer(c, carton, 45).Conseils.Any(x => x.Contains("polyester")), "colis lourd : polyester conseillé");
            Verif.Egal("Aucun cerclage.", CalculCerclageCarton.Resume(CalculCerclageCarton.Calculer(new CerclageCartonSpec(), carton, 10)), "sans cercle");
        }

        [Test("Cerclage carton : compté dans le poids du colis et dans le rapport ; saisies refusées")]
        public static void CerclageKit()
        {
            KitSpec k = TestsKit.Armoire();
            k.PoidsMax = 0;
            k.Cerclage.NombreLargeur = 3;
            k.Cerclage.ProtegeCoins = true;
            ResultatKit r = CalculKit.Calculer(k);
            Verif.Vrai(r.Valide, "valide");
            Verif.Egal(3, r.Cerclage.Cercles.Count, "3 cercles");
            Verif.Vrai(r.PoidsCerclage > 0 && Math.Abs(r.PoidsCerclage - r.Cerclage.Poids) < 1e-12, "poids du cerclage");
            Verif.Vrai(Math.Abs(r.PoidsTotal - (r.PoidsPanneaux + r.PoidsIntercalaires + r.PoidsMousse + r.PoidsSachet + r.Carton.Poids + r.PoidsCerclage)) < 1e-9, "dans le total");
            Verif.Vrai(Math.Abs(r.Cerclage.Cercles[0].Position - r.Carton.ExterieurLongueur / 6) < 1e-9, "réparti sur la longueur extérieure du carton");
            string t = TexteKit.Rapport(k, r);
            Verif.Contient(t, "Cercler le carton", "étape de cerclage");
            Verif.Contient(t, "protège-coins", "protège-coins");

            k.Cerclage.NombreLargeur = 11;
            Verif.Vrai(!CalculKit.Calculer(k).Valide, "plus de 10 cercles refusés");
            k.Cerclage.NombreLargeur = 2;
            k.Cerclage.Epaisseur = 0;
            Verif.Vrai(CalculKit.Calculer(k).Erreurs.Any(e => e.Contains("feuillard")), "épaisseur 0 refusée");
        }
    }
}
