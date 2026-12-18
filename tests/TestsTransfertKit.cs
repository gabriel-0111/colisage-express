using System;
using System.Collections.Generic;
using System.Linq;
using CalageMeubles.Core;

namespace CalageMeubles.Tests
{
    /// <summary>Envoi du carton du kit vers Colisage palette.</summary>
    public static class TestsTransfertKit
    {
        [Test("Vers la palette : le carton devient un modèle à ses cotes extérieures et à son poids total")]
        public static void Modele()
        {
            KitSpec k = TestsKit.Armoire();
            ResultatKit r = CalculKit.Calculer(k);
            ModeleMeuble m = TransfertKit.EnModele(k, r);
            Verif.Egal("Armoire", m.Nom, "nom du kit");
            Verif.Vrai(m.Longueur >= r.Carton.ExterieurLongueur && m.Longueur - r.Carton.ExterieurLongueur < 0.1 + 1e-9, "longueur extérieure");
            Verif.Vrai(m.Largeur >= r.Carton.ExterieurLargeur && m.Hauteur >= r.Carton.ExterieurHauteur, "largeur et hauteur extérieures");
            Verif.Egal(Math.Round(r.PoidsTotal, 2), m.Poids, "poids total du colis");
            Verif.Vrai(m.RotationAutorisee && !m.CouchageAutorise, "à plat, peut tourner");
            Verif.Vrai(m.HauteurCdg.HasValue && m.HauteurCdg.Value > 0 && m.HauteurCdg.Value < m.Hauteur, "centre de gravité dans le carton");
            Verif.Vrai(TransfertKit.EnModele(new KitSpec(), CalculKit.Calculer(new KitSpec())) == null, "kit non calculé : rien à envoyer");
        }

        [Test("Vers la palette : cerclé, les cotes comprennent le feuillard ; sans nom, « Meuble en kit »")]
        public static void CercleEtNom()
        {
            KitSpec k = TestsKit.Armoire();
            k.Nom = "";
            k.Cerclage = new CerclageCartonSpec { NombreLargeur = 2, NombreLongueur = 1 };
            ResultatKit r = CalculKit.Calculer(k);
            ModeleMeuble m = TransfertKit.EnModele(k, r);
            Verif.Egal("Meuble en kit", m.Nom, "nom par défaut");
            Verif.Vrai(m.Hauteur >= r.Cerclage.ColisHauteur && m.Hauteur > r.Carton.ExterieurHauteur, "hauteur avec le feuillard");
        }

        [Test("Vers la palette : un modèle de même nom est mis à jour, sa quantité et son maximum gardés")]
        public static void Fusion()
        {
            List<ModeleMeuble> l = new List<ModeleMeuble>
            {
                new ModeleMeuble { Nom = "Table", Longueur = 800, Largeur = 600, Hauteur = 750 },
                new ModeleMeuble { Nom = "armoire ", Longueur = 1, Largeur = 1, Hauteur = 1, Quantite = 12, MaximumParPalette = 4 }
            };
            KitSpec k = TestsKit.Armoire();
            ModeleMeuble m = TransfertKit.EnModele(k, CalculKit.Calculer(k));
            bool remplace;
            int i = TransfertKit.Fusionner(l, m, out remplace);
            Verif.Vrai(remplace && i == 1 && l.Count == 2, "mis à jour, pas ajouté");
            Verif.Egal(m.Longueur, l[1].Longueur, "nouvelles cotes");
            Verif.Egal(12, l[1].Quantite, "quantité gardée");
            Verif.Egal((int?)4, l[1].MaximumParPalette, "maximum gardé");
            m.Nom = "Buffet";
            TransfertKit.Fusionner(l, m, out remplace);
            Verif.Vrai(!remplace && l.Count == 3, "nouveau nom : ajouté");
        }
    }
}
