using System.Linq;
using CalageMeubles.Core;

namespace CalageMeubles.Tests
{
    /// <summary>
    /// Jeux de données communs.
    /// Palette Europe 1200 × 800, plateau 144 mm, 25 kg, hauteur max 1800 mm, charge max 1000 kg.
    ///
    /// Commode 600 × 400 × 500 mm, 30 kg : 4 par couche (2 × 2), 3 couches ((1800 − 144) / 500 = 3,3),
    ///   charge 33 → maximum possible 12, limité par la hauteur.
    /// Buffet : mêmes dimensions, 150 kg : charge 1000 / 150 = 6,7 → maximum possible 6, limité par la charge.
    /// </summary>
    public static class Jeu
    {
        public static PaletteSpec Palette()
        {
            return new PaletteSpec();
        }

        public static ModeleMeuble Meuble(string nom, double longueur, double largeur, double hauteur, double poids, int quantite)
        {
            ModeleMeuble m = new ModeleMeuble();
            m.Nom = nom;
            m.Longueur = longueur;
            m.Largeur = largeur;
            m.Hauteur = hauteur;
            m.Poids = poids;
            m.Quantite = quantite;
            m.RotationAutorisee = true;
            return m;
        }

        public static ModeleMeuble Commode(int quantite)
        {
            return Meuble("Commode", 600, 400, 500, 30, quantite);
        }

        public static ModeleMeuble Buffet(int quantite)
        {
            return Meuble("Buffet", 600, 400, 500, 150, quantite);
        }

        public static ModeleMeuble AvecMaximum(ModeleMeuble m, int? maximum)
        {
            m.MaximumParPalette = maximum;
            return m;
        }

        public static ResultatModele Calculer(ModeleMeuble m, int? maximumGlobal)
        {
            return Calculer(m, maximumGlobal, Palette());
        }

        public static ResultatModele Calculer(ModeleMeuble m, int? maximumGlobal, PaletteSpec palette)
        {
            ResultatColisage r = CalculerTout(maximumGlobal, palette, m);
            Verif.Vrai(r.Valide, "Données refusées : " + string.Join(" | ", r.Erreurs));
            return r.Modeles.Single();
        }

        public static ResultatColisage CalculerTout(int? maximumGlobal, PaletteSpec palette, params ModeleMeuble[] modeles)
        {
            DonneesColisage d = new DonneesColisage();
            d.Palette = palette;
            d.MaximumGlobalParPalette = maximumGlobal;
            d.Modeles.AddRange(modeles);
            return MoteurColisage.Calculer(d);
        }

        public static int[] Repartition(ResultatModele r)
        {
            return r.Palettes.Select(p => p.NombreMeubles).ToArray();
        }
    }
}
