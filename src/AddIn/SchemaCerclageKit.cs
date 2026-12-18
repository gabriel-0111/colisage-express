using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Linq;
using System.Windows.Forms;
using CalageMeubles.Commun;
using CalageMeubles.Core;

namespace CalageMeubles.AddIn
{
    /// <summary>
    /// Carton cerclé en perspective : le carton (cotes extérieures), les feuillards sur le dessus, l'avant et le côté droit,
    /// les protège-coins aux arêtes. Les cercles du sens de la longueur passent par-dessus ceux du sens de la largeur,
    /// les ceintures par-dessus les cercles verticaux.
    /// </summary>
    internal class SchemaCerclageKit : Control
    {
        private ResultatKit _r;
        private KitSpec _k;

        public SchemaCerclageKit()
        {
            DoubleBuffered = true;
            ResizeRedraw = true;
            Height = 260;
            Ajustement.Hauteur(this, 0.62, 260, 560);
            Margin = new Padding(0, 0, 0, 6);
        }

        public void Afficher(KitSpec k, ResultatKit r)
        {
            _k = k;
            _r = r;
            Invalidate();
        }

        private static readonly double C30 = Math.Cos(Math.PI / 6), S30 = Math.Sin(Math.PI / 6);

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.Clear(Theme.Blanc);
            g.SmoothingMode = SmoothingMode.AntiAlias;
            using (Pen bord = new Pen(Theme.Bordure))
                g.DrawRectangle(bord, 0, 0, Width - 1, Height - 1);
            if (_r == null || !_r.Valide || _r.Carton == null)
            {
                TextRenderer.DrawText(g, Langue.T("Le carton sera calculé quand les panneaux seront valides (fenêtre Panneaux)."), Theme.Police,
                    new Rectangle(8, 0, Width - 16, Height), Theme.TexteDoux, TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.WordBreak);
                return;
            }

            double l = _r.Carton.ExterieurLongueur, w = _r.Carton.ExterieurLargeur, h = _r.Carton.ExterieurHauteur;
            double agrandi = Math.Max(1, Math.Min(4, 0.3 * Math.Max(l, w) / Math.Max(1, h)));
            Func<double, double, double, PointF> brut = (x, y, z) => new PointF((float)((x - y) * C30), (float)((x + y) * S30 - z * agrandi));
            PointF[] coins = { brut(0, 0, 0), brut(l, 0, 0), brut(0, w, 0), brut(l, w, 0), brut(0, 0, h), brut(l, 0, h), brut(0, w, h), brut(l, w, h) };
            float minX = coins.Min(p => p.X), maxX = coins.Max(p => p.X), minY = coins.Min(p => p.Y), maxY = coins.Max(p => p.Y);
            float marge = 28, bas = 40;
            float s = Math.Min((Width - 2 * marge) / Math.Max(1, maxX - minX), (Height - marge - bas) / Math.Max(1, maxY - minY));
            float ox = (Width - (maxX - minX) * s) / 2 - minX * s, oy = marge - minY * s;
            Func<double, double, double, PointF> P = (x, y, z) =>
            {
                PointF b = brut(x, y, z);
                return new PointF(ox + b.X * s, oy + b.Y * s);
            };

            // Carton : dessus, avant (y = w), côté droit (x = l).
            Color c = CouleursKit.Carton;
            Face(g, new[] { P(0, 0, h), P(l, 0, h), P(l, w, h), P(0, w, h) }, CouleursKit.Assombrir(c, 1.0));
            Face(g, new[] { P(0, w, 0), P(l, w, 0), P(l, w, h), P(0, w, h) }, CouleursKit.Assombrir(c, 0.85));
            Face(g, new[] { P(l, 0, 0), P(l, w, 0), P(l, w, h), P(l, 0, h) }, CouleursKit.Assombrir(c, 0.72));
            CouleursKit.MarquesCarton(g, P, _r.Carton, l, w, h);

            CerclageCartonSpec cs = _k.Cerclage ?? new CerclageCartonSpec();
            ResultatCerclageCarton rc = _r.Cerclage;
            Color feuillard = cs.Matiere == MatiereFeuillard.Polyester ? CouleursKit.FeuillardPET : CouleursKit.FeuillardPP;
            // Largeur dessinée : au moins 3 px pour rester visible.
            double demi = Math.Max(cs.Largeur, 3 / s) / 2;
            if (rc != null)
            {
                foreach (CercleCarton x in rc.Cercles.Where(x => x.Sens == SensCerclage.Largeur))
                {
                    double a = x.Position - demi, b = x.Position + demi;
                    Face(g, new[] { P(a, 0, h), P(b, 0, h), P(b, w, h), P(a, w, h) }, feuillard);
                    Face(g, new[] { P(a, w, 0), P(b, w, 0), P(b, w, h), P(a, w, h) }, CouleursKit.Assombrir(feuillard, 0.85));
                }
                foreach (CercleCarton x in rc.Cercles.Where(x => x.Sens == SensCerclage.Longueur))
                {
                    double a = x.Position - demi, b = x.Position + demi;
                    Face(g, new[] { P(0, a, h), P(l, a, h), P(l, b, h), P(0, b, h) }, feuillard);
                    Face(g, new[] { P(l, a, 0), P(l, b, 0), P(l, b, h), P(l, a, h) }, CouleursKit.Assombrir(feuillard, 0.75));
                }
                foreach (CercleCarton x in rc.Cercles.Where(x => x.Sens == SensCerclage.Horizontal))
                {
                    double a = x.Position - demi * 1 / agrandi, b = x.Position + demi * 1 / agrandi;
                    Face(g, new[] { P(0, w, a), P(l, w, a), P(l, w, b), P(0, w, b) }, CouleursKit.Assombrir(feuillard, 0.85));
                    Face(g, new[] { P(l, 0, a), P(l, w, a), P(l, w, b), P(l, 0, b) }, CouleursKit.Assombrir(feuillard, 0.75));
                }
                if (cs.ProtegeCoins)
                {
                    // Protège-coins aux arêtes visibles franchies par le feuillard.
                    double p = Math.Max(40, 8 / s);
                    foreach (CercleCarton x in rc.Cercles)
                    {
                        if (x.Sens == SensCerclage.Largeur)
                            Coin(g, P(x.Position - p / 2, w, h), P(x.Position + p / 2, w, h));
                        else if (x.Sens == SensCerclage.Longueur)
                            Coin(g, P(l, x.Position - p / 2, h), P(l, x.Position + p / 2, h));
                        else
                            Coin(g, P(l, w, x.Position - p / 2 / agrandi), P(l, w, x.Position + p / 2 / agrandi));
                    }
                }
            }
            using (Pen arete = new Pen(CouleursKit.Assombrir(c, 0.55), 1.4f))
            {
                g.DrawPolygon(arete, new[] { P(0, 0, h), P(l, 0, h), P(l, w, h), P(0, w, h) });
                g.DrawLine(arete, P(0, w, 0), P(l, w, 0));
                g.DrawLine(arete, P(l, w, 0), P(l, 0, 0));
                g.DrawLine(arete, P(0, w, 0), P(0, w, h));
                g.DrawLine(arete, P(l, w, 0), P(l, w, h));
                g.DrawLine(arete, P(l, 0, 0), P(l, 0, h));
            }

            // Cotes extérieures et légende.
            using (Font f = new Font(Theme.Police.FontFamily, Theme.Police.Size - 0.5f))
            {
                Cote(g, f, P(0, w, 0), P(l, w, 0), CouleursKit.Nb(l));
                Cote(g, f, P(l, w, 0), P(l, 0, 0), CouleursKit.Nb(w));
                PointF h0 = P(0, w, 0), h1 = P(0, w, h);
                using (Pen p = new Pen(Theme.TexteDoux))
                    g.DrawLine(p, h0.X - 8, h0.Y, h1.X - 8, h1.Y);
                string th = CouleursKit.Nb(h);
                TextRenderer.DrawText(g, th, f, new Point((int)h1.X - 12 - TextRenderer.MeasureText(th, f).Width, (int)((h0.Y + h1.Y) / 2) - 7), Theme.Texte);
            }
            string legende = rc == null || rc.Cercles.Count == 0 ? Langue.T("Aucun cercle : choisissez un nombre de cercles, ou appliquez le conseil.")
                : CalculCerclageCarton.NomMatiere(cs.Matiere) + (agrandi > 1.05 ? " — " + string.Format(Langue.Culture, Langue.T("Hauteur agrandie × {0:0.#} pour la lisibilité"), agrandi) : "");
            TextRenderer.DrawText(g, legende, Theme.PolicePetite, new Rectangle(6, Height - 18, Width - 12, 16), Theme.TexteDoux, TextFormatFlags.EndEllipsis);
        }

        private static void Face(Graphics g, PointF[] pts, Color couleur)
        {
            using (Brush b = new SolidBrush(couleur))
                g.FillPolygon(b, pts);
            using (Pen p = new Pen(CouleursKit.Assombrir(couleur, 0.7), 1f))
                g.DrawPolygon(p, pts);
        }

        private static void Coin(Graphics g, PointF a, PointF b)
        {
            using (Pen p = new Pen(Color.FromArgb(50, 50, 50), 4f))
            {
                p.StartCap = LineCap.Flat;
                p.EndCap = LineCap.Flat;
                g.DrawLine(p, a, b);
            }
        }

        private static void Cote(Graphics g, Font f, PointF a, PointF b, string texte)
        {
            float dx = b.X - a.X, dy = b.Y - a.Y, n = (float)Math.Sqrt(dx * dx + dy * dy);
            if (n < 1)
                return;
            float px = -dy / n * 12, py = dx / n * 12;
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
}
