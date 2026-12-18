using System;
using System.Reflection;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Linq;
using System.Windows.Forms;

namespace CalageMeubles.Commun
{
    /// <summary>Bandeau sombre en haut de la fenêtre, avec l'icône, le titre et un liseré rouge.</summary>
    internal class EnTete : Control
    {
        public EnTete()
        {
            DoubleBuffered = true;
            ResizeRedraw = true;
            Height = 72;
            Dock = DockStyle.Top;
        }

        public string Titre { get; set; }
        public string SousTitre { get; set; }
        /// <summary>« © année auteur », à droite ; omise si la place manque.</summary>
        public string Signature { get; set; }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            Rectangle zone = new Rectangle(0, 0, Width, Height - 3);
            using (Brush fond = new LinearGradientBrush(zone, Theme.EnTeteHaut, Theme.EnTeteBas, 90f))
                g.FillRectangle(fond, zone);
            using (Brush rouge = new SolidBrush(Theme.Rouge))
                g.FillRectangle(rouge, 0, Height - 3, Width, 3);

            Dessin.IconeAddIn(g, new RectangleF(18, 14, 42, 42));
            g.TextRenderingHint = System.Drawing.Text.TextRenderingHint.ClearTypeGridFit;
            TextRenderer.DrawText(g, Titre ?? "", Theme.PoliceTitre, new Point(72, 13), Color.White, TextFormatFlags.NoPadding);
            TextRenderer.DrawText(g, SousTitre ?? "", Theme.Police, new Point(74, 44), Theme.TexteClair, TextFormatFlags.NoPadding);
            if (!string.IsNullOrEmpty(Signature))
            {
                Size s = TextRenderer.MeasureText(g, Signature, Theme.PolicePetite, Size.Empty, TextFormatFlags.NoPadding);
                int fin = 74 + TextRenderer.MeasureText(g, SousTitre ?? "", Theme.Police, Size.Empty, TextFormatFlags.NoPadding).Width;
                int x = Width - 14 - s.Width;
                if (x > fin + 12)
                    TextRenderer.DrawText(g, Signature, Theme.PolicePetite, new Point(x, 46), Theme.TexteClair, TextFormatFlags.NoPadding);
            }
        }
    }

    [Obfuscation(Exclude = true, ApplyToMembers = true)]

    internal enum EtatEtape
    {
        Attente,
        EnCours,
        Faite,
        Echec
    }

    /// <summary>Colonne des étapes, comme dans un gestionnaire d'installation : rond gris, en cours (rouge), faite (coche verte), échec (croix).</summary>
    internal class ListeEtapes : Control
    {
        private string[] _libelles = new string[0];
        private EtatEtape[] _etats = new EtatEtape[0];

        public ListeEtapes()
        {
            DoubleBuffered = true;
            ResizeRedraw = true;
            Width = 210;
            Dock = DockStyle.Left;
        }

        public string Titre { get; set; }

        public void Definir(string titre, string[] libelles)
        {
            Titre = titre;
            _libelles = libelles;
            _etats = new EtatEtape[libelles.Length];
            Invalidate();
        }

        /// <summary>Marque les étapes avant « courante » comme faites, « courante » comme en cours (toutes faites si courante ≥ nombre).</summary>
        public void Avancer(int courante)
        {
            for (int i = 0; i < _etats.Length; i++)
                _etats[i] = i < courante ? EtatEtape.Faite : (i == courante ? EtatEtape.EnCours : EtatEtape.Attente);
            Invalidate();
            Update();
        }

        public void Echouer()
        {
            for (int i = 0; i < _etats.Length; i++)
                if (_etats[i] == EtatEtape.EnCours)
                    _etats[i] = EtatEtape.Echec;
            Invalidate();
            Update();
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.Clear(Theme.FondEtapes);
            using (Pen bord = new Pen(Theme.Bordure))
                g.DrawLine(bord, Width - 1, 0, Width - 1, Height);

            TextRenderer.DrawText(g, (Titre ?? "").ToUpperInvariant(), Theme.PolicePetite, new Point(18, 18), Theme.TexteDoux, TextFormatFlags.NoPadding);

            const int haut = 48, pas = 46, rayon = 10, cx = 28;
            for (int i = 0; i < _libelles.Length; i++)
            {
                int cy = haut + i * pas + rayon;
                if (i < _libelles.Length - 1)
                    using (Pen trait = new Pen(_etats[i] == EtatEtape.Faite ? Theme.Vert : Theme.BordureFoncee, 2f))
                        g.DrawLine(trait, cx, cy + rayon + 3, cx, cy + pas - rayon - 3);

                RectangleF rond = new RectangleF(cx - rayon, cy - rayon, 2 * rayon, 2 * rayon);
                g.SmoothingMode = SmoothingMode.AntiAlias;
                switch (_etats[i])
                {
                    case EtatEtape.Faite:
                        using (Brush b = new SolidBrush(Theme.Vert)) g.FillEllipse(b, rond);
                        Dessin.Coche(g, RectangleF.Inflate(rond, -4, -4), Color.White, 2.2f);
                        break;
                    case EtatEtape.Echec:
                        using (Brush b = new SolidBrush(Theme.Rouge)) g.FillEllipse(b, rond);
                        Dessin.Croix(g, RectangleF.Inflate(rond, -3, -3), Color.White, 2.2f);
                        break;
                    case EtatEtape.EnCours:
                        using (Brush b = new SolidBrush(Color.White)) g.FillEllipse(b, rond);
                        using (Pen p = new Pen(Theme.Rouge, 2.5f)) g.DrawEllipse(p, RectangleF.Inflate(rond, -1, -1));
                        using (Brush b = new SolidBrush(Theme.Rouge)) g.FillEllipse(b, RectangleF.Inflate(rond, -6, -6));
                        break;
                    default:
                        using (Brush b = new SolidBrush(Color.White)) g.FillEllipse(b, rond);
                        using (Pen p = new Pen(Theme.BordureFoncee, 1.5f)) g.DrawEllipse(p, RectangleF.Inflate(rond, -1, -1));
                        break;
                }

                Font police = _etats[i] == EtatEtape.EnCours ? Theme.PoliceGras : Theme.Police;
                Color couleur = _etats[i] == EtatEtape.Attente ? Theme.TexteDoux : Theme.Texte;
                Rectangle texte = new Rectangle(cx + rayon + 10, cy - 18, Width - cx - rayon - 18, 36);
                TextRenderer.DrawText(g, _libelles[i], police, texte, couleur,
                    TextFormatFlags.VerticalCenter | TextFormatFlags.WordBreak | TextFormatFlags.NoPadding);
            }
        }
    }

    /// <summary>
    /// Groupe repliable à la manière du PropertyManager : en-tête dégradé avec titre en gras et chevron rond,
    /// contenu sur fond blanc.
    /// </summary>
    internal class GroupePM : Panel
    {
        public const int HauteurEnTete = 26;
        private readonly Panel _contenu;
        private readonly bool _repliable;
        private bool _replie;
        private int _hauteurContenu;

        public GroupePM(string titre, int hauteurContenu, bool repliable)
        {
            Titre = titre;
            _repliable = repliable;
            _hauteurContenu = hauteurContenu;
            DoubleBuffered = true;
            ResizeRedraw = true;
            BackColor = Theme.Bordure;
            Padding = new Padding(1, HauteurEnTete, 1, 1);
            Margin = new Padding(0, 0, 0, 8);
            _contenu = new Panel();
            _contenu.Dock = DockStyle.Fill;
            _contenu.BackColor = Theme.Blanc;
            _contenu.Padding = new Padding(10, 8, 10, 8);
            Controls.Add(_contenu);
            Height = HauteurEnTete + hauteurContenu + 1;
            // Le contenu garde le curseur normal ; seul l'en-tête d'un groupe repliable montre la main.
            _contenu.Cursor = Cursors.Default;
        }

        protected override void OnMouseMove(MouseEventArgs e)
        {
            base.OnMouseMove(e);
            Cursor = _repliable && e.Y < HauteurEnTete ? Cursors.Hand : Cursors.Default;
        }

        /// <summary>
        /// Groupe dont la hauteur suit son contenu (panneau de l'add-in). Le contenu est un panneau ancré en haut
        /// qui grandit avec ce qu'on y met ; replié, seul l'en-tête reste.
        /// </summary>
        public static GroupePM Auto(string titre, bool repliable)
        {
            GroupePM g = new GroupePM(titre, 0, repliable);
            g._auto = true;
            g.AutoSize = true;
            g.AutoSizeMode = AutoSizeMode.GrowAndShrink;
            g._contenu.Dock = DockStyle.Top;
            g._contenu.AutoSize = true;
            g._contenu.AutoSizeMode = AutoSizeMode.GrowAndShrink;
            g._contenu.BackColor = Theme.FondContenu;
            g._contenu.Padding = new Padding(8, 6, 8, 8);
            g.Margin = new Padding(0, 0, 0, 6);
            return g;
        }

        /// <summary>Groupe qui remplit la place restante (tableaux, rapport).</summary>
        public static GroupePM Remplissant(string titre)
        {
            GroupePM g = new GroupePM(titre, 0, false);
            g.Dock = DockStyle.Fill;
            g._contenu.BackColor = Theme.FondContenu;
            g._contenu.Padding = new Padding(6);
            g.Margin = new Padding(0, 0, 0, 6);
            return g;
        }

        private bool _auto;

        public string Titre { get; set; }

        public Panel Contenu
        {
            get { return _contenu; }
        }

        public bool Replie
        {
            get { return _replie; }
            set
            {
                _replie = value;
                _contenu.Visible = !value;
                if (!_auto)
                    Height = HauteurEnTete + (value ? 0 : _hauteurContenu) + 1;
                else if (Parent != null)
                    Parent.PerformLayout(this, "Replie");
                Invalidate();
            }
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            Rectangle tete = new Rectangle(0, 0, Width, HauteurEnTete);
            using (Brush fond = new LinearGradientBrush(tete, Theme.GroupeHaut, Theme.GroupeBas, 90f))
                g.FillRectangle(fond, tete);
            using (Pen bord = new Pen(Theme.Bordure))
                g.DrawRectangle(bord, 0, 0, Width - 1, Height - 1);
            TextRenderer.DrawText(g, Titre ?? "", Theme.PoliceGras, new Rectangle(10, 0, Width - 40, HauteurEnTete), Theme.Texte,
                TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding);

            if (!_repliable)
                return;
            // Chevron rond à droite, comme dans le PropertyManager.
            g.SmoothingMode = SmoothingMode.AntiAlias;
            RectangleF rond = new RectangleF(Width - 26, 5, 16, 16);
            using (Brush b = new SolidBrush(Color.White)) g.FillEllipse(b, rond);
            using (Pen p = new Pen(Theme.BordureFoncee)) g.DrawEllipse(p, rond);
            using (Pen p = new Pen(Theme.TexteDoux, 1.6f))
            {
                float cx = rond.X + 8, cy = rond.Y + 8, s = _replie ? 1 : -1;
                for (int k = 0; k < 2; k++)
                {
                    float y = cy + s * (k * 3.5f - 2.5f);
                    g.DrawLines(p, new[] { new PointF(cx - 3.5f, y - s * 1.8f), new PointF(cx, y + s * 1.8f), new PointF(cx + 3.5f, y - s * 1.8f) });
                }
            }
        }

        protected override void OnMouseClick(MouseEventArgs e)
        {
            base.OnMouseClick(e);
            if (_repliable && e.Y < HauteurEnTete)
                Replie = !_replie;
        }
    }

    /// <summary>Petit bouton carré à icône seule (comme dans les groupes du PropertyManager), avec bulle d'aide.</summary>
    internal class BoutonIcone : Button
    {
        public BoutonIcone(Action<Graphics, RectangleF> icone)
        {
            FlatStyle = FlatStyle.Flat;
            FlatAppearance.BorderColor = Theme.Bordure;
            FlatAppearance.MouseOverBackColor = Theme.Selection;
            FlatAppearance.MouseDownBackColor = Theme.SelectionBord;
            BackColor = Theme.Blanc;
            Size = new Size(28, 26);
            Margin = new Padding(3, 0, 0, 0);
            Cursor = Cursors.Hand;
            Image = Dessin.Image(16, icone);
            ImageAlign = ContentAlignment.MiddleCenter;
        }
    }

    [Obfuscation(Exclude = true, ApplyToMembers = true)]

    internal enum TypeMessage
    {
        Info,
        Succes,
        Avertissement,
        Erreur
    }

    /// <summary>
    /// Encadré « Message » du PropertyManager : icône à gauche, texte qui passe à la ligne, couleur selon le type.
    /// Sa hauteur suit la longueur du texte.
    /// </summary>
    internal class ZoneMessage : Control
    {
        private TypeMessage _type;

        public ZoneMessage()
        {
            DoubleBuffered = true;
            ResizeRedraw = true;
            Font = Theme.Police;
            Margin = new Padding(0, 0, 0, 6);
            Height = 32;
        }

        public void Afficher(TypeMessage type, string texte)
        {
            _type = type;
            Text = texte ?? "";
            AjusterHauteur();
            Invalidate();
        }

        /// <summary>
        /// La hauteur suit le texte mesuré sur la largeur réelle (pas sur une largeur supposée, qui ferait
        /// réserver trop de place par les tableaux de mise en page).
        /// </summary>
        private void AjusterHauteur()
        {
            if (Width <= 40)
                return;
            Size texte = TextRenderer.MeasureText(Text ?? "", Font, new Size(Width - 40, 0), TextFormatFlags.WordBreak);
            int hauteur = Math.Max(32, texte.Height + 14);
            if (hauteur != Height)
                Height = hauteur;
        }

        protected override void OnResize(EventArgs e)
        {
            base.OnResize(e);
            AjusterHauteur();
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            Color fond, bord;
            Action<Graphics, RectangleF> icone;
            switch (_type)
            {
                case TypeMessage.Succes: fond = Theme.SuccesFond; bord = Theme.SuccesBord; icone = Dessin.IconeSucces; break;
                case TypeMessage.Avertissement: fond = Theme.MessageFond; bord = Theme.MessageBord; icone = Dessin.IconeAvertissement; break;
                case TypeMessage.Erreur: fond = Theme.ErreurFond; bord = Theme.ErreurBord; icone = Dessin.IconeAvertissement; break;
                default: fond = Theme.MessageFond; bord = Theme.MessageBord; icone = Dessin.IconeInfo; break;
            }
            g.Clear(fond);
            using (Pen p = new Pen(bord))
                g.DrawRectangle(p, 0, 0, Width - 1, Height - 1);
            icone(g, new RectangleF(8, 8, 16, 16));
            TextRenderer.DrawText(g, Text ?? "", Font, new Rectangle(32, 7, Width - 40, Height - 10), Theme.Texte,
                TextFormatFlags.WordBreak | TextFormatFlags.NoPadding);
        }
    }

    /// <summary>
    /// Barre d'onglets à icônes : onglet actif en blanc avec un liseré rouge, survol en bleu pâle.
    /// Si la place manque, seules les icônes restent (le nom apparaît en bulle d'aide).
    /// </summary>
    internal class BarreOnglets : Control
    {
        private readonly string[] _noms;
        private readonly Action<Graphics, RectangleF>[] _icones;
        private readonly ToolTip _bulle = new ToolTip();
        private int _selection, _survol = -1, _bulleAffichee = -1;

        public BarreOnglets(string[] noms, Action<Graphics, RectangleF>[] icones)
        {
            _noms = noms;
            _icones = icones;
            DoubleBuffered = true;
            ResizeRedraw = true;
            Height = 34;
            Font = Theme.Police;
            Margin = new Padding(0);
        }

        public event EventHandler SelectionChangee;

        public int Selection
        {
            get { return _selection; }
            set
            {
                if (value < 0 || value >= _noms.Length || value == _selection)
                    return;
                _selection = value;
                Invalidate();
                if (SelectionChangee != null)
                    SelectionChangee(this, EventArgs.Empty);
            }
        }

        private const int MargeTexte = 30, LargeurIcone = 30;

        private int LargeurTexte(int i)
        {
            return TextRenderer.MeasureText(_noms[i], Theme.PoliceGras).Width + MargeTexte;
        }

        /// <summary>
        /// Largeurs des onglets et affichage des noms. Si tous les noms tiennent, onglets égaux avec leur nom ;
        /// sinon l'onglet actif garde son nom et les autres n'ont que leur icône ; sinon, icônes seules.
        /// </summary>
        private int[] Largeurs(out bool[] avecTexte)
        {
            int n = _noms.Length;
            int[] largeurs = new int[n];
            avecTexte = new bool[n];
            int egale = Width / n;
            bool tous = Enumerable.Range(0, n).All(i => LargeurTexte(i) <= egale);
            int actif = LargeurTexte(_selection);
            if (tous || (Width - actif) / Math.Max(1, n - 1) < LargeurIcone)
            {
                for (int i = 0; i < n; i++)
                {
                    largeurs[i] = egale;
                    avecTexte[i] = tous;
                }
            }
            else
            {
                int autre = (Width - actif) / (n - 1);
                for (int i = 0; i < n; i++)
                    largeurs[i] = i == _selection ? actif : autre;
                avecTexte[_selection] = true;
            }
            largeurs[n - 1] += Width - largeurs.Sum();
            return largeurs;
        }

        private Rectangle Onglet(int i)
        {
            bool[] avecTexte;
            int[] largeurs = Largeurs(out avecTexte);
            int x = largeurs.Take(i).Sum();
            return new Rectangle(x, 0, largeurs[i], Height);
        }

        private int OngletSous(int x)
        {
            for (int i = 0; i < _noms.Length; i++)
                if (x < Onglet(i).Right)
                    return i;
            return _noms.Length - 1;
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.Clear(Theme.FondOnglets);
            using (Pen bord = new Pen(Theme.Bordure))
                g.DrawLine(bord, 0, Height - 1, Width, Height - 1);

            bool[] noms;
            Largeurs(out noms);
            for (int i = 0; i < _noms.Length; i++)
            {
                Rectangle r = Onglet(i);
                bool actif = i == _selection;
                if (actif)
                {
                    using (Brush b = new SolidBrush(Theme.FondContenu))
                        g.FillRectangle(b, r.X, r.Y, r.Width, r.Height);
                    using (Pen p = new Pen(Theme.Bordure))
                    {
                        g.DrawLine(p, r.X, 0, r.X, r.Height);
                        g.DrawLine(p, r.Right - 1, 0, r.Right - 1, r.Height);
                    }
                    using (Brush rouge = new SolidBrush(Theme.Rouge))
                        g.FillRectangle(rouge, r.X, 0, r.Width, 3);
                }
                else if (i == _survol)
                {
                    using (Brush b = new SolidBrush(Theme.Selection))
                        g.FillRectangle(b, r.X + 1, 3, r.Width - 2, r.Height - 5);
                }

                Font police = actif ? Theme.PoliceGras : Theme.Police;
                Size texte = TextRenderer.MeasureText(_noms[i], police);
                bool avecTexte = noms[i];
                int largeurContenu = avecTexte ? 18 + 4 + texte.Width : 18;
                int x0 = r.X + (r.Width - largeurContenu) / 2;
                _icones[i](g, new RectangleF(x0, (Height - 18) / 2f + 1, 18, 18));
                if (avecTexte)
                    TextRenderer.DrawText(g, _noms[i], police, new Point(x0 + 22, (Height - texte.Height) / 2 + 1),
                        actif ? Theme.Texte : Theme.TexteDoux, TextFormatFlags.NoPadding);
            }
        }

        protected override void OnMouseMove(MouseEventArgs e)
        {
            base.OnMouseMove(e);
            int i = OngletSous(e.X);
            if (i != _survol)
            {
                _survol = i;
                Invalidate();
            }
            Cursor = Cursors.Hand;
            if (i != _bulleAffichee)
            {
                _bulleAffichee = i;
                _bulle.SetToolTip(this, _noms[i]);
            }
        }

        protected override void OnMouseLeave(EventArgs e)
        {
            base.OnMouseLeave(e);
            _survol = -1;
            _bulleAffichee = -1;
            Invalidate();
        }

        protected override void OnMouseClick(MouseEventArgs e)
        {
            base.OnMouseClick(e);
            Selection = OngletSous(e.X);
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing)
                _bulle.Dispose();
            base.Dispose(disposing);
        }
    }

    /// <summary>En-tête du panneau, à la manière du titre du PropertyManager : icône, titre, sous-titre, liseré rouge.</summary>
    internal class EnTetePanneau : Control
    {
        public EnTetePanneau()
        {
            DoubleBuffered = true;
            ResizeRedraw = true;
            Height = HauteurIdeale;
            Margin = new Padding(0);
        }

        public string Titre { get; set; }
        public string SousTitre { get; set; }
        /// <summary>« © année auteur », en haut à droite ; omise si la place manque.</summary>
        public string Signature { get; set; }

        // Mise en page calculée d'après la hauteur réelle des polices : avec le zoom d'affichage de Windows (125 %, 150 %…)
        // ou une grande taille de texte, le titre et la ligne de version grandissent, et l'en-tête avec eux.
        private const int Marge = 6, Interligne = 1, Liseré = 2;
        private int _hauteurDemandee;

        private int HauteurTitre { get { return TextRenderer.MeasureText("Ag", Theme.PoliceTitrePanneau, Size.Empty, TextFormatFlags.NoPadding).Height; } }
        private int HauteurSousTitre { get { return TextRenderer.MeasureText("Ag", Theme.PolicePetite, Size.Empty, TextFormatFlags.NoPadding).Height; } }

        private int HauteurIdeale
        {
            get { return Math.Max(46, Marge + HauteurTitre + Interligne + HauteurSousTitre + Marge + Liseré); }
        }

        public override Size GetPreferredSize(Size proposedSize)
        {
            return new Size(Math.Max(Width, 100), HauteurIdeale);
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            int ideale = HauteurIdeale;
            // Taille du texte changée depuis la création : l'en-tête prend sa nouvelle hauteur, une fois par valeur
            // (le conteneur ajuste alors la ligne de l'en-tête).
            if (Height != ideale && _hauteurDemandee != ideale)
            {
                _hauteurDemandee = ideale;
                Height = ideale;
            }
            Graphics g = e.Graphics;
            using (Brush fond = new LinearGradientBrush(new Rectangle(0, 0, Width, Height), Theme.Numero == 0 ? Color.White : Theme.GroupeHaut, Theme.GroupeBas, 90f))
                g.FillRectangle(fond, 0, 0, Width, Height);
            using (Brush rouge = new SolidBrush(Theme.Rouge))
                g.FillRectangle(rouge, 0, Height - Liseré, Width, Liseré);

            int hTitre = HauteurTitre, hSous = HauteurSousTitre;
            int hTexte = hTitre + Interligne + hSous;
            int haut = Math.Max(Marge, (Height - Liseré - hTexte) / 2);
            // L'icône suit la hauteur du bloc de texte, centrée verticalement.
            int icone = Math.Max(24, Math.Min(hTexte, Height - Liseré - 8));
            int yIcone = (Height - Liseré - icone) / 2;
            Dessin.IconeAddIn(g, new RectangleF(8, yIcone, icone, icone));
            int x = 8 + icone + 8;

            TextRenderer.DrawText(g, Titre ?? "", Theme.PoliceTitrePanneau, new Point(x, haut), Theme.Texte, TextFormatFlags.NoPadding);
            // Sous-titre coupé avec « … » plutôt que de déborder sous le bord droit.
            Rectangle zoneSous = new Rectangle(x + 1, haut + hTitre + Interligne, Math.Max(10, Width - x - 9), hSous + 2);
            TextRenderer.DrawText(g, SousTitre ?? "", Theme.PolicePetite, zoneSous, Theme.TexteDoux,
                TextFormatFlags.NoPadding | TextFormatFlags.EndEllipsis | TextFormatFlags.SingleLine);
            if (!string.IsNullOrEmpty(Signature))
            {
                Size s = TextRenderer.MeasureText(g, Signature, Theme.PolicePetite, Size.Empty, TextFormatFlags.NoPadding);
                int fin = x + TextRenderer.MeasureText(g, Titre ?? "", Theme.PoliceTitrePanneau, Size.Empty, TextFormatFlags.NoPadding).Width;
                int xs = Width - 10 - s.Width;
                // Sur la ligne du titre, alignée sur le bas du titre ; omise si elle toucherait le titre.
                if (xs > fin + 12)
                    TextRenderer.DrawText(g, Signature, Theme.PolicePetite, new Point(xs, haut + hTitre - s.Height), Theme.TexteDoux, TextFormatFlags.NoPadding);
            }
        }
    }

    /// <summary>Réglages de style communs : tableaux et champs plats, comme dans SolidWorks.</summary>
    internal static class StylePM
    {
        /// <summary>
        /// Thèmes autres que le clair : champs de saisie, listes et tableaux aux couleurs du thème (sinon Windows les laisse
        /// blancs, avec le texte clair du thème sombre dessus).
        /// </summary>
        /// <summary>
        /// Texte dessiné et mesuré par GDI (TextRenderer) et non par GDI+ : dans SolidWorks, l'add-in ne peut pas appeler
        /// Application.SetCompatibleTextRenderingDefault(false), et chaque libellé serait mesuré par GDI+ à chaque mise en page
        /// (bien plus lent, et rendu différent de l'aperçu). S'applique aussi aux contrôles ajoutés plus tard.
        /// </summary>
        public static void TexteGdi(Control parent)
        {
            Gdi(parent);
            foreach (Control c in parent.Controls)
                TexteGdi(c);
            if (!_suivis.Contains(parent))
            {
                _suivis.Add(parent);
                parent.ControlAdded += (s, e) => TexteGdi(e.Control);
                parent.Disposed += delegate { _suivis.Remove(parent); };
            }
        }

        private static readonly HashSet<Control> _suivis = new HashSet<Control>();

        private static void Gdi(Control c)
        {
            ButtonBase b = c as ButtonBase;
            if (b != null && b.UseCompatibleTextRendering)
                b.UseCompatibleTextRendering = false;
            Label l = c as Label;
            if (l != null && l.UseCompatibleTextRendering)
                l.UseCompatibleTextRendering = false;
            GroupBox g = c as GroupBox;
            if (g != null && g.UseCompatibleTextRendering)
                g.UseCompatibleTextRendering = false;
        }

        public static void Champs(Control parent)
        {
            if (Theme.Numero == 0)
                return;
            foreach (Control c in parent.Controls)
            {
                if (c is TextBox || c is ComboBox || c is NumericUpDown || c is ListBox)
                {
                    c.BackColor = Theme.Blanc;
                    c.ForeColor = Theme.Texte;
                }
                else if (c is DataGridView)
                    Grille((DataGridView)c);
                Champs(c);
            }
        }

        public static void Grille(DataGridView g)
        {
            g.BorderStyle = BorderStyle.FixedSingle;
            g.BackgroundColor = Theme.Blanc;
            g.GridColor = Theme.LigneGrille;
            g.EnableHeadersVisualStyles = false;
            g.ColumnHeadersBorderStyle = DataGridViewHeaderBorderStyle.Single;
            g.ColumnHeadersDefaultCellStyle.BackColor = Theme.EnTeteGrille;
            g.ColumnHeadersDefaultCellStyle.ForeColor = Theme.Texte;
            g.ColumnHeadersDefaultCellStyle.Font = Theme.PoliceGras;
            g.ColumnHeadersDefaultCellStyle.SelectionBackColor = Theme.EnTeteGrille;
            g.ColumnHeadersDefaultCellStyle.WrapMode = DataGridViewTriState.True;
            g.RowHeadersDefaultCellStyle.BackColor = Theme.EnTeteGrille;
            g.RowHeadersDefaultCellStyle.SelectionBackColor = Theme.Selection;
            g.RowHeadersBorderStyle = DataGridViewHeaderBorderStyle.Single;
            g.DefaultCellStyle.Font = Theme.Police;
            g.DefaultCellStyle.ForeColor = Theme.Texte;
            g.DefaultCellStyle.SelectionBackColor = Theme.Selection;
            g.DefaultCellStyle.SelectionForeColor = Theme.Texte;
            g.DefaultCellStyle.BackColor = Theme.Blanc;
            g.RowHeadersDefaultCellStyle.ForeColor = Theme.Texte;
            g.AlternatingRowsDefaultCellStyle.BackColor = Theme.Numero == 1 ? Color.FromArgb(44, 44, 47) : Color.FromArgb(250, 250, 250);
        }

        public static void Champ(TextBox t)
        {
            t.BorderStyle = BorderStyle.FixedSingle;
            t.Font = Theme.Police;
        }

        public static void Champ(NumericUpDown n)
        {
            n.BorderStyle = BorderStyle.FixedSingle;
            n.Font = Theme.Police;
        }
    }

    /// <summary>
    /// Mémoire de la taille préférée d'un bouton ou d'une case : Windows Forms la recalcule à chaque mise en page
    /// (en créant un contexte de dessin à chaque fois), et les tableaux imbriqués du panneau la demandent très souvent.
    /// Vidée dès que le texte, la police, les marges, l'image ou les tailles limites changent.
    /// </summary>
    internal class MemoireTaille
    {
        private readonly Dictionary<Size, Size> _tailles = new Dictionary<Size, Size>();

        public Size Lire(Size proposee, Func<Size, Size> calculer)
        {
            Size t;
            if (_tailles.TryGetValue(proposee, out t))
                return t;
            t = calculer(proposee);
            if (_tailles.Count > 16)
                _tailles.Clear();
            _tailles[proposee] = t;
            return t;
        }

        public void Vider()
        {
            _tailles.Clear();
        }
    }

    /// <summary>Case à cocher à texte GDI dont la taille préférée est mémorisée (voir MemoireTaille).</summary>
    internal class CasePM : CheckBox
    {
        private readonly MemoireTaille _memoire = new MemoireTaille();

        public CasePM()
        {
            UseCompatibleTextRendering = false;
        }

        public override Size GetPreferredSize(Size proposedSize)
        {
            return _memoire.Lire(proposedSize, base.GetPreferredSize);
        }

        protected override void OnTextChanged(EventArgs e) { _memoire.Vider(); base.OnTextChanged(e); }
        protected override void OnFontChanged(EventArgs e) { _memoire.Vider(); base.OnFontChanged(e); }
        protected override void OnPaddingChanged(EventArgs e) { _memoire.Vider(); base.OnPaddingChanged(e); }
        public override Size MinimumSize { get { return base.MinimumSize; } set { _memoire.Vider(); base.MinimumSize = value; } }
        public override Size MaximumSize { get { return base.MaximumSize; } set { _memoire.Vider(); base.MaximumSize = value; } }
    }

    /// <summary>
    /// Libellé à texte GDI dont la taille préférée est mémorisée : sans cela, Windows Forms relit son texte dans la fenêtre
    /// native à chaque mesure (voir MemoireTaille).
    /// </summary>
    internal class EtiquettePM : Label
    {
        private readonly MemoireTaille _memoire = new MemoireTaille();

        public EtiquettePM()
        {
            UseCompatibleTextRendering = false;
        }

        public override Size GetPreferredSize(Size proposedSize)
        {
            return _memoire.Lire(proposedSize, base.GetPreferredSize);
        }

        protected override void OnTextChanged(EventArgs e) { _memoire.Vider(); base.OnTextChanged(e); }
        protected override void OnFontChanged(EventArgs e) { _memoire.Vider(); base.OnFontChanged(e); }
        protected override void OnPaddingChanged(EventArgs e) { _memoire.Vider(); base.OnPaddingChanged(e); }
        protected override void OnAutoSizeChanged(EventArgs e) { _memoire.Vider(); base.OnAutoSizeChanged(e); }
        public override Size MinimumSize { get { return base.MinimumSize; } set { _memoire.Vider(); base.MinimumSize = value; } }
        public override Size MaximumSize { get { return base.MaximumSize; } set { _memoire.Vider(); base.MaximumSize = value; } }
    }

    /// <summary>Bouton radio à texte GDI dont la taille préférée est mémorisée (voir MemoireTaille).</summary>
    internal class RadioPM : RadioButton
    {
        private readonly MemoireTaille _memoire = new MemoireTaille();

        public RadioPM()
        {
            UseCompatibleTextRendering = false;
        }

        public override Size GetPreferredSize(Size proposedSize)
        {
            return _memoire.Lire(proposedSize, base.GetPreferredSize);
        }

        protected override void OnTextChanged(EventArgs e) { _memoire.Vider(); base.OnTextChanged(e); }
        protected override void OnFontChanged(EventArgs e) { _memoire.Vider(); base.OnFontChanged(e); }
        protected override void OnPaddingChanged(EventArgs e) { _memoire.Vider(); base.OnPaddingChanged(e); }
        public override Size MinimumSize { get { return base.MinimumSize; } set { _memoire.Vider(); base.MinimumSize = value; } }
        public override Size MaximumSize { get { return base.MaximumSize; } set { _memoire.Vider(); base.MaximumSize = value; } }
    }

    /// <summary>Bouton plat avec icône dessinée (coche verte, croix rouge…), fond blanc, survol gris.</summary>
    internal class BoutonPM : Button
    {
        private readonly MemoireTaille _memoire = new MemoireTaille();

        public override Size GetPreferredSize(Size proposedSize)
        {
            return _memoire.Lire(proposedSize, base.GetPreferredSize);
        }

        protected override void OnTextChanged(EventArgs e) { _memoire.Vider(); base.OnTextChanged(e); }
        protected override void OnFontChanged(EventArgs e) { _memoire.Vider(); base.OnFontChanged(e); }
        protected override void OnPaddingChanged(EventArgs e) { _memoire.Vider(); base.OnPaddingChanged(e); }
        public override Size MinimumSize { get { return base.MinimumSize; } set { _memoire.Vider(); base.MinimumSize = value; } }
        public override Size MaximumSize { get { return base.MaximumSize; } set { _memoire.Vider(); base.MaximumSize = value; } }

        public new Image Image
        {
            get { return base.Image; }
            set { _memoire.Vider(); base.Image = value; }
        }

        public BoutonPM(string texte, Action<Graphics, RectangleF> icone)
        {
            UseCompatibleTextRendering = false;
            Text = texte;
            Font = Theme.Police;
            ForeColor = Theme.Texte;
            BackColor = Theme.Blanc;
            FlatStyle = FlatStyle.Flat;
            FlatAppearance.BorderColor = Theme.BordureFoncee;
            FlatAppearance.MouseOverBackColor = Theme.Survol;
            FlatAppearance.MouseDownBackColor = Theme.Appui;
            AutoSize = true;
            AutoSizeMode = AutoSizeMode.GrowAndShrink;
            MinimumSize = new Size(118, 32);
            Padding = new Padding(8, 0, 10, 0);
            Margin = new Padding(8, 0, 0, 0);
            Cursor = Cursors.Hand;
            if (icone != null)
            {
                Image = Dessin.Image(18, icone);
                ImageAlign = ContentAlignment.MiddleLeft;
                TextImageRelation = TextImageRelation.ImageBeforeText;
            }
        }

        /// <summary>Bouton principal : bordure plus marquée.</summary>
        public void MettreEnAvant()
        {
            Font = Theme.PoliceGras;
            FlatAppearance.BorderColor = Theme.Texte;
        }
    }

    /// <summary>Barre de progression plate, grise avec remplissage vert.</summary>
    internal class BarreProgression : Control
    {
        private double _valeur;

        public BarreProgression()
        {
            DoubleBuffered = true;
            ResizeRedraw = true;
            Height = 8;
        }

        /// <summary>De 0 à 1.</summary>
        public double Valeur
        {
            get { return _valeur; }
            set
            {
                _valeur = Math.Max(0, Math.Min(1, value));
                Invalidate();
                Update();
            }
        }

        public Color Couleur { get; set; }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.Clear(Parent != null ? Parent.BackColor : Theme.Fond);
            RectangleF zone = new RectangleF(0, 0, Width - 1, Height - 1);
            using (GraphicsPath fond = Dessin.Arrondi(zone, Height / 2f))
            using (Brush b = new SolidBrush(Color.FromArgb(214, 214, 214)))
                g.FillPath(b, fond);
            if (_valeur > 0)
            {
                RectangleF rempli = new RectangleF(0, 0, Math.Max(Height, (float)((Width - 1) * _valeur)), Height - 1);
                using (GraphicsPath p = Dessin.Arrondi(rempli, Height / 2f))
                using (Brush b = new SolidBrush(Couleur.IsEmpty ? Theme.Vert : Couleur))
                    g.FillPath(b, p);
            }
        }
    }

    /// <summary>Ligne d'état : pastille de couleur et texte.</summary>
    internal class LigneEtat : Control
    {
        public LigneEtat()
        {
            DoubleBuffered = true;
            ResizeRedraw = true;
            Height = 22;
            Dock = DockStyle.Top;
        }

        public Color Pastille { get; set; }
        public string Detail { get; set; }

        public void Definir(Color pastille, string texte, string detail)
        {
            Pastille = pastille;
            Text = texte;
            Detail = detail;
            Invalidate();
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.Clear(Parent != null ? Parent.BackColor : Color.White);
            g.SmoothingMode = SmoothingMode.AntiAlias;
            using (Brush b = new SolidBrush(Pastille.IsEmpty ? Theme.TexteDoux : Pastille))
                g.FillEllipse(b, 1, Height / 2 - 5, 10, 10);
            Size taille = TextRenderer.MeasureText(g, Text ?? "", Theme.Police, new Size(int.MaxValue, Height), TextFormatFlags.NoPadding);
            TextRenderer.DrawText(g, Text ?? "", Theme.Police, new Rectangle(18, 0, Width - 18, Height), Theme.Texte,
                TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding | TextFormatFlags.EndEllipsis);
            if (!string.IsNullOrEmpty(Detail))
                TextRenderer.DrawText(g, Detail, Theme.Police, new Rectangle(18 + taille.Width + 8, 0, Width, Height), Theme.TexteDoux,
                    TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding | TextFormatFlags.EndEllipsis);
        }
    }
}
