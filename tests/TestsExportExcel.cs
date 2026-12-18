using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Text;
using System.Xml.Linq;
using CalageMeubles.Core;

namespace CalageMeubles.Tests
{
    /// <summary>Export Excel : un vrai classeur .xlsx (zip et XML valides), une feuille par sujet.</summary>
    public static class TestsExportExcel
    {
        private static readonly XNamespace Ns = "http://schemas.openxmlformats.org/spreadsheetml/2006/main";

        /// <summary>Écrit le classeur en mémoire et rend chaque fichier du paquet, déjà analysé en XML.</summary>
        private static Dictionary<string, XDocument> Paquet(Classeur c)
        {
            Dictionary<string, XDocument> d = new Dictionary<string, XDocument>();
            using (MemoryStream m = new MemoryStream())
            {
                c.Ecrire(m);
                m.Position = 0;
                using (ZipArchive zip = new ZipArchive(m, ZipArchiveMode.Read))
                    foreach (ZipArchiveEntry e in zip.Entries)
                        using (StreamReader r = new StreamReader(e.Open(), Encoding.UTF8))
                            d[e.FullName] = XDocument.Parse(r.ReadToEnd());
            }
            return d;
        }

        private static DonneesColisage Donnees()
        {
            DonneesColisage d = new DonneesColisage();
            d.Palette = new PaletteSpec();
            d.Modeles.Add(new ModeleMeuble { Nom = "Commode", Longueur = 800, Largeur = 500, Hauteur = 900, Poids = 30, Quantite = 10 });
            d.Modeles.Add(new ModeleMeuble { Nom = "Chevet <A&B>", Longueur = 450, Largeur = 400, Hauteur = 500, Poids = 8, Quantite = 20 });
            d.Cornieres = new CornieresSpec { Angles = true };
            return d;
        }

        [Test("Export Excel : classeur .xlsx valide, nombres en nombres, textes échappés, noms de feuilles uniques")]
        public static void Fichier()
        {
            Classeur c = new Classeur();
            FeuilleClasseur f = c.Feuille("Essai");
            f.Titre("Titre").Entete("Nom", "Valeur").Ligne("Longueur <mm> & co", 1234.5).Ligne("Oui ?", true).Ligne(null, 3);
            c.Feuille("Essai");
            c.Feuille("Un nom beaucoup trop long pour une feuille Excel : vraiment / trop");
            Verif.Egal("Essai (2)", c.Feuilles[1].Nom, "nom unique");
            Verif.Vrai(c.Feuilles[2].Nom.Length <= 31 && !c.Feuilles[2].Nom.Contains("/") && !c.Feuilles[2].Nom.Contains(":"), "nom accepté par Excel");
            Dictionary<string, XDocument> p = Paquet(c);
            foreach (string e in new[] { "[Content_Types].xml", "_rels/.rels", "xl/workbook.xml", "xl/_rels/workbook.xml.rels", "xl/styles.xml",
                "xl/worksheets/sheet1.xml", "xl/worksheets/sheet3.xml" })
                Verif.Vrai(p.ContainsKey(e), "fichier " + e);
            Verif.Egal(3, p["xl/workbook.xml"].Descendants(Ns + "sheet").Count(), "trois feuilles");
            List<XElement> cellules = p["xl/worksheets/sheet1.xml"].Descendants(Ns + "c").ToList();
            XElement nombre = cellules.Single(x => (string)x.Attribute("r") == "B3");
            Verif.Egal("1234.5", (string)nombre.Element(Ns + "v"), "nombre écrit en nombre, point décimal");
            Verif.Vrai(nombre.Attribute("t") == null, "pas de type texte");
            Verif.Egal("Longueur <mm> & co", cellules.Single(x => (string)x.Attribute("r") == "A3").Value, "texte échappé puis relu");
            Verif.Egal("1", (string)cellules.Single(x => (string)x.Attribute("r") == "A2").Attribute("s"), "en-tête stylé");
            Verif.Egal("AA", CalageMeubles.Core.Classeur.Colonne(26), "colonne 27 = AA");
        }

        [Test("Export Excel : thème SolidWorks (bandeau de titre, en-tête figé, lignes alternées, total, pied de page)")]
        public static void Theme()
        {
            Classeur c = new Classeur();
            c.Feuille("A").Titre("Titre").Entete("Nom", "Valeur", "Note").Ligne("a", 1).Ligne("b", 2).Ajouter(StyleLigne.Gras, "Total", 3);
            c.Feuille("B").Ligne("x").Vide().Entete("N").Ligne(1).Vide().Entete("M").Ligne(2);
            Dictionary<string, XDocument> p = Paquet(c);
            XDocument a = p["xl/worksheets/sheet1.xml"];
            Func<string, string> style = r => (string)a.Descendants(Ns + "c").Single(x => (string)x.Attribute("r") == r).Attribute("s");
            Verif.Egal("2", style("C1"), "le bandeau de titre couvre toutes les colonnes");
            Verif.Egal("1", style("C2"), "en-tête");
            Verif.Egal("4", style("A3"), "première ligne");
            Verif.Egal("5", style("A4"), "ligne alternée");
            Verif.Egal("5", style("C4"), "case vide quadrillée jusqu'à la largeur de l'en-tête");
            Verif.Egal("3", style("B5"), "total");
            XElement volet = a.Descendants(Ns + "pane").Single();
            Verif.Egal("2", (string)volet.Attribute("ySplit"), "titre et en-tête figés");
            Verif.Egal("0", (string)a.Descendants(Ns + "sheetView").Single().Attribute("showGridLines"), "quadrillage d'Excel masqué");
            Verif.Contient(a.Descendants(Ns + "oddFooter").Single().Value, "LENDOMER Gabriel", "pied de page signé");
            XDocument b = p["xl/worksheets/sheet2.xml"];
            Verif.Vrai(!b.Descendants(Ns + "pane").Any(), "deux tableaux : rien de figé");
            Verif.Vrai(!b.Descendants(Ns + "row").Any(x => (string)x.Attribute("r") == "2" && x.Elements().Any()), "ligne vide sans case");
            Verif.Egal("FFCE1126", (string)a.Descendants(Ns + "tabColor").Single().Attribute("rgb"), "onglet du résumé en rouge");
            Verif.Egal(7, p["xl/styles.xml"].Descendants(Ns + "cellXfs").Single().Elements().Count(), "sept styles de cellule");
        }

        [Test("Export Excel palette : résumé, modèles, résultats, palettes, plan de pose, protections, nomenclature, étapes")]
        public static void Palette()
        {
            DonneesColisage d = Donnees();
            ResultatColisage r = MoteurColisage.Calculer(d);
            Classeur c = ExportExcel.Palette(d, r, new ExportSpec(), "Essai", new DateTime(2026, 12, 18));
            List<string> noms = c.Feuilles.Select(f => f.Nom).ToList();
            Verif.Liste(new[] { "Résumé", "Modèles", "Résultats", "Palettes", "Plan de pose", "Protections", "Nomenclature", "Étapes" }, noms, "feuilles");
            FeuilleClasseur res = c.Feuilles.Single(f => f.Nom == "Résultats");
            Verif.Egal(1 + r.Modeles.Count, res.Lignes.Count, "une ligne par modèle");
            Verif.Egal(r.Modeles[0].RetenuParPalette, Convert.ToInt32(res.Lignes[1][9]), "retenu par palette");
            FeuilleClasseur pal = c.Feuilles.Single(f => f.Nom == "Palettes");
            Verif.Egal(r.NombreTotalPalettes, pal.Lignes.Count - 1, "une ligne par palette");
            FeuilleClasseur pos = c.Feuilles.Single(f => f.Nom == "Plan de pose");
            int meubles = r.Modeles.Sum(m => CalculPreparation.Pour(m, d).Couches.Sum(x => x.Meubles.Count));
            Verif.Egal(meubles, pos.Lignes.Count - 2, "une ligne par meuble posé");
            Verif.Vrai(c.Feuilles.Single(f => f.Nom == "Protections").Lignes.Any(l => l.Length > 0 && Convert.ToString(l[0]).Contains("ngle")), "cornières d'angle");
            Paquet(c);

            ExportSpec s = new ExportSpec { Saisies = false, Positions = false, Protections = false, Nomenclature = false, Etapes = false };
            Verif.Liste(new[] { "Résumé", "Résultats", "Palettes" }, ExportExcel.Palette(d, r, s, null, DateTime.Now).Feuilles.Select(f => f.Nom), "contenu décoché");
            ResultatColisage faux = new ResultatColisage();
            faux.Erreurs.Add("erreur");
            Verif.Liste(new[] { "Résumé", "Modèles" }, ExportExcel.Palette(d, faux, new ExportSpec(), null, DateTime.Now).Feuilles.Select(f => f.Nom), "sans calcul : saisies seules");
        }

        /// <summary>Titres des sections d'une feuille de colis.</summary>
        internal static List<string> Sections(FeuilleClasseur f)
        {
            return Enumerable.Range(0, f.Lignes.Count).Where(i => f.Styles[i] == StyleLigne.Section).Select(i => Convert.ToString(f.Lignes[i][0])).ToList();
        }

        /// <summary>Lignes d'une section (après son titre, jusqu'à la section suivante).</summary>
        internal static List<object[]> Bloc(FeuilleClasseur f, string debutTitre)
        {
            int i = Enumerable.Range(0, f.Lignes.Count).First(x => f.Styles[x] == StyleLigne.Section && Convert.ToString(f.Lignes[x][0]).StartsWith(debutTitre, StringComparison.Ordinal));
            List<object[]> l = new List<object[]>();
            for (i++; i < f.Lignes.Count && f.Styles[i] != StyleLigne.Section; i++)
                l.Add(f.Lignes[i]);
            return l;
        }

        [Test("Export Excel carton : une feuille par colis, avec résumé, panneaux, poids, empilage, carton, nomenclature, étapes")]
        public static void Kit()
        {
            KitSpec k = TestsKit.Armoire();
            k.CalesSachet = true;
            k.Cerclage = new CerclageCartonSpec { NombreLargeur = 2 };
            ResultatKit r = CalculKit.Calculer(k);
            Classeur c = ExportExcel.Kit(k, r, new ExportSpec(), new DateTime(2026, 12, 18));
            Verif.Liste(new[] { "Colis 1" }, c.Feuilles.Select(f => f.Nom), "une feuille pour le colis");
            FeuilleClasseur colis = c.Feuilles[0];
            Verif.Liste(new[] { "Résumé", "Panneaux", "Poids", "Empilage", "Carton", "Nomenclature", "Étapes" },
                Sections(colis).Select(x => x.Split(new[] { " — " }, StringSplitOptions.None)[0]), "sections dans l'ordre");
            Verif.Egal(r.NombrePanneaux, Bloc(colis, "Empilage").Count(l => l.Length > 2 && l[2] is int), "une ligne par panneau posé");
            Verif.Egal(Math.Round(r.PoidsTotal, 3), Convert.ToDouble(Bloc(colis, "Poids").Last(l => l.Length > 1)[1]), "poids total");
            Verif.Vrai(Bloc(colis, "Carton").Any(l => l.Length > 0 && Convert.ToString(l[0]) == "Feuillard en tout (m)"), "cerclage");
            Verif.Vrai(Bloc(colis, "Panneaux").Any(l => l.Length > 0 && Convert.ToString(l[0]) == "Poids max d'un carton (kg)"), "réglages gardés");
            Paquet(c);
            FeuilleClasseur vide = ExportExcel.Kit(new KitSpec(), CalculKit.Calculer(new KitSpec()), new ExportSpec(), DateTime.Now).Feuilles.Single();
            Verif.Liste(new[] { "Panneaux" }, Sections(vide).Select(x => x.Split(new[] { " — " }, StringSplitOptions.None)[0]), "kit vide : saisies seules");
        }
    }
}
