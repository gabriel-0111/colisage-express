using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Windows.Forms;
using CalageMeubles.Commun;
using CalageMeubles.Core;

namespace CalageMeubles.AddIn
{
    /// <summary>
    /// Espace « Colisage carton » : meubles en kit (démontés). Fenêtre Panneaux : empilage optimisé des panneaux,
    /// intercalaires en carton, sachet de quincaillerie. Fenêtre Carton : l'emballage autour des panneaux.
    /// Le calcul est refait à chaque modification.
    /// </summary>
    public partial class ColisagePanel
    {
        public const int OngletKitPanneaux = 0, OngletKitMousse = 1, OngletKitCarton = 2, OngletKitCerclage = 3, OngletKitMiseEnPlan = 4, OngletKitEtiquettes = 5, OngletKitExport = 6;
        private const int EffacerKitPanneaux = 100, EffacerKitCarton = 101, EffacerKitMousse = 102, EffacerKitCerclage = 103, EffacerKitMiseEnPlan = 104, EffacerKitEtiquettes = 105, EffacerKitExport = 106;
        private const string KNom = "KitNom", KLongueur = "KitLongueur", KLargeur = "KitLargeur", KEpaisseur = "KitEpaisseur",
            KQuantite = "KitQuantite", KPoids = "KitPoids";

        private BarreOnglets _barreKit;
        private Control[] _pagesKit;
        private TextBox _kitNom;
        private DataGridView _kitGrille;
        private Label _kitMessage, _kitResume, _kitResumeCarton;
        private NumericUpDown _kitIntercalaire, _kitGrammageIntercalaire, _kitSachetLongueur, _kitSachetLargeur, _kitSachetEpaisseur, _kitSachetPoids,
            _kitJeu, _kitEpaisseurCarton, _kitGrammageCarton, _kitPatte, _kitPoidsMax, _kitExtractionEpaisseur, _kitExtractionQuincaillerie;
        private CheckBox _kitDessusDessous, _kitSachet, _kitExtractionSachet, _kitCales, _kitSachetTraversant, _kitIntercalaires;
        private NumericUpDown _kitCalesDensite, _kitCaleMin, _kitHauteurCouvercle;
        private Label _kitDescriptionStyle;
        private TextBox _kitDossierPieces;
        private Label _kitExtraction;
        private ComboBox _kitStyle, _kitCannelure;
        private SchemaPileKit _kitPile, _kitPileCarton;
        private SchemaCouchesKit _kitCouches;
        private SchemaPatronCarton _kitPatron;
        private TextBox _kitRapport;
        private bool _kitChargement;
        private ResultatKit _kitResultat;
        /// <summary>Kit réparti en cartons (un seul s'il n'est pas trop lourd) ; _kitResultat est le calcul du carton affiché.</summary>
        private ResultatPartage _kitPartage;
        private KitSpec _kitSpecCarton;
        private int _kitCarton;
        private ComboBox _kitChoixCarton;
        private FlowLayoutPanel _kitBandeauCartons;
        private Label _kitTexteCartons;
        private CheckBox _kitPartager, _kitTousCartons;
        private NumericUpDown _kitEspacement;
        private ComboBox _kitDisposition;

        /// <summary>Le carton affiché : ses panneaux et les réglages du kit (tout le kit s'il tient dans un seul carton).</summary>
        private KitSpec KitCarton()
        {
            return _kitSpecCarton ?? LireKit();
        }

        /// <summary>Carton affiché quand le kit est partagé (0 = carton 1).</summary>
        public int CartonKitAffiche
        {
            get { return _kitCarton; }
            set
            {
                if (_kitChoixCarton != null && value >= 0 && value < _kitChoixCarton.Items.Count)
                    _kitChoixCarton.SelectedIndex = value;
            }
        }

        /// <summary>Fenêtre affichée dans l'espace Colisage carton (Panneaux ou Carton).</summary>
        public int OngletKitActif
        {
            get { return _barreKit.Selection; }
            set
            {
                MenuActif = MenuCarton;
                _barreKit.Selection = value;
                AfficherPageKit();
            }
        }

        /// <summary>Texte du rapport du carton (aperçu et vérifications).</summary>
        public string TexteRapportKit
        {
            get { return _kitRapport.Text; }
        }

        private Control ConstruireEspaceCarton()
        {
            TableLayoutPanel racine = Colonne1();
            racine.AutoSize = false;
            racine.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            racine.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            racine.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            racine.RowStyles.Add(new RowStyle(SizeType.Percent, 100));

            FlowLayoutPanel actions = Flux();
            actions.Padding = new Padding(6, 6, 6, 2);
            actions.BackColor = Theme.Fond;
            // Quatre boutons : ils passent à la ligne quand le panneau est étroit.
            actions.WrapContents = true;
            BoutonPM calculer = Bouton(Langue.T("Calculer le carton"), (g, r) => Dessin.Coche(g, r, Theme.Vert, 2.6f), CalculerKitEtInformer,
                Langue.T("Optimise l'empilage des panneaux et calcule le carton (le calcul se refait aussi à chaque modification)."));
            calculer.MettreEnAvant();
            calculer.Margin = new Padding(0, 0, 6, 4);
            actions.Controls.Add(calculer);
            BoutonPM genererKit = Bouton(Langue.T("Générer"), Dessin.IconeAssemblage, GenererAssemblageKit,
                Langue.T("Crée l'assemblage SolidWorks du colis : panneaux, intercalaires, mousse, sachet, cales, carton et cerclage, ")
                + Langue.T("chaque pièce à sa place."));
            genererKit.Margin = new Padding(0, 0, 6, 4);
            actions.Controls.Add(genererKit);
            BoutonPM versPalette = Bouton(Langue.T("Vers la palette"), Dessin.IconePalette, EnvoyerVersPalette,
                Langue.T("Envoie le carton calculé dans le tableau de Colisage palette, comme un modèle de colis : cotes extérieures ")
                + Langue.T("(feuillard compris), poids total et centre de gravité. Un modèle de même nom est mis à jour."));
            versPalette.Margin = new Padding(0, 0, 6, 4);
            actions.Controls.Add(versPalette);
            BoutonPM parametres = Bouton(Langue.T("Paramètres"), Dessin.IconeParametres, OuvrirParametres,
                Langue.T("Apparence du panneau (thème, taille du texte) et unités de saisie (mm, cm, m ou pouces ; kg ou livres)."));
            parametres.Margin = new Padding(0);
            actions.Controls.Add(parametres);
            racine.Controls.Add(actions, 0, 0);

            // Kit trop lourd, partagé : choix du carton affiché (schémas, rapport, génération, mise en plan).
            _kitBandeauCartons = Flux();
            _kitBandeauCartons.Padding = new Padding(6, 0, 6, 4);
            _kitBandeauCartons.BackColor = Theme.Fond;
            _kitBandeauCartons.WrapContents = true;
            Label choix = Etiquette(Langue.T("Carton affiché :"));
            choix.Margin = new Padding(0, 6, 6, 0);
            _kitBandeauCartons.Controls.Add(choix);
            _kitChoixCarton = new ComboBox();
            _kitChoixCarton.DropDownStyle = ComboBoxStyle.DropDownList;
            _kitChoixCarton.Width = 330;
            _kitChoixCarton.Font = Theme.Police;
            _kitChoixCarton.Margin = new Padding(0, 2, 6, 0);
            _kitChoixCarton.SelectedIndexChanged += delegate
            {
                if (_kitChoixCarton.SelectedIndex >= 0 && _kitChoixCarton.SelectedIndex != _kitCarton)
                {
                    _kitCarton = _kitChoixCarton.SelectedIndex;
                    AfficherKit();
                }
            };
            _kitBandeauCartons.Controls.Add(_kitChoixCarton);
            _kitTexteCartons = Etiquette("");
            _kitTexteCartons.ForeColor = Theme.Orange;
            _kitTexteCartons.Margin = new Padding(0, 6, 0, 0);
            _kitBandeauCartons.Controls.Add(_kitTexteCartons);
            _kitBandeauCartons.Visible = false;
            racine.Controls.Add(_kitBandeauCartons, 0, 1);

            _barreKit = new BarreOnglets(new[] { Langue.T("Panneaux"), Langue.T("Mousse"), Langue.T("Carton"), Langue.T("Cerclage"), Langue.T("Mise en plan"), Langue.T("Étiquettes"), Langue.T("Export") },
                new Action<Graphics, RectangleF>[] { IconePanneaux, IconeMousse, Dessin.IconeColis, Dessin.IconeCerclage, Dessin.IconeMiseEnPlan, Dessin.IconeEtiquette, Dessin.IconeTableur });
            _barreKit.Dock = DockStyle.Fill;
            _barreKit.SelectionChangee += delegate { AfficherPageKit(); };
            racine.Controls.Add(_barreKit, 0, 2);

            Panel hote = new Panel();
            hote.Dock = DockStyle.Fill;
            hote.BackColor = Theme.FondContenu;
            hote.Padding = new Padding(6, 8, 6, 4);
            hote.Margin = new Padding(0);
            _pagesKit = new[] { ConstruirePageKitPanneaux(), ConstruirePageKitMousse(), ConstruirePageKitCarton(), ConstruirePageKitCerclage(), ConstruirePageKitMiseEnPlan(), ConstruirePageEtiquettesKit(), ConstruirePageExportKit() };
            foreach (Control page in _pagesKit)
            {
                page.Dock = DockStyle.Fill;
                page.Visible = false;
                hote.Controls.Add(page);
            }
            racine.Controls.Add(hote, 0, 3);
            AfficherPageKit();
            return racine;
        }

        private void AfficherPageKit()
        {
            for (int i = 0; i < _pagesKit.Length; i++)
                _pagesKit[i].Visible = i == _barreKit.Selection;
        }

        private static void IconePanneaux(Graphics g, RectangleF r)
        {
            g.SmoothingMode = System.Drawing.Drawing2D.SmoothingMode.AntiAlias;
            for (int i = 0; i < 3; i++)
            {
                RectangleF p = new RectangleF(r.X + 1 + i * 1.5f, r.Bottom - 4 - i * 4.5f, r.Width - 5, 3.2f);
                using (Brush b = new SolidBrush(i == 1 ? CouleursKit.Intercalaire : CouleursKit.Panneau))
                    g.FillRectangle(b, p);
                using (Pen t = new Pen(CouleursKit.Assombrir(CouleursKit.Panneau, 0.5)))
                    g.DrawRectangle(t, p.X, p.Y, p.Width, p.Height);
            }
        }

        // ------------------------------------------------------------------ Fenêtre Panneaux

        private Control ConstruirePageKitPanneaux()
        {
            TableLayoutPanel col;
            Panel page = PageDefilante(out col);
            Ajouter(col, BoutonEffacer(Langue.T("Panneaux"), EffacerKitPanneaux));
            Ajouter(col, ConstruireExtractionKit());

            // Meuble et tableau des panneaux.
            TableLayoutPanel meuble = Colonne1();
            TableLayoutPanel f = Formulaire();
            _kitNom = Texte();
            _kitNom.TextChanged += delegate { RecalculerKit(); };
            Ligne(f, Langue.T("Meuble"), _kitNom, Langue.T("Nom du meuble en kit (facultatif), repris dans le rapport."));
            Ajouter(meuble, f);
            ConstruireGrilleKit();
            Ajouter(meuble, _kitGrille);
            FlowLayoutPanel boutons = Flux();
            boutons.Padding = new Padding(0, 4, 0, 0);
            BoutonPM ajouter = Bouton(Langue.T("Ajouter"), Dessin.IconeAjouter, delegate { AjouterPanneau(new PanneauKit { Nom = "", Longueur = 0, Largeur = 0, Epaisseur = 18, Quantite = 1 }); },
                Langue.T("Ajoute une ligne : un panneau à saisir."));
            ajouter.Margin = new Padding(0, 0, 6, 0);
            boutons.Controls.Add(ajouter);
            boutons.Controls.Add(Bouton(Langue.T("Supprimer"), (g, r) => Dessin.Corbeille(g, r, Theme.TexteDoux), SupprimerPanneaux,
                Langue.T("Supprime la ligne de la cellule sélectionnée.")));
            Ajouter(meuble, boutons);
            Ajouter(col, Groupe(Langue.T("Panneaux du meuble"), meuble,
                Langue.T("Un panneau par ligne, avec sa quantité. Les panneaux sont posés à plat, les plus grands en bas.")));

            // Intercalaires.
            _kitIntercalaires = Case(Langue.T("Mettre des intercalaires en carton"),
                Langue.T("Décoché : aucun intercalaire entre les couches (la mousse, si elle est cochée, reste). L'épaisseur et le grammage saisis sont gardés."));
            _kitIntercalaires.Name = "KitIntercalaires";
            TableLayoutPanel fi = Formulaire();
            _kitIntercalaire = Nombre(50);
            _kitIntercalaire.Increment = 1;
            Ligne(fi, Langue.T("Épaisseur (mm)"), _kitIntercalaire, Langue.T("Épaisseur du morceau de carton posé entre deux couches de panneaux (souvent 2 à 5 mm)."));
            _kitGrammageIntercalaire = Nombre(5);
            _kitGrammageIntercalaire.DecimalPlaces = 2;
            _kitGrammageIntercalaire.Increment = 0.05m;
            Ligne(fi, Langue.T("Grammage (kg/m²)"), _kitGrammageIntercalaire, Langue.T("Poids d'un mètre carré d'intercalaire, pour le poids du colis."));
            TableLayoutPanel inter = Colonne1();
            Ajouter(inter, _kitIntercalaires);
            Ajouter(inter, fi);
            _kitDessusDessous = Case(Langue.T("Aussi au fond du carton et sur le dessus"), Langue.T("Ajoute un intercalaire sous la première couche et un sur la dernière."));
            Ajouter(inter, _kitDessusDessous);
            Ajouter(col, Groupe(Langue.T("Intercalaires en carton"), inter, Langue.T("Un morceau de carton de la taille de la pile sépare chaque couche de panneaux.")));

            // Sachet de quincaillerie.
            TableLayoutPanel sachet = Colonne1();
            _kitSachet = Case(Langue.T("Sachet de quincaillerie dans le carton"), Langue.T("Vis, chevilles, charnières… L'add-in le loge dans une zone libre d'une couche assez épaisse, ou de plusieurs couches superposées, sinon sur la pile."));
            Ajouter(sachet, _kitSachet);
            TableLayoutPanel fs = Formulaire();
            _kitSachetLongueur = Nombre(2000);
            Ligne(fs, Langue.T("Longueur (mm)"), _kitSachetLongueur, null);
            _kitSachetLargeur = Nombre(2000);
            Ligne(fs, Langue.T("Largeur (mm)"), _kitSachetLargeur, null);
            _kitSachetEpaisseur = Nombre(500);
            _kitSachetEpaisseur.Increment = 5;
            Ligne(fs, Langue.T("Épaisseur (mm)"), _kitSachetEpaisseur, Langue.T("Épaisseur du sachet rempli, posé à plat."));
            _kitSachetPoids = Nombre(100);
            _kitSachetPoids.DecimalPlaces = 2;
            _kitSachetPoids.Increment = 0.1m;
            Ligne(fs, Langue.T("Poids (kg)"), _kitSachetPoids, null);
            Ajouter(sachet, fs);
            _kitSachetTraversant = Case(Langue.T("Le sachet peut traverser plusieurs couches de panneaux"),
                Langue.T("Sachet plus épais qu'une couche : il est logé dans un vide libre de plusieurs couches superposées, au milieu des panneaux, ")
                + Langue.T("et l'intercalaire et la mousse sont découpés à sa place. Sinon, il est posé sur la pile."));
            _kitSachetTraversant.Name = "KitSachetTraversant";
            Ajouter(sachet, _kitSachetTraversant);
            _kitCales = Case(Langue.T("Caler le sachet avec des cales en polystyrène"),
                Langue.T("Remplit de polystyrène le vide autour du sachet (et au-dessus s'il est moins épais que sa couche) pour qu'il ne bouge pas. Sur la pile, un cadre de cales l'entoure jusqu'aux bords."));
            _kitCales.Name = "KitCales";
            Ajouter(sachet, _kitCales);
            TableLayoutPanel fc = Formulaire();
            fc.Margin = new Padding(16, 0, 0, 0);
            _kitCalesDensite = Nombre(200);
            _kitCalesDensite.DecimalPlaces = 0;
            _kitCalesDensite.Increment = 5;
            Ligne(fc, Langue.T("Masse volumique (kg/m³)"), _kitCalesDensite, Langue.T("Polystyrène expansé : 15 à 30 kg/m³ (20 kg/m³ courant)."));
            _kitCaleMin = Nombre(500);
            _kitCaleMin.Increment = 5;
            Ligne(fc, Langue.T("Vide minimal à caler (mm)"), _kitCaleMin, Langue.T("Un vide plus étroit autour du sachet ne reçoit pas de cale."));
            Ajouter(sachet, fc);
            Ajouter(col, Groupe(Langue.T("Sachet de quincaillerie"), sachet));

            // Résultat de l'optimisation.
            TableLayoutPanel resultat = Colonne1();
            _kitMessage = Message();
            Ajouter(resultat, _kitMessage);
            _kitResume = Etiquette("");
            _kitResume.Margin = new Padding(3, 0, 3, 6);
            _messages.Add(_kitResume);
            Ajouter(resultat, _kitResume);
            _kitPile = new SchemaPileKit();
            _kitPile.Dock = DockStyle.Fill;
            Ajouter(resultat, _kitPile);
            _kitCouches = new SchemaCouchesKit();
            _kitCouches.Dock = DockStyle.Fill;
            Ajouter(resultat, _kitCouches);
            Ajouter(col, Groupe(Langue.T("Empilage optimisé"), resultat,
                Langue.T("Vue de dessus de chaque couche, avant en bas : numéros dans l'ordre de pose, Q = sachet, PS = cale en polystyrène, hachures = zones à caler.")));

            foreach (NumericUpDown n in new[] { _kitIntercalaire, _kitGrammageIntercalaire, _kitSachetLongueur, _kitSachetLargeur, _kitSachetEpaisseur, _kitSachetPoids,
                _kitCalesDensite, _kitCaleMin })
                n.ValueChanged += delegate { RecalculerKit(); };
            _kitDessusDessous.CheckedChanged += delegate { RecalculerKit(); };
            _kitSachetTraversant.CheckedChanged += delegate { RecalculerKit(); };
            _kitIntercalaires.CheckedChanged += delegate
            {
                ActiverIntercalaires();
                RecalculerKit();
            };
            _kitSachet.CheckedChanged += delegate
            {
                ActiverSachet();
                RecalculerKit();
            };
            _kitCales.CheckedChanged += delegate
            {
                ActiverSachet();
                RecalculerKit();
            };
            return page;
        }

        // ------------------------------------------------------------------ Extraction depuis SolidWorks

        private Control ConstruireExtractionKit()
        {
            TableLayoutPanel ext = Colonne1();
            BoutonPM extraire = Bouton(Langue.T("Extraire les panneaux de l'assemblage actif"), Dessin.IconeImporter, ExtrairePanneauxKit,
                Langue.T("Lit toutes les pièces de l'assemblage ouvert dans SolidWorks (ou les corps d'une pièce multicorps) et remplit le tableau des panneaux."));
            extraire.MettreEnAvant();
            extraire.Margin = new Padding(0, 0, 0, 6);
            FlowLayoutPanel ligneBouton = Flux();
            ligneBouton.Controls.Add(extraire);
            Ajouter(ext, ligneBouton);

            TableLayoutPanel f = Formulaire();
            _kitExtractionEpaisseur = Nombre(500);
            _kitExtractionEpaisseur.Increment = 5;
            Ligne(f, Langue.T("Épaisseur max d'un panneau (mm)"), _kitExtractionEpaisseur,
                Langue.T("Une pièce plus épaisse (pied massif, caisson monté…) n'est pas mise dans les couches : elle est signalée à part."));
            _kitExtractionQuincaillerie = Nombre(1000);
            _kitExtractionQuincaillerie.Increment = 10;
            Ligne(f, Langue.T("Quincaillerie jusqu'à (mm)"), _kitExtractionQuincaillerie,
                Langue.T("Une pièce dont la plus grande cote ne dépasse pas cette valeur va dans le sachet (vis, tourillons, charnières, poignées). Les pièces Toolbox y vont toujours. 0 = seulement la Toolbox."));
            Ajouter(ext, f);
            _kitExtractionSachet = Case(Langue.T("Mettre le poids de la quincaillerie trouvée dans le sachet"),
                Langue.T("Le poids du sachet devient celui des pièces de quincaillerie de l'assemblage (si leur matériau est défini)."));
            Ajouter(ext, _kitExtractionSachet);
            _kitExtraction = Message();
            Ajouter(ext, _kitExtraction);
            return Groupe(Langue.T("Extraire d'un assemblage SolidWorks"), ext,
                Langue.T("Ouvrez le meuble monté dans SolidWorks : chaque pièce devient un panneau, les pièces identiques sont regroupées, la quincaillerie part dans le sachet."));
        }

        private void ExtrairePanneauxKit()
        {
            if (_solidWorks == null)
            {
                Informer(Langue.T("L'extraction des panneaux n'est disponible que dans SolidWorks."));
                return;
            }
            string document, remarque, erreur;
            List<PieceExtraite> pieces;
            Cursor ancien = Cursor.Current;
            Cursor.Current = Cursors.WaitCursor;
            bool ok;
            try
            {
                ok = _solidWorks.LirePiecesKit(out document, out pieces, out remarque, out erreur);
            }
            finally
            {
                Cursor.Current = ancien;
            }
            if (!ok)
            {
                Avertir(erreur);
                return;
            }

            bool remplacer = true;
            if (LireKit().Panneaux.Count > 0)
            {
                DialogResult choix = MessageBox.Show(this,
                    Langue.T("Le tableau contient déjà des panneaux.\n\nOui : les remplacer par ceux de l'assemblage.\nNon : ajouter ceux de l'assemblage à la suite."),
                    Titre, MessageBoxButtons.YesNoCancel, MessageBoxIcon.Question);
                if (choix == DialogResult.Cancel)
                    return;
                remplacer = choix == DialogResult.Yes;
            }
            ImporterPiecesKit(document, pieces, remarque, remplacer);
        }

        /// <summary>Remplit le tableau avec les pièces lues (aussi utilisé par l'aperçu sans SolidWorks).</summary>
        public void ImporterPiecesKit(string document, IList<PieceExtraite> pieces, string remarque, bool remplacer)
        {
            KitSpec k = LireKit();
            ResultatExtraction r = ExtractionKit.Classer(pieces, k.ExtractionEpaisseurMax, k.ExtractionQuincaillerieMax);
            _kitChargement = true;
            try
            {
                if (remplacer)
                {
                    if (_kitGrille.IsCurrentCellInEditMode)
                        _kitGrille.CancelEdit();
                    _kitGrille.Rows.Clear();
                }
                foreach (PanneauKit p in r.Panneaux)
                    AjouterPanneau(p);
                if (remplacer || Saisie.EstVide(_kitNom.Text))
                    _kitNom.Text = document ?? "";
                if (k.ExtractionSachet && r.NombreQuincaillerie > 0)
                {
                    _kitSachet.Checked = true;
                    if (r.MasseQuincaillerie > 0)
                        Valeur(_kitSachetPoids, Math.Round(r.MasseQuincaillerie, 2));
                }
                ActiverSachet();
            }
            finally
            {
                _kitChargement = false;
            }

            string texte = ExtractionKit.Resume(document, r);
            if (!string.IsNullOrEmpty(remarque))
                texte += "\n" + remarque;
            AfficherMessage(_kitExtraction, texte);
            _kitExtraction.ForeColor = r.NombreAutres > 0 || r.Panneaux.Any(p => p.Poids <= 0) ? Theme.Orange : Theme.Texte;
            RecalculerKit();
            if (r.Panneaux.Count == 0)
                Statut(TypeMessage.Avertissement, Langue.T("Aucun panneau trouvé : vérifiez l'épaisseur max et le seuil de quincaillerie."));
            else
                Statut(TypeMessage.Succes, string.Format(Langue.T("{0} panneau(x) extrait(s) de « {1} » en {2} ligne(s)."), r.NombrePanneaux, document, r.Panneaux.Count));
        }

        private void ConstruireGrilleKit()
        {
            _kitGrille = new DataGridView();
            _kitGrille.Dock = DockStyle.Fill;
            _kitGrille.AllowUserToAddRows = false;
            _kitGrille.AllowUserToDeleteRows = true;
            _kitGrille.AllowUserToResizeRows = false;
            _kitGrille.RowHeadersWidth = 24;
            _kitGrille.SelectionMode = DataGridViewSelectionMode.CellSelect;
            _kitGrille.EditMode = DataGridViewEditMode.EditOnKeystrokeOrF2;
            _kitGrille.ColumnHeadersHeightSizeMode = DataGridViewColumnHeadersHeightSizeMode.AutoSize;
            _kitGrille.Height = 170;
            _kitGrille.Margin = new Padding(0, 4, 0, 0);
            StylePM.Grille(_kitGrille);
            ColonneKit(KNom, Langue.T("Panneau"), 110, Langue.T("Nom du panneau : côté, dessus, étagère, porte, dos…"));
            ColonneKit(KQuantite, Langue.T("Quantité"), 58, Langue.T("Nombre de panneaux identiques."));
            ColonneKit(KLongueur, Langue.T("Long. (mm)"), 58, Langue.T("Longueur du panneau."));
            ColonneKit(KLargeur, Langue.T("Larg. (mm)"), 58, Langue.T("Largeur du panneau."));
            ColonneKit(KEpaisseur, Langue.T("Ép. (mm)"), 52, Langue.T("Épaisseur du panneau."));
            ColonneKit(KPoids, Langue.T("Poids (kg)"), 58, Langue.T("Poids d'un panneau. 0 = inconnu."));
            _kitGrille.Columns[KNom].Frozen = true;
            _kitGrille.CellValueChanged += delegate { RecalculerKit(); };
            _kitGrille.RowsRemoved += delegate { RecalculerKit(); };
            _kitGrille.CellEndEdit += delegate { RecalculerKit(); };
            Ajustement.Colonnes(_kitGrille, false);
            Ajustement.HauteurSelonLignes(_kitGrille, 5, 14);
        }

        private void ColonneKit(string nom, string titre, int largeur, string aide)
        {
            DataGridViewTextBoxColumn c = new DataGridViewTextBoxColumn();
            c.Name = nom;
            c.HeaderText = Unites.Libelle(titre, _courant.Longueur, _courant.Masse);
            c.Width = largeur;
            c.ToolTipText = aide;
            c.SortMode = DataGridViewColumnSortMode.NotSortable;
            if (nom != KNom)
                c.DefaultCellStyle.Alignment = DataGridViewContentAlignment.MiddleRight;
            _kitGrille.Columns.Add(c);
        }

        private void AjouterPanneau(PanneauKit p)
        {
            DataGridViewRow ligne = _kitGrille.Rows[_kitGrille.Rows.Add()];
            bool avant = _kitChargement;
            _kitChargement = true;
            ligne.Cells[KNom].Value = p.Nom ?? "";
            ligne.Cells[KQuantite].Value = p.Quantite.ToString(System.Globalization.CultureInfo.InvariantCulture);
            ligne.Cells[KLongueur].Value = p.Longueur > 0 ? Saisie.Nombre(VersSaisieL(p.Longueur)) : "";
            ligne.Cells[KLargeur].Value = p.Largeur > 0 ? Saisie.Nombre(VersSaisieL(p.Largeur)) : "";
            ligne.Cells[KEpaisseur].Value = p.Epaisseur > 0 ? Saisie.Nombre(VersSaisieL(p.Epaisseur)) : "";
            ligne.Cells[KPoids].Value = Saisie.Nombre(VersSaisieM(p.Poids));
            _kitChargement = avant;
            RecalculerKit();
        }

        /// <summary>Épaisseur, grammage et « dessus/dessous » actifs seulement avec les intercalaires.</summary>
        private void ActiverIntercalaires()
        {
            bool actif = _kitIntercalaires.Checked;
            _kitIntercalaire.Enabled = actif;
            _kitGrammageIntercalaire.Enabled = actif;
            _kitDessusDessous.Enabled = actif;
        }

        /// <summary>Champs du sachet actifs si le sachet est coché ; ceux des cales si les cales le sont aussi.</summary>
        private void ActiverSachet()
        {
            foreach (NumericUpDown n in new[] { _kitSachetLongueur, _kitSachetLargeur, _kitSachetEpaisseur, _kitSachetPoids })
                n.Enabled = _kitSachet.Checked;
            _kitCales.Enabled = _kitSachet.Checked;
            _kitSachetTraversant.Enabled = _kitSachet.Checked;
            _kitCalesDensite.Enabled = _kitSachet.Checked && _kitCales.Checked;
            _kitCaleMin.Enabled = _kitCalesDensite.Enabled;
        }

        private void SupprimerPanneaux()
        {
            List<int> lignes = _kitGrille.SelectedCells.Cast<DataGridViewCell>().Select(c => c.RowIndex).Distinct().OrderByDescending(i => i).ToList();
            if (lignes.Count == 0 && _kitGrille.CurrentCell != null)
                lignes.Add(_kitGrille.CurrentCell.RowIndex);
            if (lignes.Count == 0)
            {
                Statut(TypeMessage.Avertissement, Langue.T("Sélectionnez une cellule de la ligne à supprimer."));
                return;
            }
            foreach (int i in lignes)
                if (i >= 0 && i < _kitGrille.Rows.Count)
                    _kitGrille.Rows.RemoveAt(i);
        }

        // ------------------------------------------------------------------ Fenêtre Carton

        private Control ConstruirePageKitCarton()
        {
            TableLayoutPanel col;
            Panel page = PageDefilante(out col);
            Ajouter(col, BoutonEffacer(Langue.T("Carton"), EffacerKitCarton));

            TableLayoutPanel f = Formulaire();
            _kitCannelure = new ComboBox();
            _kitCannelure.DropDownStyle = ComboBoxStyle.DropDownList;
            _kitCannelure.Items.AddRange(new object[]
            {
                Langue.T("Simple cannelure B (3 mm)"), Langue.T("Simple cannelure C (4 mm)"), Langue.T("Double cannelure BC (7 mm)"), Langue.T("Personnalisé")
            });
            _kitCannelure.Width = 200;
            _kitCannelure.Anchor = AnchorStyles.Left;
            _kitCannelure.Font = Theme.Police;
            Ligne(f, Langue.T("Carton ondulé"), _kitCannelure, Langue.T("Choisit l'épaisseur et le grammage courants ; « Personnalisé » garde vos valeurs."));
            _kitEpaisseurCarton = Nombre(30);
            _kitEpaisseurCarton.Increment = 1;
            Ligne(f, Langue.T("Épaisseur (mm)"), _kitEpaisseurCarton, Langue.T("Épaisseur du carton ondulé."));
            _kitGrammageCarton = Nombre(5);
            _kitGrammageCarton.DecimalPlaces = 2;
            _kitGrammageCarton.Increment = 0.05m;
            Ligne(f, Langue.T("Grammage (kg/m²)"), _kitGrammageCarton, Langue.T("Poids d'un mètre carré de carton, pour le poids du colis."));
            _kitStyle = new ComboBox();
            _kitStyle.DropDownStyle = ComboBoxStyle.DropDownList;
            // Dans l'ordre de l'énumération StyleCarton.
            _kitStyle.Items.AddRange(new object[]
            {
                TexteKit.NomStyle(StyleCarton.CaisseAmericaine), TexteKit.NomStyle(StyleCarton.RabatsRecouvrants),
                TexteKit.NomStyle(StyleCarton.Couvercle), TexteKit.NomStyle(StyleCarton.Livre)
            });
            _kitStyle.Width = 220;
            _kitStyle.DropDownWidth = 330;
            _kitStyle.Anchor = AnchorStyles.Left;
            _kitStyle.Font = Theme.Police;
            Ligne(f, Langue.T("Style d'emballage"), _kitStyle,
                Langue.T("Caisse américaine : carton classique, les rabats se rejoignent au milieu.\n")
                + Langue.T("Rabats recouvrants : carton classique plus solide, les rabats couvrent toute la largeur.\n")
                + Langue.T("Boîte à couvercle : un fond et un couvercle, on l'ouvre comme une boîte.\n")
                + Langue.T("Portefeuille : une feuille pliée autour des panneaux, on l'ouvre comme un livre."));

            _kitHauteurCouvercle = Nombre(5000);
            _kitHauteurCouvercle.Increment = 10;
            Ligne(f, Langue.T("Hauteur du couvercle (mm)"), _kitHauteurCouvercle,
                Langue.T("Boîte à couvercle : hauteur des côtés du couvercle. 0 = couvercle intégral, qui descend jusqu'en bas du fond."));
            Ajouter(col, Groupe(Langue.T("Carton"), f));

            TableLayoutPanel fd = Formulaire();
            _kitJeu = Nombre(200);
            _kitJeu.Increment = 1;
            Ligne(fd, Langue.T("Jeu par côté (mm)"), _kitJeu, Langue.T("Espace entre la pile de panneaux et l'intérieur du carton, de chaque côté et en hauteur."));
            _kitPatte = Nombre(200);
            _kitPatte.Increment = 5;
            Ligne(fd, Langue.T("Patte de collage (mm)"), _kitPatte, Langue.T("Languette collée ou agrafée qui ferme le tube du carton."));
            _kitPoidsMax = Nombre(1000);
            _kitPoidsMax.Increment = 1;
            Ligne(fd, Langue.T("Poids max d'un carton (kg)"), _kitPoidsMax, Langue.T("Poids total d'un carton : panneaux, intercalaires, mousse, sachet, cales, carton et cerclage. 0 = pas de limite."));
            _kitPartager = Case(Langue.T("Faire un deuxième carton (ou plus) si le poids maximum est dépassé"),
                Langue.T("Les panneaux sont répartis dans plusieurs cartons, chacun sous le poids maximum : les plus lourds d'abord, le sachet dans le carton 1. ")
                + Langue.T("Choisissez le carton affiché en haut du menu."));
            _kitPartager.CheckedChanged += delegate { RecalculerKit(); };
            TableLayoutPanel dimensions = Colonne1();
            Ajouter(dimensions, fd);
            Ajouter(dimensions, _kitPartager);
            Ajouter(col, Groupe(Langue.T("Dimensions"), dimensions));

            TableLayoutPanel apercu = Colonne1();
            // Comment s'ouvre le style choisi, au-dessus des schémas.
            _kitDescriptionStyle = Etiquette("");
            _kitDescriptionStyle.Margin = new Padding(3, 0, 3, 4);
            _messages.Add(_kitDescriptionStyle);
            Ajouter(apercu, _kitDescriptionStyle);
            _kitResumeCarton = Etiquette("");
            _kitResumeCarton.Margin = new Padding(3, 0, 3, 6);
            _messages.Add(_kitResumeCarton);
            Ajouter(apercu, _kitResumeCarton);
            _kitPileCarton = new SchemaPileKit();
            _kitPileCarton.AvecCarton = true;
            _kitPileCarton.Dock = DockStyle.Fill;
            Ajouter(apercu, _kitPileCarton);
            _kitPatron = new SchemaPatronCarton();
            _kitPatron.Dock = DockStyle.Fill;
            Ajouter(apercu, _kitPatron);
            Ajouter(col, Groupe(Langue.T("Emballage"), apercu, Langue.T("Le carton autour des panneaux (cotes extérieures), puis son patron à plat, plis en pointillé.")));

            TableLayoutPanel generation = Colonne1();
            BoutonPM generer = Bouton(Langue.T("Générer l'assemblage"), Dessin.IconeAssemblage, GenererAssemblageKit,
                Langue.T("Crée l'assemblage SolidWorks du colis, comme pour la palette : chaque pièce est créée en volume puis placée."));
            generer.MettreEnAvant();
            generer.Margin = new Padding(3, 4, 0, 6);
            FlowLayoutPanel ligneGenerer = Flux();
            ligneGenerer.Controls.Add(generer);
            Ajouter(generation, ligneGenerer);
            _kitDossierPieces = Texte();
            Ajouter(generation, LigneFichier(_kitDossierPieces, ChoisirDossierPiecesKit, Langue.T("Choisir le dossier des pièces du colis")));
            _kitTousCartons = Case(Langue.T("Kit en plusieurs cartons : tous dans le même assemblage"),
                Langue.T("Décoché : seulement le carton affiché en haut du menu."));
            Ajouter(generation, _kitTousCartons);
            TableLayoutPanel fa = Formulaire();
            _kitEspacement = Nombre(10000);
            _kitEspacement.Increment = 50;
            Ligne(fa, Langue.T("Espacement entre les cartons (mm)"), _kitEspacement, Langue.T("Vide laissé entre deux cartons voisins dans l'assemblage (feuillards compris). 0 = cartons collés."));
            _kitDisposition = new ComboBox();
            _kitDisposition.DropDownStyle = ComboBoxStyle.DropDownList;
            _kitDisposition.Items.AddRange(new object[]
            {
                AssemblageKit.NomDisposition(DispositionCartons.CoteACote), AssemblageKit.NomDisposition(DispositionCartons.BoutABout), AssemblageKit.NomDisposition(DispositionCartons.Empiles)
            });
            _kitDisposition.SelectedIndex = 0;
            _kitDisposition.Width = 220;
            _kitDisposition.Anchor = AnchorStyles.Left;
            _kitDisposition.Font = Theme.Police;
            Ligne(fa, Langue.T("Disposition des cartons"), _kitDisposition, Langue.T("Côte à côte : chaque carton derrière le précédent. Bout à bout : vers la droite. Empilés : les uns sur les autres."));
            Ajouter(generation, fa);
            _kitTousCartons.CheckedChanged += delegate { ActiverAssemblageCartons(); };
            Ajouter(col, Groupe(Langue.T("Assemblage SolidWorks"), generation,
                Langue.T("Une pièce par sorte de pièce (« Panneau Côté 1800x500x18.SLDPRT », « Carton FEFCO 0201 … ») dans ce dossier ; une pièce de même nom est réutilisée. Le carton est transparent.")));

            _kitRapport = new TextBox();
            _kitRapport.Multiline = true;
            _kitRapport.ReadOnly = true;
            _kitRapport.ScrollBars = ScrollBars.Vertical;
            _kitRapport.Font = new Font("Consolas", Theme.Police.Size);
            _kitRapport.Height = 260;
            _kitRapport.Dock = DockStyle.Fill;
            _kitRapport.BackColor = Theme.Blanc;
            _kitRapport.ForeColor = Theme.Texte;
            Ajouter(col, Groupe(Langue.T("Rapport détaillé"), _kitRapport));

            foreach (NumericUpDown n in new[] { _kitJeu, _kitPatte, _kitPoidsMax, _kitHauteurCouvercle })
                n.ValueChanged += delegate { RecalculerKit(); };
            _kitEpaisseurCarton.ValueChanged += delegate { SynchroniserCannelure(); RecalculerKit(); };
            _kitGrammageCarton.ValueChanged += delegate { SynchroniserCannelure(); RecalculerKit(); };
            _kitStyle.SelectedIndexChanged += delegate { SynchroniserStyle(); RecalculerKit(); };
            _kitCannelure.SelectedIndexChanged += delegate
            {
                if (_kitChargement || _kitCannelure.SelectedIndex < 0 || _kitCannelure.SelectedIndex >= Cannelures.Length)
                    return;
                bool avant = _kitChargement;
                _kitChargement = true;
                Valeur(_kitEpaisseurCarton, Cannelures[_kitCannelure.SelectedIndex][0]);
                _kitGrammageCarton.Value = (decimal)Cannelures[_kitCannelure.SelectedIndex][1];
                _kitChargement = avant;
                RecalculerKit();
            };
            return page;
        }

        /// <summary>Cartons courants : épaisseur (mm) et grammage (kg/m²).</summary>
        private static readonly double[][] Cannelures = { new[] { 3.0, 0.45 }, new[] { 4.0, 0.55 }, new[] { 7.0, 0.95 } };

        private void SynchroniserCannelure()
        {
            if (_kitChargement)
                return;
            double ep = Lire(_kitEpaisseurCarton), gr = (double)_kitGrammageCarton.Value;
            int i = Array.FindIndex(Cannelures, c => Math.Abs(c[0] - ep) < 0.01 && Math.Abs(c[1] - gr) < 0.001);
            bool avant = _kitChargement;
            _kitChargement = true;
            _kitCannelure.SelectedIndex = i >= 0 ? i : Cannelures.Length;
            _kitChargement = avant;
        }

        // ------------------------------------------------------------------ Lecture, application, calcul

        private KitSpec LireKit()
        {
            KitSpec k = new KitSpec();
            k.Nom = _kitNom.Text.Trim();
            foreach (DataGridViewRow ligne in _kitGrille.Rows)
            {
                if (ligne.IsNewRow)
                    continue;
                string nom = Convert.ToString(ligne.Cells[KNom].Value);
                double l, w, t, poids;
                int q;
                bool vide = Saisie.EstVide(nom) && Saisie.EstVide(Convert.ToString(ligne.Cells[KLongueur].Value))
                    && Saisie.EstVide(Convert.ToString(ligne.Cells[KLargeur].Value));
                if (vide)
                    continue;
                PanneauKit p = new PanneauKit();
                p.Nom = (nom ?? "").Trim();
                p.Longueur = Saisie.LireNombre(Convert.ToString(ligne.Cells[KLongueur].Value), out l) ? Unites.DepuisSaisie(l, _courant.Longueur) : 0;
                p.Largeur = Saisie.LireNombre(Convert.ToString(ligne.Cells[KLargeur].Value), out w) ? Unites.DepuisSaisie(w, _courant.Longueur) : 0;
                p.Epaisseur = Saisie.LireNombre(Convert.ToString(ligne.Cells[KEpaisseur].Value), out t) ? Unites.DepuisSaisie(t, _courant.Longueur) : 0;
                p.Poids = Saisie.LireNombre(Convert.ToString(ligne.Cells[KPoids].Value), out poids) ? Unites.DepuisSaisie(poids, _courant.Masse) : 0;
                p.Quantite = Saisie.LireEntier(Convert.ToString(ligne.Cells[KQuantite].Value), out q) ? q : (Saisie.EstVide(Convert.ToString(ligne.Cells[KQuantite].Value)) ? 1 : -1);
                k.Panneaux.Add(p);
            }
            k.EpaisseurIntercalaire = Lire(_kitIntercalaire);
            k.GrammageIntercalaire = (double)_kitGrammageIntercalaire.Value;
            k.IntercalairesDessusDessous = _kitDessusDessous.Checked;
            k.Intercalaires = _kitIntercalaires.Checked;
            k.Sachet = _kitSachet.Checked;
            k.SachetPlusieursCouches = _kitSachetTraversant.Checked;
            k.SachetLongueur = Lire(_kitSachetLongueur);
            k.SachetLargeur = Lire(_kitSachetLargeur);
            k.SachetEpaisseur = Lire(_kitSachetEpaisseur);
            k.SachetPoids = Lire(_kitSachetPoids);
            k.CalesSachet = _kitCales.Checked;
            k.CalesDensite = (double)_kitCalesDensite.Value;
            k.CaleMin = Lire(_kitCaleMin);
            k.JeuCarton = Lire(_kitJeu);
            k.EpaisseurCarton = Lire(_kitEpaisseurCarton);
            k.GrammageCarton = (double)_kitGrammageCarton.Value;
            k.Style = (StyleCarton)Math.Max(0, _kitStyle.SelectedIndex);
            k.HauteurCouvercle = Lire(_kitHauteurCouvercle);
            k.DossierPieces = _kitDossierPieces == null || Saisie.EstVide(_kitDossierPieces.Text) ? null : _kitDossierPieces.Text.Trim();
            k.PatteCollage = Lire(_kitPatte);
            k.PoidsMax = Lire(_kitPoidsMax);
            k.PartagerCartons = _kitPartager.Checked;
            k.AssemblerTousLesCartons = _kitTousCartons.Checked;
            k.EspacementCartons = Lire(_kitEspacement);
            k.Disposition = (DispositionCartons)Math.Max(0, _kitDisposition.SelectedIndex);
            k.ExtractionEpaisseurMax = Lire(_kitExtractionEpaisseur);
            k.ExtractionQuincaillerieMax = Lire(_kitExtractionQuincaillerie);
            k.ExtractionSachet = _kitExtractionSachet.Checked;
            LireKitProtection(k);
            k.MiseEnPlan = LireMiseEnPlanKit();
            k.Etiquettes = _etiqKit != null && _etiqKit.Bilingue != null ? LireEtiquettes(_etiqKit) : new EtiquettesSpec();
            return k;
        }

        private void AppliquerKit(KitSpec k)
        {
            k = k ?? new KitSpec();
            _kitChargement = true;
            try
            {
                _kitNom.Text = k.Nom ?? "";
                if (_kitGrille.IsCurrentCellInEditMode)
                    _kitGrille.CancelEdit();
                _kitGrille.Rows.Clear();
                if (k.Panneaux != null)
                    foreach (PanneauKit p in k.Panneaux)
                        if (p != null)
                            AjouterPanneau(p);
                AppliquerKitPanneauxReglages(k);
                AppliquerKitMousse(k);
                AppliquerKitCarton(k);
                AppliquerKitCerclage(k.Cerclage);
                AppliquerMiseEnPlanKit(k.MiseEnPlan);
                AppliquerEtiquettes(_etiqKit, k.Etiquettes);
            }
            finally
            {
                _kitChargement = false;
            }
            RecalculerKit();
        }

        private void AppliquerKitPanneauxReglages(KitSpec k)
        {
            Valeur(_kitIntercalaire, k.EpaisseurIntercalaire);
            _kitGrammageIntercalaire.Value = Borne(_kitGrammageIntercalaire, k.GrammageIntercalaire);
            _kitDessusDessous.Checked = k.IntercalairesDessusDessous;
            _kitIntercalaires.Checked = k.Intercalaires;
            ActiverIntercalaires();
            _kitSachet.Checked = k.Sachet;
            _kitSachetTraversant.Checked = k.SachetPlusieursCouches;
            Valeur(_kitSachetLongueur, k.SachetLongueur);
            Valeur(_kitSachetLargeur, k.SachetLargeur);
            Valeur(_kitSachetEpaisseur, k.SachetEpaisseur);
            Valeur(_kitSachetPoids, k.SachetPoids);
            _kitCales.Checked = k.CalesSachet;
            _kitCalesDensite.Value = Borne(_kitCalesDensite, k.CalesDensite);
            Valeur(_kitCaleMin, k.CaleMin);
            ActiverSachet();
            Valeur(_kitExtractionEpaisseur, k.ExtractionEpaisseurMax);
            Valeur(_kitExtractionQuincaillerie, k.ExtractionQuincaillerieMax);
            _kitExtractionSachet.Checked = k.ExtractionSachet;
        }

        private void AppliquerKitCarton(KitSpec k)
        {
            bool avant = _kitChargement;
            _kitChargement = true;
            Valeur(_kitJeu, k.JeuCarton);
            Valeur(_kitEpaisseurCarton, k.EpaisseurCarton);
            _kitGrammageCarton.Value = Borne(_kitGrammageCarton, k.GrammageCarton);
            int style = (int)k.Style;
            _kitStyle.SelectedIndex = style >= 0 && style < _kitStyle.Items.Count ? style : 0;
            Valeur(_kitHauteurCouvercle, k.HauteurCouvercle);
            _kitDossierPieces.Text = string.IsNullOrWhiteSpace(k.DossierPieces) ? DossierPiecesKitParDefaut : k.DossierPieces;
            SynchroniserStyle();
            Valeur(_kitPatte, k.PatteCollage);
            Valeur(_kitPoidsMax, k.PoidsMax);
            _kitPartager.Checked = k.PartagerCartons;
            _kitTousCartons.Checked = k.AssemblerTousLesCartons;
            Valeur(_kitEspacement, k.EspacementCartons);
            int disposition = (int)k.Disposition;
            _kitDisposition.SelectedIndex = disposition >= 0 && disposition < _kitDisposition.Items.Count ? disposition : 0;
            ActiverAssemblageCartons();
            _kitChargement = false;
            SynchroniserCannelure();
            _kitChargement = avant;
        }

        public static string DossierPiecesKitParDefaut
        {
            get { return Path.Combine(System.Environment.GetFolderPath(System.Environment.SpecialFolder.MyDocuments), "CalageMeubles", Langue.T("Colis en kit")); }
        }

        private void ChoisirDossierPiecesKit()
        {
            string choisi = ChoisirDossier(Langue.T("Dossier où enregistrer les pièces du colis en kit"), _kitDossierPieces.Text, DossierPiecesKitParDefaut);
            if (choisi != null)
                _kitDossierPieces.Text = choisi;
        }

        /// <summary>Envoi vers Colisage palette (CalageMeubles.Apercu.exe --capture).</summary>
        public void EnvoyerKitVersPalette()
        {
            EnvoyerVersPalette();
        }

        /// <summary>Le carton calculé devient un modèle de colis du tableau de Colisage palette (mis à jour s'il y est déjà).</summary>
        private void EnvoyerVersPalette()
        {
            RecalculerKit();
            if (_kitResultat == null || !_kitResultat.Valide)
            {
                Avertir(Langue.T("Envoi impossible"), _kitResultat == null ? new List<string> { Langue.T("Ajoutez au moins un panneau dans le tableau de l'onglet Panneaux.") } : _kitResultat.Erreurs);
                return;
            }
            if (_kitPartage == null || !_kitPartage.Valide)
            {
                Avertir(Langue.T("Envoi impossible"), _kitPartage.Cartons.SelectMany(c => c.Resultat.Erreurs).Distinct().ToList());
                return;
            }
            _grille.EndEdit();
            DataGridViewRow premiere = null;
            ModeleMeuble m = null;
            bool remplace = false;
            foreach (CartonDuKit c in _kitPartage.Cartons)
            {
                m = TransfertKit.EnModele(c.Spec, c.Resultat);
                bool r;
                DataGridViewRow l = EnvoyerModele(m, out r);
                remplace |= r;
                if (premiere == null)
                    premiere = l;
            }
            OngletActif = OngletColisage;
            _grille.CurrentCell = premiere.Cells[ColQuantite];
            if (_kitPartage.Partage)
            {
                Statut(TypeMessage.Succes, string.Format(Langue.Culture,
                    Langue.T("{0} cartons envoyés dans Colisage palette (un modèle par carton, {1:0.0} kg en tout). Saisissez les quantités, puis Calculer."),
                    _kitPartage.Nombre, _kitPartage.PoidsTotal));
                return;
            }
            Statut(TypeMessage.Succes, string.Format(Langue.Culture,
                remplace ? Langue.T("« {0} » mis à jour dans Colisage palette : {1} × {2} × {3} mm, {4:0.0} kg. Saisissez la quantité, puis Calculer.")
                         : Langue.T("« {0} » ajouté dans Colisage palette : {1} × {2} × {3} mm, {4:0.0} kg. Saisissez la quantité, puis Calculer."),
                m.Nom, CouleursKit.Nb(m.Longueur), CouleursKit.Nb(m.Largeur), CouleursKit.Nb(m.Hauteur), m.Poids));
        }

        /// <summary>Met à jour la ligne de même nom du tableau de Colisage palette, sinon ajoute le modèle.</summary>
        private DataGridViewRow EnvoyerModele(ModeleMeuble m, out bool remplace)
        {
            DataGridViewRow ligne = _grille.Rows.Cast<DataGridViewRow>().FirstOrDefault(l => !l.IsNewRow
                && string.Equals(Convert.ToString(l.Cells[ColNom].Value ?? "").Trim(), m.Nom, StringComparison.CurrentCultureIgnoreCase));
            remplace = ligne != null;
            if (remplace)
            {
                // Quantité, maximum par palette, gerbage et options déjà saisis sont gardés.
                ligne.Cells[ColLongueur].Value = Saisie.Nombre(VersSaisieL(m.Longueur));
                ligne.Cells[ColLargeur].Value = Saisie.Nombre(VersSaisieL(m.Largeur));
                ligne.Cells[ColHauteur].Value = Saisie.Nombre(VersSaisieL(m.Hauteur));
                ligne.Cells[ColPoids].Value = Saisie.Nombre(VersSaisieM(m.Poids));
                ligne.Cells[ColCdg].Value = m.HauteurCdg.HasValue ? Saisie.Nombre(VersSaisieL(m.HauteurCdg.Value)) : "";
            }
            else
            {
                AjouterLigne(m);
                ligne = _grille.Rows[_grille.Rows.Count - 1];
            }
            return ligne;
        }

        /// <summary>Assemblage SolidWorks du colis en kit, comme « Générer » pour la palette.</summary>
        private void GenererAssemblageKit()
        {
            if (_solidWorks == null)
            {
                Informer(Langue.T("La génération de l'assemblage n'est disponible que dans SolidWorks."));
                return;
            }
            RecalculerKit();
            if (_kitResultat == null || !_kitResultat.Valide)
            {
                Avertir(Langue.T("Génération impossible"), _kitResultat == null ? new List<string> { Langue.T("Ajoutez au moins un panneau dans le tableau de l'onglet Panneaux.") } : _kitResultat.Erreurs);
                return;
            }
            KitSpec k = LireKit();
            List<CartonDuKit> cartons = CartonsAGenerer(k);
            int nombre = AssemblageKit.NombreComposants(PiecesAGenerer(k, cartons));
            if (nombre > SeuilConfirmation && MessageBox.Show(this,
                    string.Format(Langue.T("Le colis compte {0} pièces à insérer : cela peut prendre un moment. Continuer ?"), nombre),
                    Langue.T(Titre), MessageBoxButtons.YesNo, MessageBoxIcon.Question) != DialogResult.Yes)
                return;
            string dossier = string.IsNullOrWhiteSpace(k.DossierPieces) ? DossierPiecesKitParDefaut : k.DossierPieces;
            Statut(string.Format(Langue.T("Génération de l'assemblage du colis ({0} pièces)…"), nombre));
            Refresh();
            string message;
            bool ok = _solidWorks.GenererAssemblageKit(k, cartons, dossier, out message);
            Statut(ok ? TypeMessage.Succes : TypeMessage.Avertissement, ok ? Langue.T("Assemblage du colis généré dans SolidWorks.") : Langue.T("Génération interrompue : ") + message);
            if (ok)
                Informer(message);
            else
                Avertir(message);
        }

        private void ActiverAssemblageCartons()
        {
            _kitEspacement.Enabled = _kitTousCartons.Checked;
            _kitDisposition.Enabled = _kitTousCartons.Checked;
        }

        /// <summary>Cartons à mettre dans l'assemblage : tous (kit partagé, case cochée) ou seulement le carton affiché.</summary>
        private List<CartonDuKit> CartonsAGenerer(KitSpec k)
        {
            if (_kitPartage != null && _kitPartage.Partage && k.AssemblerTousLesCartons)
                return _kitPartage.Cartons.ToList();
            return new List<CartonDuKit> { new CartonDuKit { Numero = _kitCarton + 1, Spec = KitCarton(), Resultat = _kitResultat } };
        }

        private static List<PieceKit> PiecesAGenerer(KitSpec k, List<CartonDuKit> cartons)
        {
            List<DossierKit> dossiers = cartons.Select(c => PreparationKit.Pour(c.Spec, c.Resultat, null)).ToList();
            return dossiers.Count == 1 ? AssemblageKit.Pieces(dossiers[0]) : AssemblageKit.Pieces(dossiers, k.EspacementCartons, k.Disposition);
        }

        /// <summary>Pièces et poses de l'assemblage qui serait généré (aperçu sans SolidWorks, tests de l'interface).</summary>
        public List<PieceKit> PiecesAssemblageKit()
        {
            RecalculerKit();
            if (_kitResultat == null || !_kitResultat.Valide)
                return new List<PieceKit>();
            KitSpec k = LireKit();
            return PiecesAGenerer(k, CartonsAGenerer(k));
        }

        /// <summary>Champs propres au style choisi : patte de collage (caisses), hauteur du couvercle (boîte) ; phrase d'explication.</summary>
        private void SynchroniserStyle()
        {
            if (_kitStyle == null || _kitHauteurCouvercle == null)
                return;
            StyleCarton s = (StyleCarton)Math.Max(0, _kitStyle.SelectedIndex);
            _kitPatte.Enabled = s == StyleCarton.CaisseAmericaine || s == StyleCarton.RabatsRecouvrants;
            _kitHauteurCouvercle.Enabled = s == StyleCarton.Couvercle;
            _kitDescriptionStyle.Text = TexteKit.DescriptionStyle(s);
        }

        private static decimal Borne(NumericUpDown n, double v)
        {
            decimal d = (decimal)Math.Round(v, n.DecimalPlaces);
            return Math.Max(n.Minimum, Math.Min(n.Maximum, d));
        }

        private void RecalculerKit()
        {
            if (_kitChargement || _kitGrille == null || _kitRapport == null)
                return;
            KitSpec kit = LireKit();
            _kitPartage = PartageKit.Calculer(kit);
            // Liste des cartons : le choix est gardé tant que le carton existe.
            if (_kitCarton >= _kitPartage.Nombre)
                _kitCarton = 0;
            bool avant = _kitChargement;
            _kitChargement = true;
            _kitChoixCarton.Items.Clear();
            foreach (CartonDuKit c in _kitPartage.Cartons)
                _kitChoixCarton.Items.Add(PartageKit.Ligne(c));
            _kitChoixCarton.SelectedIndex = _kitCarton;
            _kitChargement = avant;
            _kitBandeauCartons.Visible = _kitPartage.Partage;
            _kitTexteCartons.Text = _kitPartage.Partage
                ? string.Format(Langue.Culture, Langue.T("Kit réparti en {0} cartons ({1:0.0} kg en tout) : maximum {2:0.0} kg par carton."), _kitPartage.Nombre, _kitPartage.PoidsTotal, kit.PoidsMax)
                : "";
            AfficherKit();
        }

        /// <summary>Affiche le carton choisi : schémas, rapport, résumés, protections, mise en plan et étiquettes.</summary>
        private void AfficherKit()
        {
            if (_kitPartage == null)
                return;
            CartonDuKit carton = _kitPartage.Cartons[Math.Min(_kitCarton, _kitPartage.Nombre - 1)];
            KitSpec k = carton.Spec;
            ResultatKit r = carton.Resultat;
            _kitSpecCarton = _kitPartage.Partage ? k : null;
            _kitResultat = r;
            _kitPile.Afficher(k, r);
            _kitPileCarton.Afficher(k, r);
            _kitCouches.Afficher(r);
            _kitPatron.Afficher(k, r.Valide ? r.Carton : null);
            AfficherKitProtection(k, r);
            MettreAJourApercuPlanKit();
            MettreAJourEtiquettes(_etiqKit);
            _kitRapport.Text = (PartageKit.Rapport(_kitPartage) + TexteKit.Rapport(k, r)).Replace("\r\n", "\n").Replace("\n", Environment.NewLine);
            if (r.Valide)
            {
                List<string> remarques = _kitPartage.Remarques.Concat(r.Remarques).ToList();
                AfficherMessage(_kitMessage, remarques.Count > 0 ? string.Join("\n", remarques) : null);
                _kitMessage.ForeColor = r.TropLourd ? Theme.Rouge : Theme.Orange;
                string cales = TexteKit.ResumeCales(k, r);
                _kitResume.Text = (_kitPartage.Partage ? PartageKit.Resume(_kitPartage) + "\n" + string.Format(Langue.Culture, Langue.T("Carton {0} affiché : "), _kitCarton + 1) : "")
                    + TexteKit.Resume(r) + (cales.Length > 0 ? "\n" + cales : "");
                _kitResumeCarton.Text = string.Format(Langue.Culture, Langue.T("Carton extérieur {0} × {1} × {2} mm — {3:0.00} m² de carton — colis de {4:0.0} kg"),
                    CouleursKit.Nb(r.Carton.ExterieurLongueur), CouleursKit.Nb(r.Carton.ExterieurLargeur), CouleursKit.Nb(r.Carton.ExterieurHauteur),
                    r.Carton.Surface, r.PoidsTotal);
            }
            else
            {
                _kitMessage.ForeColor = Theme.Rouge;
                AfficherMessage(_kitMessage, string.Join("\n", r.Erreurs));
                _kitResume.Text = "";
                _kitResumeCarton.Text = Langue.T("Le carton sera calculé quand les panneaux seront valides (fenêtre Panneaux).");
            }
            AjusterMessages();
        }

        private void CalculerKitEtInformer()
        {
            RecalculerKit();
            if (_kitResultat == null)
                return;
            if (_kitResultat.Valide)
                Statut(_kitResultat.TropLourd ? TypeMessage.Avertissement : TypeMessage.Succes,
                    _kitPartage != null && _kitPartage.Partage ? PartageKit.Resume(_kitPartage) : TexteKit.Resume(_kitResultat));
            else
                Statut(TypeMessage.Erreur, Langue.T("Calcul impossible : ") + _kitResultat.Erreurs[0]);
        }

        private void EffacerKit(int quoi)
        {
            KitSpec defaut = new KitSpec();
            if (quoi == EffacerKitPanneaux)
            {
                _kitChargement = true;
                _kitNom.Text = "";
                _kitGrille.Rows.Clear();
                AppliquerKitPanneauxReglages(defaut);
                AfficherMessage(_kitExtraction, null);
                _kitChargement = false;
            }
            else if (quoi == EffacerKitMousse)
            {
                _kitChargement = true;
                AppliquerKitMousse(defaut);
                _kitChargement = false;
            }
            else if (quoi == EffacerKitEtiquettes)
                AppliquerEtiquettes(_etiqKit, new EtiquettesSpec());
            else if (quoi == EffacerKitMiseEnPlan)
                AppliquerMiseEnPlanKit(new MiseEnPlanSpec());
            else if (quoi == EffacerKitCerclage)
            {
                _kitChargement = true;
                AppliquerKitCerclage(defaut.Cerclage);
                _kitChargement = false;
            }
            else
                AppliquerKitCarton(defaut);
            RecalculerKit();
        }
    }
}
