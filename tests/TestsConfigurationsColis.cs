using System;
using System.Collections.Generic;
using System.Linq;
using CalageMeubles.Core;

namespace CalageMeubles.Tests
{
    /// <summary>Configurations des assemblages générés pour voir l'intérieur des colis.</summary>
    public static class TestsConfigurationsColis
    {
        /// <summary>Palette, 2 couches de 4 meubles (2 rangées selon Z), 4 cornières, film, 2 cercles, 2 étiquettes.</summary>
        private static List<ComposantColis> Palette(bool avecFilm)
        {
            List<ComposantColis> c = new List<ComposantColis>();
            c.Add(new ComposantColis(FamilleComposant.Palette, 0, 144, 0, 0));
            foreach (double bas in new[] { 144.0, 644.0 })
                foreach (double z in new[] { -200.0, 200.0 })
                    for (int x = 0; x < 2; x++)
                        c.Add(new ComposantColis(FamilleComposant.Meuble, bas, bas + 500, z, 0));
            for (int i = 0; i < 4; i++)
                c.Add(new ComposantColis(FamilleComposant.Corniere, 0, 0, 0, 0));
            if (avecFilm)
                c.Add(new ComposantColis(FamilleComposant.Film, 0, 0, 0, 0));
            c.Add(new ComposantColis(FamilleComposant.Cerclage, 0, 0, 0, 0));
            c.Add(new ComposantColis(FamilleComposant.Cerclage, 0, 0, 0, 0));
            c.Add(new ComposantColis(FamilleComposant.Etiquette, 900, 1050, 400, 0));
            c.Add(new ComposantColis(FamilleComposant.Etiquette, 900, 1050, -400, 0));
            return c;
        }

        private static List<int> De(List<ComposantColis> c, FamilleComposant f)
        {
            return Enumerable.Range(0, c.Count).Where(i => c[i].Famille == f).ToList();
        }

        [Test("Configurations de la palette : sans film, charge nue, couche 1, coupe avant retiré ; colis complet intact")]
        public static void PalettePleine()
        {
            List<ComposantColis> c = Palette(true);
            List<ConfigurationColis> l = ConfigurationsColis.Palette(c);
            Verif.Liste(new[] { "01 Sans film", "02 Charge nue", "03 Couche 1", "04 Coupe, avant retiré" }, l.Select(x => x.Nom).ToArray(), "noms et ordre");

            Verif.Liste(De(c, FamilleComposant.Film).ToArray(), l[0].Supprimes.ToArray(), "sans film : le film seul");
            List<int> emballage = De(c, FamilleComposant.Film).Concat(De(c, FamilleComposant.Cerclage)).Concat(De(c, FamilleComposant.Etiquette))
                .Concat(De(c, FamilleComposant.Corniere)).OrderBy(i => i).ToList();
            Verif.Liste(emballage.ToArray(), l[1].Supprimes.ToArray(), "charge nue : film, cerclage, étiquettes, cornières");

            List<int> meubles = De(c, FamilleComposant.Meuble);
            List<int> hauts = meubles.Where(i => c[i].Bas > 500).ToList();
            Verif.Liste(emballage.Concat(hauts).OrderBy(i => i).ToArray(), l[2].Supprimes.ToArray(), "couche 1 : la couche du haut retirée");

            List<int> avant = meubles.Where(i => c[i].CentreZ > 0).ToList();
            Verif.Egal(4, avant.Count, "4 meubles à l'avant");
            Verif.Liste(emballage.Concat(avant).OrderBy(i => i).ToArray(), l[3].Supprimes.ToArray(), "coupe : rangées avant retirées");

            foreach (ConfigurationColis x in l)
            {
                Verif.Vrai(!x.Supprimes.Contains(0), x.Nom + " : la palette reste");
                Verif.Vrai(!string.IsNullOrWhiteSpace(x.Description), x.Nom + " : description");
            }
        }

        [Test("Configurations de la palette : sans film, la configuration « Sans film » n'est pas créée ; une seule couche, pas de couche")]
        public static void PaletteSimple()
        {
            List<ConfigurationColis> l = ConfigurationsColis.Palette(Palette(false));
            Verif.Egal("01 Charge nue", l[0].Nom, "numérotée depuis 01");
            Verif.Vrai(l.All(x => !x.Nom.Contains("Sans film")), "pas de « Sans film »");

            List<ComposantColis> seule = new List<ComposantColis>();
            seule.Add(new ComposantColis(FamilleComposant.Meuble, 144, 644, -200, 0));
            seule.Add(new ComposantColis(FamilleComposant.Meuble, 144, 644, 200, 0));
            seule.Add(new ComposantColis(FamilleComposant.Film, 0, 0, 0, 0));
            l = ConfigurationsColis.Palette(seule);
            Verif.Vrai(l.All(x => !x.Nom.Contains("Couche")), "une seule couche : pas de configuration par couche");
            Verif.Vrai(l.Any(x => x.Nom.Contains("Coupe")), "coupe : un des deux meubles retiré");
            Verif.Egal(0, ConfigurationsColis.Palette(new List<ComposantColis>()).Count, "assemblage vide");
        }

        private static List<DossierKit> Cartons(out ResultatPartage p)
        {
            KitSpec k = TestsKit.Armoire();
            k.PoidsMax = 30;
            p = PartageKit.Calculer(k);
            return p.Cartons.Select(c => PreparationKit.Pour(c.Spec, c.Resultat, null)).ToList();
        }

        [Test("Configurations du kit : carton retiré, panneaux et sachet, puis couche par couche ; jamais tout retiré")]
        public static void Kit()
        {
            ResultatPartage p;
            List<DossierKit> d = Cartons(out p);
            List<PieceKit> pieces = AssemblageKit.Pieces(d[0]);
            List<ComposantColis> c = ConfigurationsColis.DuKit(pieces);
            Verif.Egal(AssemblageKit.NombreComposants(pieces), c.Count, "un composant décrit par pose");
            List<ConfigurationColis> l = ConfigurationsColis.Kit(c);
            List<string> noms = l.Select(x => x.Nom.Substring(3)).ToList();
            Verif.Vrai(noms.Contains("Carton retiré"), "carton retiré");
            Verif.Vrai(noms.Contains("Couche 1"), "couche 1");

            ConfigurationColis sansCarton = l.First(x => x.Nom.EndsWith("Carton retiré"));
            foreach (int i in De(c, FamilleComposant.Carton).Concat(De(c, FamilleComposant.Feuillard)))
                Verif.Vrai(sansCarton.Supprimes.Contains(i), "carton et feuillards retirés");
            Verif.Vrai(De(c, FamilleComposant.Panneau).All(i => !sansCarton.Supprimes.Contains(i)), "panneaux gardés");

            ConfigurationColis couche1 = l.First(x => x.Nom.EndsWith("Couche 1"));
            double bas = De(c, FamilleComposant.Panneau).Min(i => c[i].Bas);
            List<int> panneaux = De(c, FamilleComposant.Panneau);
            Verif.Vrai(panneaux.Where(i => c[i].Bas <= bas + 0.5).All(i => !couche1.Supprimes.Contains(i)), "couche 1 : la première couche reste");
            Verif.Vrai(panneaux.Any(i => couche1.Supprimes.Contains(i)), "couche 1 : des panneaux au-dessus retirés");
            foreach (ConfigurationColis x in l)
                Verif.Vrai(x.Supprimes.Count < c.Count, x.Nom + " : il reste quelque chose");
            for (int i = 1; i < l.Count; i++)
                Verif.Vrai(!l[i].Supprimes.SequenceEqual(l[i - 1].Supprimes), "deux configurations de suite différentes");
        }

        [Test("Configurations de plusieurs cartons empilés : couches comptées carton par carton")]
        public static void PlusieursCartons()
        {
            ResultatPartage p;
            List<DossierKit> d = Cartons(out p);
            Verif.Vrai(p.Nombre >= 2, "kit partagé");
            List<PieceKit> pieces = AssemblageKit.Pieces(d, 50, DispositionCartons.Empiles);
            List<ComposantColis> c = ConfigurationsColis.DuKit(pieces);
            Verif.Egal(p.Nombre, c.Select(x => x.Colis).Distinct().Count(), "un numéro par carton");
            ConfigurationColis couche1 = ConfigurationsColis.Kit(c).First(x => x.Nom.EndsWith("Couche 1"));
            for (int n = 0; n < p.Nombre; n++)
            {
                List<int> panneaux = Enumerable.Range(0, c.Count).Where(i => c[i].Colis == n && c[i].Famille == FamilleComposant.Panneau).ToList();
                double bas = panneaux.Min(i => c[i].Bas);
                Verif.Vrai(panneaux.Where(i => c[i].Bas <= bas + 0.5).All(i => !couche1.Supprimes.Contains(i)),
                    "carton " + (n + 1) + " : sa première couche reste, même au-dessus d'un autre carton");
            }
        }
    }
}
