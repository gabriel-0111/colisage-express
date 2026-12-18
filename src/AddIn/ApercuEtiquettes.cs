using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Printing;
using System.Linq;
using System.Windows.Forms;
using CalageMeubles.Commun;
using CalageMeubles.Core;

namespace CalageMeubles.AddIn
{
    /// <summary>
    /// Aperçu des étiquettes, une à la fois (flèches pour changer, double-clic pour agrandir), et rendu commun à l'écran,
    /// aux images et à l'impression.
    /// </summary>
    internal class ApercuEtiquettes : Control
    {
        private const int HauteurBarre = 24;
        private List<EtiquettePlan> _etiquettes = new List<EtiquettePlan>();
        private int _page;
        private string _message = "";

        public ApercuEtiquettes()
        {
            DoubleBuffered = true;
            ResizeRedraw = true;
            Height = 330;
            Ajustement.Hauteur(this, 0.8, 330, 760);
            BackColor = Color.FromArgb(206, 210, 216);
            Cursor = Cursors.Hand;
        }

        public List<EtiquettePlan> Etiquettes
        {
            get { return _etiquettes; }
        }

        public void Definir(List<EtiquettePlan> etiquettes, string message)
        {
            _etiquettes = etiquettes ?? new List<EtiquettePlan>();
            _message = message ?? "";
            _page = Math.Max(0, Math.Min(_etiquettes.Count - 1, _page));
            Invalidate();
        }

        public int Page
        {
            get { return _page; }
            set
            {
                _page = Math.Max(0, Math.Min(_etiquettes.Count - 1, value));
                Invalidate();
            }
        }

        protected override void OnMouseClick(MouseEventArgs e)
        {
            base.OnMouseClick(e);
            if (_etiquettes.Count == 0 || e.Button != MouseButtons.Left || e.Y < Height - HauteurBarre)
                return;
            if (e.X < Width / 3)
                Page = _page - 1;
            else if (e.X > Width * 2 / 3)
                Page = _page + 1;
        }

        protected override void OnMouseDoubleClick(MouseEventArgs e)
        {
            base.OnMouseDoubleClick(e);
            if (_etiquettes.Count == 0 || e.Y >= Height - HauteurBarre)
                return;
            using (Form f = new Form())
            {
                f.Text = Langue.T("Aperçu des étiquettes");
                f.Font = Theme.Police;
                f.StartPosition = FormStartPosition.CenterParent;
                f.Size = new Size(640, 860);
                f.ShowIcon = false;
                f.MinimizeBox = false;
                ApercuEtiquettes grand = new ApercuEtiquettes();
                grand._etiquettes = _etiquettes;
                grand._page = _page;
                grand.Cursor = Cursors.Default;
                grand.Dock = DockStyle.Fill;
                f.Controls.Add(grand);
                f.ShowDialog(FindForm());
                Page = grand._page;
            }
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.Clear(BackColor);
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.TextRenderingHint = System.Drawing.Text.TextRenderingHint.AntiAlias;
            if (_etiquettes.Count == 0)
            {
                TextRenderer.DrawText(g, _message, Theme.Police, new Rectangle(10, 0, Width - 20, Height), Theme.TexteDoux,
                    TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.WordBreak);
                return;
            }
            EtiquettePlan et = _etiquettes[_page];
            float zoneL = Width - 16, zoneH = Height - HauteurBarre - 12;
            float s = (float)Math.Min(zoneL / et.Largeur, zoneH / et.Hauteur);
            float fl = (float)(et.Largeur * s), fh = (float)(et.Hauteur * s);
            float ox = (Width - fl) / 2, oy = 6 + (zoneH - fh) / 2;
            using (SolidBrush ombre = new SolidBrush(Color.FromArgb(60, 0, 0, 0)))
                g.FillRectangle(ombre, ox + 3, oy + 3, fl, fh);
            g.FillRectangle(Brushes.White, ox, oy, fl, fh);
            Dessiner(g, et, ox, oy, s, 0.8f);

            Rectangle r = new Rectangle(0, Height - HauteurBarre, Width, HauteurBarre);
            using (SolidBrush fond = new SolidBrush(Theme.Fond))
                g.FillRectangle(fond, r);
            using (Pen bord = new Pen(Theme.Bordure))
                g.DrawLine(bord, 0, r.Top, Width, r.Top);
            TextRenderer.DrawText(g, string.Format(Langue.T("Étiquette {0} / {1} — {2}"), _page + 1, _etiquettes.Count, et.Nom), Theme.Police, r, Theme.Texte,
                TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter);
            Fleche(g, new RectangleF(8, r.Top + 6, 12, 12), true, _page > 0);
            Fleche(g, new RectangleF(Width - 20, r.Top + 6, 12, 12), false, _page < _etiquettes.Count - 1);
        }

        private static void Fleche(Graphics g, RectangleF r, bool gauche, bool active)
        {
            float x0 = gauche ? r.Right : r.Left, x1 = gauche ? r.Left : r.Right;
            using (SolidBrush b = new SolidBrush(active ? Theme.Texte : Theme.TexteClair))
                g.FillPolygon(b, new[] { new PointF(x0, r.Top), new PointF(x1, r.Top + r.Height / 2), new PointF(x0, r.Bottom) });
        }

        /// <summary>
        /// Dessine l'étiquette, coin haut gauche en (ox, oy), à « s » unités du Graphics par mm ;
        /// les traits ne descendent pas sous « minimum » unités (0 à l'impression).
        /// </summary>
        public static void Dessiner(Graphics g, EtiquettePlan e, float ox, float oy, float s, float minimum)
        {
            Func<double, double, PointF> P = (x, y) => new PointF(ox + (float)(x * s), oy + (float)((e.Hauteur - y) * s));
            Func<double[], PointF[]> points = p =>
            {
                PointF[] r = new PointF[p.Length / 2];
                for (int i = 0; i < r.Length; i++)
                    r[i] = P(p[2 * i], p[2 * i + 1]);
                return r;
            };
            foreach (double[] p in e.Pleins)
                g.FillPolygon(Brushes.Black, points(p));
            foreach (double[] p in e.Blancs)
                g.FillPolygon(Brushes.White, points(p));
            using (Pen fin = new Pen(Color.Black, Math.Max(minimum, 0.25f * s)))
            using (Pen epais = new Pen(Color.Black, Math.Max(minimum * 1.5f, 0.7f * s)))
            {
                epais.StartCap = LineCap.Round;
                epais.EndCap = LineCap.Round;
                foreach (double[] t in e.Dessin.Traits)
                    g.DrawLine(fin, P(t[0], t[1]), P(t[2], t[3]));
                foreach (double[] t in e.Dessin.TraitsEpais)
                    g.DrawLine(epais, P(t[0], t[1]), P(t[2], t[3]));
                foreach (double[] c in e.Dessin.Cercles)
                {
                    PointF centre = P(c[0], c[1]);
                    float r = (float)(c[2] * s);
                    g.DrawEllipse(fin, centre.X - r, centre.Y - r, 2 * r, 2 * r);
                }
            }
            foreach (TextePlan t in e.Dessin.Textes)
            {
                float taille = (float)(t.Hauteur * s * 1.25);
                if (taille <= 0.01f)
                    continue;
                // Texte blanc sur le bandeau noir de l'étiquette d'expédition.
                bool surNoir = e.Pleins.Any(p => p.Length == 8 && Dedans(p, t.X, t.Y));
                using (Font police = new Font("Arial", taille, t.Gras ? FontStyle.Bold : FontStyle.Regular, GraphicsUnit.World))
                using (StringFormat format = new StringFormat(StringFormat.GenericTypographic))
                {
                    format.Alignment = t.Alignement == Alignement.Centre ? StringAlignment.Center : StringAlignment.Near;
                    format.LineAlignment = StringAlignment.Center;
                    format.FormatFlags |= StringFormatFlags.NoWrap;
                    g.DrawString(t.Texte, police, surNoir ? Brushes.White : Brushes.Black, P(t.X, t.Y), format);
                }
            }
        }

        private static bool Dedans(double[] p, double x, double y)
        {
            double x0 = Math.Min(p[0], p[4]), x1 = Math.Max(p[0], p[4]), y0 = Math.Min(p[1], p[5]), y1 = Math.Max(p[1], p[5]);
            return x > x0 && x < x1 && y > y0 && y < y1 && Math.Abs(p[1] - p[3]) < 1e-9 && Math.Abs(p[2] - p[4]) < 1e-9;
        }

        /// <summary>Image d'une étiquette à « dpi » points par pouce.</summary>
        public static Bitmap Image(EtiquettePlan e, int dpi)
        {
            float s = dpi / 25.4f;
            Bitmap bmp = new Bitmap((int)Math.Ceiling(e.Largeur * s), (int)Math.Ceiling(e.Hauteur * s));
            bmp.SetResolution(dpi, dpi);
            using (Graphics g = Graphics.FromImage(bmp))
            {
                g.SmoothingMode = SmoothingMode.AntiAlias;
                g.TextRenderingHint = System.Drawing.Text.TextRenderingHint.AntiAlias;
                g.Clear(Color.White);
                Dessiner(g, e, 0, 0, s, 1f);
            }
            return bmp;
        }

        /// <summary>Document d'impression : chaque étiquette « exemplaires » fois, une par page, à la taille réelle.</summary>
        public static PrintDocument Document(List<EtiquettePlan> etiquettes, int exemplaires, string nom)
        {
            List<EtiquettePlan> pages = etiquettes.SelectMany(e => Enumerable.Repeat(e, Math.Max(1, exemplaires))).ToList();
            PrintDocument doc = new PrintDocument();
            doc.DocumentName = nom;
            if (pages.Count > 0)
            {
                // Format de l'étiquette, en centièmes de pouce.
                EtiquettePlan premiere = pages[0];
                doc.DefaultPageSettings.PaperSize = new PaperSize(Langue.T("Étiquette"), (int)Math.Round(premiere.Largeur / 0.254), (int)Math.Round(premiere.Hauteur / 0.254));
                doc.DefaultPageSettings.Margins = new Margins(0, 0, 0, 0);
            }
            int i = 0;
            doc.BeginPrint += delegate { i = 0; };
            doc.PrintPage += (o, a) =>
            {
                Graphics g = a.Graphics;
                g.PageUnit = GraphicsUnit.Millimeter;
                g.SmoothingMode = SmoothingMode.AntiAlias;
                EtiquettePlan e = pages[i];
                // Étiquette centrée sur la zone imprimable (la marge physique de l'imprimante est retirée).
                float l = a.PageSettings.PaperSize.Width * 0.254f, h = a.PageSettings.PaperSize.Height * 0.254f;
                if (a.PageSettings.Landscape)
                {
                    float x = l;
                    l = h;
                    h = x;
                }
                float ox = (l - (float)e.Largeur) / 2 - a.PageSettings.HardMarginX * 0.254f;
                float oy = (h - (float)e.Hauteur) / 2 - a.PageSettings.HardMarginY * 0.254f;
                Dessiner(g, e, Math.Max(-a.PageSettings.HardMarginX * 0.254f, ox), Math.Max(-a.PageSettings.HardMarginY * 0.254f, oy), 1f, 0.1f);
                i++;
                a.HasMorePages = i < pages.Count;
            };
            return doc;
        }
    }
}
