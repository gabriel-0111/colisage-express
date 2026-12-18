using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Globalization;
using System.Linq;
using System.Windows.Forms;
using CalageMeubles.Commun;
using CalageMeubles.Core;

namespace CalageMeubles.AddIn
{
    /// <summary>Couleurs communes des schémas du colisage en kit.</summary>
    internal static class CouleursKit
    {
        public static readonly Color Panneau = Color.FromArgb(226, 196, 150);
        public static readonly Color PanneauAlt = Color.FromArgb(205, 170, 120);
        public static readonly Color Intercalaire = Color.FromArgb(176, 150, 112);
        public static readonly Color Sachet = Color.FromArgb(70, 140, 215);
        public static readonly Color Carton = Color.FromArgb(196, 150, 90);
        public static readonly Color Libre = Color.FromArgb(235, 90, 70);
        public static readonly Color Mousse = Color.FromArgb(175, 215, 160);
        public static readonly Color Polystyrene = Color.FromArgb(236, 236, 226);
        public static readonly Color FeuillardPP = Color.FromArgb(40, 95, 190);
        public static readonly Color FeuillardPET = Color.FromArgb(40, 140, 80);

        public static Color Assombrir(Color c, double f)
        {
            return Color.FromArgb(c.A, (int)(c.R * f), (int)(c.G * f), (int)(c.B * f));
        }

        public static string Nb(double v)
        {
            return v.ToString("#,##0.#", Langue.Culture);
        }

        /// <summary>
        /// Ce qui distingue les styles sur un carton en perspective (l × w × h, avant en y = w) : jonction des rabats d'une
        /// caisse américaine, bord du couvercle d'une boîte, charnière et rabat avant d'un portefeuille.
        /// </summary>
        public static void MarquesCarton(Graphics g, Func<double, double, double, PointF> P, CartonKit ct, double l, double w, double h)
        {
            if (ct == null)
                return;
            Color c = Carton;
            using (Pen pli = new Pen(Assombrir(c, 0.6), 1f) { DashStyle = DashStyle.Dot })
            using (Pen bord = new Pen(Assombrir(c, 0.45), 1.8f))
            {
                switch (ct.Style)
                {
                    case StyleCarton.CaisseAmericaine:
                        // Rabats du dessus qui se rejoignent au milieu.
                        g.DrawLine(pli, P(0, w / 2, h), P(l, w / 2, h));
                        break;
                    case StyleCarton.RabatsRecouvrants:
                        // Le rabat extérieur couvre toute la largeur : son bord longe l'avant.
                        g.DrawLine(pli, P(0, w * 0.96, h), P(l, w * 0.96, h));
                        break;
                    case StyleCarton.Couvercle:
                    {
                        // Bord du couvercle sur l'avant et le côté droit ; couvercle un peu plus clair.
                        double z = Math.Max(0, h - Math.Min(h, ct.HauteurCouvercle));
                        using (Brush voile = new SolidBrush(Color.FromArgb(45, Color.White)))
                        {
                            g.FillPolygon(voile, new[] { P(0, w, z), P(l, w, z), P(l, w, h), P(0, w, h) });
                            g.FillPolygon(voile, new[] { P(l, 0, z), P(l, w, z), P(l, w, h), P(l, 0, h) });
                        }
                        if (z > 0)
                        {
                            g.DrawLine(bord, P(0, w, z), P(l, w, z));
                            g.DrawLine(bord, P(l, w, z), P(l, 0, z));
                        }
                        break;
                    }
                    case StyleCarton.Livre:
                    {
                        // Charnière à l'arrière du dessus ; rabat avant replié sur l'avant, jusqu'en bas.
                        g.DrawLine(bord, P(0, 0, h), P(l, 0, h));
                        double e = Math.Min(l, w) * 0.02;
                        g.DrawLine(pli, P(e, w, h), P(e, w, 0));
                        g.DrawLine(pli, P(l - e, w, h), P(l - e, w, 0));
                        break;
                    }
                }
            }
        }
    }

    /// <summary>
    /// Pile des panneaux en perspective : couches, intercalaires (en brun), sachet (en bleu) et, si demandé,
    /// le carton autour en transparence. La hauteur est agrandie quand la pile est très plate.
    /// </summary>
    internal class SchemaPileKit : Control
    {
        private ResultatKit _r;
        private KitSpec _k;

        public SchemaPileKit()
        {
            DoubleBuffered = true;
            ResizeRedraw = true;
            Height = 230;
            Ajustement.Hauteur(this, 0.55, 230, 520);
            Margin = new Padding(0, 0, 0, 6);
        }

        public bool AvecCarton { get; set; }

        public void Afficher(KitSpec k, ResultatKit r)
        {
            _k = k;
            _r = r;
            Invalidate();
        }

        private struct Boite
        {
            public double X, Y, Z, L, W, H;
            public Color Couleur;
        }

        private static readonly double C30 = Math.Cos(Math.PI / 6), S30 = Math.Sin(Math.PI / 6);

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.Clear(Theme.Blanc);
            g.SmoothingMode = SmoothingMode.AntiAlias;
            using (Pen bord = new Pen(Theme.Bordure))
                g.DrawRectangle(bord, 0, 0, Width - 1, Height - 1);
            if (_r == null || !_r.Valide)
            {
                TextRenderer.DrawText(g, Langue.T("Ajoutez des panneaux pour voir l'empilage."), Theme.Police, new Rectangle(0, 0, Width, Height),
                    Theme.TexteDoux, TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.WordBreak);
                return;
            }

            double chants = _r.MousseChants;
            // Place de la pile dans le carton : jeu et parois (doubles aux bouts d'une boîte à couvercle ou d'un portefeuille).
            double jeu = 0;
            double jx = AvecCarton ? _k.JeuCarton + _r.Carton.ParoiLongueur : 0, jy = AvecCarton ? _k.JeuCarton + _r.Carton.ParoiLargeur : 0,
                jz = AvecCarton ? _k.JeuCarton + _k.EpaisseurCarton : 0;
            double longueur = _r.EncombrementLongueur + 2 * jx, largeur = _r.EncombrementLargeur + 2 * jy, hauteur = _r.Hauteur + 2 * jz;
            // Hauteur agrandie pour une pile très plate, sans dépasser 6 fois.
            double agrandi = Math.Max(1, Math.Min(6, 0.22 * Math.Max(longueur, largeur) / Math.Max(1, hauteur)));

            List<Boite> boites = new List<Boite>();
            double ei = _k.EpaisseurIntercalaireCouches, em = _k.EpaisseurMousseCouches;
            bool cartonExt = _k.IntercalairesDessusDessous && ei > 0, mousseExt = _k.MousseDessusDessous && em > 0;
            // Une couche de séparation : la mousse contre les panneaux, l'intercalaire en carton de l'autre côté.
            // Séparations découpées là où le sachet les traverse.
            RectangleKit trou = null;
            Action<double, double, Color> feuille = (zc, h, couleur) =>
            {
                foreach (RectangleKit m in ResultatKit.AutourDuTrou(_r.Longueur, _r.Largeur, trou))
                    boites.Add(new Boite { X = m.X, Y = m.Y, Z = zc, L = m.Longueur, W = m.Largeur, H = h, Couleur = couleur });
            };
            Action<double, bool, bool, bool> separer = (z, mousse, carton, sousPanneaux) =>
            {
                double zc = z;
                if (!sousPanneaux && mousse)
                {
                    feuille(zc, em, CouleursKit.Mousse);
                    zc += em;
                }
                if (carton)
                {
                    feuille(zc, ei, CouleursKit.Intercalaire);
                    zc += ei;
                }
                if (sousPanneaux && mousse)
                    feuille(zc, em, CouleursKit.Mousse);
            };
            separer(0, mousseExt, cartonExt, true);
            for (int i = 0; i < _r.Couches.Count; i++)
            {
                CoucheKit c = _r.Couches[i];
                foreach (PanneauPlace p in c.Panneaux)
                    boites.Add(new Boite
                    {
                        X = p.Place.X, Y = p.Place.Y, Z = c.Z, L = p.Place.Longueur, W = p.Place.Largeur, H = p.Panneau.Epaisseur,
                        Couleur = i % 2 == 0 ? CouleursKit.Panneau : CouleursKit.PanneauAlt
                    });
                if (c.Sachet != null && !c.SachetSuite)
                    boites.Add(new Boite { X = c.Sachet.X, Y = c.Sachet.Y, Z = c.Z, L = c.Sachet.Longueur, W = c.Sachet.Largeur, H = _k.SachetEpaisseur, Couleur = CouleursKit.Sachet });
                bool entreDeux = i < _r.Couches.Count - 1 || _r.SachetDessus;
                trou = _r.TrouSeparation(i);
                separer(c.Z + c.Epaisseur, em > 0 && (entreDeux || mousseExt), ei > 0 && (entreDeux || cartonExt), false);
                trou = null;
            }
            if (_r.SachetDessus)
            {
                double sl = Math.Max(_k.SachetLongueur, _k.SachetLargeur), sw = Math.Min(_k.SachetLongueur, _k.SachetLargeur);
                boites.Add(new Boite { X = (_r.Longueur - sl) / 2, Y = (_r.Largeur - sw) / 2, Z = _r.ZSachet, L = sl, W = sw, H = _k.SachetEpaisseur, Couleur = CouleursKit.Sachet });
                separer(_r.ZSachet + _k.SachetEpaisseur, mousseExt, cartonExt, false);
            }
            foreach (CaleKit cale in _r.Cales)
                boites.Add(new Boite { X = cale.Place.X, Y = cale.Place.Y, Z = cale.Z, L = cale.Place.Longueur, W = cale.Place.Largeur, H = cale.Hauteur, Couleur = CouleursKit.Polystyrene });
            for (int i = 0; i < boites.Count; i++)
            {
                Boite b = boites[i];
                b.X += jx + chants;
                b.Y += jy + chants;
                b.Z += jz;
                boites[i] = b;
            }
            // Mousse des chants : les bandes arrière et gauche sous la pile, les bandes avant et droite par-dessus, en transparence.
            List<Boite> chantsArriere = new List<Boite>(), chantsAvant = new List<Boite>();
            if (chants > 0)
            {
                double le = _r.EncombrementLongueur, we = _r.EncombrementLargeur, h = _r.Hauteur;
                Color m = CouleursKit.Mousse, mt = Color.FromArgb(120, CouleursKit.Mousse);
                chantsArriere.Add(new Boite { X = jx, Y = jy, Z = jz, L = le, W = chants, H = h, Couleur = m });
                chantsArriere.Add(new Boite { X = jx, Y = jy + chants, Z = jz, L = chants, W = we - 2 * chants, H = h, Couleur = m });
                chantsAvant.Add(new Boite { X = jx + le - chants, Y = jy + chants, Z = jz, L = chants, W = we - 2 * chants, H = h, Couleur = mt });
                chantsAvant.Add(new Boite { X = jx, Y = jy + we - chants, Z = jz, L = le, W = chants, H = h, Couleur = mt });
            }

            // Échelle : tout le dessin (carton compris) tient dans le contrôle, avec une marge pour les cotes.
            Func<double, double, double, PointF> brut = (x, y, z) => new PointF((float)((x - y) * C30), (float)((x + y) * S30 - z * agrandi));
            PointF[] coins =
            {
                brut(0, 0, 0), brut(longueur, 0, 0), brut(0, largeur, 0), brut(longueur, largeur, 0),
                brut(0, 0, hauteur), brut(longueur, 0, hauteur), brut(0, largeur, hauteur), brut(longueur, largeur, hauteur)
            };
            float minX = coins.Min(p => p.X), maxX = coins.Max(p => p.X), minY = coins.Min(p => p.Y), maxY = coins.Max(p => p.Y);
            float marge = 26, bas = 34;
            float echelle = Math.Min((Width - 2 * marge) / Math.Max(1, maxX - minX), (Height - marge - bas) / Math.Max(1, maxY - minY));
            float ox = (Width - (maxX - minX) * echelle) / 2 - minX * echelle, oy = marge - minY * echelle;
            Func<double, double, double, PointF> P = (x, y, z) =>
            {
                PointF b = brut(x, y, z);
                return new PointF(ox + b.X * echelle, oy + b.Y * echelle);
            };

            if (AvecCarton)
                Carton(g, P, longueur, largeur, hauteur, false, _r.Carton);
            // Du plus loin au plus proche : par couche, puis le long de la diagonale avant.
            foreach (Boite b in chantsArriere)
                Dessiner(g, P, b);
            foreach (Boite b in boites.OrderBy(b => Math.Round(b.Z, 3)).ThenBy(b => b.X + b.Y))
                Dessiner(g, P, b);
            foreach (Boite b in chantsAvant)
                Dessiner(g, P, b);
            if (AvecCarton)
                Carton(g, P, longueur, largeur, hauteur, true, _r.Carton);

            // Cotes de la pile, mousse des chants comprise (ou du carton extérieur).
            double cl = AvecCarton ? _r.Carton.ExterieurLongueur : _r.EncombrementLongueur, cw = AvecCarton ? _r.Carton.ExterieurLargeur : _r.EncombrementLargeur,
                ch = AvecCarton ? _r.Carton.ExterieurHauteur : _r.Hauteur;
            double x0 = AvecCarton ? 0 : jeu, x1 = AvecCarton ? longueur : jeu + _r.EncombrementLongueur, y1 = AvecCarton ? largeur : jeu + _r.EncombrementLargeur;
            using (Font f = new Font(Theme.Police.FontFamily, Theme.Police.Size - 0.5f))
            {
                Cote(g, f, P(x0, y1, 0), P(x1, y1, 0), CouleursKit.Nb(cl), 1);
                Cote(g, f, P(x1, y1, 0), P(x1, AvecCarton ? 0 : jeu, 0), CouleursKit.Nb(cw), 1);
                PointF h0 = P(x0, y1, 0), h1 = P(x0, y1, AvecCarton ? hauteur : jeu + _r.Hauteur);
                using (Pen p = new Pen(Theme.TexteDoux))
                    g.DrawLine(p, h0.X - 8, h0.Y, h1.X - 8, h1.Y);
                TextRenderer.DrawText(g, CouleursKit.Nb(ch), f, new Point((int)h1.X - 12 - TextRenderer.MeasureText(CouleursKit.Nb(ch), f).Width, (int)((h0.Y + h1.Y) / 2) - 7), Theme.Texte);
                string legende = agrandi > 1.05 ? string.Format(Langue.Culture, Langue.T("Hauteur agrandie × {0:0.#} pour la lisibilité"), agrandi) : "";
                if (legende.Length > 0)
                    TextRenderer.DrawText(g, legende, Theme.PolicePetite, new Point(6, Height - 18), Theme.TexteDoux);
            }
        }

        private static void Dessiner(Graphics g, Func<double, double, double, PointF> P, Boite b)
        {
            PointF[] dessus = { P(b.X, b.Y, b.Z + b.H), P(b.X + b.L, b.Y, b.Z + b.H), P(b.X + b.L, b.Y + b.W, b.Z + b.H), P(b.X, b.Y + b.W, b.Z + b.H) };
            PointF[] avant = { P(b.X, b.Y + b.W, b.Z), P(b.X + b.L, b.Y + b.W, b.Z), P(b.X + b.L, b.Y + b.W, b.Z + b.H), P(b.X, b.Y + b.W, b.Z + b.H) };
            PointF[] droite = { P(b.X + b.L, b.Y, b.Z), P(b.X + b.L, b.Y + b.W, b.Z), P(b.X + b.L, b.Y + b.W, b.Z + b.H), P(b.X + b.L, b.Y, b.Z + b.H) };
            using (Pen trait = new Pen(CouleursKit.Assombrir(b.Couleur, 0.55), 1f))
            {
                foreach (KeyValuePair<PointF[], double> face in new[]
                {
                    new KeyValuePair<PointF[], double>(avant, 0.8), new KeyValuePair<PointF[], double>(droite, 0.68), new KeyValuePair<PointF[], double>(dessus, 1.0)
                })
                {
                    using (Brush br = new SolidBrush(CouleursKit.Assombrir(b.Couleur, face.Value)))
                        g.FillPolygon(br, face.Key);
                    g.DrawPolygon(trait, face.Key);
                }
            }
        }

        /// <summary>Carton en transparence : les faces arrière d'abord, les arêtes avant par-dessus la pile.</summary>
        private static void Carton(Graphics g, Func<double, double, double, PointF> P, double l, double w, double h, bool avant, CartonKit ct)
        {
            Color c = CouleursKit.Carton;
            if (!avant)
            {
                using (Brush fond = new SolidBrush(Color.FromArgb(40, c)))
                {
                    g.FillPolygon(fond, new[] { P(0, 0, 0), P(l, 0, 0), P(l, 0, h), P(0, 0, h) });
                    g.FillPolygon(fond, new[] { P(0, 0, 0), P(0, w, 0), P(0, w, h), P(0, 0, h) });
                    g.FillPolygon(fond, new[] { P(0, 0, 0), P(l, 0, 0), P(l, w, 0), P(0, w, 0) });
                }
                using (Pen p = new Pen(CouleursKit.Assombrir(c, 0.8), 1f) { DashStyle = DashStyle.Dash })
                {
                    g.DrawLine(p, P(0, 0, 0), P(l, 0, 0));
                    g.DrawLine(p, P(0, 0, 0), P(0, w, 0));
                    g.DrawLine(p, P(0, 0, 0), P(0, 0, h));
                }
                return;
            }
            using (Brush fond = new SolidBrush(Color.FromArgb(55, c)))
            {
                g.FillPolygon(fond, new[] { P(0, w, 0), P(l, w, 0), P(l, w, h), P(0, w, h) });
                g.FillPolygon(fond, new[] { P(l, 0, 0), P(l, w, 0), P(l, w, h), P(l, 0, h) });
            }
            using (Pen p = new Pen(CouleursKit.Assombrir(c, 0.7), 1.6f))
            {
                PointF[] haut = { P(0, 0, h), P(l, 0, h), P(l, w, h), P(0, w, h) };
                g.DrawPolygon(p, haut);
                g.DrawLine(p, P(0, w, 0), P(l, w, 0));
                g.DrawLine(p, P(l, w, 0), P(l, 0, 0));
                g.DrawLine(p, P(0, w, 0), P(0, w, h));
                g.DrawLine(p, P(l, w, 0), P(l, w, h));
                g.DrawLine(p, P(l, 0, 0), P(l, 0, h));
                CouleursKit.MarquesCarton(g, P, ct, l, w, h);
            }
        }

        private static void Cote(Graphics g, Font f, PointF a, PointF b, string texte, int sens)
        {
            float dx = b.X - a.X, dy = b.Y - a.Y, n = (float)Math.Sqrt(dx * dx + dy * dy);
            if (n < 1)
                return;
            float px = -dy / n * 10 * sens, py = dx / n * 10 * sens;
            if (py < 0) { px = -px; py = -py; }
            PointF a2 = new PointF(a.X + px, a.Y + py), b2 = new PointF(b.X + px, b.Y + py);
            using (Pen p = new Pen(Theme.TexteDoux))
            {
                p.CustomStartCap = new AdjustableArrowCap(3, 4);
                p.CustomEndCap = new AdjustableArrowCap(3, 4);
                g.DrawLine(p, a2, b2);
            }
            Size t = TextRenderer.MeasureText(texte, f);
            TextRenderer.DrawText(g, texte, f, new Point((int)((a2.X + b2.X) / 2 - t.Width / 2 + px * 0.6f), (int)((a2.Y + b2.Y) / 2 + py * 0.4f)), Theme.Texte);
        }
    }

    /// <summary>Vue de dessus de chaque couche : panneaux numérotés dans l'ordre de pose, sachet en bleu, zones à caler hachurées.</summary>
    internal class SchemaCouchesKit : Control
    {
        private ResultatKit _r;

        public SchemaCouchesKit()
        {
            DoubleBuffered = true;
            ResizeRedraw = true;
            Height = 60;
            Margin = new Padding(0, 0, 0, 6);
        }

        public void Afficher(ResultatKit r)
        {
            _r = r;
            AjusterHauteur();
            Invalidate();
        }

        protected override void OnResize(EventArgs e)
        {
            base.OnResize(e);
            AjusterHauteur();
        }

        private const int Titre = 18, Ecart = 10;

        private float Echelle()
        {
            return _r == null || !_r.Valide ? 0 : (float)((Width - 12) / Math.Max(1, _r.Longueur));
        }

        private void AjusterHauteur()
        {
            if (_r == null || !_r.Valide || Width < 40)
                return;
            int h = 6 + _r.Couches.Count * (Titre + (int)Math.Ceiling(_r.Largeur * Echelle()) + Ecart);
            h = Math.Max(60, h);
            if (h != Height)
                Height = h;
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.Clear(Theme.Blanc);
            using (Pen bord = new Pen(Theme.Bordure))
                g.DrawRectangle(bord, 0, 0, Width - 1, Height - 1);
            if (_r == null || !_r.Valide)
                return;
            float s = Echelle();
            float y = 6;
            using (Font petit = new Font(Theme.Police.FontFamily, Math.Max(6.5f, Theme.Police.Size - 1)))
            using (Font numero = new Font(Theme.Police.FontFamily, Theme.Police.Size, FontStyle.Bold))
            using (HatchBrush hachure = new HatchBrush(HatchStyle.BackwardDiagonal, Color.FromArgb(140, CouleursKit.Libre), Color.Transparent))
            {
                foreach (CoucheKit c in _r.Couches)
                {
                    string titre = string.Format(Langue.Culture, Langue.T("Couche {0} — {1} mm : {2}"), c.Numero, CouleursKit.Nb(c.Epaisseur), TexteKit.ContenuCouche(c));
                    TextRenderer.DrawText(g, titre, Theme.PoliceGras, new Rectangle(6, (int)y, Width - 12, Titre), Theme.Texte, TextFormatFlags.EndEllipsis);
                    y += Titre;
                    RectangleF fond = new RectangleF(6, y, (float)(_r.Longueur * s), (float)(_r.Largeur * s));
                    using (Brush b = new SolidBrush(Color.FromArgb(246, 240, 230)))
                        g.FillRectangle(b, fond);
                    foreach (RectangleKit l in c.Libres)
                        g.FillRectangle(hachure, Rect(fond, l, s));
                    foreach (PanneauPlace p in c.Panneaux)
                    {
                        RectangleF r = Rect(fond, p.Place, s);
                        Color couleur = p.Panneau.Epaisseur < c.Epaisseur - 1e-6 ? CouleursKit.PanneauAlt : CouleursKit.Panneau;
                        using (Brush b = new SolidBrush(couleur))
                            g.FillRectangle(b, r);
                        using (Pen trait = new Pen(CouleursKit.Assombrir(couleur, 0.5)))
                            g.DrawRectangle(trait, r.X, r.Y, r.Width, r.Height);
                        string t = p.Numero.ToString(CultureInfo.InvariantCulture);
                        string nom = TexteKit.NomPanneau(p.Panneau);
                        Size tn = TextRenderer.MeasureText(t + " " + nom, petit);
                        string affiche = tn.Width < r.Width - 4 && tn.Height < r.Height ? t + " " + nom : t;
                        TextRenderer.DrawText(g, affiche, affiche == t ? numero : petit, Rectangle.Round(r), Color.FromArgb(60, 40, 20),
                            TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding);
                    }
                    foreach (CaleKit cale in _r.Cales.Where(x => x.Couche == c.Numero && !x.SurSachet))
                    {
                        RectangleF r = Rect(fond, cale.Place, s);
                        using (Brush b = new SolidBrush(CouleursKit.Polystyrene))
                            g.FillRectangle(b, r);
                        using (HatchBrush points = new HatchBrush(HatchStyle.DottedGrid, Color.FromArgb(150, 150, 140), Color.Transparent))
                            g.FillRectangle(points, r);
                        using (Pen trait = new Pen(Color.FromArgb(130, 130, 120)))
                            g.DrawRectangle(trait, r.X, r.Y, r.Width, r.Height);
                        if (r.Width > 16 && r.Height > 12)
                            TextRenderer.DrawText(g, Langue.T("PS"), petit, Rectangle.Round(r), Color.FromArgb(90, 90, 80),
                                TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding);
                    }
                    if (c.Sachet != null)
                    {
                        RectangleF r = Rect(fond, c.Sachet, s);
                        using (Brush b = new SolidBrush(CouleursKit.Sachet))
                            g.FillRectangle(b, r);
                        TextRenderer.DrawText(g, Langue.T("Q"), numero, Rectangle.Round(r), Color.White, TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter);
                    }
                    using (Pen p = new Pen(Theme.BordureFoncee))
                        g.DrawRectangle(p, fond.X, fond.Y, fond.Width, fond.Height);
                    y += fond.Height + Ecart;
                }
            }
        }

        /// <summary>Le coin avant gauche de la couche est en bas à gauche du dessin (vue de dessus, avant en bas).</summary>
        private RectangleF Rect(RectangleF fond, RectangleKit r, float s)
        {
            return new RectangleF(fond.X + (float)(r.X * s), fond.Bottom - (float)((r.Y + r.Largeur) * s), (float)(r.Longueur * s), (float)(r.Largeur * s));
        }
    }

    /// <summary>
    /// Patron à plat du carton, plis en pointillé : caisse (patte de collage, 4 faces, rabats en haut et en bas), boîte à couvercle
    /// (fond et couvercle, chacun un plateau aux côtés relevés) ou portefeuille (fond, dos, dessus, rabat avant, rabats d'extrémité).
    /// </summary>
    internal class SchemaPatronCarton : Control
    {
        private CartonKit _c;
        private KitSpec _k;

        public SchemaPatronCarton()
        {
            DoubleBuffered = true;
            ResizeRedraw = true;
            Height = 190;
            Margin = new Padding(0, 0, 0, 6);
        }

        public void Afficher(KitSpec k, CartonKit c)
        {
            _k = k;
            _c = c;
            AjusterHauteur();
            Invalidate();
        }

        private const float Marge = 14, Bas = 30;
        /// <summary>Écart entre le fond et le couvercle dessinés côte à côte (part de la longueur du fond).</summary>
        private const double Ecart = 0.06;

        /// <summary>Largeur × hauteur de tout ce qui est dessiné (mm).</summary>
        private double[] Emprise()
        {
            if (_c.Patrons == null || _c.Patrons.Count == 0)
                return new[] { _c.PatronLongueur, _c.PatronHauteur };
            double l = _c.Patrons.Sum(p => p.Longueur) + (_c.Patrons.Count - 1) * Ecart * _c.Patrons[0].Longueur;
            return new[] { l, _c.Patrons.Max(p => p.Hauteur) };
        }

        /// <summary>Boîte à couvercle et portefeuille : les feuilles côte à côte, avec leurs plis et leurs découpes.</summary>
        private void DessinerFeuilles(Graphics g)
        {
            double[] e = Emprise();
            float s = (float)Math.Min((Width - 2 * Marge) / e[0], (Height - Marge - Bas) / e[1]);
            float x = (float)((Width - e[0] * s) / 2);
            Color fond = Color.FromArgb(232, 205, 160);
            using (Brush b = new SolidBrush(fond))
            using (Pen trait = new Pen(CouleursKit.Assombrir(fond, 0.5), 1.4f))
            using (Pen pli = new Pen(CouleursKit.Assombrir(fond, 0.5), 1f) { DashStyle = DashStyle.Dash })
            using (Font petit = new Font(Theme.Police.FontFamily, Math.Max(6.5f, Theme.Police.Size - 1.5f)))
            {
                foreach (PatronCarton p in _c.Patrons)
                {
                    float y = Marge + (float)((e[1] - p.Hauteur) * s / 2);
                    float c = (float)(p.Cotes * s), cl = (float)(p.CentreLongueur * s), cw = (float)(p.CentreLargeur * s);
                    if (_c.Style == StyleCarton.Couvercle)
                    {
                        // Plateau en croix : le centre, un côté sur chaque bord, et des pattes d'angle repliées à l'intérieur.
                        float x0 = x + c, y0 = y + c, patte = Math.Min(c * 0.8f, Math.Min(cl, cw) / 4);
                        PointF[] contour =
                        {
                            new PointF(x0, y), new PointF(x0 + cl, y), new PointF(x0 + cl, y0 - c + 0.01f),
                            new PointF(x0 + cl + patte, y0 - patte), new PointF(x0 + cl + c, y0), new PointF(x0 + cl + c, y0 + cw),
                            new PointF(x0 + cl + patte, y0 + cw + patte), new PointF(x0 + cl, y0 + cw + c), new PointF(x0, y0 + cw + c),
                            new PointF(x0 - patte, y0 + cw + patte), new PointF(x, y0 + cw), new PointF(x, y0), new PointF(x0 - patte, y0 - patte)
                        };
                        g.FillPolygon(b, contour);
                        g.DrawPolygon(trait, contour);
                        g.DrawRectangle(pli, x0, y0, cl, cw);
                        TextRenderer.DrawText(g, string.Format(Langue.Culture, "{0}\n{1} × {2}", p.Nom, CouleursKit.Nb(p.CentreLongueur), CouleursKit.Nb(p.CentreLargeur)),
                            petit, new Rectangle((int)x0, (int)y0, (int)cl, (int)cw), Color.FromArgb(90, 60, 30),
                            TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.WordBreak);
                    }
                    else
                    {
                        // Portefeuille, de haut en bas : rabat avant, dessus, dos, fond ; rabats d'extrémité à gauche et à droite du dessus et du fond.
                        float x0 = x + c, dos = c;
                        float yRabat = y, yDessus = y + c, yDos = yDessus + cw, yFond = yDos + dos, yBas = yFond + cw;
                        g.FillRectangle(b, x0, yRabat, cl, yBas - yRabat);
                        foreach (float yy in new[] { yDessus, yFond })
                        {
                            g.FillRectangle(b, x, yy + 2, c, cw - 4);
                            g.FillRectangle(b, x0 + cl, yy + 2, c, cw - 4);
                            g.DrawRectangle(trait, x, yy + 2, c, cw - 4);
                            g.DrawRectangle(trait, x0 + cl, yy + 2, c, cw - 4);
                        }
                        g.DrawRectangle(trait, x0, yRabat, cl, yBas - yRabat);
                        foreach (float yy in new[] { yDessus, yDos, yFond })
                            g.DrawLine(pli, x0, yy, x0 + cl, yy);
                        foreach (float yy in new[] { yDessus, yFond })
                        {
                            g.DrawLine(pli, x0, yy + 2, x0, yy + cw - 2);
                            g.DrawLine(pli, x0 + cl, yy + 2, x0 + cl, yy + cw - 2);
                        }
                        string[] noms = { Langue.T("Rabat avant"), Langue.T("Dessus"), Langue.T("Dos"), Langue.T("Fond") };
                        float[] hauts = { yRabat, yDessus, yDos, yFond, yBas };
                        for (int i = 0; i < 4; i++)
                            TextRenderer.DrawText(g, noms[i], petit, new Rectangle((int)x0, (int)hauts[i], (int)cl, (int)(hauts[i + 1] - hauts[i])), Color.FromArgb(90, 60, 30),
                                TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis);
                    }
                    x += (float)((p.Longueur + Ecart * _c.Patrons[0].Longueur) * s);
                }
                string cote = string.Join("  +  ", _c.Patrons.Select(p => string.Format(Langue.Culture, "{0} {1} × {2}", p.Nom, CouleursKit.Nb(p.Longueur), CouleursKit.Nb(p.Hauteur))))
                    + string.Format(Langue.Culture, Langue.T(" mm — {0:0.00} m²"), _c.Surface);
                TextRenderer.DrawText(g, cote, Theme.Police, new Rectangle(0, Height - (int)Bas + 6, Width, (int)Bas - 6), Theme.Texte, TextFormatFlags.HorizontalCenter | TextFormatFlags.EndEllipsis);
            }
        }

        protected override void OnResize(EventArgs e)
        {
            base.OnResize(e);
            AjusterHauteur();
        }

        /// <summary>Hauteur à la proportion du patron (au moins 90 px pour un patron très allongé).</summary>
        private void AjusterHauteur()
        {
            if (_c == null || Width < 40)
                return;
            double[] e = Emprise();
            int h = (int)Math.Ceiling(Marge + Bas + (Width - 2 * Marge) * e[1] / e[0]);
            h = Math.Max(90, Math.Min(400, h));
            if (h != Height)
                Height = h;
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.Clear(Theme.Blanc);
            g.SmoothingMode = SmoothingMode.AntiAlias;
            using (Pen bord = new Pen(Theme.Bordure))
                g.DrawRectangle(bord, 0, 0, Width - 1, Height - 1);
            if (_c == null)
                return;
            if (_c.Style == StyleCarton.Couvercle || _c.Style == StyleCarton.Livre)
            {
                DessinerFeuilles(g);
                return;
            }
            double ep = _k.EpaisseurCarton;
            double[] colonnes = { _k.PatteCollage, _c.InterieurLongueur + ep, _c.InterieurLargeur + ep, _c.InterieurLongueur + ep, _c.InterieurLargeur + ep };
            double hFace = _c.InterieurHauteur + 2 * ep;
            float marge = Marge, bas = Bas;
            float s = (float)Math.Min((Width - 2 * marge) / _c.PatronLongueur, (Height - marge - bas) / _c.PatronHauteur);
            float x0 = (float)((Width - _c.PatronLongueur * s) / 2), y0 = marge;
            float rabat = (float)(_c.Rabat * s), face = (float)(hFace * s);
            Color fond = Color.FromArgb(232, 205, 160);
            using (Brush b = new SolidBrush(fond))
            using (Pen trait = new Pen(CouleursKit.Assombrir(fond, 0.5), 1.4f))
            using (Pen pli = new Pen(CouleursKit.Assombrir(fond, 0.5), 1f) { DashStyle = DashStyle.Dash })
            using (Font petit = new Font(Theme.Police.FontFamily, Math.Max(6.5f, Theme.Police.Size - 1.5f)))
            {
                float x = x0;
                for (int i = 0; i < colonnes.Length; i++)
                {
                    float w = (float)(colonnes[i] * s);
                    if (i == 0)
                    {
                        // Patte de collage : trapèze sur la hauteur de la face.
                        PointF[] patte = { new PointF(x + w, y0 + rabat), new PointF(x, y0 + rabat + Math.Min(w, face / 4)), new PointF(x, y0 + rabat + face - Math.Min(w, face / 4)), new PointF(x + w, y0 + rabat + face) };
                        g.FillPolygon(b, patte);
                        g.DrawLines(trait, patte);
                    }
                    else
                    {
                        g.FillRectangle(b, x, y0, w, rabat * 2 + face);
                        g.DrawRectangle(trait, x, y0, w, rabat * 2 + face);
                        g.DrawLine(pli, x, y0 + rabat, x + w, y0 + rabat);
                        g.DrawLine(pli, x, y0 + rabat + face, x + w, y0 + rabat + face);
                        string nom = i % 2 == 1 ? "L " + CouleursKit.Nb(_c.InterieurLongueur) : "l " + CouleursKit.Nb(_c.InterieurLargeur);
                        // Cote de la face dans le rabat du haut (la face elle-même est souvent trop basse pour un texte).
                        Rectangle zoneTexte = face >= 14 ? new Rectangle((int)x, (int)(y0 + rabat), (int)w, (int)face) : new Rectangle((int)x, (int)y0, (int)w, (int)rabat);
                        TextRenderer.DrawText(g, nom, petit, zoneTexte, Color.FromArgb(90, 60, 30),
                            TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis);
                    }
                    if (i > 0 && i < colonnes.Length)
                        g.DrawLine(pli, x, y0 + rabat, x, y0 + rabat + face);
                    x += w;
                }
                string cote = string.Format(Langue.Culture, Langue.T("Patron à plat : {0} × {1} mm — {2:0.00} m²"),
                    CouleursKit.Nb(_c.PatronLongueur), CouleursKit.Nb(_c.PatronHauteur), _c.Surface);
                TextRenderer.DrawText(g, cote, Theme.Police, new Rectangle(0, Height - (int)bas + 6, Width, (int)bas - 6), Theme.Texte, TextFormatFlags.HorizontalCenter);
            }
        }
    }
}
