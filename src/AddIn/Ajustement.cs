using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;
using System.Windows.Forms;

namespace CalageMeubles.AddIn
{
    /// <summary>
    /// Tailles qui suivent la largeur du volet : colonnes des tableaux étirées, hauteur des tableaux selon leurs lignes,
    /// aperçus et schémas proportionnels à leur largeur, listes déroulantes élargies.
    /// Dans un volet étroit, tout garde sa taille d'origine (le tableau défile alors horizontalement).
    /// </summary>
    internal static class Ajustement
    {
        /// <summary>Réglages d'un tableau : largeurs de base des colonnes et facteur d'étirement courant.</summary>
        private class EtatGrille
        {
            public bool SelonContenu;
            public Dictionary<DataGridViewColumn, int> Bases = new Dictionary<DataGridViewColumn, int>();
            public double Facteur = 1;
            public bool EnCours;
        }

        private static readonly Dictionary<DataGridView, EtatGrille> _grilles = new Dictionary<DataGridView, EtatGrille>();

        /// <summary>
        /// Les colonnes gardent au moins leur largeur de base (celle donnée à la création, ou celle du contenu si « selonContenu »)
        /// et se partagent la place en plus, proportionnellement, quand le tableau est plus large.
        /// Une colonne élargie à la main garde sa nouvelle largeur comme base.
        /// </summary>
        public static void Colonnes(DataGridView g, bool selonContenu)
        {
            EtatGrille etat = new EtatGrille { SelonContenu = selonContenu };
            _grilles[g] = etat;
            if (selonContenu)
                g.AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.None;
            else
                foreach (DataGridViewColumn c in g.Columns)
                    etat.Bases[c] = c.Width;
            EventHandler maj = delegate { Etirer(g); };
            g.Resize += maj;
            g.HandleCreated += maj;
            g.VisibleChanged += maj;
            g.RowsAdded += delegate { Etirer(g); };
            g.RowsRemoved += delegate { Etirer(g); };
            g.CellValueChanged += delegate { if (etat.SelonContenu) Etirer(g); };
            g.ColumnWidthChanged += (s, e) =>
            {
                if (!etat.EnCours && !etat.SelonContenu)
                    etat.Bases[e.Column] = Math.Max(e.Column.MinimumWidth, (int)Math.Round(e.Column.Width / etat.Facteur));
            };
            g.Disposed += delegate { _grilles.Remove(g); };
        }

        /// <summary>Largeur utile du tableau, sans en-têtes de lignes ni barre de défilement verticale.</summary>
        private static int Disponible(DataGridView g)
        {
            // Zone d'affichage des cellules : bordures et barre de défilement verticale déjà retirées.
            int l = g.DisplayRectangle.Width - 2;
            if (g.RowHeadersVisible)
                l -= g.RowHeadersWidth;
            return l;
        }

        public static void Etirer(DataGridView g)
        {
            EtatGrille etat;
            if (!_grilles.TryGetValue(g, out etat) || etat.EnCours || g.ClientSize.Width <= 0 || !g.IsHandleCreated)
                return;
            List<DataGridViewColumn> colonnes = g.Columns.Cast<DataGridViewColumn>().Where(c => c.Visible).OrderBy(c => c.DisplayIndex).ToList();
            if (colonnes.Count == 0)
                return;
            etat.EnCours = true;
            try
            {
                List<int> bases = colonnes.Select(c => etat.SelonContenu
                    ? Math.Max(c.MinimumWidth, c.GetPreferredWidth(DataGridViewAutoSizeColumnMode.AllCells, true))
                    : (etat.Bases.ContainsKey(c) ? etat.Bases[c] : c.Width)).ToList();
                int somme = bases.Sum(), dispo = Disponible(g);
                double f = dispo > somme ? (double)dispo / somme : 1;
                for (int i = 0; i < colonnes.Count; i++)
                {
                    DataGridViewColumn c = colonnes[i];
                    // Plus large : la dernière colonne remplit exactement le reste (pas de barre de défilement pour un pixel).
                    bool remplit = f > 1 && i == colonnes.Count - 1;
                    DataGridViewAutoSizeColumnMode mode = remplit ? DataGridViewAutoSizeColumnMode.Fill : DataGridViewAutoSizeColumnMode.None;
                    if (c.AutoSizeMode != mode)
                        c.AutoSizeMode = mode;
                    if (remplit)
                        continue;
                    int l = Math.Max(c.MinimumWidth, (int)Math.Floor(bases[i] * f));
                    if (c.Width != l)
                        c.Width = l;
                }
                etat.Facteur = f;
            }
            finally
            {
                etat.EnCours = false;
            }
        }

        /// <summary>Hauteur du tableau selon son nombre de lignes, entre « min » et « max » lignes visibles.</summary>
        public static void HauteurSelonLignes(DataGridView g, int min, int max)
        {
            Action maj = () =>
            {
                int lignes = Math.Max(min, Math.Min(max, g.Rows.Count));
                int barre = g.Controls.OfType<HScrollBar>().Any(b => b.Visible) ? SystemInformation.HorizontalScrollBarHeight : 0;
                int h = g.ColumnHeadersHeight + lignes * g.RowTemplate.Height + barre + 3;
                if (g.Height != h)
                    g.Height = h;
            };
            g.RowsAdded += delegate { maj(); };
            g.RowsRemoved += delegate { maj(); };
            g.ColumnHeadersHeightChanged += delegate { maj(); };
            g.Resize += delegate { maj(); };
            g.HandleCreated += delegate { maj(); };
        }

        /// <summary>
        /// Hauteur proportionnelle à la largeur (largeur × ratio), entre min et max px. Sans effet si le contrôle remplit
        /// une fenêtre à lui seul (aperçu agrandi) : c'est alors la fenêtre qui décide.
        /// </summary>
        public static void Hauteur(Control c, double ratio, int min, int max)
        {
            c.Resize += delegate
            {
                if (c.Parent == null || c.Parent is Form || c.Width <= 0)
                    return;
                int h = Math.Max(min, Math.Min(max, (int)Math.Round(c.Width * ratio)));
                if (c.Height != h)
                    c.Height = h;
            };
        }

        /// <summary>
        /// Listes déroulantes d'un formulaire : elles suivent la largeur de leur colonne, sans descendre sous leur largeur
        /// d'origine ni dépasser « max » px (une liste trop longue se lit mal).
        /// </summary>
        public static void Champs(Control racine, int max)
        {
            foreach (Control c in racine.Controls)
            {
                ComboBox liste = c as ComboBox;
                if (liste != null && racine is TableLayoutPanel && (liste.Anchor & AnchorStyles.Right) == 0 && liste.Dock == DockStyle.None)
                    Elargir((TableLayoutPanel)racine, liste, max);
                Champs(c, max);
            }
        }

        /// <summary>
        /// La liste reste ancrée à gauche (ancrée des deux côtés, la ligne du tableau ne compte plus sa hauteur et la ligne
        /// suivante la recouvre) ; sa largeur suit celle de sa colonne quand le tableau change de taille.
        /// </summary>
        private static void Elargir(TableLayoutPanel t, ComboBox liste, int max)
        {
            int origine = liste.Width;
            bool enCours = false;
            EventHandler maj = delegate
            {
                if (enCours || !t.IsHandleCreated)
                    return;
                int col = t.GetColumn(liste);
                int[] largeurs = t.GetColumnWidths();
                if (col < 0 || col >= largeurs.Length)
                    return;
                int l = Math.Max(origine, Math.Min(Math.Max(origine, max), largeurs[col] - liste.Margin.Horizontal));
                if (liste.Width == l)
                    return;
                enCours = true;
                try
                {
                    liste.Width = l;
                }
                finally
                {
                    enCours = false;
                }
            };
            t.SizeChanged += maj;
            t.HandleCreated += maj;
            t.VisibleChanged += maj;
        }
    }
}
