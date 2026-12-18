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
    /// Aperçu des feuilles de la mise en plan : cadre, cartouche, cotes, textes, plan des couches et vues
    /// (dessinées ici en projection simple ; SolidWorks les remplace par les vraies vues du modèle).
    /// Flèches pour changer de feuille ; double-clic pour agrandir.
    /// </summary>
    internal class ApercuMiseEnPlan : Control
    {
        private static readonly Color Bois = Color.FromArgb(196, 146, 92);
        private static readonly Color Carton = Color.FromArgb(232, 204, 160);
        private static readonly Color CartonBord = Color.FromArgb(120, 90, 55);
        private static readonly Color Corniere = Color.FromArgb(232, 140, 30);
        private static readonly Color Feuillard = Color.FromArgb(30, 110, 200);
        private static readonly Color Film = Color.FromArgb(70, 140, 200, 240);
        private const int HauteurBarre = 24;

        private DossierPreparation _dossier;
        private PalettePleine _contenu;
        private CornieresSpec _cornieres;
        private List<FeuillePlan> _feuilles = new List<FeuillePlan>();
        private double _largeur = 420, _hauteur = 297;
        private double[] _zoneCartouche = { MiseEnPlanSpec.LargeurCartoucheAddIn, MiseEnPlanSpec.HauteurCartoucheAddIn };
        private string _nomFond;
        private int _page;
        private string _message = Langue.T("Calculez le colisage pour voir l'aperçu de la mise en plan.");

        public ApercuMiseEnPlan()
        {
            DoubleBuffered = true;
            ResizeRedraw = true;
            Height = 250;
            Ajustement.Hauteur(this, 0.6, 250, 900);
            BackColor = Color.FromArgb(206, 210, 216);
            Cursor = Cursors.Hand;
        }

        public int NombreFeuilles
        {
            get { return _feuilles.Count; }
        }

        public int Page
        {
            get { return _page; }
            set
            {
                _page = Math.Max(0, Math.Min(_feuilles.Count - 1, value));
                Invalidate();
            }
        }

        /// <summary>Feuille « page » seule, en image de « largeurPixels » de large.</summary>
        public Bitmap Image(int page, int largeurPixels)
        {
            float s = (float)(largeurPixels / _largeur);
            Bitmap bmp = new Bitmap(largeurPixels, (int)Math.Ceiling(_hauteur * s));
            using (Graphics g = Graphics.FromImage(bmp))
            {
                g.SmoothingMode = SmoothingMode.AntiAlias;
                g.TextRenderingHint = System.Drawing.Text.TextRenderingHint.AntiAlias;
                g.Clear(Color.White);
                Dessiner(g, _feuilles[page], 0, 0, s);
            }
            return bmp;
        }

        public void Definir(DossierPreparation dossier, CornieresSpec cornieres, MiseEnPlanSpec spec)
        {
            _dossier = dossier;
            _contenu = dossier.Contenu;
            _cornieres = cornieres ?? new CornieresSpec();
            _largeur = spec.Format == FormatFeuille.A4Paysage ? 297 : 420;
            _hauteur = spec.Format == FormatFeuille.A4Paysage ? 210 : 297;
            _zoneCartouche = spec.ZoneCartouche;
            _nomFond = spec.FondImporte ? System.IO.Path.GetFileNameWithoutExtension(spec.FondDePlan.Trim()) : null;
            _feuilles = MiseEnPage.Feuilles(dossier, spec, _largeur, _hauteur);
            _message = _feuilles.Count == 0 ? Langue.T("Cochez au moins un contenu à mettre dans la mise en plan.") : null;
            Page = _page;
        }

        /// <summary>Feuilles déjà mises en page, entièrement dessinées (mise en plan d'un kit : pas de vue de modèle).</summary>
        public void DefinirFeuilles(List<FeuillePlan> feuilles, MiseEnPlanSpec spec)
        {
            _dossier = null;
            _contenu = null;
            _largeur = spec.Format == FormatFeuille.A4Paysage ? 297 : 420;
            _hauteur = spec.Format == FormatFeuille.A4Paysage ? 210 : 297;
            _zoneCartouche = spec.ZoneCartouche;
            _nomFond = spec.FondImporte ? System.IO.Path.GetFileNameWithoutExtension(spec.FondDePlan.Trim()) : null;
            _feuilles = feuilles ?? new List<FeuillePlan>();
            _message = _feuilles.Count == 0 ? Langue.T("Cochez au moins un contenu à mettre dans la mise en plan.") : null;
            Page = _page;
        }

        public void Vider(string message)
        {
            _dossier = null;
            _contenu = null;
            _feuilles = new List<FeuillePlan>();
            _message = message;
            _page = 0;
            Invalidate();
        }

        protected override void OnMouseClick(MouseEventArgs e)
        {
            base.OnMouseClick(e);
            if (_feuilles.Count == 0 || e.Button != MouseButtons.Left)
                return;
            if (e.Y >= Height - HauteurBarre)
            {
                if (e.X < Width / 3)
                    Page = _page - 1;
                else if (e.X > Width * 2 / 3)
                    Page = _page + 1;
            }
        }

        protected override void OnMouseDoubleClick(MouseEventArgs e)
        {
            base.OnMouseDoubleClick(e);
            if (_feuilles.Count == 0 || e.Y >= Height - HauteurBarre)
                return;
            using (Form f = new Form())
            {
                f.Text = Langue.T("Aperçu de la mise en plan");
                f.Font = Theme.Police;
                f.StartPosition = FormStartPosition.CenterParent;
                f.Size = new Size(1100, 820);
                f.ShowIcon = false;
                f.MinimizeBox = false;
                ApercuMiseEnPlan grand = new ApercuMiseEnPlan();
                grand._dossier = _dossier;
                grand._contenu = _contenu;
                grand._cornieres = _cornieres;
                grand._feuilles = _feuilles;
                grand._largeur = _largeur;
                grand._hauteur = _hauteur;
                grand._zoneCartouche = _zoneCartouche;
                grand._nomFond = _nomFond;
                grand._page = _page;
                grand._message = _message;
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
            if (_feuilles.Count == 0)
            {
                TextRenderer.DrawText(g, _message ?? "", Theme.Police, new Rectangle(10, 0, Width - 20, Height), Theme.TexteDoux,
                    TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.WordBreak);
                return;
            }

            // Feuille centrée, au format, avec une ombre.
            float zoneL = Width - 16, zoneH = Height - HauteurBarre - 12;
            float s = (float)Math.Min(zoneL / _largeur, zoneH / _hauteur);
            float fl = (float)(_largeur * s), fh = (float)(_hauteur * s);
            float ox = (Width - fl) / 2, oy = 6 + (zoneH - fh) / 2;
            using (SolidBrush ombre = new SolidBrush(Color.FromArgb(60, 0, 0, 0)))
                g.FillRectangle(ombre, ox + 3, oy + 3, fl, fh);
            g.FillRectangle(Brushes.White, ox, oy, fl, fh);
            Dessiner(g, _feuilles[_page], ox, oy, s);
            Barre(g);
        }

        private void Barre(Graphics g)
        {
            Rectangle r = new Rectangle(0, Height - HauteurBarre, Width, HauteurBarre);
            using (SolidBrush fond = new SolidBrush(Theme.Fond))
                g.FillRectangle(fond, r);
            using (Pen bord = new Pen(Theme.Bordure))
                g.DrawLine(bord, 0, r.Top, Width, r.Top);
            string texte = string.Format(Langue.T("Feuille {0} / {1} — {2}"), _page + 1, _feuilles.Count, _feuilles[_page].Nom);
            TextRenderer.DrawText(g, texte, Theme.Police, r, Theme.Texte, TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter);
            Fleche(g, new RectangleF(8, r.Top + 6, 12, 12), true, _page > 0);
            Fleche(g, new RectangleF(Width - 20, r.Top + 6, 12, 12), false, _page < _feuilles.Count - 1);
        }

        private static void Fleche(Graphics g, RectangleF r, bool gauche, bool active)
        {
            float x0 = gauche ? r.Right : r.Left, x1 = gauche ? r.Left : r.Right;
            using (SolidBrush b = new SolidBrush(active ? Theme.Texte : Theme.TexteClair))
                g.FillPolygon(b, new[] { new PointF(x0, r.Top), new PointF(x1, r.Top + r.Height / 2), new PointF(x0, r.Bottom) });
        }

        private void Dessiner(Graphics g, FeuillePlan f, float ox, float oy, float s)
        {
            Func<double, double, PointF> P = (x, y) => new PointF(ox + (float)(x * s), oy + (float)((_hauteur - y) * s));
            using (Pen cadre = new Pen(Color.Black, Math.Max(1f, 0.5f * s)))
            using (Pen fin = new Pen(Color.Black, Math.Max(0.6f, 0.18f * s)))
            using (Pen epais = new Pen(Color.Black, Math.Max(1.2f, 0.5f * s)))
            using (Pen gris = new Pen(Color.FromArgb(170, 170, 170), Math.Max(0.6f, 0.18f * s)))
            {
                bool cadreDessine = f.Cadre.TraitsEpais.Count > 0;
                if (!cadreDessine)
                {
                    // Format du modèle de SolidWorks : son cadre et son cartouche, figurés en gris.
                    Rect(g, gris, P(20, _hauteur - 10), P(_largeur - 10, 10));
                    double cx0 = Math.Max(20, _largeur - _zoneCartouche[0]), cy1 = Math.Max(15, _zoneCartouche[1]);
                    Rect(g, gris, P(cx0, cy1), P(_largeur - 10, 10));
                    if (_nomFond != null)
                        Texte(g, P, s, new TextePlan { X = 20, Y = _hauteur - 6, Texte = Langue.T("Fond de plan : ") + _nomFond, Hauteur = 3, Alignement = Alignement.Gauche }, Color.Gray);
                    Texte(g, P, s, new TextePlan { X = (cx0 + _largeur - 10) / 2, Y = (10 + cy1) / 2, Texte = _nomFond != null ? Langue.T("cartouche du fond importé") : Langue.T("cartouche du modèle SolidWorks"), Hauteur = 3.5, Alignement = Alignement.Centre }, Color.Gray);
                }
                Traits(g, f.Cadre, P, s, fin, cadre);

                if (_dossier != null)
                    foreach (VuePlan v in f.Vues)
                        Vue(g, v, P, s);
                Traits(g, f.Dessin, P, s, fin, epais);
                foreach (VuePlan v in f.Vues)
                    Traits(g, v.Habillage, P, s, fin, epais);
            }
            foreach (TextePlan t in f.TousLesTextes.Concat(f.Cadre.Textes))
                Texte(g, P, s, t, Color.Black);
        }

        private static void Rect(Graphics g, Pen p, PointF a, PointF b)
        {
            g.DrawRectangle(p, Math.Min(a.X, b.X), Math.Min(a.Y, b.Y), Math.Abs(b.X - a.X), Math.Abs(b.Y - a.Y));
        }

        private static void Traits(Graphics g, DessinPlan d, Func<double, double, PointF> P, float s, Pen fin, Pen epais)
        {
            foreach (double[] t in d.Traits)
                g.DrawLine(fin, P(t[0], t[1]), P(t[2], t[3]));
            foreach (double[] t in d.TraitsEpais)
                g.DrawLine(epais, P(t[0], t[1]), P(t[2], t[3]));
            foreach (double[] c in d.Cercles)
            {
                PointF centre = P(c[0], c[1]);
                float r = (float)(c[2] * s);
                g.DrawEllipse(fin, centre.X - r, centre.Y - r, 2 * r, 2 * r);
            }
        }

        private static void Texte(Graphics g, Func<double, double, PointF> P, float s, TextePlan t, Color couleur)
        {
            float px = (float)(t.Hauteur * s * 1.25);
            PointF p = P(t.X, t.Y);
            bool vertical = Math.Abs(Math.Sin(t.Angle)) > 0.5;
            if (px < 4.5f)
            {
                // Trop petit pour être lu : une ligne grise de la longueur du texte.
                float l = (float)(t.Largeur * s * 0.85);
                float x0 = t.Alignement == Alignement.Centre || vertical ? -l / 2 : 0;
                using (Pen p2 = new Pen(Color.FromArgb(150, couleur), Math.Max(1f, px * 0.45f)))
                {
                    if (vertical)
                        g.DrawLine(p2, p.X, p.Y - x0, p.X, p.Y - x0 - l);
                    else
                        g.DrawLine(p2, p.X + x0, p.Y, p.X + x0 + l, p.Y);
                }
                return;
            }
            using (Font police = new Font("Arial", px, t.Gras ? FontStyle.Bold : FontStyle.Regular, GraphicsUnit.Pixel))
            using (SolidBrush b = new SolidBrush(couleur))
            using (StringFormat format = new StringFormat(StringFormat.GenericTypographic))
            {
                format.Alignment = t.Alignement == Alignement.Centre || vertical ? StringAlignment.Center : StringAlignment.Near;
                format.LineAlignment = StringAlignment.Center;
                GraphicsState etat = g.Save();
                g.TranslateTransform(p.X, p.Y);
                if (t.Angle != 0)
                    g.RotateTransform((float)(-t.Angle * 180 / Math.PI));
                g.DrawString(t.Texte, police, b, 0, 0, format);
                g.Restore(etat);
            }
        }

        // ------------------------------------------------------------------ Vues du modèle (projection simple)

        private class Boite
        {
            public double[] B;
            public Color Couleur;
            public Color Bord;
        }

        private List<Boite> Boites(PalettePleine contenu, bool cercles)
        {
            List<Boite> boites = new List<Boite>();
            foreach (PiecePlan p in CalculEclate.Pieces(contenu, _dossier.Modele, _dossier.Palette, _cornieres))
            {
                if (p.Type == PieceNomenclature.Film || (p.Type == PieceNomenclature.Cercle) != cercles)
                    continue;
                switch (p.Type)
                {
                    case PieceNomenclature.Palette: boites.Add(new Boite { B = p.Boite, Couleur = Bois, Bord = Color.FromArgb(110, 70, 35) }); break;
                    case PieceNomenclature.Meuble: boites.Add(new Boite { B = p.Boite, Couleur = Carton, Bord = CartonBord }); break;
                    case PieceNomenclature.Corniere: boites.Add(new Boite { B = p.Boite, Couleur = Corniere, Bord = Color.FromArgb(170, 90, 10) }); break;
                    default: boites.Add(new Boite { B = p.Boite, Couleur = Feuillard, Bord = Feuillard }); break;
                }
            }
            return boites;
        }

        private void Vue(Graphics g, VuePlan v, Func<double, double, PointF> P, float s)
        {
            PalettePleine contenu = v.Eclatee ? _dossier.Eclate : _contenu;
            Func<double, double, double, PointF> Q = (x, y, z) =>
            {
                double[] q = MiseEnPage.SurFeuille(v, x, y, z);
                return P(q[0], q[1]);
            };
            Func<Boite, double> profondeur;
            switch (v.Vue)
            {
                case VueStandard.Face: profondeur = b => b.B[5]; break;
                case VueStandard.Dessus: profondeur = b => b.B[3]; break;
                case VueStandard.Gauche: profondeur = b => -b.B[0]; break;
                default: profondeur = b => (b.B[0] + b.B[1] + b.B[2] + b.B[3] + b.B[4] + b.B[5]) / 2; break;
            }
            // Charge, film par-dessus, puis cercles autour du film.
            Boites(g, v, Q, s, Boites(contenu, false).OrderBy(profondeur));
            Voile(g, v, Q, contenu.Film);
            Boites(g, v, Q, s, Boites(contenu, true).OrderBy(profondeur));
        }

        private static void Boites(Graphics g, VuePlan v, Func<double, double, double, PointF> Q, float s, IEnumerable<Boite> boites)
        {
            using (Pen bord = new Pen(Color.Black, Math.Max(0.5f, 0.13f * s)))
                foreach (Boite b in boites)
                {
                    double x0 = b.B[0], x1 = b.B[1], y0 = b.B[2], y1 = b.B[3], z0 = b.B[4], z1 = b.B[5];
                    bord.Color = b.Bord;
                    if (v.Vue == VueStandard.Isometrique)
                    {
                        Face(g, bord, Eclaircir(b.Couleur, 1.08), Q(x0, y1, z0), Q(x1, y1, z0), Q(x1, y1, z1), Q(x0, y1, z1));
                        Face(g, bord, b.Couleur, Q(x0, y0, z1), Q(x1, y0, z1), Q(x1, y1, z1), Q(x0, y1, z1));
                        Face(g, bord, Eclaircir(b.Couleur, 0.82), Q(x1, y0, z0), Q(x1, y0, z1), Q(x1, y1, z1), Q(x1, y1, z0));
                    }
                    else
                    {
                        PointF a = Q(x0, y0, z0), c = Q(x1, y1, z1);
                        Face(g, bord, b.Couleur, a, new PointF(c.X, a.Y), c, new PointF(a.X, c.Y));
                    }
                }
        }

        private static void Voile(Graphics g, VuePlan v, Func<double, double, double, PointF> Q, FilmCalcule film)
        {
            if (film != null)
            {
                double[] f = film.Exterieur();
                using (SolidBrush voile = new SolidBrush(Film))
                using (Pen bord = new Pen(Color.FromArgb(70, 130, 190), 1f))
                {
                    if (v.Vue == VueStandard.Isometrique)
                    {
                        PointF[][] faces =
                        {
                            new[] { Q(f[0], f[3], f[4]), Q(f[1], f[3], f[4]), Q(f[1], f[3], f[5]), Q(f[0], f[3], f[5]) },
                            new[] { Q(f[0], f[2], f[5]), Q(f[1], f[2], f[5]), Q(f[1], f[3], f[5]), Q(f[0], f[3], f[5]) },
                            new[] { Q(f[1], f[2], f[4]), Q(f[1], f[2], f[5]), Q(f[1], f[3], f[5]), Q(f[1], f[3], f[4]) }
                        };
                        foreach (PointF[] face in faces)
                        {
                            g.FillPolygon(voile, face);
                            g.DrawPolygon(bord, face);
                        }
                    }
                    else
                    {
                        PointF a = Q(f[0], f[2], f[4]), c = Q(f[1], f[3], f[5]);
                        RectangleF r = RectangleF.FromLTRB(Math.Min(a.X, c.X), Math.Min(a.Y, c.Y), Math.Max(a.X, c.X), Math.Max(a.Y, c.Y));
                        g.FillRectangle(voile, r);
                        g.DrawRectangle(bord, r.X, r.Y, r.Width, r.Height);
                    }
                }
            }
        }

        private static void Face(Graphics g, Pen bord, Color couleur, params PointF[] points)
        {
            using (SolidBrush b = new SolidBrush(couleur))
                g.FillPolygon(b, points);
            g.DrawPolygon(bord, points);
        }

        private static Color Eclaircir(Color c, double f)
        {
            Func<int, int> k = v => Math.Max(0, Math.Min(255, (int)(v * f)));
            return Color.FromArgb(c.A, k(c.R), k(c.G), k(c.B));
        }
    }
}
