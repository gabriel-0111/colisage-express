using System;
using System.Reflection;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text.RegularExpressions;

namespace CalageMeubles.Core
{
    /// <summary>Un corps solide lu dans SolidWorks : ses trois cotes (mm, dans n'importe quel ordre) et sa masse (kg, 0 = inconnue).</summary>
    public class PieceExtraite
    {
        public PieceExtraite(string nom, double a, double b, double c, double masse, bool toolbox)
        {
            Nom = nom;
            double[] d = new[] { a, b, c }.OrderByDescending(x => x).ToArray();
            Longueur = d[0];
            Largeur = d[1];
            Epaisseur = d[2];
            Masse = masse;
            Toolbox = toolbox;
        }

        public string Nom { get; private set; }
        public double Longueur { get; private set; }
        public double Largeur { get; private set; }
        public double Epaisseur { get; private set; }
        public double Masse { get; private set; }
        /// <summary>Pièce de la bibliothèque Toolbox (vis, écrou…) : toujours de la quincaillerie.</summary>
        public bool Toolbox { get; private set; }
    }

    [Obfuscation(Exclude = true, ApplyToMembers = true)]

    public enum NaturePiece { Panneau, Quincaillerie, Autre }

    public class ResultatExtraction
    {
        public ResultatExtraction()
        {
            Panneaux = new List<PanneauKit>();
            Quincaillerie = new List<string>();
            Autres = new List<string>();
        }

        public List<PanneauKit> Panneaux { get; private set; }
        public int NombrePieces { get; set; }
        public int NombrePanneaux { get; set; }
        public int NombreQuincaillerie { get; set; }
        public double MasseQuincaillerie { get; set; }
        /// <summary>Au moins une pièce de quincaillerie sans masse connue.</summary>
        public bool MasseQuincaillerieIncomplete { get; set; }
        /// <summary>« 8 × Vis » : quincaillerie regroupée par nom.</summary>
        public List<string> Quincaillerie { get; private set; }
        /// <summary>Pièces trop épaisses pour une couche de panneaux (pieds massifs, caissons…), à emballer à part.</summary>
        public List<string> Autres { get; private set; }
        public int NombreAutres { get; set; }
    }

    /// <summary>
    /// Tri des pièces d'un assemblage pour le colisage en kit : panneaux (regroupés en lignes avec quantité),
    /// quincaillerie (pour le sachet) et autres pièces.
    /// </summary>
    public static class ExtractionKit
    {
        public static NaturePiece Nature(PieceExtraite p, double epaisseurMax, double quincaillerieMax)
        {
            if (p.Toolbox)
                return NaturePiece.Quincaillerie;
            if (quincaillerieMax > 0 && p.Longueur <= quincaillerieMax + 1e-6)
                return NaturePiece.Quincaillerie;
            if (p.Epaisseur <= epaisseurMax + 1e-6)
                return NaturePiece.Panneau;
            return NaturePiece.Autre;
        }

        public static ResultatExtraction Classer(IEnumerable<PieceExtraite> pieces, double epaisseurMax, double quincaillerieMax)
        {
            ResultatExtraction r = new ResultatExtraction();
            Dictionary<string, PanneauKit> panneaux = new Dictionary<string, PanneauKit>(StringComparer.OrdinalIgnoreCase);
            List<KeyValuePair<string, int>> quincaillerie = new List<KeyValuePair<string, int>>();
            List<KeyValuePair<string, int>> autres = new List<KeyValuePair<string, int>>();

            foreach (PieceExtraite p in pieces)
            {
                if (p == null || p.Longueur <= 0)
                    continue;
                r.NombrePieces++;
                string nom = string.IsNullOrWhiteSpace(p.Nom) ? Langue.T("Panneau") : p.Nom.Trim();
                switch (Nature(p, epaisseurMax, quincaillerieMax))
                {
                    case NaturePiece.Panneau:
                        {
                            r.NombrePanneaux++;
                            double l = Math.Round(p.Longueur, 1), w = Math.Round(p.Largeur, 1), t = Math.Round(p.Epaisseur, 1);
                            double m = Math.Round(p.Masse, 2);
                            // Deux pièces identiques (même nom, mêmes cotes, même poids) font une ligne avec une quantité.
                            string cle = string.Format(CultureInfo.InvariantCulture, "{0}|{1}|{2}|{3}|{4}", nom, l, w, t, m);
                            PanneauKit existant;
                            if (panneaux.TryGetValue(cle, out existant))
                                existant.Quantite++;
                            else
                            {
                                PanneauKit k = new PanneauKit { Nom = nom, Longueur = l, Largeur = w, Epaisseur = t, Quantite = 1, Poids = m };
                                panneaux.Add(cle, k);
                                r.Panneaux.Add(k);
                            }
                            break;
                        }
                    case NaturePiece.Quincaillerie:
                        r.NombreQuincaillerie++;
                        r.MasseQuincaillerie += p.Masse;
                        if (p.Masse <= 0)
                            r.MasseQuincaillerieIncomplete = true;
                        Compter(quincaillerie, nom);
                        break;
                    default:
                        r.NombreAutres++;
                        Compter(autres, string.Format(Langue.T("{0} ({1} × {2} × {3} mm)"), nom,
                            Math.Round(p.Longueur).ToString("#,0", Langue.Culture), Math.Round(p.Largeur).ToString("#,0", Langue.Culture),
                            Math.Round(p.Epaisseur).ToString("#,0", Langue.Culture)));
                        break;
                }
            }
            r.Quincaillerie.AddRange(quincaillerie.Select(x => x.Value + " × " + x.Key));
            r.Autres.AddRange(autres.Select(x => x.Value + " × " + x.Key));
            return r;
        }

        private static void Compter(List<KeyValuePair<string, int>> liste, string nom)
        {
            int i = liste.FindIndex(x => string.Equals(x.Key, nom, StringComparison.OrdinalIgnoreCase));
            if (i < 0)
                liste.Add(new KeyValuePair<string, int>(nom, 1));
            else
                liste[i] = new KeyValuePair<string, int>(liste[i].Key, liste[i].Value + 1);
        }

        /// <summary>
        /// Nom lisible d'un composant SolidWorks : « Sous-ensemble-1/Côté gauche-2 » donne « Côté gauche »
        /// (dernier niveau, sans le numéro d'instance ni le suffixe « ^assemblage » d'une pièce virtuelle).
        /// </summary>
        public static string NomComposant(string nom)
        {
            if (string.IsNullOrWhiteSpace(nom))
                return "";
            string n = nom.Trim();
            int barre = n.LastIndexOf('/');
            if (barre >= 0)
                n = n.Substring(barre + 1);
            int chapeau = n.IndexOf('^');
            if (chapeau > 0)
                n = n.Substring(0, chapeau) + Regex.Match(n.Substring(chapeau), @"-\d+$").Value;
            n = Regex.Replace(n, @"-\d+$", "");
            return n.Trim();
        }

        /// <summary>Compte rendu court de l'extraction, pour la fenêtre Panneaux.</summary>
        public static string Resume(string document, ResultatExtraction r)
        {
            List<string> phrases = new List<string>();
            phrases.Add(string.Format(Langue.T("« {0} » : {1} pièce(s) lue(s), {2} panneau(x) en {3} ligne(s)."),
                document, r.NombrePieces, r.NombrePanneaux, r.Panneaux.Count));
            if (r.NombreQuincaillerie > 0)
                phrases.Add(string.Format(Langue.T("Quincaillerie pour le sachet : {0} pièce(s), {1:0.00} kg{2} ({3})."),
                    r.NombreQuincaillerie, r.MasseQuincaillerie, r.MasseQuincaillerieIncomplete ? Langue.T(" au moins") : "",
                    Abreger(r.Quincaillerie)));
            if (r.NombreAutres > 0)
                phrases.Add(string.Format(Langue.T("Non retenu, trop épais pour une couche : {0}. À emballer à part ou à saisir à la main."),
                    Abreger(r.Autres)));
            if (r.Panneaux.Any(p => p.Poids <= 0))
                phrases.Add(Langue.T("Certains panneaux n'ont pas de matériau : saisissez leur poids."));
            return string.Join("\n", phrases);
        }

        private static string Abreger(List<string> elements)
        {
            const int Max = 6;
            if (elements.Count <= Max)
                return string.Join(", ", elements);
            return string.Join(", ", elements.Take(Max)) + string.Format(Langue.T(" et {0} autre(s)"), elements.Count - Max);
        }
    }
}
