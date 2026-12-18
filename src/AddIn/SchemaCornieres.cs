using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;
using CalageMeubles.Core;

namespace CalageMeubles.AddIn
{
    /// <summary>
    /// Petit schéma en perspective : une charge (ou un meuble) sur palette, avec en orange les arêtes
    /// qui recevront une cornière (Angle = verticales, Côté = bas, Dessus = haut).
    /// </summary>
    internal class SchemaCornieres : Control
    {
        private static readonly Color Orange = Color.FromArgb(230, 120, 20);
        private static readonly Color Carton = Color.FromArgb(236, 214, 178);
        private static readonly Color CartonSombre = Color.FromArgb(214, 186, 142);
        private static readonly Color Bois = Color.FromArgb(166, 112, 58);
        private static readonly Color BoisClair = Color.FromArgb(196, 146, 92);

        private bool _angles, _cotes, _dessus, _parMeuble;

        public SchemaCornieres()
        {
            DoubleBuffered = true;
            ResizeRedraw = true;
            Height = 170;
            Ajustement.Hauteur(this, 0.4, 170, 420);
            BackColor = SystemColors.Window;
        }

        public void Definir(bool angles, bool cotes, bool dessus, bool parMeuble)
        {
            _angles = angles;
            _cotes = cotes;
            _dessus = dessus;
            _parMeuble = parMeuble;
            Invalidate();
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.Clear(BackColor);

            // Charge de 3 × 2 × 2 (X, Y, Z) sur une palette un peu plus grande, vue de dessus, de face et de droite.
            double w = 3, h = 2, d = 2, debord = 0.25, epaisseurPalette = 0.35;
            double largeurUnites = (w + d + 4 * debord) * 0.866, hauteurUnites = h + epaisseurPalette + (w + d + 2 * debord) * 0.5;
            double echelle = Math.Max(1, Math.Min((Width - 20) / largeurUnites, (Height - 34) / hauteurUnites));
            double origineX = (Width - largeurUnites * echelle) / 2 + (d + 2 * debord) * 0.866 * echelle;
            double origineY = 8 + h * echelle;

            Func<double, double, double, PointF> P = (x, y, z) => new PointF(
                (float)(origineX + (x - z) * 0.866 * echelle),
                (float)(origineY - y * echelle + (x + z) * 0.5 * echelle));

            // Palette
            double px0 = -debord, px1 = w + debord, pz0 = -debord, pz1 = d + debord, py0 = -epaisseurPalette;
            Face(g, Bois, P(px0, 0, pz0), P(px1, 0, pz0), P(px1, 0, pz1), P(px0, 0, pz1));
            Face(g, BoisClair, P(px1, py0, pz0), P(px1, 0, pz0), P(px1, 0, pz1), P(px1, py0, pz1));
            Face(g, Bois, P(px0, py0, pz1), P(px1, py0, pz1), P(px1, 0, pz1), P(px0, 0, pz1));

            // Charge (ou meuble)
            Face(g, Carton, P(0, h, 0), P(w, h, 0), P(w, h, d), P(0, h, d));
            Face(g, CartonSombre, P(w, 0, 0), P(w, h, 0), P(w, h, d), P(w, 0, d));
            Face(g, Carton, P(0, 0, d), P(w, 0, d), P(w, h, d), P(0, h, d));
            if (_parMeuble)
            {
                // Séparations entre meubles.
                using (Pen fin = new Pen(Color.FromArgb(150, 120, 80)))
                {
                    g.DrawLine(fin, P(w / 2, 0, d), P(w / 2, h, d));
                    g.DrawLine(fin, P(w / 2, h, d), P(w / 2, h, 0));
                    g.DrawLine(fin, P(0, h / 2, d), P(w, h / 2, d));
                    g.DrawLine(fin, P(w, h / 2, d), P(w, h / 2, 0));
                    g.DrawLine(fin, P(w, h, d / 2), P(0, h, d / 2));
                    g.DrawLine(fin, P(w, h, d / 2), P(w, 0, d / 2));
                }
            }

            // Arêtes : le coin (0, 0, 0) est caché, ses trois arêtes sont en pointillé.
            double[][] sommets = { new double[] { 0, 0, 0 }, new double[] { w, 0, 0 }, new double[] { w, 0, d }, new double[] { 0, 0, d } };
            for (int i = 0; i < 4; i++)
            {
                double[] a = sommets[i], b = sommets[(i + 1) % 4];
                bool cachee = i == 0 || i == 3;
                Arete(g, P(a[0], 0, a[2]), P(b[0], 0, b[2]), _cotes, cachee);
                Arete(g, P(a[0], h, a[2]), P(b[0], h, b[2]), _dessus, false);
                Arete(g, P(a[0], 0, a[2]), P(a[0], h, a[2]), _angles, i == 0);
            }

            string legende = _parMeuble ? Langue.T("Autour de chaque meuble") : Langue.T("Autour de la charge entière");
            using (Brush texte = new SolidBrush(Color.DimGray))
                g.DrawString(legende, Font, texte, 6, Height - Font.Height - 4);
        }

        private static void Face(Graphics g, Color couleur, params PointF[] points)
        {
            using (Brush b = new SolidBrush(couleur))
                g.FillPolygon(b, points);
            using (Pen p = new Pen(Color.FromArgb(120, 90, 60)))
                g.DrawPolygon(p, points);
        }

        private static void Arete(Graphics g, PointF a, PointF b, bool protegee, bool cachee)
        {
            using (Pen p = protegee ? new Pen(Orange, 5f) : new Pen(Color.FromArgb(110, 90, 70), 1f))
            {
                p.StartCap = LineCap.Round;
                p.EndCap = LineCap.Round;
                if (cachee)
                {
                    p.DashStyle = DashStyle.Dash;
                    if (protegee)
                        p.Color = Color.FromArgb(150, Orange);
                }
                g.DrawLine(p, a, b);
            }
        }
    }
}
