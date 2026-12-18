using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;
using CalageMeubles.Core;

namespace CalageMeubles.AddIn
{
    /// <summary>
    /// Schéma en perspective du cerclage : la charge sur sa palette, avec en bleu les cercles
    /// dans le sens de la longueur, de la largeur et les ceintures horizontales.
    /// </summary>
    internal class SchemaCerclage : Control
    {
        private static readonly Color Bleu = Color.FromArgb(30, 110, 200);
        internal static readonly Color Carton = Color.FromArgb(236, 214, 178);
        internal static readonly Color CartonSombre = Color.FromArgb(214, 186, 142);
        internal static readonly Color Bois = Color.FromArgb(166, 112, 58);
        internal static readonly Color BoisClair = Color.FromArgb(196, 146, 92);

        private int _longueur, _largeur, _horizontal;
        private bool _sousPlateau = true;

        public SchemaCerclage()
        {
            DoubleBuffered = true;
            ResizeRedraw = true;
            Height = 170;
            Ajustement.Hauteur(this, 0.4, 170, 420);
            BackColor = SystemColors.Window;
        }

        public void Definir(int longueur, int largeur, int horizontal, bool sousPlateau)
        {
            _sousPlateau = sousPlateau;
            _longueur = longueur;
            _largeur = largeur;
            _horizontal = horizontal;
            Invalidate();
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.Clear(BackColor);

            double w = 3, h = 2, d = 2, ep = 0.5;
            double largeurUnites = (w + d) * 0.866, hauteurUnites = h + ep + (w + d) * 0.5;
            double echelle = Math.Max(1, Math.Min((Width - 24) / largeurUnites, (Height - 34) / hauteurUnites));
            double origineX = (Width - largeurUnites * echelle) / 2 + d * 0.866 * echelle;
            double origineY = 10 + h * echelle;
            Func<double, double, double, PointF> P = (x, y, z) => new PointF(
                (float)(origineX + (x - z) * 0.866 * echelle),
                (float)(origineY - y * echelle + (x + z) * 0.5 * echelle));

            // Palette (même emprise que la charge), avec ses planches du dessus et ses ouvertures, puis charge.
            double plateau = ep * 0.3;
            Palette(g, (u, y) => P(w, y, u * d), BoisClair, ep, plateau);
            Palette(g, (u, y) => P(u * w, y, d), Bois, ep, plateau);
            Face(g, Carton, P(0, h, 0), P(w, h, 0), P(w, h, d), P(0, h, d));
            Face(g, CartonSombre, P(w, 0, 0), P(w, h, 0), P(w, h, d), P(w, 0, d));
            Face(g, Carton, P(0, 0, d), P(w, 0, d), P(w, h, d), P(0, h, d));

            // Brin du dessous : dans la palette, juste sous les planches du dessus, ou sous toute la palette.
            double bas = _sousPlateau ? -plateau : -ep;

            // Sens de la longueur : dessus, bout droit visible, bout gauche et dessous cachés.
            for (int i = 0; i < _longueur; i++)
            {
                double z = d * (i + 0.5) / _longueur;
                Brin(g, P(0, bas, z), P(0, h, z), true);
                Brin(g, P(0, bas, z), P(w, bas, z), true);
                Brin(g, P(0, h, z), P(w, h, z), false);
                Brin(g, P(w, h, z), P(w, bas, z), false);
            }
            // Sens de la largeur : dessus, face avant visible, face arrière et dessous cachés.
            for (int j = 0; j < _largeur; j++)
            {
                double x = w * (j + 0.5) / _largeur;
                Brin(g, P(x, bas, 0), P(x, h, 0), true);
                Brin(g, P(x, bas, 0), P(x, bas, d), true);
                Brin(g, P(x, h, 0), P(x, h, d), false);
                Brin(g, P(x, h, d), P(x, bas, d), false);
            }
            // Ceintures : faces avant et droite visibles, faces arrière et gauche cachées.
            for (int k = 0; k < _horizontal; k++)
            {
                double y = h * (k + 0.5) / _horizontal;
                Brin(g, P(0, y, 0), P(w, y, 0), true);
                Brin(g, P(0, y, 0), P(0, y, d), true);
                Brin(g, P(w, y, 0), P(w, y, d), false);
                Brin(g, P(0, y, d), P(w, y, d), false);
            }

            int total = _longueur + _largeur + _horizontal;
            string legende = total == 0 ? Langue.T("Aucun cercle") : total + Langue.T(" cercle(s) par palette");
            using (Brush texte = new SolidBrush(Color.DimGray))
                g.DrawString(legende, Font, texte, 6, Height - Font.Height - 4);
        }

        /// <summary>Face visible de la palette : planches du dessous, ouverture sombre, dés aux deux bouts, planches du dessus.</summary>
        /// <param name="pt">Point de la face : u de 0 à 1 le long de la face, y la hauteur.</param>
        internal static void Palette(Graphics g, Func<double, double, PointF> pt, Color bois, double ep, double plateau)
        {
            double semelle = ep * 0.15, de = 0.13;
            Face(g, Color.FromArgb(78, 54, 30), pt(0, -ep + semelle), pt(1, -ep + semelle), pt(1, -plateau), pt(0, -plateau));
            Face(g, bois, pt(0, -ep), pt(1, -ep), pt(1, -ep + semelle), pt(0, -ep + semelle));
            foreach (double u in new[] { 0, 1 - de })
                Face(g, bois, pt(u, -ep + semelle), pt(u + de, -ep + semelle), pt(u + de, -plateau), pt(u, -plateau));
            Face(g, bois, pt(0, -plateau), pt(1, -plateau), pt(1, 0), pt(0, 0));
        }

        internal static void Face(Graphics g, Color couleur, params PointF[] points)
        {
            using (Brush b = new SolidBrush(couleur))
                g.FillPolygon(b, points);
            using (Pen p = new Pen(Color.FromArgb(120, 90, 60)))
                g.DrawPolygon(p, points);
        }

        private static void Brin(Graphics g, PointF a, PointF b, bool cache)
        {
            using (Pen p = new Pen(cache ? Color.FromArgb(140, Bleu) : Bleu, cache ? 2.5f : 4f))
            {
                p.StartCap = LineCap.Round;
                p.EndCap = LineCap.Round;
                if (cache)
                    p.DashStyle = DashStyle.Dash;
                g.DrawLine(p, a, b);
            }
        }
    }
}
