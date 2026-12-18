using System;
using System.Reflection;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;

namespace CalageMeubles.Core
{
    [Obfuscation(Exclude = true, ApplyToMembers = true)]
    public enum Alignement
    {
        Gauche,
        Centre
    }

    /// <summary>Une ligne de texte sur la feuille (mm). Y = milieu de la ligne ; X = début (Gauche) ou milieu (Centre).</summary>
    public class TextePlan
    {
        public double X { get; set; }
        public double Y { get; set; }
        public string Texte { get; set; }
        public double Hauteur { get; set; }
        public Alignement Alignement { get; set; }
        public bool Gras { get; set; }
        /// <summary>Rotation (radians) : π/2 pour un texte vertical, lu de bas en haut.</summary>
        public double Angle { get; set; }

        public double Largeur
        {
            get { return Texte.Length * Hauteur * MiseEnPage.LargeurCaractere; }
        }

        /// <summary>Encombrement estimé {x0, y0, x1, y1} (mm).</summary>
        public double[] Emprise()
        {
            double l = Largeur, h = Hauteur * 1.2;
            bool vertical = Math.Abs(Math.Sin(Angle)) > 0.5;
            double w = vertical ? h : l, t = vertical ? l : h;
            double x0 = Alignement == Alignement.Centre || vertical ? X - w / 2 : X;
            return new[] { x0, Y - t / 2, x0 + w, Y + t / 2 };
        }
    }

    /// <summary>Traits, cercles et textes à dessiner sur une feuille (mm, origine en bas à gauche de la feuille).</summary>
    public class DessinPlan
    {
        public DessinPlan()
        {
            Traits = new List<double[]>();
            TraitsEpais = new List<double[]>();
            Cercles = new List<double[]>();
            Textes = new List<TextePlan>();
        }

        /// <summary>{x1, y1, x2, y2}.</summary>
        public List<double[]> Traits { get; private set; }
        public List<double[]> TraitsEpais { get; private set; }
        /// <summary>{cx, cy, rayon}.</summary>
        public List<double[]> Cercles { get; private set; }
        public List<TextePlan> Textes { get; private set; }

        public void Trait(double x1, double y1, double x2, double y2, bool epais = false)
        {
            (epais ? TraitsEpais : Traits).Add(new[] { x1, y1, x2, y2 });
        }

        public void Rectangle(double x0, double y0, double x1, double y1, bool epais = false)
        {
            Trait(x0, y0, x1, y0, epais);
            Trait(x1, y0, x1, y1, epais);
            Trait(x1, y1, x0, y1, epais);
            Trait(x0, y1, x0, y0, epais);
        }

        public void Cercle(double cx, double cy, double rayon)
        {
            Cercles.Add(new[] { cx, cy, rayon });
        }

        public TextePlan Texte(double x, double y, string texte, double hauteur, Alignement alignement = Alignement.Gauche, bool gras = false)
        {
            TextePlan t = new TextePlan();
            t.X = x;
            t.Y = y;
            t.Texte = texte;
            t.Hauteur = hauteur;
            t.Alignement = alignement;
            t.Gras = gras;
            Textes.Add(t);
            return t;
        }

        public void Ajouter(DessinPlan autre)
        {
            Traits.AddRange(autre.Traits);
            TraitsEpais.AddRange(autre.TraitsEpais);
            Cercles.AddRange(autre.Cercles);
            Textes.AddRange(autre.Textes);
        }

        /// <summary>
        /// Moins de traits à envoyer à SolidWorks, même dessin : traits de longueur nulle ôtés, traits alignés qui se chevauchent
        /// ou se touchent réunis en un seul, parties de traits fins recouvertes par un trait épais ôtées. Retourne le nombre de traits ôtés.
        /// </summary>
        public int Simplifier()
        {
            int avant = Traits.Count + TraitsEpais.Count;
            Dictionary<string, List<double[]>> epais = Fusionner(TraitsEpais);
            Dictionary<string, List<double[]>> fins = Fusionner(Traits);
            TraitsEpais.Clear();
            Traits.Clear();
            foreach (KeyValuePair<string, List<double[]>> l in epais)
                foreach (double[] i in l.Value)
                    TraitsEpais.Add(Segment(l.Key, i));
            foreach (KeyValuePair<string, List<double[]>> l in fins)
            {
                List<double[]> reste = l.Value;
                List<double[]> dessous;
                if (epais.TryGetValue(l.Key, out dessous))
                    reste = Soustraire(reste, dessous);
                foreach (double[] i in reste)
                    Traits.Add(Segment(l.Key, i));
            }
            return avant - Traits.Count - TraitsEpais.Count;
        }

        private const double PasDroite = 0.01, PasAngle = 1e-4;

        /// <summary>Clé de la droite portant le trait (angle et distance à l'origine arrondis), et ses abscisses sur cette droite.</summary>
        private static string Droite(double[] t, out double a0, out double a1)
        {
            double dx = t[2] - t[0], dy = t[3] - t[1];
            double angle = Math.Atan2(dy, dx);
            if (angle < -PasAngle / 2)
                angle += Math.PI;
            if (angle >= Math.PI - PasAngle / 2)
                angle -= Math.PI;
            long ka = (long)Math.Round(angle / PasAngle);
            double th = ka * PasAngle, c = Math.Cos(th), s = Math.Sin(th);
            long kd = (long)Math.Round((-s * t[0] + c * t[1]) / PasDroite);
            double u0 = c * t[0] + s * t[1], u1 = c * t[2] + s * t[3];
            a0 = Math.Min(u0, u1);
            a1 = Math.Max(u0, u1);
            return ka.ToString(CultureInfo.InvariantCulture) + ";" + kd.ToString(CultureInfo.InvariantCulture);
        }

        private static double[] Segment(string cle, double[] i)
        {
            string[] p = cle.Split(';');
            double th = long.Parse(p[0], CultureInfo.InvariantCulture) * PasAngle, d = long.Parse(p[1], CultureInfo.InvariantCulture) * PasDroite;
            double c = Math.Cos(th), s = Math.Sin(th);
            return new[] { c * i[0] - s * d, s * i[0] + c * d, c * i[1] - s * d, s * i[1] + c * d };
        }

        /// <summary>Intervalles réunis de chaque droite.</summary>
        private static Dictionary<string, List<double[]>> Fusionner(List<double[]> traits)
        {
            Dictionary<string, List<double[]>> parDroite = new Dictionary<string, List<double[]>>();
            foreach (double[] t in traits)
            {
                if (Math.Abs(t[2] - t[0]) < 1e-6 && Math.Abs(t[3] - t[1]) < 1e-6)
                    continue;
                double a0, a1;
                string cle = Droite(t, out a0, out a1);
                List<double[]> l;
                if (!parDroite.TryGetValue(cle, out l))
                    parDroite[cle] = l = new List<double[]>();
                l.Add(new[] { a0, a1 });
            }
            Dictionary<string, List<double[]>> r = new Dictionary<string, List<double[]>>();
            foreach (KeyValuePair<string, List<double[]>> l in parDroite)
            {
                List<double[]> fus = new List<double[]>();
                foreach (double[] i in l.Value.OrderBy(x => x[0]))
                {
                    if (fus.Count > 0 && i[0] <= fus[fus.Count - 1][1] + PasDroite)
                        fus[fus.Count - 1][1] = Math.Max(fus[fus.Count - 1][1], i[1]);
                    else
                        fus.Add(new[] { i[0], i[1] });
                }
                r[l.Key] = fus;
            }
            return r;
        }

        /// <summary>Parties des intervalles « a » hors des intervalles « b » (triés, disjoints), plus longues que 0,05 mm.</summary>
        private static List<double[]> Soustraire(List<double[]> a, List<double[]> b)
        {
            List<double[]> r = new List<double[]>();
            foreach (double[] i in a)
            {
                double debut = i[0];
                foreach (double[] j in b)
                {
                    if (j[1] <= debut || j[0] >= i[1])
                        continue;
                    if (j[0] > debut + 0.05)
                        r.Add(new[] { debut, j[0] });
                    debut = Math.Max(debut, j[1]);
                }
                if (i[1] > debut + 0.05)
                    r.Add(new[] { debut, i[1] });
            }
            return r;
        }

        /// <summary>Copie décalée de (dx, dy).</summary>
        public DessinPlan Decaler(double dx, double dy)
        {
            DessinPlan d = new DessinPlan();
            d.Traits.AddRange(Traits.Select(t => new[] { t[0] + dx, t[1] + dy, t[2] + dx, t[3] + dy }));
            d.TraitsEpais.AddRange(TraitsEpais.Select(t => new[] { t[0] + dx, t[1] + dy, t[2] + dx, t[3] + dy }));
            d.Cercles.AddRange(Cercles.Select(c => new[] { c[0] + dx, c[1] + dy, c[2] }));
            foreach (TextePlan t in Textes)
            {
                TextePlan c = d.Texte(t.X + dx, t.Y + dy, t.Texte, t.Hauteur, t.Alignement, t.Gras);
                c.Angle = t.Angle;
            }
            return d;
        }
    }

    [Obfuscation(Exclude = true, ApplyToMembers = true)]

    public enum VueStandard
    {
        Face,
        Dessus,
        /// <summary>Vue de gauche, placée à droite de la vue de face (projection européenne).</summary>
        Gauche,
        Isometrique
    }

    /// <summary>Vue du modèle à placer sur la feuille : centre (mm), échelle 1:Echelle, encombrement attendu (mm), et son habillage (cotes, titre).</summary>
    public class VuePlan
    {
        public VuePlan()
        {
            Habillage = new DessinPlan();
        }

        public VueStandard Vue { get; set; }
        public double X { get; set; }
        public double Y { get; set; }
        public int Echelle { get; set; }
        public double Largeur { get; set; }
        public double Hauteur { get; set; }
        /// <summary>Vue de l'assemblage éclaté (sinon de l'assemblage de la palette pleine).</summary>
        public bool Eclatee { get; set; }
        /// <summary>Encombrement de ce que montre la vue {minX, maxX, minY, maxY, minZ, maxZ} (mm) : son centre est au centre de la vue.</summary>
        public double[] HorsTout { get; set; }
        /// <summary>Cotes et titre de la vue : décalés avec elle si SolidWorks la place un peu ailleurs.</summary>
        public DessinPlan Habillage { get; private set; }

        public double[] Emprise()
        {
            return new[] { X - Largeur / 2, Y - Hauteur / 2, X + Largeur / 2, Y + Hauteur / 2 };
        }
    }

    public class FeuillePlan
    {
        public FeuillePlan(string nom)
        {
            Nom = nom;
            Vues = new List<VuePlan>();
            Dessin = new DessinPlan();
            Cadre = new DessinPlan();
        }

        /// <summary>Nom de la feuille dans SolidWorks (unique dans la mise en plan).</summary>
        public string Nom { get; set; }
        public List<VuePlan> Vues { get; private set; }
        public DessinPlan Dessin { get; private set; }
        /// <summary>Cadre et cartouche (formats A3 et A4 ; vide avec le format du modèle de SolidWorks, qui a les siens).</summary>
        public DessinPlan Cadre { get; private set; }

        /// <summary>Tous les textes de la feuille, habillage des vues compris.</summary>
        public IEnumerable<TextePlan> TousLesTextes
        {
            get { return Dessin.Textes.Concat(Vues.SelectMany(v => v.Habillage.Textes)); }
        }
    }

    /// <summary>
    /// Mise en page de la mise en plan de préparation (mm, origine en bas à gauche de la feuille). Les feuilles ISO de SolidWorks
    /// ont un cadre et un cartouche en bas à droite : le contenu reste dans les marges et laisse la place du cartouche.
    /// </summary>
    public static partial class MiseEnPage
    {
        public const double MargeGauche = 25, MargeDroite = 15, MargeBas = 15, MargeHaut = 15;
        // Place réservée au cartouche, en bas à droite (depuis le coin de la feuille) : celle de la mise en page en cours.
        [ThreadStatic] private static double _cartoucheLargeur, _cartoucheHauteur;

        /// <summary>Largeur réservée au cartouche, en bas à droite, depuis le bord de la feuille (mm).</summary>
        public static double CartoucheLargeur
        {
            get { return _cartoucheLargeur > 0 ? _cartoucheLargeur : MiseEnPlanSpec.LargeurCartoucheAddIn; }
        }

        /// <summary>Hauteur réservée au cartouche, depuis le bas de la feuille (mm).</summary>
        public static double CartoucheHauteur
        {
            get { return _cartoucheHauteur > 0 ? _cartoucheHauteur : MiseEnPlanSpec.HauteurCartoucheAddIn; }
        }
        /// <summary>Largeur moyenne d'un caractère rapportée à la hauteur du texte (estimation prudente).</summary>
        public const double LargeurCaractere = 0.62;
        public static readonly int[] Echelles = { 1, 2, 5, 10, 15, 20, 25, 30, 40, 50, 75, 100, 150, 200, 250, 500 };

        private const double TexteTitre = 5, TexteSousTitre = 3.5, TexteCourant = 2.8, TexteTableau = 2.5;
        private static CultureInfo Fr { get { return Langue.Culture; } }

        /// <summary>
        /// Feuilles de la mise en plan, dans l'ordre : vue d'ensemble, plan des couches, étapes. En A3 et A4, chaque feuille
        /// a son cadre et son cartouche (date : aujourd'hui si elle n'est pas donnée).
        /// </summary>
        public static List<FeuillePlan> Feuilles(DossierPreparation d, MiseEnPlanSpec s, double largeur, double hauteur, DateTime? date = null)
        {
            double[] zone = s.ZoneCartouche;
            _cartoucheLargeur = zone[0];
            _cartoucheHauteur = zone[1];
            List<FeuillePlan> feuilles = Contenu(d, s, largeur, hauteur);
            // Noms uniques : « Étapes (suite) », « Étapes (suite 2) »…
            HashSet<string> pris = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            foreach (FeuillePlan f in feuilles)
            {
                string nom = f.Nom;
                for (int k = 2; pris.Contains(nom); k++)
                    nom = f.Nom.EndsWith(")") ? f.Nom.Substring(0, f.Nom.Length - 1) + " " + k + ")" : f.Nom + " " + k;
                f.Nom = nom;
                pris.Add(nom);
            }
            if (s.CadreAddIn)
                for (int i = 0; i < feuilles.Count; i++)
                    feuilles[i].Cadre.Ajouter(CadreEtCartouche(d, s, feuilles[i], i + 1, feuilles.Count, largeur, hauteur, date ?? DateTime.Today));
            return feuilles;
        }

        /// <summary>Cadre (20 mm à gauche pour la reliure, 10 mm ailleurs) et cartouche 185 × 60 mm en bas à droite.</summary>
        public static DessinPlan CadreEtCartouche(DossierPreparation d, MiseEnPlanSpec s, FeuillePlan f, int numero, int total, double W, double H, DateTime date)
        {
            DessinPlan c = new DessinPlan();
            c.Rectangle(20, 10, W - 10, H - 10, true);
            double x0 = W - 10 - (CartoucheLargeur - 10), x1 = W - 10, y0 = 10, y1 = 10 + CartoucheHauteur - 10;
            c.Rectangle(x0, y0, x1, y1, true);
            double[] colonnes = { 75, 60, 50 };
            double[] lignes = { y1 - 14, y1 - 25, y1 - 36 };
            foreach (double y in lignes)
                c.Trait(x0, y, x1, y);
            double xa = x0 + colonnes[0], xb = xa + colonnes[1];
            c.Trait(xa, y0, xa, lignes[0]);
            c.Trait(xb, y0, xb, lignes[0]);

            Case(c, x0, y1, x1 - x0, Langue.T("Titre"), d.Titre, 3.5, true);
            Case(c, x0, lignes[0], colonnes[0], Langue.T("Modèle"), d.Modele.Nom, 2.8, true);
            Case(c, xa, lignes[0], colonnes[1], Langue.T("Palette"), NomPalette(d.Palette), 2.8, false);
            Case(c, xb, lignes[0], colonnes[2], Langue.T("Meubles"), string.Format(Fr, Langue.T("{0} en {1} couche(s)"), d.NombreMeubles, d.NombreCouches), 2.8, false);
            Case(c, x0, lignes[1], colonnes[0], Langue.T("Dessiné par"), string.IsNullOrWhiteSpace(s.DessinePar) ? "—" : s.DessinePar.Trim(), 2.8, false);
            Case(c, xa, lignes[1], colonnes[1], Langue.T("Date"), date.ToString("dd/MM/yyyy", Fr), 2.8, false);
            Case(c, xb, lignes[1], colonnes[2], Langue.T("Format"), (s.Format == FormatFeuille.A4Paysage ? "A4" : "A3") + Langue.T(" paysage"), 2.8, false);
            Case(c, x0, lignes[2], colonnes[0], Langue.T("Document"), Langue.T("Préparation de palette"), 2.8, true);
            c.Texte(x0 + 1.5, lignes[2] - 12.5, Auteur.Signature, 2.5);
            c.Texte(x0 + 1.5, lignes[2] - 17, Langue.T("Projection européenne"), 2.5);
            Case(c, xa, lignes[2], colonnes[1], Langue.T("Feuille"), string.Format(Fr, "{0} / {1}", numero, total), 3.5, true);
            c.Texte(xa + 1.5, lignes[2] - 13, Couper(f.Nom, colonnes[1] - 3, 2.5), 2.5);
            Case(c, xb, lignes[2], colonnes[2], Langue.T("Échelle"), f.Vues.Count > 0 ? Langue.T("voir sous les vues") : "—", 2.8, false);
            return c;
        }

        /// <summary>Case du cartouche : libellé en petit en haut, valeur dessous, coupée à la largeur.</summary>
        private static void Case(DessinPlan c, double x, double yHaut, double largeur, string libelle, string valeur, double hauteur, bool gras)
        {
            c.Texte(x + 1.5, yHaut - 2, libelle, 1.8);
            c.Texte(x + 1.5, yHaut - 4 - hauteur * 0.75, Couper(valeur, largeur - 3, hauteur), hauteur, Alignement.Gauche, gras);
        }

        /// <summary>Texte coupé pour tenir dans « largeur » mm, terminé par « … » s'il est trop long.</summary>
        public static string Couper(string texte, double largeur, double hauteur)
        {
            texte = texte ?? "";
            int max = Math.Max(4, (int)Math.Floor(largeur / (hauteur * LargeurCaractere)));
            return texte.Length <= max ? texte : texte.Substring(0, max - 1).TrimEnd() + "…";
        }

        private static List<FeuillePlan> Contenu(DossierPreparation d, MiseEnPlanSpec s, double largeur, double hauteur)
        {
            List<FeuillePlan> feuilles = new List<FeuillePlan>();
            // Avec la vue éclatée, la nomenclature est sur sa feuille, à côté des repères.
            bool tableSurEnsemble = s.Nomenclature && !s.VueEclatee;
            bool nomenclatureAPart = false;
            if (s.VuesEnsemble || tableSurEnsemble)
                feuilles.Add(Ensemble(d, s, tableSurEnsemble, largeur, hauteur, out nomenclatureAPart));
            if (s.VueEclatee && d.HorsToutEclate != null)
            {
                bool aPart;
                feuilles.Add(FeuilleEclate(d, largeur, hauteur, out aPart));
                nomenclatureAPart |= aPart;
            }
            if (nomenclatureAPart)
                feuilles.Add(NomenclatureAPart(d, largeur, hauteur));
            if (s.PlanCouches && d.Couches.Count > 0)
                feuilles.AddRange(FeuillesCouches(d, largeur, hauteur));
            if (s.Etapes)
                feuilles.AddRange(EtapesDePreparation(d, largeur, hauteur));
            if (s.VuesEnsemble && d.Etiquettes != null && d.Etiquettes.Poses.Count > 0)
                feuilles.Add(FeuilleEtiquettes(d.Etiquettes, d.Titre, largeur, hauteur));
            return feuilles;
        }

        /// <summary>Plus petite échelle normalisée 1:e qui fait tenir l'objet dans la zone.</summary>
        public static int Echelle(double largeurObjet, double hauteurObjet, double largeurZone, double hauteurZone)
        {
            foreach (int e in Echelles)
                if (largeurObjet / e <= largeurZone && hauteurObjet / e <= hauteurZone)
                    return e;
            return Echelles[Echelles.Length - 1];
        }

        /// <summary>Coupe un texte en lignes qui tiennent dans « largeur » mm.</summary>
        public static List<string> Envelopper(string texte, double largeur, double hauteurTexte)
        {
            int max = Math.Max(8, (int)Math.Floor(largeur / (hauteurTexte * LargeurCaractere)));
            List<string> lignes = new List<string>();
            string courante = "";
            foreach (string mot in (texte ?? "").Split(' '))
            {
                string essai = courante.Length == 0 ? mot : courante + " " + mot;
                if (essai.Length <= max || courante.Length == 0)
                {
                    courante = essai;
                    while (courante.Length > max)
                    {
                        lignes.Add(courante.Substring(0, max));
                        courante = courante.Substring(max);
                    }
                }
                else
                {
                    lignes.Add(courante);
                    courante = mot;
                }
            }
            if (courante.Length > 0 || lignes.Count == 0)
                lignes.Add(courante);
            return lignes;
        }

        /// <summary>Cote horizontale entre x1 et x2 d'un objet dont le bord est à yObjet ; ligne de cote à yLigne, texte au-dessus.</summary>
        public static DessinPlan CoteHorizontale(double x1, double x2, double yObjet, double yLigne, string texte)
        {
            DessinPlan d = new DessinPlan();
            double sens = Math.Sign(yLigne - yObjet);
            d.Trait(x1, yObjet + sens * 1, x1, yLigne + sens * 2);
            d.Trait(x2, yObjet + sens * 1, x2, yLigne + sens * 2);
            d.Trait(x1, yLigne, x2, yLigne);
            Fleche(d, x1, yLigne, 1, 0);
            Fleche(d, x2, yLigne, -1, 0);
            d.Texte((x1 + x2) / 2, yLigne + TexteSousTitre * 0.8, texte, TexteSousTitre, Alignement.Centre);
            return d;
        }

        /// <summary>Cote verticale entre y1 et y2 d'un objet dont le bord est à xObjet ; ligne de cote à xLigne, texte à gauche, vertical.</summary>
        public static DessinPlan CoteVerticale(double y1, double y2, double xObjet, double xLigne, string texte)
        {
            DessinPlan d = new DessinPlan();
            double sens = Math.Sign(xLigne - xObjet);
            d.Trait(xObjet + sens * 1, y1, xLigne + sens * 2, y1);
            d.Trait(xObjet + sens * 1, y2, xLigne + sens * 2, y2);
            d.Trait(xLigne, y1, xLigne, y2);
            Fleche(d, xLigne, y1, 0, 1);
            Fleche(d, xLigne, y2, 0, -1);
            TextePlan t = d.Texte(xLigne - TexteSousTitre * 0.8, (y1 + y2) / 2, texte, TexteSousTitre, Alignement.Centre);
            t.Angle = Math.PI / 2;
            return d;
        }

        /// <summary>
        /// Flèche de cotation pleine (3 × 1 mm) dont la pointe est en (x, y) et qui s'ouvre vers (ux, uy) :
        /// un triangle fermé, rempli de traits partant de la pointe (une esquisse de feuille n'a pas de remplissage).
        /// </summary>
        public static void Fleche(DessinPlan d, double x, double y, double ux, double uy)
        {
            const double l = 3, e = 0.5;
            double ax = x + ux * l - uy * e, ay = y + uy * l + ux * e, bx = x + ux * l + uy * e, by = y + uy * l - ux * e;
            d.Trait(x, y, ax, ay);
            d.Trait(x, y, bx, by);
            d.Trait(ax, ay, bx, by);
            for (int i = 1; i < 6; i++)
            {
                double s = i / 6.0;
                d.Trait(x, y, ax + (bx - ax) * s, ay + (by - ay) * s);
            }
        }

        // ------------------------------------------------------------------ Feuille 1 : vue d'ensemble

        /// <param name="nomenclatureAPart">Vrai si la nomenclature ne tient pas sur cette feuille : elle va sur une feuille à elle.</param>
        private static FeuillePlan Ensemble(DossierPreparation d, MiseEnPlanSpec s, bool avecTable, double W, double H, out bool nomenclatureAPart)
        {
            nomenclatureAPart = false;
            FeuillePlan f = new FeuillePlan(Langue.T("Ensemble"));
            double haut = TitreFeuille(f.Dessin, d.Titre, Langue.T("Vue d'ensemble de la palette pleine"), W, H);
            double largeurZone = W - MargeGauche - MargeDroite;
            double lx = d.LongueurHorsTout, lz = d.LargeurHorsTout, ht = d.HorsTout[3] - d.HorsTout[2];

            double xDroite = MargeGauche, largeurDroite = largeurZone;
            if (s.VuesEnsemble)
            {
                // Plus grande échelle normalisée où les trois vues tiennent : face et gauche côte à côte, dessus sous la face.
                // Une vue qui passe au-dessus du cartouche (en x) s'arrête au-dessus de lui. Sans nomenclature à côté,
                // les vues prennent toute la largeur sauf une colonne de 100 mm pour les caractéristiques et la vue 3D.
                double largeurVues = avecTable ? largeurZone * 0.58 : largeurZone - 100;
                double xCartouche = W - CartoucheLargeur - 2, hautCartouche = MargeBas + CartoucheHauteur + 6;
                int e = Echelles[Echelles.Length - 1];
                foreach (int essai in Echelles)
                {
                    double ex = lx / essai, ez = lz / essai, eh = ht / essai;
                    double droiteFace = MargeGauche + 18 + ex, droiteGauche = droiteFace + 25 + ez;
                    double basGauche = haut - eh - 15, basDessus = haut - eh - 26 - ez - 10;
                    bool tient = droiteGauche <= MargeGauche + largeurVues
                        && basDessus >= (droiteFace > xCartouche ? hautCartouche : MargeBas)
                        && (droiteGauche <= xCartouche || basGauche >= hautCartouche);
                    if (tient)
                    {
                        e = essai;
                        break;
                    }
                }
                double fx = lx / e, fz = lz / e, fh = ht / e;
                string echelle = string.Format("1:{0}", e);

                VuePlan face = Vue(f, VueStandard.Face, MargeGauche + 18 + fx / 2, haut - fh / 2, e, fx, fh, d.HorsTout);
                face.Habillage.Ajouter(CoteHorizontale(face.X - fx / 2, face.X + fx / 2, face.Y - fh / 2, face.Y - fh / 2 - 7, Cote(lx)));
                face.Habillage.Ajouter(CoteVerticale(face.Y - fh / 2, face.Y + fh / 2, face.X - fx / 2, face.X - fx / 2 - 7, Cote(ht)));
                TitreVue(face, face.Y - fh / 2 - 13, Langue.T("Vue de face ") + echelle, W);
                EtiquettesSurVue(d, face);

                VuePlan droite = Vue(f, VueStandard.Gauche, face.X + fx / 2 + 25 + fz / 2, face.Y, e, fz, fh, d.HorsTout);
                droite.Habillage.Ajouter(CoteHorizontale(droite.X - fz / 2, droite.X + fz / 2, droite.Y - fh / 2, droite.Y - fh / 2 - 7, Cote(lz)));
                TitreVue(droite, droite.Y - fh / 2 - 13, Langue.T("Vue de gauche ") + echelle, W);
                EtiquettesSurVue(d, droite);

                VuePlan dessus = Vue(f, VueStandard.Dessus, face.X, face.Y - fh / 2 - 26 - fz / 2, e, fx, fz, d.HorsTout);
                dessus.Habillage.Ajouter(CoteVerticale(dessus.Y - fz / 2, dessus.Y + fz / 2, dessus.X - fx / 2, dessus.X - fx / 2 - 7, Cote(lz)));
                TitreVue(dessus, dessus.Y - fz / 2 - 6, Langue.T("Vue de dessus ") + echelle + Langue.T(", avant en bas"), W);
                EtiquettesSurVue(d, dessus);

                // La colonne de droite commence juste après les vues réellement dessinées.
                xDroite = Math.Min(MargeGauche + largeurVues, droite.X + fz / 2 + 4) + 12;
                largeurDroite = W - MargeDroite - xDroite;
            }

            // Colonne de droite, de bas en haut : nomenclature au-dessus du cartouche, caractéristiques, vue 3D.
            double yBas = MargeBas + CartoucheHauteur + 6;
            double hauteurTableauCaracs;
            DessinPlan tableauCaracs = TableauCaracteristiques(d, xDroite, largeurDroite, out hauteurTableauCaracs);
            double hauteurCaracs = 7 + hauteurTableauCaracs;
            if (avecTable)
            {
                double hauteurTableau;
                DessinPlan tableau = TableauNomenclature(d, xDroite, largeurDroite, out hauteurTableau);
                if (yBas + hauteurTableau + 10 + hauteurCaracs <= haut)
                {
                    f.Dessin.Ajouter(tableau.Decaler(0, yBas + hauteurTableau));
                    f.Dessin.Texte(xDroite, yBas + hauteurTableau + 4, Langue.T("Nomenclature"), TexteSousTitre, Alignement.Gauche, true);
                    yBas += hauteurTableau + 10;
                }
                else
                {
                    nomenclatureAPart = true;
                }
            }

            f.Dessin.Texte(xDroite, yBas + hauteurCaracs - 2, Langue.T("Caractéristiques"), TexteSousTitre, Alignement.Gauche, true);
            f.Dessin.Ajouter(tableauCaracs.Decaler(0, yBas + hauteurTableauCaracs));
            yBas += hauteurCaracs + 6;

            if (s.VuesEnsemble && haut - yBas > 40)
            {
                // Vue isométrique : projection d'une boîte a × b × c = ((a + b)·0,707) × (c·0,816 + (a + b)·0,408).
                double wIso = (lx + lz) * 0.7071, hIso = ht * 0.8165 + (lx + lz) * 0.4082;
                int e = Echelle(wIso, hIso, largeurDroite, haut - yBas - 8);
                VuePlan iso = Vue(f, VueStandard.Isometrique, xDroite + largeurDroite / 2, yBas + 8 + (haut - yBas - 8) / 2, e, wIso / e, hIso / e, d.HorsTout);
                TitreVue(iso, iso.Y - iso.Hauteur / 2 - 4, string.Format(Langue.T("Vue 3D 1:{0}"), e), W);
                EtiquettesSurVue(d, iso);
            }
            return f;
        }

        /// <summary>Contour et repère (M, E) des étiquettes collées sur les faces que la vue montre de face.</summary>
        private static void EtiquettesSurVue(DossierPreparation d, VuePlan v)
        {
            if (d.Etiquettes != null && d.Etiquettes.Poses.Count > 0)
                v.Habillage.Ajouter(CalculEtiquettes.DessinerSurVue(d.Etiquettes, v.Vue, (x, y, z) => SurFeuille(v, x, y, z)));
        }

        /// <summary>Tableau de la nomenclature, coin haut gauche en (x0, 0).</summary>
        private static DessinPlan TableauNomenclature(DossierPreparation d, double x0, double largeur, out double hauteur)
        {
            List<string[]> lignes = new List<string[]> { EnTeteNomenclature };
            lignes.AddRange(d.Nomenclature.Select(l => new[]
            {
                l.Repere.ToString(Fr), l.Designation, l.Quantite.ToString(Fr), Tiret(l.Dimensions), Tiret(l.Poids), Tiret(l.Pose)
            }));
            return Tableau(x0, 0, ColonnesNomenclature(largeur), lignes, out hauteur);
        }

        /// <summary>Une colonne par information.</summary>
        public static string[] EnTeteNomenclature { get { return new[] { Langue.T("Rep."), Langue.T("Désignation"), Langue.T("Qté"), Langue.T("Dimensions (mm)"), Langue.T("Poids"), Langue.T("Pose / emplacement") }; } }

        private static string Tiret(string s)
        {
            return string.IsNullOrWhiteSpace(s) ? "—" : s;
        }

        /// <summary>Caractéristiques « libellé : valeur » en tableau à deux colonnes, coin haut gauche en (x0, 0).</summary>
        private static DessinPlan TableauCaracteristiques(DossierPreparation d, double x0, double largeur, out double hauteur)
        {
            List<string[]> lignes = new List<string[]> { new[] { Langue.T("Caractéristique"), Langue.T("Valeur") } };
            foreach (string c in d.Caracteristiques)
            {
                string separateur = Langue.T(" : ");
                int i = c.IndexOf(separateur, StringComparison.Ordinal);
                lignes.Add(i > 0 ? new[] { c.Substring(0, i), c.Substring(i + separateur.Length) } : new[] { c, "" });
            }
            double libelle = Math.Min(42, Math.Round(largeur * 0.38, 1));
            return Tableau(x0, 0, new[] { libelle, largeur - libelle }, lignes, out hauteur, new int[0]);
        }

        /// <summary>Feuille de la nomenclature seule, quand elle ne tient pas sur la vue d'ensemble.</summary>
        private static FeuillePlan NomenclatureAPart(DossierPreparation d, double W, double H)
        {
            FeuillePlan f = new FeuillePlan(Langue.T("Nomenclature"));
            double haut = TitreFeuille(f.Dessin, d.Titre, Langue.T("Nomenclature d'une palette pleine"), W, H);
            // À gauche du cartouche si la place suffit (le tableau peut alors descendre jusqu'en bas), sinon sur toute la largeur.
            double largeur = W - MargeGauche - MargeDroite - CartoucheLargeur - 8;
            if (largeur < 160)
                largeur = W - MargeGauche - MargeDroite;
            double hauteurTableau;
            DessinPlan tableau = TableauNomenclature(d, MargeGauche, largeur, out hauteurTableau);
            f.Dessin.Ajouter(tableau.Decaler(0, haut));
            return f;
        }

        private static double[] ColonnesNomenclature(double largeur)
        {
            // Rep. | Désignation | Qté | Dimensions | Poids | Pose : colonnes fixes pour les nombres, le reste partagé.
            double rep = 10, qte = 9, poids = 17;
            double reste = largeur - rep - qte - poids;
            double designation = Math.Round(reste * 0.36, 1), dimensions = Math.Round(reste * 0.27, 1);
            return new[] { rep, designation, qte, dimensions, poids, reste - designation - dimensions };
        }

        /// <summary>Titre centré sous une vue, ramené dans les marges si la vue est plus étroite que lui.</summary>
        private static void TitreVue(VuePlan v, double y, string texte, double W)
        {
            TextePlan t = v.Habillage.Texte(v.X, y, texte, TexteCourant, Alignement.Centre, true);
            double demi = t.Largeur / 2;
            t.X = Math.Max(MargeGauche + demi, Math.Min(W - MargeDroite - demi, t.X));
        }

        private static VuePlan Vue(FeuillePlan f, VueStandard vue, double x, double y, int echelle, double largeur, double hauteur, double[] horsTout)
        {
            VuePlan v = new VuePlan();
            v.Vue = vue;
            v.X = x;
            v.Y = y;
            v.Echelle = echelle;
            v.Largeur = largeur;
            v.Hauteur = hauteur;
            v.HorsTout = horsTout;
            f.Vues.Add(v);
            return v;
        }

        /// <summary>
        /// Projection d'un point du modèle (mm) sur le plan d'une vue standard de SolidWorks : (horizontal, vertical).
        /// Face : depuis Z+ ; dessus : depuis Y+, avant en bas ; gauche : depuis X− ; 3D : isométrique depuis (+X, +Y, +Z).
        /// </summary>
        public static double[] Projeter(VueStandard v, double x, double y, double z)
        {
            switch (v)
            {
                case VueStandard.Face: return new[] { x, y };
                case VueStandard.Dessus: return new[] { x, -z };
                case VueStandard.Gauche: return new[] { z, y };
                default: return new[] { (x - z) * 0.70711, (-x + 2 * y - z) * 0.40825 };
            }
        }

        /// <summary>Point du modèle (mm) sur la feuille (mm) : le centre de l'encombrement projeté est au centre de la vue.</summary>
        public static double[] SurFeuille(VuePlan v, double x, double y, double z)
        {
            double u0 = double.MaxValue, u1 = double.MinValue, w0 = double.MaxValue, w1 = double.MinValue;
            double[] h = v.HorsTout;
            for (int i = 0; i < 8; i++)
            {
                double[] c = Projeter(v.Vue, h[(i & 1) == 0 ? 0 : 1], h[(i & 2) == 0 ? 2 : 3], h[(i & 4) == 0 ? 4 : 5]);
                u0 = Math.Min(u0, c[0]); u1 = Math.Max(u1, c[0]);
                w0 = Math.Min(w0, c[1]); w1 = Math.Max(w1, c[1]);
            }
            double[] q = Projeter(v.Vue, x, y, z);
            return new[] { v.X + (q[0] - (u0 + u1) / 2) / v.Echelle, v.Y + (q[1] - (w0 + w1) / 2) / v.Echelle };
        }

        // ------------------------------------------------------------------ Feuille de la vue éclatée

        /// <summary>Rayon des bulles de repère, réduit jusqu'au minimum quand la place manque.</summary>
        public const double RayonRepere = 3.5, RayonRepereMin = 2.5;

        /// <param name="nomenclatureAPart">Vrai si la nomenclature ne tient pas à côté de la vue : elle va sur une feuille à elle.</param>
        private static FeuillePlan FeuilleEclate(DossierPreparation d, double W, double H, out bool nomenclatureAPart)
        {
            nomenclatureAPart = false;
            FeuillePlan f = new FeuillePlan(Langue.T("Éclaté"));
            double haut = TitreFeuille(f.Dessin, d.Titre, Langue.T("Vue éclatée : pièces écartées dans l'ordre de montage, de bas en haut"), W, H);
            double xCartouche = W - CartoucheLargeur - 2, hautCartouche = MargeBas + CartoucheHauteur + 6;

            // Nomenclature à droite, juste au-dessus du cartouche et de sa largeur, si elle y tient.
            double xCol = W - CartoucheLargeur, largeurCol = W - MargeDroite - xCol;
            double hauteurTableau;
            DessinPlan tableau = TableauNomenclature(d, xCol, largeurCol, out hauteurTableau);
            // Vue isométrique de l'assemblage éclaté à gauche ; à sa droite, la colonne des bulles numérotées, reliées aux éléments
            // par des flèches. Les noms des éléments sont dans la nomenclature, ou à défaut dans la liste « Éléments » en haut à droite.
            List<string> noms = d.Nomenclature.Select(NomRepere).ToList();
            double largeurNoms = noms.Count == 0 ? 0 : noms.Max(n => n.Length * TexteCourant * LargeurCaractere) + 1;
            double colonneBulles = 2 * RayonRepere + 2, hauteurBulles = d.Nomenclature.Count * (2 * RayonRepereMin + 0.5);
            double pasListe = 6.5, hauteurListe = 8 + d.Nomenclature.Count * pasListe;
            double[] h = d.HorsToutEclate;
            double lx = h[1] - h[0], ly = h[3] - h[2], lz = h[5] - h[4];
            double wIso = (lx + lz) * 0.7071, hIso = ly * 0.8165 + (lx + lz) * 0.4082;

            // Plus grande échelle où tout tient : avec la nomenclature à droite si possible, sinon avec la liste des éléments.
            int e = 0;
            double basVue = MargeBas + 9, basBulles = MargeBas + 2;
            bool avecTable = false;
            foreach (bool table in new[] { true, false })
            {
                if (table && hautCartouche + hauteurTableau + 8 > haut)
                    continue;
                foreach (int essai in Echelles)
                {
                    double w = wIso / essai, hv = hIso / essai, xBulles = MargeGauche + 8 + w + 6;
                    double bv = MargeGauche + 8 + w > xCartouche ? hautCartouche : MargeBas + 9;
                    double bb = xBulles + colonneBulles > xCartouche ? hautCartouche : MargeBas + 2;
                    bool tient = hv <= haut - bv && hauteurBulles <= haut - bb && (table
                        ? xBulles + colonneBulles <= xCol - 6
                        : xBulles + colonneBulles + 12 + 9 + Math.Min(largeurNoms, 60) <= W - MargeDroite && hauteurListe <= haut - hautCartouche);
                    if (tient)
                    {
                        e = essai;
                        basVue = bv;
                        basBulles = bb;
                        break;
                    }
                }
                if (e > 0)
                {
                    avecTable = table;
                    break;
                }
            }
            if (e == 0)
                e = Echelles[Echelles.Length - 1];
            double lv = wIso / e, hvue = hIso / e;
            VuePlan v = Vue(f, VueStandard.Isometrique, MargeGauche + 8 + lv / 2, basVue + (haut - basVue) / 2, e, lv, hvue, h);
            v.Eclatee = true;
            TitreVue(v, v.Y - v.Hauteur / 2 - 4, string.Format(Langue.T("Vue éclatée 1:{0}"), e), W);
            double xBullesVue = v.X + v.Largeur / 2 + 6;
            v.Habillage.Ajouter(Reperes(d, v, xBullesVue, basBulles, haut));

            if (avecTable)
            {
                f.Dessin.Ajouter(tableau.Decaler(0, hautCartouche + hauteurTableau));
                f.Dessin.Texte(xCol, hautCartouche + hauteurTableau + 4, Langue.T("Nomenclature"), TexteSousTitre, Alignement.Gauche, true);
            }
            else
            {
                // Liste des éléments : bulle et nom, dans l'ordre des repères. La nomenclature complète a sa feuille.
                nomenclatureAPart = true;
                double xListe = xBullesVue + colonneBulles + 12, largeurListe = W - MargeDroite - xListe - 9;
                f.Dessin.Texte(xListe, haut - 2, Langue.T("Éléments"), TexteSousTitre, Alignement.Gauche, true);
                for (int i = 0; i < d.Nomenclature.Count; i++)
                {
                    double y = haut - 10 - i * pasListe;
                    f.Dessin.Cercle(xListe + 2.8, y, 2.8);
                    f.Dessin.Texte(xListe + 2.8, y, d.Nomenclature[i].Repere.ToString(Fr), 2.8, Alignement.Centre, true);
                    f.Dessin.Texte(xListe + 9, y, Couper(noms[i], largeurListe, TexteCourant), TexteCourant);
                }
            }
            return f;
        }

        /// <summary>Nom d'un élément à côté de son repère : désignation, emplacement des cornières et des cercles, quantité.</summary>
        public static string NomRepere(LigneNomenclature l)
        {
            string nom = l.Designation;
            if ((l.Piece == PieceNomenclature.Corniere || l.Piece == PieceNomenclature.Cercle) && !string.IsNullOrEmpty(l.Pose))
                nom += ", " + l.Pose;
            if (l.Quantite > 1)
                nom += string.Format(Fr, " (×{0})", l.Quantite);
            return nom;
        }
        /// <summary>Direction du modèle vers l'observateur de la vue.</summary>
        private static double[] VersLObservateur(VueStandard v)
        {
            switch (v)
            {
                case VueStandard.Face: return new double[] { 0, 0, 1 };
                case VueStandard.Dessus: return new double[] { 0, 1, 0 };
                case VueStandard.Gauche: return new double[] { -1, 0, 0 };
                default: return new double[] { 1, 1, 1 };
            }
        }

        /// <summary>
        /// Point visé sur une pièce : le milieu de sa face tournée vers l'observateur (en 3D, la face avant) pour la palette,
        /// les meubles et le film ; le milieu de la pièce pour les pièces minces (ailes de cornière, brins de cerclage).
        /// </summary>
        private static double[] PointVise(PiecePlan p, VueStandard v)
        {
            double[] b = p.Boite;
            double[] m = { (b[0] + b[1]) / 2, (b[2] + b[3]) / 2, (b[4] + b[5]) / 2 };
            if (p.Type == PieceNomenclature.Corniere || p.Type == PieceNomenclature.Cercle)
                return m;
            switch (v)
            {
                case VueStandard.Dessus: m[1] = b[3]; break;
                case VueStandard.Gauche: m[0] = b[0]; break;
                default: m[2] = b[5]; break;
            }
            return m;
        }

        /// <summary>Vrai si le rayon parti de « m » dans la direction « u » entre dans la boîte (bords exclus).</summary>
        private static bool Traverse(double[] m, double[] u, double[] b)
        {
            double t0 = 1e-3, t1 = double.MaxValue;
            for (int k = 0; k < 3; k++)
            {
                double min = b[2 * k], max = b[2 * k + 1];
                if (Math.Abs(u[k]) < 1e-12)
                {
                    if (m[k] <= min + 1e-9 || m[k] >= max - 1e-9)
                        return false;
                    continue;
                }
                double a = (min - m[k]) / u[k], c = (max - m[k]) / u[k];
                t0 = Math.Max(t0, Math.Min(a, c));
                t1 = Math.Min(t1, Math.Max(a, c));
                if (t0 >= t1)
                    return false;
            }
            return true;
        }

        private static List<string> LegendeEclate(DossierPreparation d)
        {
            PalettePleine c = d.Eclate;
            List<string> ordre = new List<string> { Langue.T("la palette") };
            if (c.Cornieres.Any(x => x.Emplacement == EmplacementCorniere.Cote) && !d.ReglagesCornieres.ParMeuble)
                ordre.Add(Langue.T("les cornières du bas"));
            ordre.Add(d.NombreCouches > 1 ? string.Format(Fr, Langue.T("les couches de meubles, de 1 à {0}"), d.NombreCouches) : Langue.T("la couche de meubles"));
            if (c.Cornieres.Any(x => x.Emplacement != EmplacementCorniere.Cote) && !d.ReglagesCornieres.ParMeuble)
                ordre.Add(Langue.T("les cornières d'angle et du dessus"));
            if (c.Film != null)
                ordre.Add(Langue.T("le film"));
            if (c.Cercles.Count > 0)
                ordre.Add(Langue.T("les cercles"));
            List<string> l = new List<string>
            {
                Langue.T("De bas en haut : ") + string.Join(", ", ordre.Take(ordre.Count - 1)) + (ordre.Count > 1 ? Langue.T(" puis ") : "") + ordre.Last() + "."
            };
            if (d.ReglagesCornieres.ParMeuble && c.Cornieres.Count > 0)
                l.Add(Langue.T("Chaque meuble est montré avec ses cornières, écartées de ses arêtes."));
            l.Add(string.Format(Fr, Langue.T("Sur la vue, les couches sont écartées de {0} mm et les cornières tirées vers l'extérieur : sur la palette, tout est jointif."),
                Nb(d.EcartEclate)));
            l.Add(Langue.T("Les repères renvoient à la nomenclature."));
            return l;
        }

        /// <summary>
        /// Repères de nomenclature : une bulle numérotée par ligne, en colonne à droite de la vue (x = xBulles), reliée par un trait
        /// à une pièce de la ligne. Parmi les pièces de la ligne : une visible (aucune pièce opaque devant elle ; le film est transparent),
        /// loin des cibles déjà prises, puis la plus proche des bulles. Les lignes qui ont le moins de pièces choisissent d'abord.
        /// </summary>
        /// <param name="largeurNoms">Place du nom de l'élément, à droite de sa bulle (0 : numéro seul).</param>
        public static DessinPlan Reperes(DossierPreparation d, VuePlan v, double xBulles, double yMin, double yMax, double largeurNoms = 0)
        {
            Dictionary<int, string> noms = d.Nomenclature.ToDictionary(l => l.Repere, NomRepere);
            DessinPlan dessin = new DessinPlan();
            List<PiecePlan> pieces = CalculEclate.Pieces(v.Eclatee ? d.Eclate : d.Contenu, d.Modele, d.Palette, d.ReglagesCornieres);
            List<PiecePlan> opaques = pieces.Where(p => p.Type != PieceNomenclature.Film).ToList();
            double[] versLOeil = VersLObservateur(v.Vue);
            var lignes = d.Nomenclature
                .Select(l => new { Ligne = l, Pieces = pieces.Where(x => x.Type == l.Piece && l.Indices.Contains(x.Indice)).ToList() })
                .Where(x => x.Pieces.Count > 0)
                .OrderBy(x => x.Pieces.Count).ThenBy(x => x.Ligne.Repere).ToList();
            List<KeyValuePair<int, double[]>> cibles = new List<KeyValuePair<int, double[]>>();
            foreach (var x in lignes)
            {
                double meilleur = double.MinValue;
                double[] cible = null;
                foreach (PiecePlan p in x.Pieces)
                {
                    double[] m = PointVise(p, v.Vue);
                    double[] s = SurFeuille(v, m[0], m[1], m[2]);
                    bool visible = !opaques.Any(q => !(q.Type == p.Type && q.Indice == p.Indice) && Traverse(m, versLOeil, q.Boite));
                    double ecart = cibles.Count == 0 ? 15 : Math.Min(15, cibles.Min(c => Math.Sqrt(Math.Pow(c.Value[0] - s[0], 2) + Math.Pow(c.Value[1] - s[1], 2))));
                    double score = (visible ? 10000 : 0) + 20 * ecart + s[0];
                    if (score > meilleur)
                    {
                        meilleur = score;
                        cible = s;
                    }
                }
                cibles.Add(new KeyValuePair<int, double[]>(x.Ligne.Repere, cible));
            }
            cibles = cibles.OrderByDescending(c => c.Value[1]).ThenByDescending(c => c.Value[0]).ToList();

            // Bulles de haut en bas, dans l'ordre des cibles, sans se toucher : plus petites si la place manque.
            double parBulle = cibles.Count > 0 ? (yMax - yMin) / cibles.Count : 2 * RayonRepere + 1.5;
            double r = Math.Max(RayonRepereMin, Math.Min(RayonRepere, (parBulle - 0.8) / 2));
            double pas = Math.Max(2 * r + 0.5, Math.Min(2 * r + 1.5, parBulle));
            double[] y = new double[cibles.Count];
            // Deux passes : de haut en bas (chaque bulle au plus haut à hauteur de sa cible), puis de bas en haut
            // (aucune sous le bas de la colonne) ; seules les bulles qui manquent de place remontent.
            for (int i = 0; i < cibles.Count; i++)
                y[i] = Math.Min(cibles[i].Value[1], i == 0 ? yMax - r : y[i - 1] - pas);
            for (int i = cibles.Count - 1; i >= 0; i--)
                y[i] = Math.Max(y[i], i == cibles.Count - 1 ? yMin + r : y[i + 1] + pas);

            double bx = xBulles + r;
            for (int i = 0; i < cibles.Count; i++)
            {
                double[] t = cibles[i].Value;
                dessin.Cercle(bx, y[i], r);
                dessin.Texte(bx, y[i], cibles[i].Key.ToString(Fr), Math.Min(3.5, r), Alignement.Centre, true);
                if (largeurNoms > 0)
                    dessin.Texte(bx + r + 2, y[i], Couper(noms[cibles[i].Key], largeurNoms, TexteCourant), TexteCourant);
                // Ligne de repère de la bulle à l'élément, terminée par une flèche pleine sur l'élément.
                double dx = t[0] - bx, dy = t[1] - y[i], l = Math.Sqrt(dx * dx + dy * dy);
                if (l > r + 4)
                {
                    dessin.Trait(bx + dx / l * r, y[i] + dy / l * r, t[0], t[1]);
                    Fleche(dessin, t[0], t[1], -dx / l, -dy / l);
                }
            }
            return dessin;
        }

        /// <summary>Titre et sous-titre en haut à gauche ; retourne le haut de la zone de contenu.</summary>
        private static double TitreFeuille(DessinPlan d, string titre, string sousTitre, double W, double H)
        {
            d.Texte(MargeGauche, H - MargeHaut - 4, titre, TexteTitre, Alignement.Gauche, true);
            d.Texte(MargeGauche, H - MargeHaut - 11, sousTitre, TexteSousTitre);
            return H - MargeHaut - 20;
        }

        /// <summary>
        /// Tableau dont le coin haut gauche est en (x0, yHaut). Le texte des cellules est coupé à la largeur des colonnes ;
        /// la première ligne est l'en-tête, en gras. La colonne 2 (quantité) est centrée.
        /// </summary>
        /// <param name="centrees">Colonnes centrées (par défaut la troisième, celle des quantités).</param>
        public static DessinPlan Tableau(double x0, double yHaut, double[] largeurs, List<string[]> lignes, out double hauteur, int[] centrees = null)
        {
            centrees = centrees ?? new[] { 2 };
            DessinPlan d = new DessinPlan();
            double pas = TexteTableau * 1.6, largeurTotale = largeurs.Sum();
            double y = yHaut;
            d.Trait(x0, y, x0 + largeurTotale, y, true);
            for (int r = 0; r < lignes.Count; r++)
            {
                List<string>[] cellules = new List<string>[largeurs.Length];
                for (int c = 0; c < largeurs.Length; c++)
                    cellules[c] = Envelopper(c < lignes[r].Length ? lignes[r][c] : "", largeurs[c] - 2.5, TexteTableau);
                double hauteurLigne = cellules.Max(l => l.Count) * pas + 2;
                double x = x0;
                for (int c = 0; c < largeurs.Length; c++)
                {
                    for (int k = 0; k < cellules[c].Count; k++)
                    {
                        if (cellules[c][k].Length == 0)
                            continue;
                        double yt = y - 1 - pas / 2 - k * pas;
                        if (centrees.Contains(c))
                            d.Texte(x + largeurs[c] / 2, yt, cellules[c][k], TexteTableau, Alignement.Centre, r == 0);
                        else
                            d.Texte(x + 1.2, yt, cellules[c][k], TexteTableau, Alignement.Gauche, r == 0);
                    }
                    x += largeurs[c];
                }
                y -= hauteurLigne;
                d.Trait(x0, y, x0 + largeurTotale, y, r == 0 || r == lignes.Count - 1);
            }
            double xc = x0;
            for (int c = 0; c <= largeurs.Length; c++)
            {
                d.Trait(xc, yHaut, xc, y, c == 0 || c == largeurs.Length);
                if (c < largeurs.Length)
                    xc += largeurs[c];
            }
            hauteur = yHaut - y;
            return d;
        }

        // ------------------------------------------------------------------ Plan d'une couche (vue de dessus)

        /// <summary>
        /// Palette, meubles numérotés dans l'ordre de pose et leur face avant, mot « AVANT » sous la palette et repère du coin de
        /// départ. sx et sy donnent la position sur la feuille d'un X et d'un Z du modèle (avant de la palette, Z+, en bas).
        /// </summary>
        private static void DessinerPlanCouche(DessinPlan dessin, CouchePreparation c, PaletteSpec p, Func<double, double> sx, Func<double, double> sy, double ez1)
        {
            double cx = sx(0);
            // Palette (avant = Z+ en bas), son avant et le coin de départ.
            dessin.Rectangle(sx(-p.Longueur / 2), sy(p.Largeur / 2), sx(p.Longueur / 2), sy(-p.Largeur / 2), true);
            dessin.Texte(cx, sy(Math.Max(p.Largeur / 2, ez1)) - 4.5, Langue.T("AVANT"), TexteCourant, Alignement.Centre, true);
            if (p.Depart != DepartPose.Centre)
            {
                bool avant = p.Depart == DepartPose.CoinAvantGauche || p.Depart == DepartPose.CoinAvantDroit;
                bool gauche = p.Depart == DepartPose.CoinAvantGauche || p.Depart == DepartPose.CoinArriereGauche;
                double xc = sx(gauche ? -p.Longueur / 2 : p.Longueur / 2), yc = sy(avant ? p.Largeur / 2 : -p.Largeur / 2);
                double vx = gauche ? -1 : 1, vy = avant ? -1 : 1;
                dessin.Trait(xc, yc, xc + vx * 3, yc + vy * 3);
                dessin.Trait(xc, yc, xc + vx * 1.5, yc);
                dessin.Trait(xc, yc, xc, yc + vy * 1.5);
                // Sous le coin (ou au-dessus), vers l'intérieur de la palette : le texte ne sort pas du panneau.
                // Sur une petite palette, il toucherait « AVANT » : il passe alors à côté du coin, hors de la palette, juste
                // sous le bord avant (au-dessus, il toucherait la cote de largeur de la palette).
                TextePlan depart = new TextePlan { X = xc - vx * 7, Y = yc + vy * 4.5, Texte = Langue.T("départ"), Hauteur = TexteCourant, Alignement = Alignement.Centre, Gras = true };
                TextePlan avantPalette = dessin.Textes.Last();
                double[] a = depart.Emprise(), b = avantPalette.Emprise();
                if (avant && a[0] < b[2] + 1 && b[0] < a[2] + 1)
                {
                    depart.X = xc + vx * (depart.Largeur / 2 + 1.5);
                    depart.Y = yc - 2;
                }
                dessin.Textes.Add(depart);
            }

            foreach (MeublePose m in c.Meubles)
            {
                double rx0 = sx(m.X0), rx1 = sx(m.X1), ry0 = sy(m.Z1), ry1 = sy(m.Z0);
                double rw = rx1 - rx0, rh = ry1 - ry0;
                dessin.Rectangle(rx0, ry0, rx1, ry1);
                double th = Math.Max(1.8, Math.Min(6, Math.Min(rw, rh) * 0.35));
                dessin.Texte((rx0 + rx1) / 2, (ry0 + ry1) / 2, m.Ordre.ToString(Fr), th, Alignement.Centre, true);

                double i = Math.Max(0.4, Math.Min(1.2, Math.Min(rw, rh) * 0.08));
                switch (m.Face)
                {
                    case FaceAvant.Avant: dessin.Trait(rx0 + i, ry0 + i, rx1 - i, ry0 + i, true); break;
                    case FaceAvant.Arriere: dessin.Trait(rx0 + i, ry1 - i, rx1 - i, ry1 - i, true); break;
                    case FaceAvant.Gauche: dessin.Trait(rx0 + i, ry0 + i, rx0 + i, ry1 - i, true); break;
                    case FaceAvant.Droite: dessin.Trait(rx1 - i, ry0 + i, rx1 - i, ry1 - i, true); break;
                    default:
                        double r = Math.Max(0.6, Math.Min(rw, rh) * 0.09), qx = rx0 + 2 * i + r, qy = ry1 - 2 * i - r;
                        if (m.Face == FaceAvant.Dessus)
                            dessin.Cercle(qx, qy, r);
                        else
                        {
                            dessin.Trait(qx - r, qy - r, qx + r, qy + r);
                            dessin.Trait(qx - r, qy + r, qx + r, qy - r);
                        }
                        break;
                }
            }
        }

        /// <summary>Cote d'encombrement : arrondie au millimètre supérieur.</summary>
        public static string Cote(double v)
        {
            return Nb(Math.Ceiling(v - 0.05));
        }

        /// <summary>Nom de la palette, avec ses dimensions s'il ne les donne pas déjà.</summary>
        private static string NomPalette(PaletteSpec p)
        {
            string nom = string.IsNullOrWhiteSpace(p.Nom) ? Langue.T("Palette") : p.Nom.Trim();
            string longueur = Math.Round(p.Longueur).ToString(CultureInfo.InvariantCulture);
            return nom.Contains(longueur) ? nom : string.Format(Fr, "{0} — {1} × {2}", nom, Nb(p.Longueur), Nb(p.Largeur));
        }

        private static string Nb(double v)
        {
            return CalculPreparation.Nb(v);
        }
    }
}
