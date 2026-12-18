using System;
using CalageMeubles.Commun;
using System.Drawing;
using System.Windows.Forms;

namespace CalageMeubles.Installateur
{
    /// <summary>
    /// Fenêtre de l'installateur, dans l'esprit de l'interface de SolidWorks :
    /// bandeau sombre à liseré rouge, colonne des étapes à gauche, groupes repliables du PropertyManager,
    /// boutons à coche verte et croix rouge.
    /// </summary>
    public class FenetreInstallation : Form
    {
        private const string Titre = "Colisage Express";

        private readonly bool _desinstallerAuDemarrage;
        private readonly Timer _surveillance = new Timer();
        private ListeEtapes _etapes;
        private LigneEtat _swVersion, _swOuvert, _addinEtat, _addinVersion;
        private TextBox _journal;
        private Label _statut;
        private BarreProgression _barre;
        private BoutonPM _installer, _desinstaller, _fermer;
        private bool _occupe;
        private bool? _solidWorksDetecte;

        public FenetreInstallation(bool desinstallerAuDemarrage)
        {
            _desinstallerAuDemarrage = desinstallerAuDemarrage;
            Text = "Installation — " + Titre;
            Font = Theme.Police;
            BackColor = Theme.Fond;
            FormBorderStyle = FormBorderStyle.FixedSingle;
            MaximizeBox = false;
            StartPosition = FormStartPosition.CenterScreen;
            ClientSize = new Size(720, 520);
            Icon = Icon.ExtractAssociatedIcon(Application.ExecutablePath);

            Construire();
            MettreAJourEtat();

            _surveillance.Interval = 1500;
            _surveillance.Tick += delegate { if (!_occupe) MettreAJourSolidWorks(); };
            _surveillance.Start();

            Shown += delegate
            {
                if (_desinstallerAuDemarrage)
                    Desinstaller();
            };
        }

        // ------------------------------------------------------------------ Construction

        private void Construire()
        {
            SuspendLayout();

            EnTete entete = new EnTete();
            entete.Titre = "Colisage Express";
            entete.SousTitre = "Add-in pour SolidWorks  ·  version " + Installation.Version;
            entete.Signature = "© 2026 LENDOMER Gabriel";

            _etapes = new ListeEtapes();
            _etapes.Definir("Installation", Installation.EtapesInstallation);

            Panel pied = ConstruirePied();
            Panel corps = ConstruireCorps();

            // Ordre d'ajout = ordre inverse d'ancrage : le bandeau occupe toute la largeur, puis le pied, puis la colonne.
            Controls.Add(corps);
            Controls.Add(_etapes);
            Controls.Add(pied);
            Controls.Add(entete);

            AcceptButton = _installer;
            CancelButton = _fermer;
            ResumeLayout(true);
        }

        private Panel ConstruireCorps()
        {
            Panel corps = new Panel();
            corps.Dock = DockStyle.Fill;
            corps.Padding = new Padding(16, 14, 16, 8);
            corps.BackColor = Theme.Fond;

            TableLayoutPanel t = new TableLayoutPanel();
            t.Dock = DockStyle.Fill;
            t.ColumnCount = 1;
            t.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
            for (int i = 0; i < 3; i++)
                t.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            t.RowStyles.Add(new RowStyle(SizeType.Percent, 100));

            // Emplacement
            GroupePM emplacement = new GroupePM("Emplacement d'installation", 50, true);
            emplacement.Anchor = AnchorStyles.Left | AnchorStyles.Right | AnchorStyles.Top;
            Label chemin = new Label();
            chemin.Text = Installation.Dossier;
            chemin.Font = Theme.PoliceGras;
            chemin.ForeColor = Theme.Texte;
            chemin.AutoSize = true;
            chemin.Dock = DockStyle.Top;
            Label note = new Label();
            note.Text = "Le dossier est créé si besoin. Vos profils enregistrés ne sont jamais modifiés.";
            note.Font = Theme.PolicePetite;
            note.ForeColor = Theme.TexteDoux;
            note.AutoSize = true;
            note.Dock = DockStyle.Top;
            note.Padding = new Padding(0, 4, 0, 0);
            emplacement.Contenu.Controls.Add(note);
            emplacement.Contenu.Controls.Add(chemin);
            t.Controls.Add(emplacement, 0, 0);

            // SolidWorks
            GroupePM solidworks = new GroupePM("SolidWorks", 54, true);
            solidworks.Anchor = AnchorStyles.Left | AnchorStyles.Right | AnchorStyles.Top;
            _swVersion = new LigneEtat();
            _swOuvert = new LigneEtat();
            solidworks.Contenu.Controls.Add(_swOuvert);
            solidworks.Contenu.Controls.Add(_swVersion);
            t.Controls.Add(solidworks, 0, 1);

            // Add-in
            GroupePM addin = new GroupePM("Add-in Colisage Express", 54, true);
            addin.Anchor = AnchorStyles.Left | AnchorStyles.Right | AnchorStyles.Top;
            _addinEtat = new LigneEtat();
            _addinVersion = new LigneEtat();
            addin.Contenu.Controls.Add(_addinVersion);
            addin.Contenu.Controls.Add(_addinEtat);
            t.Controls.Add(addin, 0, 2);

            // Détails
            GroupePM details = new GroupePM("Détails", 80, false);
            details.Dock = DockStyle.Fill;
            details.Margin = new Padding(0);
            details.Contenu.Padding = new Padding(8, 6, 4, 6);
            _journal = new TextBox();
            _journal.Dock = DockStyle.Fill;
            _journal.Multiline = true;
            _journal.ReadOnly = true;
            _journal.BorderStyle = BorderStyle.None;
            _journal.ScrollBars = ScrollBars.Vertical;
            _journal.BackColor = Theme.Blanc;
            _journal.ForeColor = Theme.Texte;
            _journal.Font = Theme.PoliceJournal;
            details.Contenu.Controls.Add(_journal);
            t.Controls.Add(details, 0, 3);

            corps.Controls.Add(t);
            return corps;
        }

        private Panel ConstruirePied()
        {
            Panel pied = new Panel();
            pied.Dock = DockStyle.Bottom;
            pied.Height = 64;
            pied.BackColor = Theme.Fond;
            pied.Paint += delegate(object s, PaintEventArgs e)
            {
                using (Pen p = new Pen(Theme.Bordure))
                    e.Graphics.DrawLine(p, 0, 0, pied.Width, 0);
            };

            FlowLayoutPanel boutons = new FlowLayoutPanel();
            boutons.Dock = DockStyle.Right;
            boutons.AutoSize = true;
            boutons.AutoSizeMode = AutoSizeMode.GrowAndShrink;
            boutons.FlowDirection = FlowDirection.RightToLeft;
            boutons.WrapContents = false;
            boutons.Padding = new Padding(0, 16, 16, 0);
            boutons.BackColor = Theme.Fond;

            _fermer = new BoutonPM("Fermer", (g, r) => Dessin.Croix(g, r, Theme.Rouge, 2.6f));
            _fermer.Click += delegate { Close(); };
            _desinstaller = new BoutonPM("Désinstaller", (g, r) => Dessin.Corbeille(g, r, Theme.TexteDoux));
            _desinstaller.Click += delegate { Desinstaller(); };
            _installer = new BoutonPM("Installer", (g, r) => Dessin.Coche(g, r, Theme.Vert, 2.8f));
            _installer.MettreEnAvant();
            _installer.Click += delegate { Installer(); };
            boutons.Controls.Add(_fermer);
            boutons.Controls.Add(_desinstaller);
            boutons.Controls.Add(_installer);

            Panel progression = new Panel();
            progression.Dock = DockStyle.Fill;
            progression.Padding = new Padding(16, 14, 16, 0);
            progression.BackColor = Theme.Fond;
            _statut = new Label();
            _statut.Dock = DockStyle.Top;
            _statut.Height = 20;
            _statut.ForeColor = Theme.TexteDoux;
            _statut.Text = "Prêt.";
            _barre = new BarreProgression();
            _barre.Dock = DockStyle.Top;
            progression.Controls.Add(_barre);
            progression.Controls.Add(_statut);

            pied.Controls.Add(progression);
            pied.Controls.Add(boutons);
            return pied;
        }

        // ------------------------------------------------------------------ État

        private void MettreAJourEtat()
        {
            MettreAJourSolidWorks();

            string installee = Installation.VersionInstallee;
            if (installee == null)
            {
                _addinEtat.Definir(Theme.BordureFoncee, "Non installé", null);
                _installer.Text = "Installer";
            }
            else
            {
                _addinEtat.Definir(Theme.Vert, "Installé", "version " + installee);
                _installer.Text = installee == Installation.Version ? "Réinstaller" : "Mettre à jour";
            }
            if (installee == null)
                _addinVersion.Definir(Theme.BordureFoncee, "Ce programme installe la version " + Installation.Version, null);
            else if (installee == Installation.Version)
                _addinVersion.Definir(Theme.BordureFoncee, "Déjà à jour", "— ce programme contient la même version");
            else
                _addinVersion.Definir(Theme.Orange, "Mise à jour disponible", "— " + installee + " → " + Installation.Version);
            _desinstaller.Enabled = installee != null && !_occupe;
        }

        private void MettreAJourSolidWorks()
        {
            if (!_solidWorksDetecte.HasValue)
            {
                string nom, version;
                _solidWorksDetecte = Installation.DetecterSolidWorks(out nom, out version);
                if (_solidWorksDetecte.Value)
                    _swVersion.Definir(Theme.Vert, nom + " détecté", "version " + version);
                else
                    _swVersion.Definir(Theme.Orange, "SolidWorks non détecté sur ce poste", "(l'add-in peut être installé quand même)");
            }

            if (Installation.SolidWorksOuvert)
                _swOuvert.Definir(Theme.Rouge, "SolidWorks est ouvert", "— fermez-le avant de continuer");
            else
                _swOuvert.Definir(Theme.Vert, "SolidWorks est fermé", "— prêt");
        }

        private void Journal(string ligne)
        {
            _journal.AppendText(ligne + Environment.NewLine);
            Application.DoEvents();
        }

        // ------------------------------------------------------------------ Actions

        private void Installer()
        {
            if (!AttendreFermetureSolidWorks())
                return;
            Executer(false);
        }

        private void Desinstaller()
        {
            if (MessageBox.Show(this, "Désinstaller l'add-in « Colisage Express » ?\n\nVos profils enregistrés sont conservés.",
                    Titre, MessageBoxButtons.YesNo, MessageBoxIcon.Question) != DialogResult.Yes)
                return;
            if (!AttendreFermetureSolidWorks())
                return;
            Executer(true);
        }

        private bool AttendreFermetureSolidWorks()
        {
            while (Installation.SolidWorksOuvert)
            {
                MettreAJourSolidWorks();
                if (MessageBox.Show(this, "SolidWorks est ouvert. Fermez-le, puis cliquez sur « Réessayer ».", Titre,
                        MessageBoxButtons.RetryCancel, MessageBoxIcon.Warning) != DialogResult.Retry)
                    return false;
            }
            MettreAJourSolidWorks();
            return true;
        }

        private void Executer(bool desinstaller)
        {
            string[] libelles = desinstaller ? Installation.EtapesDesinstallation : Installation.EtapesInstallation;
            string nom = desinstaller ? "Désinstallation" : "Installation";
            _etapes.Definir(nom, libelles);
            _journal.Clear();
            _barre.Couleur = Theme.Vert;
            _barre.Valeur = 0;
            _occupe = true;
            _installer.Enabled = _desinstaller.Enabled = _fermer.Enabled = false;
            UseWaitCursor = true;

            Action<int> surEtape = delegate(int i)
            {
                _etapes.Avancer(i);
                _barre.Valeur = (double)i / libelles.Length;
                _statut.Text = i < libelles.Length
                    ? string.Format("Étape {0} sur {1} : {2}…", i + 1, libelles.Length, libelles[i])
                    : nom + " terminée.";
                _statut.Refresh();
                Application.DoEvents();
            };

            try
            {
                Installation installation = new Installation(Journal, surEtape);
                if (desinstaller)
                    installation.Desinstaller();
                else
                    installation.Installer();
                surEtape(libelles.Length);
                UseWaitCursor = false;
                MessageBox.Show(this, desinstaller
                        ? "Désinstallation terminée."
                        : "Installation terminée.\n\nDémarrez SolidWorks : l'onglet « Colisage Express » apparaît dans le volet des tâches.\n"
                          + "Pour l'activer ou le désactiver : Outils > Compléments > Colisage Express.",
                    Titre, MessageBoxButtons.OK, MessageBoxIcon.Information);
            }
            catch (Exception ex)
            {
                _etapes.Echouer();
                _barre.Couleur = Theme.Rouge;
                _barre.Invalidate();
                bool prevue = ex is ErreurInstallation;
                Journal("ÉCHEC : " + (prevue ? ex.Message : ex.ToString()));
                _statut.Text = "Échec : " + ex.Message;
                UseWaitCursor = false;
                MessageBox.Show(this, prevue ? ex.Message : "Erreur inattendue : " + ex.Message, Titre, MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
            finally
            {
                UseWaitCursor = false;
                _occupe = false;
                _installer.Enabled = _fermer.Enabled = true;
                MettreAJourEtat();
            }
        }

        /// <summary>Aperçu d'une installation en cours (pour contrôler l'affichage, option /capture).</summary>
        internal void ApercuProgression()
        {
            _etapes.Definir("Installation", Installation.EtapesInstallation);
            _etapes.Avancer(2);
            _barre.Valeur = 0.5;
            _statut.Text = string.Format("Étape 3 sur {0} : {1}…", Installation.EtapesInstallation.Length, Installation.EtapesInstallation[2]);
            _journal.Text = "Vérifications…\r\nCopie des fichiers dans " + Installation.Dossier + " :\r\n  CalageMeubles.AddIn.dll\r\n"
                + "  CalageMeubles.Core.dll\r\n  SolidWorks.Interop.sldworks.dll\r\nEnregistrement de l'add-in dans SolidWorks…";
            _installer.Enabled = _desinstaller.Enabled = _fermer.Enabled = false;
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing)
                _surveillance.Dispose();
            base.Dispose(disposing);
        }
    }
}
