using System;
using System.Linq;
using CalageMeubles.Core;

namespace CalageMeubles.Tests
{
    /// <summary>Styles d'emballage : caisse classique, boîte à couvercle, portefeuille (s'ouvre comme un livre).</summary>
    public static class TestsStylesCarton
    {
        private static KitSpec Spec(StyleCarton style)
        {
            KitSpec k = new KitSpec();
            k.JeuCarton = 5;
            k.EpaisseurCarton = 4;
            k.PatteCollage = 35;
            k.GrammageCarton = 0.5;
            k.Style = style;
            return k;
        }

        [Test("Styles : boîte à couvercle, fond et couvercle intégral emboîté")]
        public static void Couvercle()
        {
            CartonKit c = CalculKit.Carton(Spec(StyleCarton.Couvercle), 1000, 500, 100);
            Verif.Egal(1010.0, c.InterieurLongueur, "même intérieur que la caisse");
            Verif.Egal(110.0, c.InterieurHauteur, "intérieur h");
            Verif.Egal(1026.0, c.ExterieurLongueur, "parois doubles (fond + couvercle) : 1010 + 4 × 4");
            Verif.Egal(526.0, c.ExterieurLargeur, "extérieur l");
            Verif.Egal(118.0, c.ExterieurHauteur, "extérieur h : fond et dessus du couvercle");
            Verif.Egal(2, c.Patrons.Count, "deux feuilles : fond et couvercle");
            Verif.Egal(1238.0, c.Patrons[0].Longueur, "fond à plat : 1010 + 2 × 114");
            Verif.Egal(738.0, c.Patrons[0].Hauteur, "fond à plat : 510 + 2 × 114");
            Verif.Egal(118.0, c.HauteurCouvercle, "0 = couvercle intégral");
            Verif.Egal(1254.0, c.Patrons[1].Longueur, "couvercle : 1018 + 2 × 118");
            Verif.Egal(754.0, c.Patrons[1].Hauteur, "couvercle : 518 + 2 × 118");
            double surface = 1.238 * 0.738 + 1.254 * 0.754;
            Verif.Vrai(Math.Abs(c.Surface - surface) < 1e-9, "surface des deux feuilles");
            Verif.Vrai(Math.Abs(c.Poids - surface * 0.5) < 1e-9, "poids = surface × grammage");
        }

        [Test("Styles : couvercle partiel, moins de carton")]
        public static void CouverclePartiel()
        {
            KitSpec k = Spec(StyleCarton.Couvercle);
            k.HauteurCouvercle = 40;
            CartonKit c = CalculKit.Carton(k, 1000, 500, 100);
            Verif.Egal(40.0, c.HauteurCouvercle, "hauteur demandée");
            Verif.Egal(1098.0, c.Patrons[1].Longueur, "couvercle : 1018 + 2 × 40");
            Verif.Egal(598.0, c.Patrons[1].Hauteur, "couvercle : 518 + 2 × 40");
            Verif.Vrai(c.Surface < CalculKit.Carton(Spec(StyleCarton.Couvercle), 1000, 500, 100).Surface, "moins de carton qu'un couvercle intégral");
            k.HauteurCouvercle = 500;
            Verif.Egal(118.0, CalculKit.Carton(k, 1000, 500, 100).HauteurCouvercle, "jamais plus haut que la boîte");
            k.HauteurCouvercle = -1;
            k.Panneaux.Add(TestsKit.Panneau("Plateau", 1000, 500, 20, 1));
            Verif.Vrai(CalculKit.Verifier(k).Any(e => e.Contains("couvercle")), "hauteur négative refusée");
        }

        [Test("Styles : portefeuille, une feuille qui s'ouvre comme un livre")]
        public static void Livre()
        {
            CartonKit c = CalculKit.Carton(Spec(StyleCarton.Livre), 1000, 500, 100);
            Verif.Egal(1, c.Patrons.Count, "une seule feuille");
            Verif.Egal(1026.0, c.ExterieurLongueur, "rabats d'extrémité doubles aux bouts");
            Verif.Egal(518.0, c.ExterieurLargeur, "parois simples à l'avant et à l'arrière");
            Verif.Egal(114.0, c.Rabat, "côtés = hauteur intérieure + épaisseur");
            Verif.Egal(1246.0, c.PatronLongueur, "1010 + 8 + 2 × 114");
            Verif.Egal(1256.0, c.PatronHauteur, "fond + dessus (2 × 514) + dos et rabat avant (2 × 114)");
            Verif.Vrai(Math.Abs(c.Surface - 1.246 * 1.256) < 1e-9, "surface");
        }

        [Test("Styles : les caisses classiques gardent leur patron, une seule feuille")]
        public static void Classiques()
        {
            CartonKit c = CalculKit.Carton(Spec(StyleCarton.CaisseAmericaine), 1000, 500, 100);
            Verif.Egal(1, c.Patrons.Count, "une feuille");
            Verif.Egal(1018.0, c.ExterieurLongueur, "parois simples");
            Verif.Egal(3091.0, c.Patrons[0].Longueur, "patron inchangé");
        }

        [Test("Styles : consignes de montage et de fermeture propres à chaque style")]
        public static void Consignes()
        {
            foreach (StyleCarton s in new[] { StyleCarton.CaisseAmericaine, StyleCarton.Couvercle, StyleCarton.Livre })
            {
                KitSpec k = TestsKit.Armoire();
                k.Style = s;
                ResultatKit r = CalculKit.Calculer(k);
                Verif.Vrai(r.Valide, "kit valide");
                DossierKit d = PreparationKit.Pour(k, r, null);
                EtapePreparation fermer = d.Etapes.First(e => e.Titre == Langue.T("Fermer le carton"));
                string texte = string.Join(" ", fermer.Consignes);
                if (s == StyleCarton.Couvercle)
                    Verif.Contient(texte, "couvercle", "on emboîte le couvercle");
                else if (s == StyleCarton.Livre)
                    Verif.Contient(texte, "livre", "on rabat le dessus comme un livre");
                else
                    Verif.Contient(texte, "rabats du dessus", "caisse classique");
                Verif.Contient(TexteKit.Rapport(k, r), TexteKit.NomStyle(s), "le rapport nomme le style");
                Verif.Vrai(d.Nomenclature.Count(l => l.Cle == "CT") == (s == StyleCarton.Couvercle ? 2 : 1), "pièces de carton dans la nomenclature");
            }
        }

        [Test("Styles : le style et la hauteur du couvercle sont gardés dans le profil")]
        public static void Profil()
        {
            ProfilColisage p = new ProfilColisage();
            p.Kit.Style = StyleCarton.Livre;
            p.Kit.HauteurCouvercle = 55;
            ProfilColisage lu = GestionnaireProfils.Deserialiser(GestionnaireProfils.Serialiser(p));
            Verif.Egal(StyleCarton.Livre, lu.Kit.Style, "style");
            Verif.Egal(55.0, lu.Kit.HauteurCouvercle, "hauteur du couvercle");
        }
    }
}
