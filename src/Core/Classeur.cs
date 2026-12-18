using System;
using System.Reflection;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Text;

namespace CalageMeubles.Core
{
    /// <summary>Style d'une ligne de classeur.</summary>
    [Obfuscation(Exclude = true, ApplyToMembers = true)]
    public enum StyleLigne
    {
        Normal = 0,
        Entete = 1,
        Titre = 2,
        Gras = 3,
        /// <summary>Titre de section dans une feuille qui en a plusieurs (une feuille par colis).</summary>
        Section = 4
    }

    /// <summary>Une feuille de classeur : des lignes de cellules (texte, nombre, booléen ou vide).</summary>
    public class FeuilleClasseur
    {
        public FeuilleClasseur(string nom)
        {
            Nom = nom;
            Lignes = new List<object[]>();
            Styles = new List<StyleLigne>();
        }

        public string Nom { get; private set; }
        public List<object[]> Lignes { get; private set; }
        public List<StyleLigne> Styles { get; private set; }

        public FeuilleClasseur Titre(string texte)
        {
            return Ajouter(StyleLigne.Titre, texte);
        }

        public FeuilleClasseur Section(string texte)
        {
            return Ajouter(StyleLigne.Section, texte);
        }

        public FeuilleClasseur Entete(params object[] cellules)
        {
            return Ajouter(StyleLigne.Entete, cellules);
        }

        public FeuilleClasseur Ligne(params object[] cellules)
        {
            return Ajouter(StyleLigne.Normal, cellules);
        }

        /// <summary>Un libellé, puis ses valeurs.</summary>
        public FeuilleClasseur Valeur(string libelle, params object[] valeurs)
        {
            return Ajouter(StyleLigne.Normal, new object[] { libelle }.Concat(valeurs).ToArray());
        }

        public FeuilleClasseur Vide()
        {
            return Ajouter(StyleLigne.Normal);
        }

        public FeuilleClasseur Ajouter(StyleLigne style, params object[] cellules)
        {
            Lignes.Add(cellules ?? new object[0]);
            Styles.Add(style);
            return this;
        }

        /// <summary>Texte d'une cellule (pour les tests et la largeur des colonnes).</summary>
        public static string Texte(object v)
        {
            if (v == null)
                return "";
            if (v is bool)
                return (bool)v ? Langue.T("oui") : Langue.T("non");
            if (v is double || v is float || v is decimal)
                return Convert.ToDouble(v).ToString("0.##", Langue.Culture);
            return Convert.ToString(v, Langue.Culture);
        }
    }

    /// <summary>
    /// Classeur Excel (.xlsx, Office Open XML) écrit sans Excel ni bibliothèque : un paquet zip de quelques fichiers XML.
    /// Les nombres restent des nombres (on peut calculer dessus dans Excel), la mise en forme reprend le thème de SolidWorks (bandeau anthracite et rouge, en-têtes gris foncé, lignes alternées).
    /// </summary>
    public class Classeur
    {
        private const string Ns = "http://schemas.openxmlformats.org/spreadsheetml/2006/main";

        public Classeur()
        {
            Feuilles = new List<FeuilleClasseur>();
        }

        public List<FeuilleClasseur> Feuilles { get; private set; }

        public FeuilleClasseur Feuille(string nom)
        {
            FeuilleClasseur f = new FeuilleClasseur(NomFeuille(nom));
            Feuilles.Add(f);
            return f;
        }

        /// <summary>Nom de feuille accepté par Excel : 31 caractères au plus, sans : \ / ? * [ ], et unique.</summary>
        private string NomFeuille(string nom)
        {
            string s = string.IsNullOrWhiteSpace(nom) ? "Feuille" : nom.Trim();
            foreach (char c in new[] { ':', '\\', '/', '?', '*', '[', ']' })
                s = s.Replace(c, '-');
            if (s.Length > 31)
                s = s.Substring(0, 31);
            string essai = s;
            for (int i = 2; Feuilles.Any(f => string.Equals(f.Nom, essai, StringComparison.OrdinalIgnoreCase)); i++)
            {
                string suffixe = " (" + i + ")";
                essai = (s.Length + suffixe.Length > 31 ? s.Substring(0, 31 - suffixe.Length) : s) + suffixe;
            }
            return essai;
        }

        public void Enregistrer(string chemin)
        {
            using (FileStream flux = new FileStream(chemin, FileMode.Create, FileAccess.Write))
                Ecrire(flux);
        }

        public void Ecrire(Stream flux)
        {
            if (Feuilles.Count == 0)
                Feuille(Langue.T("Feuille"));
            using (ZipArchive zip = new ZipArchive(flux, ZipArchiveMode.Create, true))
            {
                StringBuilder types = new StringBuilder();
                types.Append("<?xml version=\"1.0\" encoding=\"UTF-8\" standalone=\"yes\"?>");
                types.Append("<Types xmlns=\"http://schemas.openxmlformats.org/package/2006/content-types\">");
                types.Append("<Default Extension=\"rels\" ContentType=\"application/vnd.openxmlformats-package.relationships+xml\"/>");
                types.Append("<Default Extension=\"xml\" ContentType=\"application/xml\"/>");
                types.Append("<Override PartName=\"/xl/workbook.xml\" ContentType=\"application/vnd.openxmlformats-officedocument.spreadsheetml.sheet.main+xml\"/>");
                types.Append("<Override PartName=\"/xl/styles.xml\" ContentType=\"application/vnd.openxmlformats-officedocument.spreadsheetml.styles+xml\"/>");
                types.Append("<Override PartName=\"/docProps/core.xml\" ContentType=\"application/vnd.openxmlformats-package.core-properties+xml\"/>");
                for (int i = 1; i <= Feuilles.Count; i++)
                    types.Append("<Override PartName=\"/xl/worksheets/sheet" + i + ".xml\" ContentType=\"application/vnd.openxmlformats-officedocument.spreadsheetml.worksheet+xml\"/>");
                types.Append("</Types>");
                Entree(zip, "[Content_Types].xml", types.ToString());

                Entree(zip, "_rels/.rels", "<?xml version=\"1.0\" encoding=\"UTF-8\" standalone=\"yes\"?>"
                    + "<Relationships xmlns=\"http://schemas.openxmlformats.org/package/2006/relationships\">"
                    + "<Relationship Id=\"rId1\" Type=\"http://schemas.openxmlformats.org/officeDocument/2006/relationships/officeDocument\" Target=\"xl/workbook.xml\"/>"
                    + "<Relationship Id=\"rId2\" Type=\"http://schemas.openxmlformats.org/package/2006/relationships/metadata/core-properties\" Target=\"docProps/core.xml\"/>"
                    + "</Relationships>");

                // Propriétés du classeur (Fichier > Informations dans Excel) : auteur et droits de Colisage Express.
                Entree(zip, "docProps/core.xml", "<?xml version=\"1.0\" encoding=\"UTF-8\" standalone=\"yes\"?>"
                    + "<cp:coreProperties xmlns:cp=\"http://schemas.openxmlformats.org/package/2006/metadata/core-properties\""
                    + " xmlns:dc=\"http://purl.org/dc/elements/1.1/\" xmlns:dcterms=\"http://purl.org/dc/terms/\""
                    + " xmlns:xsi=\"http://www.w3.org/2001/XMLSchema-instance\">"
                    + "<dc:creator>" + Xml(Auteur.Nom) + "</dc:creator>"
                    + "<dc:description>" + Xml(Auteur.Signature) + "</dc:description>"
                    + "<cp:keywords>Colisage Express</cp:keywords>"
                    + "</cp:coreProperties>");

                StringBuilder classeur = new StringBuilder();
                classeur.Append("<?xml version=\"1.0\" encoding=\"UTF-8\" standalone=\"yes\"?>");
                classeur.Append("<workbook xmlns=\"" + Ns + "\" xmlns:r=\"http://schemas.openxmlformats.org/officeDocument/2006/relationships\"><sheets>");
                for (int i = 0; i < Feuilles.Count; i++)
                    classeur.Append("<sheet name=\"" + Xml(Feuilles[i].Nom) + "\" sheetId=\"" + (i + 1) + "\" r:id=\"rId" + (i + 1) + "\"/>");
                classeur.Append("</sheets></workbook>");
                Entree(zip, "xl/workbook.xml", classeur.ToString());

                StringBuilder liens = new StringBuilder();
                liens.Append("<?xml version=\"1.0\" encoding=\"UTF-8\" standalone=\"yes\"?>");
                liens.Append("<Relationships xmlns=\"http://schemas.openxmlformats.org/package/2006/relationships\">");
                for (int i = 1; i <= Feuilles.Count; i++)
                    liens.Append("<Relationship Id=\"rId" + i + "\" Type=\"http://schemas.openxmlformats.org/officeDocument/2006/relationships/worksheet\" Target=\"worksheets/sheet" + i + ".xml\"/>");
                liens.Append("<Relationship Id=\"rId" + (Feuilles.Count + 1) + "\" Type=\"http://schemas.openxmlformats.org/officeDocument/2006/relationships/styles\" Target=\"styles.xml\"/>");
                liens.Append("</Relationships>");
                Entree(zip, "xl/_rels/workbook.xml.rels", liens.ToString());

                Entree(zip, "xl/styles.xml", Styles());

                for (int i = 0; i < Feuilles.Count; i++)
                    Entree(zip, "xl/worksheets/sheet" + (i + 1) + ".xml", FeuilleXml(Feuilles[i], i == 0));
            }
        }

        // Thème « SolidWorks » : bandeau anthracite liseré de rouge, en-têtes gris foncé, lignes alternées gris clair,
        // police Segoe UI comme l'interface de SolidWorks et du panneau.
        private const string Anthracite = "FF2D2D30";
        private const string GrisEntete = "FF4A4A4F";
        private const string Rouge = "FFCE1126";
        private const string GrisAlterne = "FFF2F2F2";
        private const string GrisTotal = "FFE1E1E1";
        private const string Trait = "FFD0D0D0";
        private const string Texte = "FF262626";

        // Index des styles de cellule (cellXfs) ; 1 = en-tête, gardé pour la compatibilité.
        private const int XfEntete = 1, XfTitre = 2, XfTotal = 3, XfCase = 4, XfCaseAlterne = 5, XfSection = 6;

        private static string Styles()
        {
            Func<string, string> trait = couleur => "<left style=\"thin\"><color rgb=\"" + couleur + "\"/></left><right style=\"thin\"><color rgb=\"" + couleur + "\"/></right>";
            Func<string, string> plein = couleur => "<fill><patternFill patternType=\"solid\"><fgColor rgb=\"" + couleur + "\"/><bgColor indexed=\"64\"/></patternFill></fill>";
            Func<int, int, int, string, string> xf = (police, fond, bord, alignement) =>
                "<xf numFmtId=\"0\" fontId=\"" + police + "\" fillId=\"" + fond + "\" borderId=\"" + bord + "\" xfId=\"0\" applyFont=\"1\" applyFill=\"1\" applyBorder=\"1\""
                + (alignement == null ? "/>" : " applyAlignment=\"1\"><alignment " + alignement + "/></xf>");
            return "<?xml version=\"1.0\" encoding=\"UTF-8\" standalone=\"yes\"?>"
                + "<styleSheet xmlns=\"" + Ns + "\">"
                + "<fonts count=\"5\">"
                + "<font><sz val=\"10\"/><color rgb=\"" + Texte + "\"/><name val=\"Segoe UI\"/><family val=\"2\"/></font>"
                + "<font><b/><sz val=\"10\"/><color rgb=\"FFFFFFFF\"/><name val=\"Segoe UI\"/><family val=\"2\"/></font>"
                + "<font><b/><sz val=\"14\"/><color rgb=\"FFFFFFFF\"/><name val=\"Segoe UI\"/><family val=\"2\"/></font>"
                + "<font><b/><sz val=\"10\"/><color rgb=\"" + Texte + "\"/><name val=\"Segoe UI\"/><family val=\"2\"/></font>"
                + "<font><b/><sz val=\"11\"/><color rgb=\"" + Texte + "\"/><name val=\"Segoe UI\"/><family val=\"2\"/></font>"
                + "</fonts>"
                + "<fills count=\"6\"><fill><patternFill patternType=\"none\"/></fill><fill><patternFill patternType=\"gray125\"/></fill>"
                + plein(GrisEntete) + plein(Anthracite) + plein(GrisTotal) + plein(GrisAlterne) + "</fills>"
                + "<borders count=\"6\">"
                + "<border><left/><right/><top/><bottom/><diagonal/></border>"
                // 1 : en-tête, séparations claires et trait rouge dessous
                + "<border>" + trait("FF6A6A70") + "<top/><bottom style=\"thin\"><color rgb=\"" + Rouge + "\"/></bottom><diagonal/></border>"
                // 2 : bandeau de titre, liseré rouge épais dessous
                + "<border><left/><right/><top/><bottom style=\"thick\"><color rgb=\"" + Rouge + "\"/></bottom><diagonal/></border>"
                // 3 : ligne de total, trait foncé dessus
                + "<border>" + trait(Trait) + "<top style=\"medium\"><color rgb=\"" + GrisEntete + "\"/></top><bottom style=\"thin\"><color rgb=\"" + Trait + "\"/></bottom><diagonal/></border>"
                // 4 : case de tableau
                + "<border>" + trait(Trait) + "<top style=\"thin\"><color rgb=\"" + Trait + "\"/></top><bottom style=\"thin\"><color rgb=\"" + Trait + "\"/></bottom><diagonal/></border>"
                // 5 : titre de section, trait rouge moyen dessous
                + "<border><left/><right/><top/><bottom style=\"medium\"><color rgb=\"" + Rouge + "\"/></bottom><diagonal/></border>"
                + "</borders>"
                + "<cellStyleXfs count=\"1\"><xf numFmtId=\"0\" fontId=\"0\" fillId=\"0\" borderId=\"0\"/></cellStyleXfs>"
                + "<cellXfs count=\"7\">"
                + "<xf numFmtId=\"0\" fontId=\"0\" fillId=\"0\" borderId=\"0\" xfId=\"0\"/>"
                + xf(1, 2, 1, "vertical=\"center\" wrapText=\"1\"")
                + xf(2, 3, 2, "vertical=\"center\" indent=\"1\"")
                + xf(3, 4, 3, "vertical=\"center\"")
                + xf(0, 0, 4, "vertical=\"center\"")
                + xf(0, 5, 4, "vertical=\"center\"")
                + xf(4, 4, 5, "vertical=\"center\" indent=\"1\"")
                + "</cellXfs>"
                + "<cellStyles count=\"1\"><cellStyle name=\"Normal\" xfId=\"0\" builtinId=\"0\"/></cellStyles>"
                + "</styleSheet>";
        }

        private static void Entree(ZipArchive zip, string nom, string contenu)
        {
            ZipArchiveEntry e = zip.CreateEntry(nom, CompressionLevel.Optimal);
            using (StreamWriter w = new StreamWriter(e.Open(), new UTF8Encoding(false)))
                w.Write(contenu);
        }

        private static string FeuilleXml(FeuilleClasseur f, bool premiere)
        {
            StringBuilder sb = new StringBuilder();
            sb.Append("<?xml version=\"1.0\" encoding=\"UTF-8\" standalone=\"yes\"?>");
            sb.Append("<worksheet xmlns=\"" + Ns + "\">");
            // Onglet rouge pour la première feuille (résumé), gris foncé pour les autres ; impression ajustée à la largeur.
            sb.Append("<sheetPr><tabColor rgb=\"" + (premiere ? Rouge : GrisEntete) + "\"/><pageSetUpPr fitToPage=\"1\"/></sheetPr>");
            // Une seule ligne d'en-tête en haut de la feuille : elle reste visible au défilement.
            List<int> entetes = Enumerable.Range(0, f.Lignes.Count).Where(l => f.Styles[l] == StyleLigne.Entete).ToList();
            int figees = entetes.Count == 1 && entetes[0] <= 2 ? entetes[0] + 1 : 0;
            sb.Append("<sheetViews><sheetView showGridLines=\"0\" workbookViewId=\"0\">");
            if (figees > 0)
                sb.Append("<pane ySplit=\"" + figees + "\" topLeftCell=\"A" + (figees + 1) + "\" activePane=\"bottomLeft\" state=\"frozen\"/>");
            sb.Append("</sheetView></sheetViews>");
            // Largeur des colonnes d'après le contenu (les titres, sur une seule cellule, ne comptent pas).
            int colonnes = f.Lignes.Count == 0 ? 0 : f.Lignes.Max(l => l.Length);
            if (colonnes > 0)
            {
                sb.Append("<cols>");
                for (int c = 0; c < colonnes; c++)
                {
                    int largeur = 10;
                    for (int l = 0; l < f.Lignes.Count; l++)
                        if (f.Styles[l] != StyleLigne.Titre && f.Styles[l] != StyleLigne.Section && c < f.Lignes[l].Length)
                            largeur = Math.Max(largeur, FeuilleClasseur.Texte(f.Lignes[l][c]).Length + 3);
                    sb.Append("<col min=\"" + (c + 1) + "\" max=\"" + (c + 1) + "\" width=\"" + Math.Min(70, largeur).ToString(CultureInfo.InvariantCulture) + "\" customWidth=\"1\"/>");
                }
                sb.Append("</cols>");
            }
            sb.Append("<sheetData>");
            int largeurTableau = 0, rang = 0;
            for (int l = 0; l < f.Lignes.Count; l++)
            {
                object[] ligne = f.Lignes[l];
                StyleLigne sorte = f.Styles[l];
                // Nombre de cases stylées : le bandeau de titre couvre toutes les colonnes, une ligne de tableau la largeur
                // de son en-tête (cases vides comprises, pour un quadrillage régulier) ; une ligne vide reste vide.
                int cases;
                int style;
                if (sorte == StyleLigne.Titre)
                {
                    cases = Math.Max(colonnes, ligne.Length);
                    style = XfTitre;
                    largeurTableau = 0;
                }
                else if (sorte == StyleLigne.Section)
                {
                    cases = Math.Max(colonnes, ligne.Length);
                    style = XfSection;
                    largeurTableau = 0;
                }
                else if (sorte == StyleLigne.Entete)
                {
                    cases = ligne.Length;
                    style = XfEntete;
                    largeurTableau = ligne.Length;
                    rang = 0;
                }
                else if (ligne.Length == 0)
                {
                    cases = 0;
                    style = 0;
                    largeurTableau = 0;
                }
                else if (sorte == StyleLigne.Gras)
                {
                    cases = Math.Max(ligne.Length, largeurTableau);
                    style = XfTotal;
                }
                else
                {
                    cases = Math.Max(ligne.Length, largeurTableau);
                    style = rang++ % 2 == 0 ? XfCase : XfCaseAlterne;
                }
                string hauteur = sorte == StyleLigne.Titre ? " ht=\"30\" customHeight=\"1\"" : sorte == StyleLigne.Section ? " ht=\"22\" customHeight=\"1\"" : sorte == StyleLigne.Entete ? " ht=\"20\" customHeight=\"1\"" : "";
                sb.Append("<row r=\"" + (l + 1) + "\"" + hauteur + ">");
                for (int c = 0; c < cases; c++)
                {
                    object v = c < ligne.Length ? ligne[c] : null;
                    string reference = Colonne(c) + (l + 1);
                    string s = style == 0 ? "" : " s=\"" + style + "\"";
                    if (v == null)
                    {
                        if (style != 0)
                            sb.Append("<c r=\"" + reference + "\"" + s + "/>");
                        continue;
                    }
                    if (v is double || v is int || v is float || v is decimal || v is long)
                    {
                        double d = Convert.ToDouble(v, CultureInfo.InvariantCulture);
                        if (double.IsNaN(d) || double.IsInfinity(d))
                            continue;
                        sb.Append("<c r=\"" + reference + "\"" + s + "><v>" + d.ToString("R", CultureInfo.InvariantCulture) + "</v></c>");
                    }
                    else
                        sb.Append("<c r=\"" + reference + "\"" + s + " t=\"inlineStr\"><is><t xml:space=\"preserve\">" + Xml(FeuilleClasseur.Texte(v)) + "</t></is></c>");
                }
                sb.Append("</row>");
            }
            sb.Append("</sheetData>");
            // Impression : A4 paysage sur une page de large, pied de page « Colisage Express — © … » et numéro de page.
            sb.Append("<pageMargins left=\"0.5\" right=\"0.5\" top=\"0.6\" bottom=\"0.6\" header=\"0.3\" footer=\"0.3\"/>");
            sb.Append("<pageSetup paperSize=\"9\" orientation=\"landscape\" fitToWidth=\"1\" fitToHeight=\"0\"/>");
            sb.Append("<headerFooter><oddFooter>" + Xml("&L&\"Segoe UI\"&8 " + Auteur.Signature.Replace("&", "&&")
                + "&R&\"Segoe UI\"&8 " + f.Nom.Replace("&", "&&") + " — &P / &N") + "</oddFooter></headerFooter>");
            sb.Append("</worksheet>");
            return sb.ToString();
        }

        /// <summary>Lettres de colonne : 0 → A, 25 → Z, 26 → AA.</summary>
        public static string Colonne(int i)
        {
            string s = "";
            for (int n = i + 1; n > 0; n = (n - 1) / 26)
                s = (char)('A' + (n - 1) % 26) + s;
            return s;
        }

        private static string Xml(string s)
        {
            StringBuilder sb = new StringBuilder(s.Length);
            foreach (char c in s)
            {
                switch (c)
                {
                    case '&': sb.Append("&amp;"); break;
                    case '<': sb.Append("&lt;"); break;
                    case '>': sb.Append("&gt;"); break;
                    case '"': sb.Append("&quot;"); break;
                    default:
                        // Caractères de contrôle interdits en XML, sauf tabulation et retours à la ligne.
                        if (c >= 0x20 || c == '\t' || c == '\n' || c == '\r')
                            sb.Append(c);
                        break;
                }
            }
            return sb.ToString();
        }
    }
}
