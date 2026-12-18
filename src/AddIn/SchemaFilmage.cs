using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;
using CalageMeubles.Core;

namespace CalageMeubles.AddIn
{
    /// <summary>
    /// Schéma en perspective du filmage : les meubles sur leur palette, enveloppés d'un film bleuté transparent
    /// sur les côtés et (ou) sur le dessus.
    /// </summary>
    internal class SchemaFilmage : Control
    {
        private static readonly Color Film = Color.FromArgb(95, 150, 205, 240);
        private static readonly Color BordFilm = Color.FromArgb(70, 130, 190);
        private static readonly Color Reflet = Color.FromArgb(200, 255, 255, 255);

        private bool _cotes, _dessus;

        public SchemaFilmage()
        {
            DoubleBuffered = true;
            ResizeRedraw = true;
            Height = 170;
            Ajustement.Hauteur(this, 0.4, 170, 420);
            BackColor = SystemColors.Window;
        }

        public void Definir(bool cotes, bool dessus)
        {
            _cotes = cotes;
            _dessus = dessus;
            Invalidate();
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.Clear(BackColor);

            double w = 3, h = 2, d = 2, ep = 0.5, f = 0.07;
            double largeurUnites = (w + d) * 0.866, hauteurUnites = h + ep + (w + d) * 0.5;
            double echelle = Math.Max(1, Math.Min((Width - 24) / largeurUnites, (Height - 34) / hauteurUnites));
            double origineX = (Width - largeurUnites * echelle) / 2 + d * 0.866 * echelle;
            double origineY = 10 + h * echelle;
            Func<double, double, double, PointF> P = (x, y, z) => new PointF(
                (float)(origineX + (x - z) * 0.866 * echelle),
                (float)(origineY - y * echelle + (x + z) * 0.5 * echelle));

            // Palette, puis quatre meubles (deux par deux sur deux couches), vus par leurs faces visibles.
            SchemaCerclage.Palette(g, (u, y) => P(w, y, u * d), SchemaCerclage.BoisClair, ep, ep * 0.3);
            SchemaCerclage.Palette(g, (u, y) => P(u * w, y, d), SchemaCerclage.Bois, ep, ep * 0.3);
            SchemaCerclage.Face(g, SchemaCerclage.Carton, P(0, h, 0), P(w, h, 0), P(w, h, d), P(0, h, d));
            SchemaCerclage.Face(g, SchemaCerclage.CartonSombre, P(w, 0, 0), P(w, h, 0), P(w, h, d), P(w, 0, d));
            SchemaCerclage.Face(g, SchemaCerclage.Carton, P(0, 0, d), P(w, 0, d), P(w, h, d), P(0, h, d));
            using (Pen joint = new Pen(Color.FromArgb(150, 120, 80)))
            {
                g.DrawLine(joint, P(w / 2, 0, d), P(w / 2, h, d));
                g.DrawLine(joint, P(0, h / 2, d), P(w, h / 2, d));
                g.DrawLine(joint, P(w, h / 2, 0), P(w, h / 2, d));
                g.DrawLine(joint, P(w / 2, h, 0), P(w / 2, h, d));
            }

            // Film : un peu à l'extérieur des meubles, du dessus de la palette au dessus de la charge.
            double x0 = -f, x1 = w + f, z0 = -f, z1 = d + f, haut = h + (_dessus ? f : 0);
            if (_cotes)
            {
                Voile(g, P(x1, 0, z0), P(x1, haut, z0), P(x1, haut, z1), P(x1, 0, z1));
                Voile(g, P(x0, 0, z1), P(x1, 0, z1), P(x1, haut, z1), P(x0, haut, z1));
                using (Pen reflet = new Pen(Reflet, 2f))
                {
                    g.DrawLine(reflet, P(0.4, 0.3, z1), P(1.3, 1.6, z1));
                    g.DrawLine(reflet, P(1.6, 0.2, z1), P(2.5, 1.5, z1));
                    g.DrawLine(reflet, P(x1, 0.4, 0.5), P(x1, 1.5, 1.4));
                }
            }
            if (_dessus)
            {
                Voile(g, P(x0, haut, z0), P(x1, haut, z0), P(x1, haut, z1), P(x0, haut, z1));
                using (Pen reflet = new Pen(Reflet, 2f))
                    g.DrawLine(reflet, P(0.6, haut, 0.5), P(1.9, haut, 1.3));
            }

            string legende = _cotes && _dessus ? Langue.T("Film sur les côtés et le dessus")
                : _cotes ? Langue.T("Film sur les côtés") : _dessus ? Langue.T("Film sur le dessus (coiffe)") : Langue.T("Aucun film");
            using (Brush texte = new SolidBrush(Color.DimGray))
                g.DrawString(legende, Font, texte, 6, Height - Font.Height - 4);
        }

        private static void Voile(Graphics g, params PointF[] points)
        {
            using (Brush b = new SolidBrush(Film))
                g.FillPolygon(b, points);
            using (Pen p = new Pen(BordFilm, 1.5f))
                g.DrawPolygon(p, points);
        }
    }
}
