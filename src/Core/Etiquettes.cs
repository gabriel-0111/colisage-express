using System;
using System.Reflection;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Runtime.Serialization;

namespace CalageMeubles.Core
{
    [Obfuscation(Exclude = true, ApplyToMembers = true)]
    public enum FormatEtiquette
    {
        /// <summary>100 × 150 mm : le format des imprimantes d'étiquettes.</summary>
        Format100x150 = 0,
        /// <summary>A6, 105 × 148 mm.</summary>
        A6 = 1,
        /// <summary>A5, 148 × 210 mm.</summary>
        A5 = 2
    }

    /// <summary>Réglages des étiquettes d'un colis (palette ou carton) : pictogrammes de manutention et étiquette d'expédition.</summary>
    // Noms enregistrés dans les profils et parametres.json : jamais obscurcis.
    [Obfuscation(Exclude = true, ApplyToMembers = true)]
    [DataContract(Name = "Etiquettes", Namespace = "")]
    public class EtiquettesSpec
    {
        public const int MaxExemplaires = 4;
        public const double MaxGerbage = 10000;

        public EtiquettesSpec()
        {
            AppliquerValeursParDefaut();
        }

        /// <summary>Pictogramme « Fragile » (verre).</summary>
        [DataMember(Order = 1)] public bool Fragile { get; set; }
        /// <summary>Pictogramme « Haut » (deux flèches).</summary>
        [DataMember(Order = 2)] public bool Haut { get; set; }
        /// <summary>Pictogramme « Craint l'humidité » (parapluie).</summary>
        [DataMember(Order = 3)] public bool Humidite { get; set; }
        /// <summary>Pictogramme « Ne pas gerber ».</summary>
        [DataMember(Order = 4)] public bool NePasGerber { get; set; }
        /// <summary>Charge maximale à poser dessus (kg) ; 0 = pas de pictogramme « Limite de gerbage ».</summary>
        [DataMember(Order = 5)] public double GerbageMax { get; set; }
        /// <summary>Étiquette d'expédition (expéditeur, destinataire, poids, dimensions, informations d'exportation).</summary>
        [DataMember(Order = 6)] public bool Expedition { get; set; }
        [DataMember(Order = 7)] public string Expediteur { get; set; }
        [DataMember(Order = 8)] public string Destinataire { get; set; }
        [DataMember(Order = 9)] public string PaysDestination { get; set; }
        [DataMember(Order = 10)] public string PaysOrigine { get; set; }
        [DataMember(Order = 11)] public string Commande { get; set; }
        [DataMember(Order = 12)] public string Reference { get; set; }
        /// <summary>Code du système harmonisé (douane), par exemple 9403 60 pour des meubles en bois.</summary>
        [DataMember(Order = 13)] public string CodeSH { get; set; }
        [DataMember(Order = 14)] public string Incoterm { get; set; }
        [DataMember(Order = 15)] public string Remarque { get; set; }
        /// <summary>Mention « Palette traitée NIMP 15 » (emballage en bois pour l'exportation).</summary>
        [DataMember(Order = 16)] public bool Nimp15 { get; set; }
        [DataMember(Order = 17)] public FormatEtiquette Format { get; set; }
        /// <summary>Exemplaires de chaque étiquette par colis (2 = deux faces opposées).</summary>
        [DataMember(Order = 18)] public int Exemplaires { get; set; }
        /// <summary>Libellés en français et en anglais (export).</summary>
        [DataMember(Order = 19)] public bool Bilingue { get; set; }
        /// <summary>Étiquettes posées sur le colis dans l'assemblage 3D et dessinées sur la mise en plan.</summary>
        [DataMember(Order = 20)] public bool SurColis { get; set; }
        /// <summary>Face du premier exemplaire ; les suivants vont sur la face opposée, puis sur les deux autres côtés.</summary>
        [DataMember(Order = 21)] public FaceEtiquette Face { get; set; }

        public bool AvecPictogrammes
        {
            get { return Fragile || Haut || Humidite || NePasGerber || GerbageMax > 0; }
        }

        public bool Actif
        {
            get { return AvecPictogrammes || Expedition; }
        }

        /// <summary>Largeur × hauteur de l'étiquette (mm, portrait).</summary>
        public double[] Taille
        {
            get
            {
                switch (Format)
                {
                    case FormatEtiquette.A6: return new[] { 105.0, 148.0 };
                    case FormatEtiquette.A5: return new[] { 148.0, 210.0 };
                    default: return new[] { 100.0, 150.0 };
                }
            }
        }

        [OnDeserializing]
        private void AvantLecture(StreamingContext contexte)
        {
            AppliquerValeursParDefaut();
        }

        private void AppliquerValeursParDefaut()
        {
            Fragile = true;
            Haut = true;
            Humidite = true;
            NePasGerber = false;
            GerbageMax = 0;
            Expedition = true;
            PaysOrigine = "France";
            Format = FormatEtiquette.Format100x150;
            Exemplaires = 2;
            Bilingue = true;
            SurColis = true;
            Face = FaceEtiquette.Avant;
        }

        public EtiquettesSpec Copier()
        {
            return (EtiquettesSpec)MemberwiseClone();
        }
    }

    /// <summary>Ce que l'on sait du colis à étiqueter (calculé par l'add-in).</summary>
    public class InfosColis
    {
        public string Contenu { get; set; }
        public double PoidsBrut { get; set; }
        /// <summary>Poids des meubles seuls (kg), 0 si inconnu.</summary>
        public double PoidsNet { get; set; }
        public double Longueur { get; set; }
        public double Largeur { get; set; }
        public double Hauteur { get; set; }
        public int Numero { get; set; }
        public int Total { get; set; }
        public bool Palette { get; set; }
    }

    /// <summary>Une étiquette dessinée (mm, origine en bas à gauche) : traits, textes, et surfaces pleines des pictogrammes.</summary>
    public class EtiquettePlan
    {
        public EtiquettePlan(string nom, double largeur, double hauteur)
        {
            Nom = nom;
            Largeur = largeur;
            Hauteur = hauteur;
            Dessin = new DessinPlan();
            Pleins = new List<double[]>();
            Blancs = new List<double[]>();
        }

        public string Nom { get; private set; }
        public double Largeur { get; private set; }
        public double Hauteur { get; private set; }
        public DessinPlan Dessin { get; private set; }
        /// <summary>Polygones remplis en noir {x0, y0, x1, y1, …}.</summary>
        public List<double[]> Pleins { get; private set; }
        /// <summary>Polygones remplis en blanc, par-dessus les noirs (fêlure du verre…).</summary>
        public List<double[]> Blancs { get; private set; }
    }

    /// <summary>Contenu et dessin des étiquettes.</summary>
    public static partial class CalculEtiquettes
    {
        public static readonly string[] Incoterms = { "EXW", "FCA", "CPT", "CIP", "DAP", "DPU", "DDP", "FAS", "FOB", "CFR", "CIF" };
        private const double Marge = 4;

        private static CultureInfo Fr { get { return Langue.Culture; } }

        private static string Nb(double v)
        {
            return v.ToString("#,##0.#", Fr);
        }

        public static List<string> Verifier(EtiquettesSpec s)
        {
            List<string> e = new List<string>();
            if (s == null)
                return e;
            if (s.Exemplaires < 1 || s.Exemplaires > EtiquettesSpec.MaxExemplaires)
                e.Add(string.Format(Langue.T("Étiquettes : le nombre d'exemplaires par colis doit être compris entre 1 et {0}."), EtiquettesSpec.MaxExemplaires));
            if (s.GerbageMax < 0 || s.GerbageMax > EtiquettesSpec.MaxGerbage || double.IsNaN(s.GerbageMax))
                e.Add(string.Format(Fr, Langue.T("Étiquettes : la limite de gerbage doit être comprise entre 0 (aucune) et {0} kg."), Nb(EtiquettesSpec.MaxGerbage)));
            return e;
        }

        /// <summary>Remarques sur les informations manquantes (l'étiquette est quand même dessinée).</summary>
        public static List<string> Remarques(EtiquettesSpec s)
        {
            List<string> r = new List<string>();
            if (s == null || !s.Expedition)
                return r;
            if (string.IsNullOrWhiteSpace(s.Destinataire))
                r.Add(Langue.T("Le destinataire n'est pas renseigné."));
            if (string.IsNullOrWhiteSpace(s.Expediteur))
                r.Add(Langue.T("L'expéditeur n'est pas renseigné."));
            bool export = !string.IsNullOrWhiteSpace(s.PaysDestination) && !string.IsNullOrWhiteSpace(s.PaysOrigine)
                && !string.Equals(s.PaysDestination.Trim(), s.PaysOrigine.Trim(), StringComparison.OrdinalIgnoreCase);
            if (export && string.IsNullOrWhiteSpace(s.CodeSH))
                r.Add(Langue.T("Exportation : le code SH (douane) n'est pas renseigné."));
            if (export && string.IsNullOrWhiteSpace(s.Incoterm))
                r.Add(Langue.T("Exportation : l'Incoterm n'est pas renseigné."));
            return r;
        }

        /// <summary>Libellé, suivi de l'anglais si l'étiquette est bilingue et l'interface en français.</summary>
        public static string Libelle(EtiquettesSpec s, string francais)
        {
            string t = Langue.T(francais);
            string en;
            if (s.Bilingue && Langue.Courante == LangueAffichage.Francais && Langue.Anglais.TryGetValue(francais, out en) && en != francais)
                return t + " / " + en;
            return t;
        }

        /// <summary>Étiquette de manutention (si un pictogramme est coché), puis une étiquette d'expédition par colis.</summary>
        public static List<EtiquettePlan> Dessiner(EtiquettesSpec s, IList<InfosColis> colis)
        {
            List<EtiquettePlan> l = new List<EtiquettePlan>();
            if (s == null)
                return l;
            double[] t = s.Taille;
            if (s.AvecPictogrammes)
                l.Add(Manutention(s, t[0], t[1]));
            if (s.Expedition && colis != null)
                foreach (InfosColis c in colis)
                    l.Add(Expedition(s, c, t[0], t[1]));
            return l;
        }

        // ------------------------------------------------------------------ Étiquette de manutention

        private class Picto
        {
            public string Libelle;
            public Action<EtiquettePlan, double, double, double> Dessiner;
        }

        private static List<Picto> Pictos(EtiquettesSpec s)
        {
            List<Picto> l = new List<Picto>();
            if (s.Fragile)
                l.Add(new Picto { Libelle = Libelle(s, "FRAGILE"), Dessiner = Verre });
            if (s.Haut)
                l.Add(new Picto { Libelle = Libelle(s, "HAUT"), Dessiner = Fleches });
            if (s.Humidite)
                l.Add(new Picto { Libelle = Libelle(s, "CRAINT L'HUMIDITÉ"), Dessiner = Parapluie });
            if (s.NePasGerber)
                l.Add(new Picto { Libelle = Libelle(s, "NE PAS GERBER"), Dessiner = NePasGerber });
            if (s.GerbageMax > 0 && !s.NePasGerber)
            {
                string max = string.Format(Fr, "{0} kg max", Nb(s.GerbageMax));
                l.Add(new Picto { Libelle = Libelle(s, "LIMITE DE GERBAGE"), Dessiner = (e, cx, cy, c) => Gerbage(e, cx, cy, c, max) });
            }
            return l;
        }

        private static EtiquettePlan Manutention(EtiquettesSpec s, double W, double H)
        {
            EtiquettePlan e = new EtiquettePlan(Langue.T("Manutention"), W, H);
            e.Dessin.Rectangle(1, 1, W - 1, H - 1, true);
            List<Picto> pictos = Pictos(s);
            int n = pictos.Count, colonnes = n <= 2 ? 1 : 2, lignes = (n + colonnes - 1) / colonnes;
            double haut = H - Marge, larg = (W - 2 * Marge) / colonnes, cellule = (haut - Marge) / lignes;
            double texte = Math.Min(4.5, W / 30.0);
            for (int i = 0; i < n; i++)
            {
                int col = i % colonnes, lig = i / colonnes;
                // Dernier pictogramme seul sur sa ligne : centré.
                double x0 = Marge + (lig == lignes - 1 && n % colonnes == 1 && colonnes == 2 ? larg / 2 : col * larg);
                double y1 = haut - lig * cellule, y0 = y1 - cellule;
                e.Dessin.Rectangle(x0 + 1, y0 + 1, x0 + larg - 1, y1 - 1);
                List<string> mots = MiseEnPage.Envelopper(pictos[i].Libelle, larg - 4, texte);
                double hTexte = mots.Count * texte * 1.25 + 2;
                double c = Math.Min(larg - 8, cellule - hTexte - 6);
                pictos[i].Dessiner(e, x0 + larg / 2, (y0 + hTexte + y1) / 2, c);
                for (int k = 0; k < mots.Count; k++)
                    e.Dessin.Texte(x0 + larg / 2, y0 + hTexte - 1 - (k + 0.5) * texte * 1.25, mots[k], texte, Alignement.Centre, true);
            }
            return e;
        }

        private static void Plein(EtiquettePlan e, params double[] points)
        {
            e.Pleins.Add(points);
        }

        private static double[] Arc(double cx, double cy, double r, double a0, double a1, int n)
        {
            double[] p = new double[2 * (n + 1)];
            for (int i = 0; i <= n; i++)
            {
                double a = a0 + (a1 - a0) * i / n;
                p[2 * i] = cx + r * Math.Cos(a);
                p[2 * i + 1] = cy + r * Math.Sin(a);
            }
            return p;
        }

        /// <summary>Verre à pied fêlé, dans un carré de côté c centré en (cx, cy).</summary>
        public static void Verre(EtiquettePlan e, double cx, double cy, double c)
        {
            double u = c / 10;
            // Coupe : bord droit en haut, fond arrondi.
            List<double> coupe = new List<double> { cx - 2.6 * u, cy + 4.6 * u, cx + 2.6 * u, cy + 4.6 * u };
            coupe.AddRange(Arc(cx, cy + 1.6 * u, 2.6 * u, 0, -Math.PI, 16));
            Plein(e, coupe.ToArray());
            // Pied et socle.
            Plein(e, cx - 0.35 * u, cy - 1.2 * u, cx + 0.35 * u, cy - 1.2 * u, cx + 0.35 * u, cy - 4.0 * u, cx - 0.35 * u, cy - 4.0 * u);
            Plein(e, cx - 2.2 * u, cy - 4.0 * u, cx + 2.2 * u, cy - 4.0 * u, cx + 2.2 * u, cy - 4.6 * u, cx - 2.2 * u, cy - 4.6 * u);
            // Fêlure.
            e.Blancs.Add(new[] { cx - 0.4 * u, cy + 4.7 * u, cx + 0.5 * u, cy + 3.2 * u, cx - 0.3 * u, cy + 2.4 * u, cx + 0.6 * u, cy + 1.0 * u,
                cx + 0.2 * u, cy + 0.9 * u, cx - 0.8 * u, cy + 2.4 * u, cx + 0.0 * u, cy + 3.2 * u, cx - 0.9 * u, cy + 4.7 * u });
        }

        /// <summary>Deux flèches vers le haut sur un trait (« Haut »).</summary>
        public static void Fleches(EtiquettePlan e, double cx, double cy, double c)
        {
            double u = c / 10;
            foreach (double dx in new[] { -2.2 * u, 2.2 * u })
            {
                double x = cx + dx;
                Plein(e, x - 0.6 * u, cy - 3.6 * u, x + 0.6 * u, cy - 3.6 * u, x + 0.6 * u, cy + 1.6 * u, x + 1.8 * u, cy + 1.6 * u,
                    x, cy + 4.6 * u, x - 1.8 * u, cy + 1.6 * u, x - 0.6 * u, cy + 1.6 * u);
            }
            Plein(e, cx - 4.2 * u, cy - 4.0 * u, cx + 4.2 * u, cy - 4.0 * u, cx + 4.2 * u, cy - 4.7 * u, cx - 4.2 * u, cy - 4.7 * u);
        }

        /// <summary>Parapluie sous la pluie (« Craint l'humidité »).</summary>
        public static void Parapluie(EtiquettePlan e, double cx, double cy, double c)
        {
            double u = c / 10;
            Plein(e, Arc(cx, cy, 4.2 * u, 0, Math.PI, 24));
            // Manche et crosse.
            Plein(e, cx - 0.3 * u, cy, cx + 0.3 * u, cy, cx + 0.3 * u, cy - 3.6 * u, cx - 0.3 * u, cy - 3.6 * u);
            double[] crosse = Arc(cx - 0.9 * u, cy - 3.6 * u, 0.9 * u, 0, -Math.PI, 10);
            for (int i = 0; i + 3 < crosse.Length; i += 2)
                e.Dessin.Trait(crosse[i], crosse[i + 1], crosse[i + 2], crosse[i + 3], true);
            // Gouttes.
            foreach (double[] g in new[] { new[] { -3.0, 4.9 }, new[] { 0.0, 5.0 }, new[] { 3.0, 4.9 } })
            {
                double gx = cx + g[0] * u, gy = cy + g[1] * u;
                List<double> goutte = new List<double> { gx, gy - 0.3 * u };
                double[] bas = Arc(gx, gy - 0.9 * u, 0.4 * u, 0.25 * Math.PI, -1.25 * Math.PI, 10);
                goutte.AddRange(bas);
                Plein(e, goutte.ToArray());
            }
        }

        /// <summary>Colis plein, colis vide barré au-dessus (« Ne pas gerber »).</summary>
        public static void NePasGerber(EtiquettePlan e, double cx, double cy, double c)
        {
            double u = c / 10;
            Plein(e, cx - 3.4 * u, cy - 4.6 * u, cx + 3.4 * u, cy - 4.6 * u, cx + 3.4 * u, cy - 0.6 * u, cx - 3.4 * u, cy - 0.6 * u);
            e.Dessin.Rectangle(cx - 3.4 * u, cy + 0.4 * u, cx + 3.4 * u, cy + 4.4 * u, true);
            e.Dessin.Trait(cx - 4.4 * u, cy - 0.2 * u, cx + 4.4 * u, cy + 5.0 * u, true);
            e.Dessin.Trait(cx - 4.4 * u, cy + 5.0 * u, cx + 4.4 * u, cy - 0.2 * u, true);
        }

        /// <summary>Charge posée sur le colis, avec la masse maximale (« Limite de gerbage »).</summary>
        public static void Gerbage(EtiquettePlan e, double cx, double cy, double c, string max)
        {
            double u = c / 10;
            Plein(e, cx - 3.6 * u, cy - 4.6 * u, cx + 3.6 * u, cy - 4.6 * u, cx + 3.6 * u, cy - 1.2 * u, cx - 3.6 * u, cy - 1.2 * u);
            Plein(e, cx - 4.4 * u, cy - 0.8 * u, cx + 4.4 * u, cy - 0.8 * u, cx + 4.4 * u, cy - 0.3 * u, cx - 4.4 * u, cy - 0.3 * u);
            Plein(e, cx - 0.35 * u, cy + 2.6 * u, cx + 0.35 * u, cy + 2.6 * u, cx + 0.35 * u, cy + 1.2 * u, cx + 1.2 * u, cy + 1.2 * u,
                cx, cy - 0.1 * u, cx - 1.2 * u, cy + 1.2 * u, cx - 0.35 * u, cy + 1.2 * u);
            e.Dessin.Texte(cx, cy + 3.9 * u, max, Math.Max(1.8, 1.3 * u), Alignement.Centre, true);
        }

        // ------------------------------------------------------------------ Étiquette d'expédition

        /// <summary>Lignes {libellé, valeur} du tableau de l'étiquette d'expédition (vides omises, sauf poids et dimensions).</summary>
        public static List<string[]> Lignes(EtiquettesSpec s, InfosColis c)
        {
            List<string[]> l = new List<string[]>();
            Action<string, string> ajouter = (libelle, valeur) =>
            {
                if (!string.IsNullOrWhiteSpace(valeur))
                    l.Add(new[] { Libelle(s, libelle), valeur.Trim() });
            };
            ajouter("N° de commande", s.Commande);
            ajouter("Référence", s.Reference);
            ajouter("Contenu", c.Contenu);
            ajouter(c.Palette ? "Palette" : "Colis", string.Format(Fr, "{0} / {1}", c.Numero, c.Total));
            ajouter("Poids brut", string.Format(Fr, "{0:0.0} kg", c.PoidsBrut));
            if (c.PoidsNet > 0)
                ajouter("Poids net", string.Format(Fr, "{0:0.0} kg", c.PoidsNet));
            ajouter("Dimensions", string.Format(Fr, "{0} × {1} × {2} mm", Nb(c.Longueur), Nb(c.Largeur), Nb(c.Hauteur)));
            ajouter("Pays d'origine", s.PaysOrigine);
            ajouter("Code SH", s.CodeSH);
            ajouter("Incoterm", s.Incoterm);
            return l;
        }

        private static EtiquettePlan Expedition(EtiquettesSpec s, InfosColis c, double W, double H)
        {
            EtiquettePlan e = new EtiquettePlan(string.Format(Fr, Langue.T("Expédition {0} / {1}"), c.Numero, c.Total), W, H);
            DessinPlan d = e.Dessin;
            double k = W / 100.0, x0 = Marge, x1 = W - Marge, l = x1 - x0;
            d.Rectangle(1, 1, W - 1, H - 1, true);

            // Bandeau.
            double y = H - Marge;
            double hb = 9 * k;
            Plein(e, x0, y, x1, y, x1, y - hb, x0, y - hb);
            e.Dessin.Textes.Add(new TextePlan { X = W / 2, Y = y - hb / 2, Texte = Libelle(s, "EXPÉDITION"), Hauteur = 4.2 * k, Alignement = Alignement.Centre, Gras = true });
            y -= hb + 2;

            // Expéditeur.
            y = Bloc(d, Libelle(s, "Expéditeur"), s.Expediteur, x0, x1, y, 2.6 * k, 4);
            // Destinataire, en grand, avec le pays.
            List<string> dest = Lignes(s.Destinataire);
            if (!string.IsNullOrWhiteSpace(s.PaysDestination))
                dest.Add(s.PaysDestination.Trim().ToUpper(Fr));
            y = Bloc(d, Libelle(s, "Destinataire"), string.Join("\n", dest), x0, x1, y - 1.5, 3.6 * k, 6);

            // Tableau des informations.
            List<string[]> lignes = Lignes(s, c);
            // Libellé bilingue sur deux lignes (l'anglais plus petit) ; valeur sur deux lignes au plus.
            double th = 2.6 * k, te = 2.0 * k, col = Math.Round(l * 0.38, 1), interligne = 1.25;
            y -= 1.5;
            double yTable = y;
            for (int i = 0; i < lignes.Count; i++)
            {
                int coupure = lignes[i][0].IndexOf(" / ", StringComparison.Ordinal);
                string fr = coupure < 0 ? lignes[i][0] : lignes[i][0].Substring(0, coupure), en = coupure < 0 ? null : lignes[i][0].Substring(coupure + 3);
                List<string> valeur = MiseEnPage.Envelopper(lignes[i][1], l - col - 2.4, th);
                if (valeur.Count > 2)
                    valeur = new List<string> { valeur[0], MiseEnPage.Couper(string.Join(" ", valeur.Skip(1)), l - col - 2.4, th) };
                double hLibelle = th * interligne + (en != null ? te * interligne : 0), hValeur = valeur.Count * th * interligne;
                double pas = Math.Max(hLibelle, hValeur) + th * 0.7, yl = y - pas;
                d.Trait(x0, yl, x1, yl);
                double yf = y - (pas - hLibelle) / 2 - th * interligne / 2;
                d.Texte(x0 + 1.2, yf, MiseEnPage.Couper(fr, col - 2, th), th);
                if (en != null)
                    d.Texte(x0 + 1.2, yf - (th + te) * interligne / 2, MiseEnPage.Couper(en, col - 2, te), te);
                double yv = y - (pas - hValeur) / 2 - th * interligne / 2;
                for (int j = 0; j < valeur.Count; j++)
                    d.Texte(x0 + col + 1.2, yv - j * th * interligne, valeur[j], th, Alignement.Gauche, true);
                y = yl;
            }
            d.Rectangle(x0, y, x1, yTable);
            d.Trait(x0 + col, y, x0 + col, yTable);

            // Mentions.
            List<string> mentions = new List<string>();
            if (s.Nimp15 && c.Palette)
                mentions.Add(Libelle(s, "Palette traitée NIMP 15"));
            if (!string.IsNullOrWhiteSpace(s.Remarque))
                mentions.Add(s.Remarque.Trim());
            double tm = 2.4 * k;
            foreach (string m in mentions)
                foreach (string ligne in MiseEnPage.Envelopper(m, l, tm))
                {
                    y -= tm * 1.45;
                    d.Texte(x0, y, ligne, tm, Alignement.Gauche, mentions.IndexOf(m) == 0 && s.Nimp15 && c.Palette);
                }

            // Pictogrammes en pied d'étiquette.
            List<Picto> pictos = Pictos(s);
            double place = y - Marge - 2;
            if (pictos.Count > 0 && place > 10 * k)
            {
                double taille = Math.Min(Math.Min(20 * k, place - 2), (l - (pictos.Count - 1) * 2) / pictos.Count);
                double xp = W / 2 - (pictos.Count * taille + (pictos.Count - 1) * 2) / 2;
                double yc = Marge + 1 + taille / 2;
                foreach (Picto p in pictos)
                {
                    d.Rectangle(xp, yc - taille / 2, xp + taille, yc + taille / 2);
                    p.Dessiner(e, xp + taille / 2, yc, taille * 0.86);
                    xp += taille + 2;
                }
            }
            return e;
        }

        private static List<string> Lignes(string texte)
        {
            return (texte ?? "").Replace("\r", "").Split('\n').Select(x => x.Trim()).Where(x => x.Length > 0).ToList();
        }

        /// <summary>Cadre titré avec un texte de plusieurs lignes ; renvoie le bas du cadre.</summary>
        private static double Bloc(DessinPlan d, string titre, string texte, double x0, double x1, double yHaut, double hauteurTexte, int maxLignes)
        {
            double ht = hauteurTexte * 0.62;
            List<string> lignes = new List<string>();
            foreach (string l in Lignes(texte))
                lignes.AddRange(MiseEnPage.Envelopper(l, x1 - x0 - 3, hauteurTexte));
            if (lignes.Count == 0)
                lignes.Add("—");
            if (lignes.Count > maxLignes)
                lignes = lignes.Take(maxLignes).ToList();
            double y = yHaut - 1.2 - ht;
            d.Texte(x0 + 1.2, y, titre, ht, Alignement.Gauche, false);
            y -= ht * 0.6;
            foreach (string l in lignes)
            {
                y -= hauteurTexte * 1.3;
                d.Texte(x0 + 1.5, y + hauteurTexte * 0.35, l, hauteurTexte, Alignement.Gauche, true);
            }
            double bas = y - 1.5;
            d.Rectangle(x0, bas, x1, yHaut);
            return bas;
        }

        // ------------------------------------------------------------------ Colis à étiqueter

        /// <summary>Une palette par étiquette d'expédition, pour un modèle calculé.</summary>
        public static List<InfosColis> Palettes(ResultatModele r, PaletteSpec palette)
        {
            List<InfosColis> l = new List<InfosColis>();
            if (r == null || r.Erreur != null)
                return l;
            for (int i = 0; i < r.Palettes.Count; i++)
            {
                PaletteCalculee p = r.Palettes[i];
                l.Add(new InfosColis
                {
                    Contenu = string.Format(Fr, "{0} × {1}", p.NombreMeubles, r.Modele.Nom),
                    PoidsBrut = p.PoidsTotal,
                    PoidsNet = r.Modele.Poids > 0 ? p.NombreMeubles * r.Modele.Poids : 0,
                    Longueur = palette.Longueur,
                    Largeur = palette.Largeur,
                    Hauteur = p.HauteurTotale,
                    Numero = i + 1,
                    Total = r.Palettes.Count,
                    Palette = true
                });
            }
            return l;
        }

        /// <summary>Le colis d'un meuble en kit (cerclé s'il y a des cercles).</summary>
        public static List<InfosColis> Kit(KitSpec k, ResultatKit r)
        {
            List<InfosColis> l = new List<InfosColis>();
            if (k == null || r == null || !r.Valide)
                return l;
            bool cercle = r.Cerclage != null && r.Cerclage.Cercles.Count > 0;
            string nom = string.IsNullOrWhiteSpace(k.Nom) ? Langue.T("meuble en kit") : k.Nom.Trim();
            l.Add(new InfosColis
            {
                Contenu = string.Format(Fr, Langue.T("{0} en kit ({1} panneaux)"), nom, r.NombrePanneaux),
                PoidsBrut = r.PoidsTotal,
                PoidsNet = r.PoidsPanneaux + r.PoidsSachet,
                Longueur = cercle ? r.Cerclage.ColisLongueur : r.Carton.ExterieurLongueur,
                Largeur = cercle ? r.Cerclage.ColisLargeur : r.Carton.ExterieurLargeur,
                Hauteur = cercle ? r.Cerclage.ColisHauteur : r.Carton.ExterieurHauteur,
                Numero = 1,
                Total = 1
            });
            return l;
        }

        /// <summary>Kit partagé : une étiquette d'expédition par carton, numérotées « colis 1 / 2 ».</summary>
        public static List<InfosColis> Kit(ResultatPartage p)
        {
            List<InfosColis> l = new List<InfosColis>();
            if (p == null || !p.Valide)
                return l;
            foreach (CartonDuKit c in p.Cartons)
                foreach (InfosColis i in Kit(c.Spec, c.Resultat))
                {
                    i.Numero = c.Numero;
                    i.Total = p.Nombre;
                    l.Add(i);
                }
            return l;
        }

        /// <summary>Exemple : « 3 étiquettes, 2 exemplaires de chacune : 6 à imprimer ».</summary>
        public static string Resume(EtiquettesSpec s, int nombre)
        {
            if (nombre == 0)
                return Langue.T("Aucune étiquette : cochez un pictogramme ou l'étiquette d'expédition.");
            double[] t = s.Taille;
            return string.Format(Fr, Langue.T("{0} étiquette(s) de {1} × {2} mm, {3} exemplaire(s) de chacune : {4} à imprimer. Collez-les sur des faces opposées, flèches vers le haut."),
                nombre, Nb(t[0]), Nb(t[1]), s.Exemplaires, nombre * s.Exemplaires);
        }
    }
}
