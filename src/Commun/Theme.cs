using System.Collections.Generic;
using System;
using System.Drawing;
using System.Drawing.Drawing2D;

namespace CalageMeubles.Commun
{
    /// <summary>
    /// Couleurs et polices inspirées de l'interface de SolidWorks : gris clairs, bandeau sombre, accent rouge,
    /// coche verte et croix rouge du PropertyManager. Aucun logo ni marque de l'éditeur n'est reproduit.
    /// </summary>
    internal static class Theme
    {
        public static Color Fond = Color.FromArgb(240, 240, 240);
        public static Color FondEtapes = Color.FromArgb(228, 228, 228);
        public static Color Blanc = Color.White;
        public static Color Bordure = Color.FromArgb(196, 196, 196);
        public static Color BordureFoncee = Color.FromArgb(160, 160, 160);
        public static Color EnTeteHaut = Color.FromArgb(68, 68, 70);
        public static Color EnTeteBas = Color.FromArgb(40, 40, 42);
        public static Color GroupeHaut = Color.FromArgb(252, 252, 252);
        public static Color GroupeBas = Color.FromArgb(226, 226, 226);
        public static Color Rouge = Color.FromArgb(218, 41, 28);
        public static Color Vert = Color.FromArgb(46, 160, 67);
        public static Color Orange = Color.FromArgb(232, 140, 30);
        public static Color Texte = Color.FromArgb(38, 38, 38);
        public static Color TexteDoux = Color.FromArgb(112, 112, 112);
        public static Color TexteClair = Color.FromArgb(200, 200, 200);
        public static Color Survol = Color.FromArgb(232, 232, 232);
        public static Color Appui = Color.FromArgb(214, 214, 214);

        // Panneau de l'add-in (PropertyManager)
        public static Color FondContenu = Color.FromArgb(248, 248, 248);
        public static Color FondOnglets = Color.FromArgb(226, 226, 226);
        public static Color Selection = Color.FromArgb(204, 228, 247);
        public static Color SelectionBord = Color.FromArgb(120, 174, 229);
        public static Color Bleu = Color.FromArgb(30, 110, 200);
        public static Color MessageFond = Color.FromArgb(255, 252, 222);
        public static Color MessageBord = Color.FromArgb(226, 205, 120);
        public static Color SuccesFond = Color.FromArgb(232, 246, 234);
        public static Color SuccesBord = Color.FromArgb(140, 200, 150);
        public static Color ErreurFond = Color.FromArgb(253, 233, 231);
        public static Color ErreurBord = Color.FromArgb(226, 150, 140);
        public static Color LigneGrille = Color.FromArgb(218, 218, 218);
        public static Color EnTeteGrille = Color.FromArgb(234, 234, 234);

        public static Font Police = new Font("Segoe UI", 9F);
        public static Font PoliceTitrePanneau = new Font("Segoe UI Semibold", 11F);
        public static Font PoliceGras = new Font("Segoe UI", 9F, FontStyle.Bold);
        public static Font PolicePetite = new Font("Segoe UI", 8F);
        public static Font PoliceTitre = new Font("Segoe UI Semibold", 15F);
        public static Font PoliceJournal = new Font("Consolas", 8.5F);

        /// <summary>Thème en cours : 0 clair (par défaut), 1 sombre, 2 contraste élevé.</summary>
        public static int Numero { get; private set; }

        /// <summary>
        /// Change les couleurs et la taille du texte. Les contrôles créés ensuite les prennent ; les contrôles dessinés
        /// à la main les relisent à chaque dessin.
        /// </summary>
        /// <param name="theme">0 clair, 1 sombre, 2 contraste élevé.</param>
        /// <param name="taille">Taille du texte courant (points) : 9 par défaut.</param>
        public static void Appliquer(int theme, float taille)
        {
            Numero = theme;
            if (theme == 1)
            {
                Fond = Color.FromArgb(52, 52, 54); FondEtapes = Color.FromArgb(44, 44, 46); Blanc = Color.FromArgb(36, 36, 38);
                Bordure = Color.FromArgb(82, 82, 86); BordureFoncee = Color.FromArgb(110, 110, 114);
                EnTeteHaut = Color.FromArgb(30, 30, 32); EnTeteBas = Color.FromArgb(16, 16, 18);
                GroupeHaut = Color.FromArgb(68, 68, 72); GroupeBas = Color.FromArgb(56, 56, 60);
                Texte = Color.FromArgb(232, 232, 232); TexteDoux = Color.FromArgb(170, 170, 170); TexteClair = Color.FromArgb(112, 112, 112);
                Survol = Color.FromArgb(74, 74, 78); Appui = Color.FromArgb(90, 90, 96);
                FondContenu = Color.FromArgb(45, 45, 47); FondOnglets = Color.FromArgb(60, 60, 64);
                Selection = Color.FromArgb(38, 79, 128); SelectionBord = Color.FromArgb(80, 140, 210); Bleu = Color.FromArgb(96, 166, 240);
                MessageFond = Color.FromArgb(72, 64, 34); MessageBord = Color.FromArgb(140, 120, 60);
                SuccesFond = Color.FromArgb(34, 64, 42); SuccesBord = Color.FromArgb(72, 132, 84);
                ErreurFond = Color.FromArgb(82, 40, 38); ErreurBord = Color.FromArgb(152, 82, 72);
                LigneGrille = Color.FromArgb(72, 72, 76); EnTeteGrille = Color.FromArgb(62, 62, 66);
            }
            else if (theme == 2)
            {
                Fond = Color.White; FondEtapes = Color.FromArgb(235, 235, 235); Blanc = Color.White;
                Bordure = Color.FromArgb(60, 60, 60); BordureFoncee = Color.Black;
                EnTeteHaut = Color.Black; EnTeteBas = Color.Black;
                GroupeHaut = Color.White; GroupeBas = Color.FromArgb(225, 225, 225);
                Texte = Color.Black; TexteDoux = Color.FromArgb(40, 40, 40); TexteClair = Color.FromArgb(150, 150, 150);
                Survol = Color.FromArgb(215, 232, 255); Appui = Color.FromArgb(180, 210, 250);
                FondContenu = Color.White; FondOnglets = Color.FromArgb(225, 225, 225);
                Selection = Color.FromArgb(255, 236, 120); SelectionBord = Color.Black; Bleu = Color.FromArgb(0, 70, 170);
                MessageFond = Color.FromArgb(255, 248, 200); MessageBord = Color.Black;
                SuccesFond = Color.FromArgb(220, 245, 225); SuccesBord = Color.Black;
                ErreurFond = Color.FromArgb(255, 225, 220); ErreurBord = Color.Black;
                LigneGrille = Color.FromArgb(120, 120, 120); EnTeteGrille = Color.FromArgb(220, 220, 220);
            }
            else
            {
                Numero = 0;
                Fond = Color.FromArgb(240, 240, 240); FondEtapes = Color.FromArgb(228, 228, 228); Blanc = Color.White;
                Bordure = Color.FromArgb(196, 196, 196); BordureFoncee = Color.FromArgb(160, 160, 160);
                EnTeteHaut = Color.FromArgb(68, 68, 70); EnTeteBas = Color.FromArgb(40, 40, 42);
                GroupeHaut = Color.FromArgb(252, 252, 252); GroupeBas = Color.FromArgb(226, 226, 226);
                Texte = Color.FromArgb(38, 38, 38); TexteDoux = Color.FromArgb(112, 112, 112); TexteClair = Color.FromArgb(200, 200, 200);
                Survol = Color.FromArgb(232, 232, 232); Appui = Color.FromArgb(214, 214, 214);
                FondContenu = Color.FromArgb(248, 248, 248); FondOnglets = Color.FromArgb(226, 226, 226);
                Selection = Color.FromArgb(204, 228, 247); SelectionBord = Color.FromArgb(120, 174, 229); Bleu = Color.FromArgb(30, 110, 200);
                MessageFond = Color.FromArgb(255, 252, 222); MessageBord = Color.FromArgb(226, 205, 120);
                SuccesFond = Color.FromArgb(232, 246, 234); SuccesBord = Color.FromArgb(140, 200, 150);
                ErreurFond = Color.FromArgb(253, 233, 231); ErreurBord = Color.FromArgb(226, 150, 140);
                LigneGrille = Color.FromArgb(218, 218, 218); EnTeteGrille = Color.FromArgb(234, 234, 234);
            }
            float k = Math.Max(7f, Math.Min(14f, taille)) / 9f;
            Police = new Font("Segoe UI", 9F * k);
            PoliceTitrePanneau = new Font("Segoe UI Semibold", 11F * k);
            PoliceGras = new Font("Segoe UI", 9F * k, FontStyle.Bold);
            PolicePetite = new Font("Segoe UI", 8F * k);
            PoliceTitre = new Font("Segoe UI Semibold", 15F * k);
            PoliceJournal = new Font("Consolas", 8.5F * k);
        }
    }

    /// <summary>Dessins vectoriels : icône de l'installateur, coche, croix, corbeille.</summary>
    internal static class Dessin
    {
        /// <summary>Icône : un colis sur une palette, avec une cornière rouge, sur fond gris foncé arrondi.</summary>
        public static void IconeAddIn(Graphics g, RectangleF r)
        {
            // Logo de Colisage Express, dessiné sur une grille de 32 × 32 : tuile anthracite, palette et colis en perspective
            // isométrique, cerclage rouge, traits de vitesse (« Express »). Les détails fins disparaissent sous 32 pixels.
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.PixelOffsetMode = PixelOffsetMode.HighQuality;
            float u = r.Width / 32f;
            bool detaille = r.Width >= 30;
            Func<float, float, PointF> P = (x, y) => new PointF(r.X + x * u, r.Y + y * u);
            Action<Color, PointF[]> face = (couleur, points) =>
            {
                using (Brush b = new SolidBrush(couleur))
                    g.FillPolygon(b, points);
            };

            // Tuile : dégradé anthracite, reflet clair en haut, liseré rouge en bas (comme le bandeau de l'add-in).
            RectangleF tuile = new RectangleF(r.X, r.Y, r.Width, r.Height);
            using (GraphicsPath fond = Arrondi(tuile, 7 * u))
            {
                using (Brush degrade = new LinearGradientBrush(tuile, Color.FromArgb(84, 84, 88), Color.FromArgb(30, 30, 32), 90f))
                    g.FillPath(degrade, fond);
                Region avant = g.Clip;
                g.SetClip(fond, CombineMode.Intersect);
                using (Brush rouge = new SolidBrush(Theme.Rouge))
                    g.FillRectangle(rouge, r.X, r.Y + r.Height - 2.2f * u, r.Width, 2.2f * u);
                g.Clip = avant;
                if (detaille)
                    using (Pen reflet = new Pen(Color.FromArgb(60, 255, 255, 255), Math.Max(1f, 0.6f * u)))
                        g.DrawPath(reflet, fond);
            }

            // Palette : plateau en losange (centre 16 ; 17,5), épaisseur 3, dés plus sombres sur les faces.
            Color boisHaut = Color.FromArgb(214, 158, 96), boisGauche = Color.FromArgb(170, 116, 62), boisDroit = Color.FromArgb(138, 90, 46), des = Color.FromArgb(96, 60, 30);
            face(boisGauche, new[] { P(4.5f, 17.5f), P(16, 23.25f), P(16, 26.25f), P(4.5f, 20.5f) });
            face(boisDroit, new[] { P(16, 23.25f), P(27.5f, 17.5f), P(27.5f, 20.5f), P(16, 26.25f) });
            face(boisHaut, new[] { P(16, 11.75f), P(27.5f, 17.5f), P(16, 23.25f), P(4.5f, 17.5f) });
            if (detaille)
            {
                // Passages de fourche entre les dés.
                face(des, new[] { P(7.5f, 20.2f), P(10.5f, 21.7f), P(10.5f, 23.2f), P(7.5f, 21.7f) });
                face(des, new[] { P(21.5f, 21.7f), P(24.5f, 20.2f), P(24.5f, 21.7f), P(21.5f, 23.2f) });
            }

            // Colis : base en losange (centre 16 ; 17,5, demi-largeur 8), hauteur 9.
            Color kraftHaut = Color.FromArgb(240, 206, 150), kraftGauche = Color.FromArgb(222, 178, 112), kraftDroit = Color.FromArgb(190, 142, 80);
            PointF hT = P(16, 4.5f), hD = P(24, 8.5f), hB = P(16, 12.5f), hG = P(8, 8.5f);
            PointF bD = P(24, 17.5f), bB = P(16, 21.5f), bG = P(8, 17.5f);
            face(kraftGauche, new[] { hG, hB, bB, bG });
            face(kraftDroit, new[] { hB, hD, bD, bB });
            face(kraftHaut, new[] { hT, hD, hB, hG });

            // Ruban adhésif sur le dessus, dans la longueur.
            if (detaille)
                face(Color.FromArgb(212, 170, 108), new[] { P(19.4f, 6.2f), P(20.6f, 6.8f), P(12.6f, 10.8f), P(11.4f, 10.2f) });

            // Cerclage rouge : en travers du dessus puis descendant sur la face droite.
            Color rougeFonce = Color.FromArgb(170, 14, 32);
            float e = detaille ? 1.1f : 1.6f;
            // (largeur prise le long de l'autre axe isométrique, (1 ; -0,5), pour que la bande reste à plat sur chaque face)
            face(Theme.Rouge, new[] { P(12 + e, 6.5f - e / 2), P(12 - e, 6.5f + e / 2), P(20 - e, 10.5f + e / 2), P(20 + e, 10.5f - e / 2) });
            face(rougeFonce, new[] { P(20 + e, 10.5f - e / 2), P(20 - e, 10.5f + e / 2), P(20 - e, 19.5f + e / 2), P(20 + e, 19.5f - e / 2) });

            // Arêtes claires du colis, pour le relief.
            if (detaille)
                using (Pen arete = new Pen(Color.FromArgb(120, 255, 246, 226), Math.Max(1f, 0.45f * u)))
                {
                    arete.LineJoin = LineJoin.Round;
                    g.DrawLines(arete, new[] { hG, hB, hD });
                    g.DrawLine(arete, hB, bB);
                }

            // Traits de vitesse à gauche du colis.
            if (detaille)
                using (Pen vitesse = new Pen(Color.FromArgb(230, 235, 235, 235), 1.3f * u))
                using (Pen vitesseRouge = new Pen(Theme.Rouge, 1.3f * u))
                {
                    vitesse.StartCap = vitesse.EndCap = LineCap.Round;
                    vitesseRouge.StartCap = vitesseRouge.EndCap = LineCap.Round;
                    g.DrawLine(vitesse, P(3.2f, 8.2f), P(6.3f, 8.2f));
                    g.DrawLine(vitesseRouge, P(1.9f, 11.2f), P(6.3f, 11.2f));
                    g.DrawLine(vitesse, P(3.2f, 14.2f), P(6.3f, 14.2f));
                }
        }

        public static void Coche(Graphics g, RectangleF r, Color couleur, float epaisseur)
        {
            g.SmoothingMode = SmoothingMode.AntiAlias;
            using (Pen p = new Pen(couleur, epaisseur))
            {
                p.StartCap = LineCap.Round;
                p.EndCap = LineCap.Round;
                p.LineJoin = LineJoin.Round;
                g.DrawLines(p, new[]
                {
                    new PointF(r.X + r.Width * 0.15f, r.Y + r.Height * 0.52f),
                    new PointF(r.X + r.Width * 0.40f, r.Y + r.Height * 0.78f),
                    new PointF(r.X + r.Width * 0.86f, r.Y + r.Height * 0.22f)
                });
            }
        }

        public static void Croix(Graphics g, RectangleF r, Color couleur, float epaisseur)
        {
            g.SmoothingMode = SmoothingMode.AntiAlias;
            using (Pen p = new Pen(couleur, epaisseur))
            {
                p.StartCap = LineCap.Round;
                p.EndCap = LineCap.Round;
                float m = r.Width * 0.22f;
                g.DrawLine(p, r.X + m, r.Y + m, r.Right - m, r.Bottom - m);
                g.DrawLine(p, r.Right - m, r.Y + m, r.X + m, r.Bottom - m);
            }
        }

        public static void Corbeille(Graphics g, RectangleF r, Color couleur)
        {
            g.SmoothingMode = SmoothingMode.AntiAlias;
            using (Pen p = new Pen(couleur, Math.Max(1.2f, r.Width / 12f)))
            {
                float x = r.X, y = r.Y, w = r.Width, h = r.Height;
                g.DrawLine(p, x + w * 0.15f, y + h * 0.25f, x + w * 0.85f, y + h * 0.25f);
                g.DrawLine(p, x + w * 0.38f, y + h * 0.25f, x + w * 0.42f, y + h * 0.12f);
                g.DrawLine(p, x + w * 0.42f, y + h * 0.12f, x + w * 0.58f, y + h * 0.12f);
                g.DrawLine(p, x + w * 0.58f, y + h * 0.12f, x + w * 0.62f, y + h * 0.25f);
                g.DrawLines(p, new[]
                {
                    new PointF(x + w * 0.24f, y + h * 0.32f), new PointF(x + w * 0.30f, y + h * 0.90f),
                    new PointF(x + w * 0.70f, y + h * 0.90f), new PointF(x + w * 0.76f, y + h * 0.32f)
                });
                g.DrawLine(p, x + w * 0.42f, y + h * 0.42f, x + w * 0.44f, y + h * 0.78f);
                g.DrawLine(p, x + w * 0.58f, y + h * 0.42f, x + w * 0.56f, y + h * 0.78f);
            }
        }

        // ------------------------------------------------------------------ Icônes du panneau (16 × 16 de référence)

        private static RectangleF Unite(RectangleF r, float x, float y, float w, float h)
        {
            float u = r.Width / 16f;
            return new RectangleF(r.X + x * u, r.Y + y * u, w * u, h * u);
        }

        private static PointF Point(RectangleF r, float x, float y)
        {
            float u = r.Width / 16f;
            return new PointF(r.X + x * u, r.Y + y * u);
        }

        private static void Rempli(Graphics g, Color c, RectangleF r)
        {
            using (Brush b = new SolidBrush(c))
                g.FillRectangle(b, r);
        }

        private static void Contour(Graphics g, Color c, RectangleF r)
        {
            using (Pen p = new Pen(c))
                g.DrawRectangle(p, r.X, r.Y, r.Width, r.Height);
        }

        /// <summary>Palette : plateau de lattes sur trois dés.</summary>
        public static void IconePalette(Graphics g, RectangleF r)
        {
            g.SmoothingMode = SmoothingMode.AntiAlias;
            Color bois = Color.FromArgb(176, 120, 64), sombre = Color.FromArgb(120, 80, 40);
            for (int i = 0; i < 4; i++)
                Rempli(g, bois, Unite(r, 1 + i * 3.6f, 6, 2.8f, 4));
            Rempli(g, sombre, Unite(r, 1, 10, 14, 1.5f));
            Rempli(g, bois, Unite(r, 1.5f, 11.5f, 3, 3));
            Rempli(g, bois, Unite(r, 6.5f, 11.5f, 3, 3));
            Rempli(g, bois, Unite(r, 11.5f, 11.5f, 3, 3));
        }

        /// <summary>Colis en carton avec sa bande adhésive.</summary>
        public static void IconeColis(Graphics g, RectangleF r)
        {
            Rempli(g, Color.FromArgb(222, 186, 132), Unite(r, 2, 3, 12, 11));
            Rempli(g, Color.FromArgb(186, 146, 92), Unite(r, 7, 3, 2, 11));
            Contour(g, Color.FromArgb(140, 100, 60), Unite(r, 2, 3, 12, 11));
        }

        /// <summary>Cornière en L, orange.</summary>
        public static void IconeCorniere(Graphics g, RectangleF r)
        {
            Rempli(g, Color.FromArgb(222, 186, 132), Unite(r, 4, 4, 10, 10));
            Rempli(g, Theme.Orange, Unite(r, 2, 2, 3.5f, 12));
            Rempli(g, Theme.Orange, Unite(r, 2, 2, 12, 3.5f));
        }

        /// <summary>Colis cerclé : deux bandes bleues.</summary>
        public static void IconeCerclage(Graphics g, RectangleF r)
        {
            Rempli(g, Color.FromArgb(222, 186, 132), Unite(r, 2, 3, 12, 11));
            Contour(g, Color.FromArgb(140, 100, 60), Unite(r, 2, 3, 12, 11));
            Rempli(g, Theme.Bleu, Unite(r, 5, 2, 2, 13));
            Rempli(g, Theme.Bleu, Unite(r, 1, 8, 14, 2));
        }

        /// <summary>Colis filmé : film bleuté transparent, avec ses reflets en biais.</summary>
        public static void IconeFilm(Graphics g, RectangleF r)
        {
            g.SmoothingMode = SmoothingMode.AntiAlias;
            Rempli(g, Color.FromArgb(222, 186, 132), Unite(r, 3, 4, 10, 10));
            Rempli(g, Color.FromArgb(120, 150, 205, 240), Unite(r, 1.5f, 2.5f, 13, 12.5f));
            Contour(g, Color.FromArgb(70, 130, 190), Unite(r, 1.5f, 2.5f, 13, 12.5f));
            using (Pen reflet = new Pen(Color.FromArgb(230, 255, 255, 255), r.Width / 12f))
            {
                g.DrawLine(reflet, Point(r, 3.5f, 9), Point(r, 8, 4.5f));
                g.DrawLine(reflet, Point(r, 7, 13), Point(r, 12.5f, 7.5f));
            }
        }

        /// <summary>Mise en plan : feuille avec son cadre, une vue cotée et le cartouche.</summary>
        public static void IconeMiseEnPlan(Graphics g, RectangleF r)
        {
            Rempli(g, Color.White, Unite(r, 1, 3, 14, 11));
            Contour(g, Color.FromArgb(90, 90, 90), Unite(r, 1, 3, 14, 11));
            Rempli(g, Color.FromArgb(222, 186, 132), Unite(r, 3, 5.5f, 5, 4));
            Contour(g, Color.FromArgb(140, 100, 60), Unite(r, 3, 5.5f, 5, 4));
            Rempli(g, Color.FromArgb(176, 120, 64), Unite(r, 3, 9.5f, 5, 1));
            Rempli(g, Theme.Bleu, Unite(r, 3, 11.5f, 5, 0.8f));
            Rempli(g, Theme.Bleu, Unite(r, 9.5f, 10, 4.5f, 3));
            Rempli(g, Color.FromArgb(150, 150, 150), Unite(r, 9.5f, 5, 4, 0.8f));
            Rempli(g, Color.FromArgb(150, 150, 150), Unite(r, 9.5f, 7, 4, 0.8f));
        }

        /// <summary>Étiquettes : étiquette blanche avec un verre fragile et un bandeau rouge.</summary>
        public static void IconeEtiquette(Graphics g, RectangleF r)
        {
            Rempli(g, Color.White, Unite(r, 3, 1, 10, 14));
            Contour(g, Color.FromArgb(90, 90, 90), Unite(r, 3, 1, 10, 14));
            Rempli(g, Color.FromArgb(200, 40, 40), Unite(r, 4, 2, 8, 2.5f));
            Rempli(g, Color.FromArgb(40, 40, 40), Unite(r, 5.5f, 5.5f, 5, 3));
            Rempli(g, Color.FromArgb(40, 40, 40), Unite(r, 7.6f, 8.5f, 0.8f, 2.5f));
            Rempli(g, Color.FromArgb(40, 40, 40), Unite(r, 6, 11, 4, 0.8f));
            Rempli(g, Color.FromArgb(150, 150, 150), Unite(r, 4.5f, 13, 7, 0.8f));
        }

        /// <summary>Export : feuille de tableur (quadrillage, ligne d'en-tête verte).</summary>
        public static void IconeTableur(Graphics g, RectangleF r)
        {
            Rempli(g, Color.White, Unite(r, 1.5f, 2, 13, 12));
            Rempli(g, Color.FromArgb(40, 130, 80), Unite(r, 1.5f, 2, 13, 3));
            Color trait = Color.FromArgb(120, 150, 130);
            foreach (float y in new[] { 8, 11 })
                Rempli(g, trait, Unite(r, 1.5f, y, 13, 0.7f));
            foreach (float x in new[] { 5.5f, 10 })
                Rempli(g, trait, Unite(r, x, 5, 0.7f, 9));
            Contour(g, Color.FromArgb(30, 100, 60), Unite(r, 1.5f, 2, 13, 12));
        }

        /// <summary>Résultats : histogramme.</summary>
        public static void IconeResultats(Graphics g, RectangleF r)
        {
            Rempli(g, Theme.Bleu, Unite(r, 2, 9, 3, 5));
            Rempli(g, Theme.Vert, Unite(r, 6.5f, 5, 3, 9));
            Rempli(g, Theme.Orange, Unite(r, 11, 2, 3, 12));
            Rempli(g, Theme.TexteDoux, Unite(r, 1, 14, 14, 1));
        }

        /// <summary>Assemblage : trois blocs empilés, pour « Générer ».</summary>
        public static void IconeAssemblage(Graphics g, RectangleF r)
        {
            Color bleu = Color.FromArgb(70, 140, 215), bord = Color.FromArgb(30, 80, 150);
            foreach (RectangleF b in new[] { Unite(r, 1, 9, 6.5f, 5.5f), Unite(r, 8.5f, 9, 6.5f, 5.5f), Unite(r, 4.75f, 2.5f, 6.5f, 5.5f) })
            {
                Rempli(g, bleu, b);
                Contour(g, bord, b);
            }
        }

        /// <summary>Roue dentée grise, pour « Paramètres ».</summary>
        public static void IconeParametres(Graphics g, RectangleF r)
        {
            g.SmoothingMode = SmoothingMode.AntiAlias;
            float cx = r.X + r.Width / 2, cy = r.Y + r.Height / 2, u = r.Width / 16f;
            using (GraphicsPath p = new GraphicsPath())
            {
                const int dents = 8;
                List<PointF> points = new List<PointF>();
                for (int i = 0; i < dents * 4; i++)
                {
                    double a = (i - 0.5) * Math.PI * 2 / (dents * 4);
                    float rayon = (i % 4 == 0 || i % 4 == 1) ? 7.2f * u : 5.4f * u;
                    points.Add(new PointF(cx + (float)Math.Cos(a) * rayon, cy + (float)Math.Sin(a) * rayon));
                }
                p.AddPolygon(points.ToArray());
                p.AddEllipse(cx - 2.4f * u, cy - 2.4f * u, 4.8f * u, 4.8f * u);
                p.FillMode = FillMode.Alternate;
                using (Brush b = new SolidBrush(Color.FromArgb(120, 124, 130)))
                    g.FillPath(b, p);
                using (Pen c = new Pen(Color.FromArgb(70, 72, 76)))
                    g.DrawPath(c, p);
            }
        }

        /// <summary>Dossier jaune.</summary>
        public static void IconeDossier(Graphics g, RectangleF r)
        {
            g.SmoothingMode = SmoothingMode.AntiAlias;
            Color jaune = Color.FromArgb(240, 196, 80), bord = Color.FromArgb(180, 140, 40);
            Rempli(g, jaune, Unite(r, 1.5f, 3.5f, 5, 2));
            Rempli(g, jaune, Unite(r, 1.5f, 5, 13, 8.5f));
            Contour(g, bord, Unite(r, 1.5f, 5, 13, 8.5f));
        }

        /// <summary>Disquette bleue, pour « Enregistrer ».</summary>
        public static void IconeDisquette(Graphics g, RectangleF r)
        {
            Rempli(g, Color.FromArgb(60, 110, 180), Unite(r, 2, 2, 12, 12));
            Rempli(g, Color.White, Unite(r, 4.5f, 2, 7, 4.5f));
            Rempli(g, Color.FromArgb(60, 110, 180), Unite(r, 9, 2.8f, 1.5f, 3));
            Rempli(g, Color.FromArgb(225, 230, 240), Unite(r, 4, 9, 8, 5));
        }

        /// <summary>Signe plus vert, pour « Ajouter ».</summary>
        public static void IconeAjouter(Graphics g, RectangleF r)
        {
            Rempli(g, Theme.Vert, Unite(r, 6.5f, 2, 3, 12));
            Rempli(g, Theme.Vert, Unite(r, 2, 6.5f, 12, 3));
        }

        /// <summary>Flèche qui entre dans un colis, pour « Ajouter le modèle actif ».</summary>
        public static void IconeImporter(Graphics g, RectangleF r)
        {
            g.SmoothingMode = SmoothingMode.AntiAlias;
            Rempli(g, Color.FromArgb(222, 186, 132), Unite(r, 2, 8, 12, 6.5f));
            Contour(g, Color.FromArgb(140, 100, 60), Unite(r, 2, 8, 12, 6.5f));
            using (Brush b = new SolidBrush(Theme.Vert))
                g.FillPolygon(b, new[] { Point(r, 6.5f, 1), Point(r, 9.5f, 1), Point(r, 9.5f, 6), Point(r, 12, 6), Point(r, 8, 10), Point(r, 4, 6), Point(r, 6.5f, 6) });
        }

        /// <summary>Rond bleu avec un « i ».</summary>
        public static void IconeInfo(Graphics g, RectangleF r)
        {
            g.SmoothingMode = SmoothingMode.AntiAlias;
            using (Brush b = new SolidBrush(Theme.Bleu)) g.FillEllipse(b, Unite(r, 1, 1, 14, 14));
            Rempli(g, Color.White, Unite(r, 7, 7, 2, 5.5f));
            using (Brush b = new SolidBrush(Color.White)) g.FillEllipse(b, Unite(r, 6.8f, 3.5f, 2.4f, 2.4f));
        }

        /// <summary>Triangle jaune avec un « ! ».</summary>
        public static void IconeAvertissement(Graphics g, RectangleF r)
        {
            g.SmoothingMode = SmoothingMode.AntiAlias;
            using (Brush b = new SolidBrush(Color.FromArgb(240, 180, 30)))
                g.FillPolygon(b, new[] { Point(r, 8, 1), Point(r, 15.5f, 14.5f), Point(r, 0.5f, 14.5f) });
            Rempli(g, Color.FromArgb(60, 45, 10), Unite(r, 7.1f, 5.5f, 1.8f, 5));
            Rempli(g, Color.FromArgb(60, 45, 10), Unite(r, 7.1f, 11.6f, 1.8f, 1.8f));
        }

        /// <summary>Rond vert avec une coche.</summary>
        public static void IconeSucces(Graphics g, RectangleF r)
        {
            g.SmoothingMode = SmoothingMode.AntiAlias;
            using (Brush b = new SolidBrush(Theme.Vert)) g.FillEllipse(b, Unite(r, 1, 1, 14, 14));
            Coche(g, Unite(r, 3.5f, 3.5f, 9, 9), Color.White, Math.Max(1.5f, r.Width / 8f));
        }

        public static GraphicsPath Arrondi(RectangleF r, float rayon)
        {
            GraphicsPath p = new GraphicsPath();
            float d = Math.Min(rayon * 2, Math.Min(r.Width, r.Height));
            p.AddArc(r.X, r.Y, d, d, 180, 90);
            p.AddArc(r.Right - d, r.Y, d, d, 270, 90);
            p.AddArc(r.Right - d, r.Bottom - d, d, d, 0, 90);
            p.AddArc(r.X, r.Bottom - d, d, d, 90, 90);
            p.CloseFigure();
            return p;
        }

        /// <summary>Image de la taille demandée, fond transparent.</summary>
        public static Bitmap Image(int taille, Action<Graphics, RectangleF> dessin)
        {
            Bitmap bmp = new Bitmap(taille, taille, System.Drawing.Imaging.PixelFormat.Format32bppArgb);
            using (Graphics g = Graphics.FromImage(bmp))
            {
                g.Clear(Color.Transparent);
                g.SmoothingMode = SmoothingMode.AntiAlias;
                dessin(g, new RectangleF(0, 0, taille, taille));
            }
            return bmp;
        }
    }
}
