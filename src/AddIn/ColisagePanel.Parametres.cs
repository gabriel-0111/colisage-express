using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;
using System.Windows.Forms;
using CalageMeubles.Commun;
using CalageMeubles.Core;

namespace CalageMeubles.AddIn
{
    /// <summary>
    /// Bouton « Paramètres » : apparence du panneau (thème, taille du texte) et unités de saisie (longueurs, masses).
    /// Les valeurs restent en mm et en kg dans les profils et les calculs : seuls les champs du panneau sont convertis.
    /// </summary>
    public partial class ColisagePanel
    {
        /// <summary>Paramètres en cours (un seul panneau par session SolidWorks).</summary>
        private static ParametresAffichage _courant = new ParametresAffichage();
        private static HashSet<NumericUpDown> _champsLongueur = new HashSet<NumericUpDown>();
        private static HashSet<NumericUpDown> _champsMasse = new HashSet<NumericUpDown>();

        /// <summary>Paramètres en cours, tels que la fenêtre Paramètres les a enregistrés.</summary>
        public ParametresAffichage Parametres
        {
            get { return _courant.Copie(); }
        }

        /// <summary>Texte du rapport de l'onglet Résultats (aperçu et vérifications).</summary>
        public string TexteRapport
        {
            get { return _rapport.Text; }
        }

        /// <summary>Fenêtre « Paramètres » préremplie, sans l'ouvrir (aperçu).</summary>
        public Form CreerFenetreParametres()
        {
            return new FenetreParametres(_courant);
        }

        /// <summary>Valeur d'un champ en mm ou en kg (celle d'un champ sans unité telle quelle).</summary>
        private static double Lire(NumericUpDown n)
        {
            double v = (double)n.Value;
            if (_champsLongueur.Contains(n))
                return Unites.DepuisSaisie(v, _courant.Longueur);
            if (_champsMasse.Contains(n))
                return Unites.DepuisSaisie(v, _courant.Masse);
            return v;
        }

        private static double VersSaisieL(double mm)
        {
            return Unites.Arrondi(Unites.VersSaisie(mm, _courant.Longueur), Unites.Decimales(_courant.Longueur));
        }

        private static double VersSaisieM(double kg)
        {
            return Unites.Arrondi(Unites.VersSaisie(kg, _courant.Masse), Unites.Decimales(_courant.Masse));
        }

        /// <summary>Après la construction : champs de longueur et de masse dans l'unité choisie (bornes, décimales, pas).</summary>
        private void ConfigurerUnites()
        {
            _champsLongueur = new HashSet<NumericUpDown>
            {
                _longueur, _largeur, _hauteurPlateau, _hauteurMax, _debord, _hauteurMaxCdg, _decalageMaxCdg, _jeu,
                _cornAile, _cornEpaisseur, _cercLargeurFeuillard, _cercEpaisseur, _cercProfondeurLongueur, _cercProfondeurLargeur,
                _kitIntercalaire, _kitSachetLongueur, _kitSachetLargeur, _kitSachetEpaisseur, _kitJeu, _kitEpaisseurCarton, _kitPatte, _kitExtractionEpaisseur, _kitExtractionQuincaillerie,
                _kitMousseEpaisseur, _kitMousseChants, _kitFeuillardLargeur, _kitFeuillardEpaisseur, _kitCerclageRecouvrement, _kitCaleMin, _kitHauteurCouvercle
            };
            _champsMasse = new HashSet<NumericUpDown> { _poidsPalette, _chargeMax, _kitSachetPoids, _kitPoidsMax, _etiqPalette.Gerbage, _etiqKit.Gerbage };
            foreach (NumericUpDown n in _champsLongueur)
                Adapter(n, Unites.Facteur(_courant.Longueur), Unites.Decimales(_courant.Longueur));
            foreach (NumericUpDown n in _champsMasse)
                Adapter(n, Unites.Facteur(_courant.Masse), Unites.Decimales(_courant.Masse));
        }

        /// <summary>Bornes et pas d'un champ créé en mm (ou en kg), ramenés à une unité valant « facteur » mm (ou kg).</summary>
        private static void Adapter(NumericUpDown n, double facteur, int decimales)
        {
            if (Math.Abs(facteur - 1) < 1e-12)
                return;
            n.DecimalPlaces = decimales;
            n.Maximum = (decimal)Math.Ceiling((double)n.Maximum / facteur);
            n.Minimum = (decimal)((double)n.Minimum / facteur);
            n.Increment = (decimal)PasRond((double)n.Increment / facteur);
        }

        /// <summary>Pas de 1, 2 ou 5 fois une puissance de dix.</summary>
        private static double PasRond(double v)
        {
            if (v <= 0)
                return 1;
            double p = Math.Pow(10, Math.Floor(Math.Log10(v))), m = v / p;
            return (m < 1.5 ? 1 : m < 3.5 ? 2 : m < 7.5 ? 5 : 10) * p;
        }

        private void OuvrirParametres()
        {
            using (FenetreParametres f = new FenetreParametres(_courant))
            {
                if (f.ShowDialog(FindForm()) != DialogResult.OK)
                    return;
                ParametresAffichage p = f.Resultat;
                try
                {
                    p.Enregistrer(ParametresAffichage.FichierParDefaut);
                }
                catch (Exception ex)
                {
                    Avertir(Langue.T("Les paramètres s'appliquent, mais n'ont pas pu être enregistrés : ") + ex.Message);
                }
                AppliquerParametres(p);
                Statut(TypeMessage.Succes, string.Format(Langue.T("Paramètres appliqués : longueurs en {0}, masses en {1}."),
                    Unites.Symbole(p.Longueur), Unites.Symbole(p.Masse)));
            }
        }

        /// <summary>
        /// Applique de nouveaux paramètres : le panneau est reconstruit avec le thème et les unités choisis, et garde
        /// tout ce qui était saisi (converti dans les nouvelles unités), le profil choisi, les résultats et l'onglet ouvert.
        /// </summary>
        public void AppliquerParametres(ParametresAffichage nouveaux)
        {
            if (_grille.IsCurrentCellInEditMode && !_grille.EndEdit())
                _grille.CancelEdit();

            // Ce qui est saisi, en mm et en kg.
            ProfilColisage saisie = new ProfilColisage();
            saisie.Palette = LirePalette();
            saisie.JeuEmballage = Lire(_jeu);
            saisie.Cornieres = LireCornieres();
            saisie.Cerclage = LireCerclage();
            saisie.Filmage = LireFilmage();
            saisie.MiseEnPlan = LireMiseEnPlan();
            saisie.Kit = LireKit();
            saisie.Etiquettes = LireEtiquettes(_etiqPalette);
            saisie.Modeles = new List<ModeleMeuble>();
            string maxGlobal = _maxGlobal.Text, profil = _profil.Text;
            string[] colonnesL = { ColLongueur, ColLargeur, ColHauteur, ColCdg };
            List<Dictionary<string, object>> lignes = new List<Dictionary<string, object>>();
            foreach (DataGridViewRow ligne in _grille.Rows)
            {
                if (ligne.IsNewRow)
                    continue;
                Dictionary<string, object> cellules = new Dictionary<string, object>();
                foreach (DataGridViewColumn c in _grille.Columns)
                {
                    object v = ligne.Cells[c.Name].Value;
                    double nombre;
                    // Nombres avec unité : gardés en mm ou en kg ; un texte illisible reste tel quel.
                    if ((colonnesL.Contains(c.Name) || c.Name == ColPoids) && Saisie.LireNombre(Convert.ToString(v), out nombre))
                        v = c.Name == ColPoids ? Unites.DepuisSaisie(nombre, _courant.Masse) : Unites.DepuisSaisie(nombre, _courant.Longueur);
                    cellules[c.Name] = v;
                }
                lignes.Add(cellules);
            }
            ResultatColisage resultat = _resultat;
            DonneesColisage donnees = _donnees;
            int onglet = OngletActif;
            int menu = MenuActif;
            int ongletKit = OngletKitActif;

            _courant = nouveaux.Copie();
            Theme.Appliquer((int)_courant.Theme, _courant.Points);
            Langue.Courante = _courant.LangueInterface;
            ServiceSolidWorks.ConfigurationsActives = !_courant.SansConfigurations;

            SuspendLayout();
            _planPret = false;
            List<Control> anciens = Controls.Cast<Control>().ToList();
            Controls.Clear();
            foreach (Control c in anciens)
                c.Dispose();
            _messages.Clear();
            _aide.RemoveAll();
            Font = Theme.Police;
            Construire();
            ConfigurerUnites();
            AppliquerProfil(saisie);
            _maxGlobal.Text = maxGlobal;
            foreach (Dictionary<string, object> cellules in lignes)
            {
                DataGridViewRow ligne = _grille.Rows[_grille.Rows.Add()];
                foreach (KeyValuePair<string, object> c in cellules)
                {
                    object v = c.Value;
                    if (v is double)
                        v = Saisie.Nombre(c.Key == ColPoids ? VersSaisieM((double)v) : VersSaisieL((double)v));
                    ligne.Cells[c.Key].Value = v;
                }
            }
            RafraichirProfils(null);
            _profil.Text = profil;
            if (resultat != null)
            {
                _resultat = resultat;
                _donnees = donnees;
                AfficherResultats();
            }
            OngletActif = onglet;
            OngletKitActif = ongletKit;
            MenuActif = menu;
            ResumeLayout(true);
            // Les hauteurs mesurées pendant la construction (panneau encore étroit) sont recalculées à la largeur réelle.
            RelancerMiseEnPage(this);
            AjusterMessages();
        }

        private static void RelancerMiseEnPage(Control c)
        {
            foreach (Control enfant in c.Controls)
                RelancerMiseEnPage(enfant);
            c.PerformLayout();
        }
    }

    /// <summary>Fenêtre « Paramètres » : apparence et unités, dans le style du panneau.</summary>
    internal class FenetreParametres : Form
    {
        private readonly ComboBox _theme, _taille, _langue, _longueur, _masse, _configurations;

        public FenetreParametres(ParametresAffichage actuels)
        {
            StylePM.TexteGdi(this);
            Text = Langue.T("Paramètres — Colisage Express");
            FormBorderStyle = FormBorderStyle.FixedDialog;
            MaximizeBox = false;
            MinimizeBox = false;
            ShowInTaskbar = false;
            StartPosition = FormStartPosition.CenterParent;
            AutoSize = true;
            AutoSizeMode = AutoSizeMode.GrowAndShrink;
            BackColor = Theme.Fond;
            ForeColor = Theme.Texte;
            Font = Theme.Police;
            Padding = new Padding(10);

            TableLayoutPanel racine = new TableLayoutPanel();
            racine.ColumnCount = 1;
            racine.AutoSize = true;
            racine.AutoSizeMode = AutoSizeMode.GrowAndShrink;
            racine.Dock = DockStyle.Fill;

            _theme = Liste(new[] { Langue.T("Clair (gris, comme SolidWorks)"), Langue.T("Sombre"), Langue.T("Contraste élevé") }, (int)actuels.Theme);
            _taille = Liste(new[] { Langue.T("Normale"), Langue.T("Grande"), Langue.T("Très grande") }, (int)actuels.Taille);
            _langue = Liste(Enum.GetValues(typeof(LangueAffichage)).Cast<LangueAffichage>().Select(Langue.Nom).ToArray(), (int)actuels.LangueInterface);
            racine.Controls.Add(Groupe(Langue.T("Apparence"), new[] { Langue.T("Thème"), Langue.T("Taille du texte"), Langue.T("Langue") },
                new Control[] { _theme, _taille, _langue }));

            _longueur = Liste(Enum.GetValues(typeof(UniteLongueur)).Cast<UniteLongueur>().Select(Unites.Nom).ToArray(), (int)actuels.Longueur);
            _masse = Liste(Enum.GetValues(typeof(UniteMasse)).Cast<UniteMasse>().Select(Unites.Nom).ToArray(), (int)actuels.Masse);
            racine.Controls.Add(Groupe(Langue.T("Unités de saisie"), new[] { Langue.T("Longueurs"), Langue.T("Masses") }, new Control[] { _longueur, _masse }));

            _configurations = Liste(new[] { Langue.T("Oui (voir l'intérieur des colis)"), Langue.T("Non (génération plus rapide)") }, actuels.SansConfigurations ? 1 : 0);
            racine.Controls.Add(Groupe(Langue.T("Génération dans SolidWorks"), new[] { Langue.T("Configurations") }, new Control[] { _configurations }));

            Label note = new EtiquettePM();
            note.Text = Langue.T("Les valeurs déjà saisies sont converties. Les profils, les calculs, le rapport et la mise en plan ")
                + Langue.T("restent en mm et en kg ; l'épaisseur du film reste en µm.");
            note.MaximumSize = new Size(340, 0);
            note.AutoSize = true;
            note.ForeColor = Theme.TexteDoux;
            note.Font = Theme.PolicePetite;
            note.Margin = new Padding(3, 2, 3, 10);
            racine.Controls.Add(note);

            Label droits = new EtiquettePM();
            droits.Text = "Colisage Express " + CalageAddin.Version + " — " + Auteur.DroitsReserves;
            droits.MaximumSize = new Size(340, 0);
            droits.AutoSize = true;
            droits.ForeColor = Theme.TexteDoux;
            droits.Font = Theme.PolicePetite;
            droits.Margin = new Padding(3, 0, 3, 10);
            racine.Controls.Add(droits);

            FlowLayoutPanel boutons = new FlowLayoutPanel();
            boutons.FlowDirection = FlowDirection.RightToLeft;
            boutons.AutoSize = true;
            boutons.Dock = DockStyle.Fill;
            boutons.WrapContents = false;
            BoutonPM annuler = new BoutonPM(Langue.T("Annuler"), (g, r) => Dessin.Croix(g, r, Theme.Rouge, 2.2f));
            annuler.DialogResult = DialogResult.Cancel;
            annuler.MinimumSize = new Size(0, 30);
            BoutonPM ok = new BoutonPM("OK", (g, r) => Dessin.Coche(g, r, Theme.Vert, 2.6f));
            ok.MettreEnAvant();
            ok.DialogResult = DialogResult.OK;
            ok.MinimumSize = new Size(0, 30);
            ok.Margin = new Padding(6, 0, 0, 0);
            boutons.Controls.Add(annuler);
            boutons.Controls.Add(ok);
            racine.Controls.Add(boutons);
            Controls.Add(racine);
            StylePM.Champs(this);
            AcceptButton = ok;
            CancelButton = annuler;
        }

        public ParametresAffichage Resultat
        {
            get
            {
                ParametresAffichage p = new ParametresAffichage();
                p.Theme = (ThemeAffichage)Math.Max(0, _theme.SelectedIndex);
                p.Taille = (TailleTexte)Math.Max(0, _taille.SelectedIndex);
                p.Longueur = (UniteLongueur)Math.Max(0, _longueur.SelectedIndex);
                p.Masse = (UniteMasse)Math.Max(0, _masse.SelectedIndex);
                p.LangueInterface = (LangueAffichage)Math.Max(0, _langue.SelectedIndex);
                p.SansConfigurations = _configurations.SelectedIndex == 1;
                return p;
            }
        }

        private static ComboBox Liste(string[] choix, int selection)
        {
            ComboBox c = new ComboBox();
            c.DropDownStyle = ComboBoxStyle.DropDownList;
            c.Items.AddRange(choix);
            c.SelectedIndex = selection >= 0 && selection < choix.Length ? selection : 0;
            c.Width = 210;
            c.Font = Theme.Police;
            c.BackColor = Theme.Blanc;
            c.ForeColor = Theme.Texte;
            c.Margin = new Padding(3, 3, 3, 3);
            return c;
        }

        private static GroupePM Groupe(string titre, string[] libelles, Control[] champs)
        {
            GroupePM g = GroupePM.Auto(titre, false);
            g.Width = 360;
            g.Dock = DockStyle.Top;
            TableLayoutPanel t = new TableLayoutPanel();
            t.ColumnCount = 2;
            t.AutoSize = true;
            t.Dock = DockStyle.Top;
            t.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
            t.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
            for (int i = 0; i < libelles.Length; i++)
            {
                Label l = new EtiquettePM();
                l.Text = libelles[i];
                l.AutoSize = true;
                l.ForeColor = Theme.Texte;
                l.Anchor = AnchorStyles.Left;
                l.Margin = new Padding(3, 6, 10, 3);
                t.Controls.Add(l, 0, i);
                t.Controls.Add(champs[i], 1, i);
            }
            g.Contenu.Controls.Add(t);
            return g;
        }
    }
}
