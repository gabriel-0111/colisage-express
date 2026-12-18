using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Windows.Forms;
using CalageMeubles.Commun;
using CalageMeubles.Core;

namespace CalageMeubles.AddIn
{
    /// <summary>
    /// Interface du panneau, dans le style du PropertyManager de SolidWorks :
    /// en-tête titré, barre d'actions (Calculer, Générer), encadré « Message », groupe « Profil »,
    /// barre d'onglets à icônes, et dans chaque onglet des groupes repliables à chevron.
    /// </summary>
    public partial class ColisagePanel
    {
        public const int OngletPalette = 0, OngletColisage = 1, OngletCorniere = 2, OngletFilmage = 3, OngletCerclage = 4, OngletResultats = 5, OngletMiseEnPlan = 6, OngletEtiquettes = 7, OngletExport = 8;

        private BarreOnglets _barreOnglets, _menu;
        private Control[] _pages, _espaces;

        public const int MenuPalette = 0, MenuCarton = 1;

        /// <summary>Menu affiché : colisage palette ou colisage carton.</summary>
        public int MenuActif
        {
            get { return _menu.Selection; }
            set
            {
                _menu.Selection = value;
                AfficherEspace();
            }
        }
        private ZoneMessage _zoneMessage;

        /// <summary>Onglet affiché (voir les constantes Onglet…).</summary>
        public int OngletActif
        {
            get { return _barreOnglets.Selection; }
            set
            {
                MenuActif = MenuPalette;
                _barreOnglets.Selection = value;
                AfficherPage();
            }
        }

        // ------------------------------------------------------------------ Construction générale

        private void Construire()
        {
            SuspendLayout();
            // Texte en GDI pour tout ce qui sera ajouté au panneau (voir StylePM.TexteGdi).
            StylePM.TexteGdi(this);
            BackColor = Theme.Fond;
            ForeColor = Theme.Texte;
            Font = Theme.Police;

            // Haut du panneau : l'en-tête, puis le menu (colisage palette ou colisage carton), puis l'espace choisi.
            TableLayoutPanel cadre = Colonne1();
            cadre.Dock = DockStyle.Fill;
            cadre.AutoSize = false;
            cadre.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            cadre.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            cadre.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            cadre.RowStyles.Add(new RowStyle(SizeType.Percent, 100));

            EnTetePanneau entete = new EnTetePanneau();
            entete.Titre = Langue.T(Titre);
            entete.SousTitre = Langue.T("Colisage de meubles sur palette — version ") + CalageAddin.Version;
            entete.Signature = Auteur.Copyright;
            entete.Dock = DockStyle.Fill;
            cadre.Controls.Add(entete, 0, 0);

            _menu = new BarreOnglets(new[] { Langue.T("Colisage palette"), Langue.T("Colisage carton") },
                new Action<Graphics, RectangleF>[] { Dessin.IconePalette, Dessin.IconeColis });
            _menu.Dock = DockStyle.Fill;
            _menu.Height = 38;
            _menu.Font = Theme.PoliceGras;
            _menu.SelectionChangee += delegate { AfficherEspace(); };
            cadre.Controls.Add(_menu, 0, 1);
            // Message et profil : communs aux deux menus (un profil garde la palette et le kit).
            cadre.Controls.Add(ConstruireHaut(), 0, 2);

            Panel espaces = new Panel();
            espaces.Dock = DockStyle.Fill;
            espaces.Margin = new Padding(0);
            espaces.BackColor = Theme.Fond;
            cadre.Controls.Add(espaces, 0, 3);

            // Colisage palette : boutons, puis les fenêtres Palette à Mise en plan.
            TableLayoutPanel racine = Colonne1();
            racine.Dock = DockStyle.Fill;
            racine.AutoSize = false;
            for (int i = 0; i < 3; i++)
                racine.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            racine.RowStyles.Add(new RowStyle(SizeType.Percent, 100));

            racine.Controls.Add(ConstruireActions(), 0, 0);

            _barreOnglets = new BarreOnglets(
                new[] { Langue.T("Palette"), Langue.T("Colisage"), Langue.T("Cornière"), Langue.T("Filmage"), Langue.T("Cerclage"), Langue.T("Résultats"), Langue.T("Mise en plan"), Langue.T("Étiquettes"), Langue.T("Export") },
                new Action<Graphics, RectangleF>[] { Dessin.IconePalette, Dessin.IconeColis, Dessin.IconeCorniere, Dessin.IconeFilm, Dessin.IconeCerclage, Dessin.IconeResultats,
                    Dessin.IconeMiseEnPlan, Dessin.IconeEtiquette, Dessin.IconeTableur });
            _barreOnglets.Dock = DockStyle.Fill;
            _barreOnglets.SelectionChangee += delegate { AfficherPage(); };
            racine.Controls.Add(_barreOnglets, 0, 2);

            Panel hote = new Panel();
            hote.Dock = DockStyle.Fill;
            hote.BackColor = Theme.FondContenu;
            hote.Padding = new Padding(6, 8, 6, 4);
            hote.Margin = new Padding(0);
            _pages = new[] { ConstruirePagePalette(), ConstruirePageColisage(), ConstruirePageCorniere(), ConstruirePageFilmage(), ConstruirePageCerclage(),
                ConstruirePageResultats(), ConstruirePageMiseEnPlan(), ConstruirePageEtiquettesPalette(), ConstruirePageExportPalette() };
            foreach (Control page in _pages)
            {
                page.Dock = DockStyle.Fill;
                page.Visible = false;
                hote.Controls.Add(page);
            }
            racine.Controls.Add(hote, 0, 3);

            Control carton = ConstruireEspaceCarton();
            carton.Dock = DockStyle.Fill;
            _espaces = new Control[] { racine, carton };
            foreach (Control c in _espaces)
            {
                c.Visible = false;
                espaces.Controls.Add(c);
            }

            Controls.Add(cadre);
            StylePM.Champs(this);
            Ajustement.Champs(this, 320);
            OngletActif = OngletColisage;
            ResumeLayout(true);
        }

        private void AfficherEspace()
        {
            for (int i = 0; i < _espaces.Length; i++)
                _espaces[i].Visible = i == _menu.Selection;
        }

        private void AfficherPage()
        {
            for (int i = 0; i < _pages.Length; i++)
                _pages[i].Visible = i == _barreOnglets.Selection;
        }

        /// <summary>Barre d'actions, comme les boutons en tête du PropertyManager.</summary>
        private Control ConstruireActions()
        {
            FlowLayoutPanel actions = Flux();
            actions.Padding = new Padding(6, 6, 6, 2);
            actions.BackColor = Theme.Fond;
            BoutonPM calculer = Bouton(Langue.T("Calculer"), (g, r) => Dessin.Coche(g, r, Theme.Vert, 2.6f), Calculer,
                Langue.T("Calcule le colisage de tous les meubles du tableau (onglet Colisage)."));
            calculer.MettreEnAvant();
            calculer.Margin = new Padding(0, 0, 6, 0);
            actions.Controls.Add(calculer);
            BoutonPM generer = Bouton(Langue.T("Générer"), Dessin.IconeAssemblage, GenererAssemblage,
                Langue.T("Crée l'assemblage SolidWorks d'une palette pleine du modèle choisi dans l'onglet Résultats :\n")
                + Langue.T("palette, meubles, cornières et cerclage."));
            generer.Margin = new Padding(0, 0, 6, 0);
            actions.Controls.Add(generer);
            BoutonPM parametres = Bouton(Langue.T("Paramètres"), Dessin.IconeParametres, OuvrirParametres,
                Langue.T("Apparence du panneau (thème, taille du texte) et unités de saisie (mm, cm, m ou pouces ; kg ou livres)."));
            parametres.Margin = new Padding(0);
            actions.Controls.Add(parametres);
            return actions;
        }

        /// <summary>Encadré « Message » et groupe « Profil » (comme « Favoris » dans SolidWorks).</summary>
        private Control ConstruireHaut()
        {
            TableLayoutPanel haut = Colonne1();
            haut.Dock = DockStyle.Fill;
            haut.Padding = new Padding(6, 4, 6, 2);
            haut.BackColor = Theme.Fond;

            _zoneMessage = new ZoneMessage();
            _zoneMessage.Dock = DockStyle.Fill;
            _zoneMessage.Afficher(TypeMessage.Info, Langue.T("Renseignez la palette et les meubles, puis cliquez sur « Calculer »."));
            Ajouter(haut, _zoneMessage);

            GroupePM profil = GroupePM.Auto(Langue.T("Profil"), true);
            profil.Dock = DockStyle.Fill;
            profil.Margin = new Padding(0);
            TableLayoutPanel ligne = new TableLayoutPanel();
            ligne.ColumnCount = 4;
            ligne.AutoSize = true;
            ligne.Dock = DockStyle.Top;
            ligne.Margin = new Padding(0);
            ligne.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
            for (int i = 0; i < 3; i++)
                ligne.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
            _profil = new ComboBox();
            _profil.Dock = DockStyle.Fill;
            _profil.DropDownStyle = ComboBoxStyle.DropDown;
            _profil.Font = Theme.Police;
            _profil.Margin = new Padding(0, 2, 0, 0);
            _aide.SetToolTip(_profil, Langue.T("Choisissez un profil puis « Charger », ou tapez un nouveau nom puis « Enregistrer ».\n")
                + Langue.T("Un profil mémorise la palette, les meubles, les cornières et le cerclage."));
            ligne.Controls.Add(_profil, 0, 0);
            ligne.Controls.Add(BoutonCarre(Dessin.IconeDossier, Charger, Langue.T("Charger le profil")), 1, 0);
            ligne.Controls.Add(BoutonCarre(Dessin.IconeDisquette, Enregistrer, Langue.T("Enregistrer le profil")), 2, 0);
            ligne.Controls.Add(BoutonCarre((g, r) => Dessin.Corbeille(g, r, Theme.TexteDoux), SupprimerProfil, Langue.T("Supprimer le profil")), 3, 0);
            profil.Contenu.Controls.Add(ligne);
            Ajouter(haut, profil);
            return haut;
        }

        // ------------------------------------------------------------------ Onglet Palette

        private Control ConstruirePagePalette()
        {
            TableLayoutPanel col;
            Panel page = PageDefilante(out col);

            TableLayoutPanel f = Formulaire();
            _paletteNom = Texte();
            Ligne(f, Langue.T("Nom"), _paletteNom, null);
            _longueur = Nombre(10000);
            Ligne(f, Langue.T("Longueur (mm)"), _longueur, Langue.T("Longueur de la palette (axe X de l'assemblage)."));
            _largeur = Nombre(10000);
            Ligne(f, Langue.T("Largeur (mm)"), _largeur, Langue.T("Largeur de la palette (axe Z de l'assemblage)."));
            _hauteurPlateau = Nombre(2000);
            Ligne(f, Langue.T("Hauteur du plateau (mm)"), _hauteurPlateau, Langue.T("Hauteur de la palette vide."));
            _poidsPalette = Nombre(5000);
            Ligne(f, Langue.T("Poids à vide (kg)"), _poidsPalette, null);
            Ajouter(col, Groupe(Langue.T("Palette"), f));

            f = Formulaire();
            _hauteurMax = Nombre(10000);
            Ligne(f, Langue.T("Hauteur max chargée (mm)"), _hauteurMax, Langue.T("Hauteur maximale de la palette chargée, palette comprise."));
            _chargeMax = Nombre(100000);
            Ligne(f, Langue.T("Charge max (kg)"), _chargeMax, Langue.T("Charge maximale admissible, hors poids de la palette."));
            _debord = Nombre(1000);
            Ligne(f, Langue.T("Débord par côté (mm)"), _debord, Langue.T("Dépassement autorisé de chaque côté de la palette. 0 = aucun."));
            Ajouter(col, Groupe(Langue.T("Limites de chargement"), f));

            f = Formulaire();
            _depart = new ComboBox();
            _depart.DropDownStyle = ComboBoxStyle.DropDownList;
            _depart.Font = Theme.Police;
            _depart.Width = 170;
            foreach (DepartPose d in Enum.GetValues(typeof(DepartPose)))
            {
                string nom = TexteResultats.NomDepart(d);
                _depart.Items.Add(char.ToUpper(nom[0]) + nom.Substring(1));
            }
            Ligne(f, Langue.T("Départ de la pose"), _depart,
                Langue.T("Coin contre lequel les meubles sont poussés (vue de face SolidWorks : X vers la droite, Z vers vous).\n")
                + Langue.T("Avant = côté Z+, arrière = côté Z−, gauche = côté X−, droit = côté X+.\n")
                + Langue.T("« Centrée » répartit le vide autour de la charge. Le centre de gravité est calculé en conséquence."));
            Ajouter(col, Groupe(Langue.T("Pose sur la palette"), f));

            f = Formulaire();
            _hauteurMaxCdg = Nombre(10000);
            Ligne(f, Langue.T("Hauteur max (mm)"), _hauteurMaxCdg, Langue.T("Hauteur maximale du centre de gravité de la palette chargée, depuis le sol. 0 = non vérifiée."));
            _decalageMaxCdg = Nombre(5000);
            Ligne(f, Langue.T("Décalage max (mm)"), _decalageMaxCdg, Langue.T("Écart horizontal maximal entre le centre de gravité et le centre de la palette. 0 = non vérifié."));
            Ajouter(col, Groupe(Langue.T("Centre de gravité"), f, Langue.T("0 = non vérifié.")));

            _fichierPalette = Texte();
            Ajouter(col, Groupe(Langue.T("Modèle SolidWorks de la palette"),
                LigneFichier(_fichierPalette, ChoisirFichierPalette, Langue.T("Choisir le fichier de la palette")),
                Langue.T("Pièce ou assemblage de la PALETTE (pas du meuble), facultatif. Son sens est détecté automatiquement.")));
            _aide.SetToolTip(_fichierPalette, Langue.T("Par exemple « PALETTE 800x1200.SLDPRT ». Inséré sous les meubles par « Générer »."));
            return page;
        }

        // ------------------------------------------------------------------ Onglet Colisage

        private Control ConstruirePageColisage()
        {
            TableLayoutPanel page = Colonne1();
            page.AutoSize = false;
            page.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            page.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            page.RowStyles.Add(new RowStyle(SizeType.Percent, 100));

            // Maximum par palette
            TableLayoutPanel max = Colonne1();
            FlowLayoutPanel ligneMax = Flux();
            ligneMax.Controls.Add(Etiquette(Langue.T("Nombre maximum par palette")));
            _maxGlobal = Texte();
            _maxGlobal.Name = "MaximumGlobal";
            _maxGlobal.Dock = DockStyle.None;
            _maxGlobal.Width = 56;
            _maxGlobal.TextAlign = HorizontalAlignment.Right;
            _maxGlobal.Margin = new Padding(3, 3, 3, 3);
            _maxGlobal.TextChanged += delegate { VerifierMaxGlobal(); };
            string aideMax = Langue.T("Facultatif. Nombre entier, au moins 1. Vide = pas de limite : l'add-in cherche le maximum possible.\n")
                + Langue.T("C'est un plafond, pas un objectif : l'add-in en met moins si la surface, la hauteur, la charge,\n")
                + Langue.T("le gerbage ou le centre de gravité l'imposent. Le reste va sur d'autres palettes.");
            _aide.SetToolTip(_maxGlobal, aideMax);
            ligneMax.Controls.Add(_maxGlobal);
            Ajouter(max, ligneMax);
            _messageMaxGlobal = Message();
            Ajouter(max, _messageMaxGlobal);
            Ajouter(page, Groupe(Langue.T("Maximum de meubles par palette"), max, Langue.T("Facultatif : vide = pas de limite. C'est un plafond, pas un objectif.")));

            // Import depuis SolidWorks
            TableLayoutPanel import = Colonne1();
            FlowLayoutPanel ligneJeu = Flux();
            ligneJeu.Controls.Add(Etiquette(Unites.Libelle(Langue.T("Jeu d'emballage (mm par côté)"), _courant.Longueur, _courant.Masse)));
            _jeu = Nombre(500);
            _jeu.Increment = 5;
            _aide.SetToolTip(_jeu, Langue.T("Ajouté de chaque côté aux dimensions lues dans SolidWorks."));
            ligneJeu.Controls.Add(_jeu);
            Ajouter(import, ligneJeu);
            BoutonPM ajouter = Bouton(Langue.T("Ajouter le modèle actif"), Dessin.IconeImporter, AjouterModeleActif,
                Langue.T("Lit l'encombrement et la masse de la pièce ou de l'assemblage ouvert dans SolidWorks\net l'ajoute au tableau des meubles."));
            ajouter.Margin = new Padding(3, 4, 0, 0);
            Ajouter(import, ajouter);
            Ajouter(page, Groupe(Langue.T("Import depuis SolidWorks"), import));

            // Tableau des meubles
            GroupePM meubles = GroupePM.Remplissant(Langue.T("Meubles"));
            TableLayoutPanel contenu = Colonne1();
            contenu.AutoSize = false;
            contenu.Dock = DockStyle.Fill;
            contenu.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
            contenu.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            contenu.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            ConstruireGrilleMeubles();
            contenu.Controls.Add(_grille, 0, 0);
            _messageGrille = Message();
            contenu.Controls.Add(_messageGrille, 0, 1);
            FlowLayoutPanel boutons = Flux();
            boutons.Padding = new Padding(0, 4, 0, 0);
            BoutonPM ligne = Bouton(Langue.T("Ajouter"), Dessin.IconeAjouter, AjouterLigneVide, Langue.T("Ajoute une ligne : un meuble à saisir à la main."));
            ligne.Margin = new Padding(0, 0, 6, 0);
            boutons.Controls.Add(ligne);
            boutons.Controls.Add(Bouton(Langue.T("Supprimer"), (g, r) => Dessin.Corbeille(g, r, Theme.TexteDoux), SupprimerLignes,
                Langue.T("Supprime la ligne de la cellule sélectionnée.")));
            contenu.Controls.Add(boutons, 0, 2);
            meubles.Contenu.Controls.Add(contenu);
            page.Controls.Add(meubles, 0, 2);
            return page;
        }

        private void ConstruireGrilleMeubles()
        {
            _grille = new DataGridView();
            _grille.Dock = DockStyle.Fill;
            _grille.AllowUserToAddRows = false;
            _grille.AllowUserToDeleteRows = true;
            _grille.AllowUserToResizeRows = false;
            _grille.RowHeadersWidth = 24;
            _grille.SelectionMode = DataGridViewSelectionMode.CellSelect;
            _grille.EditMode = DataGridViewEditMode.EditOnKeystrokeOrF2;
            _grille.ColumnHeadersHeightSizeMode = DataGridViewColumnHeadersHeightSizeMode.AutoSize;
            _grille.MinimumSize = new Size(100, 120);
            _grille.Margin = new Padding(0);
            StylePM.Grille(_grille);

            // Quantité et maximum juste après le nom : ce sont les choix de colisage, visibles même dans un volet étroit.
            ColonneGrille(ColNom, Langue.T("Modèle"), 110, Langue.T("Nom du modèle de meuble."));
            ColonneGrille(ColQuantite, Langue.T("Quantité"), 58, Langue.T("Nombre de meubles de ce modèle à coliser."));
            ColonneGrille(ColMax, Langue.T("Maximum par palette"), 72,
                Langue.T("Facultatif. Plafond propre à ce modèle (entier, au moins 1). Vide = pas de limite propre au modèle.\n")
                + Langue.T("S'il y a aussi un nombre maximum global, le plus petit des deux s'applique."));
            ColonneGrille(ColLongueur, Langue.T("Long. (mm)"), 58, Langue.T("Longueur du colis, emballage compris (axe X du modèle)."));
            ColonneGrille(ColLargeur, Langue.T("Larg. (mm)"), 58, Langue.T("Largeur du colis, emballage compris (axe Z du modèle)."));
            ColonneGrille(ColHauteur, Langue.T("Haut. (mm)"), 58, Langue.T("Hauteur du colis, emballage compris (axe Y du modèle)."));
            ColonneGrille(ColPoids, Langue.T("Poids (kg)"), 58, Langue.T("Poids d'un colis. 0 = inconnu : la charge et le centre de gravité ne sont alors pas vérifiés."));
            _grille.Columns[ColNom].Frozen = true;
            ColonneCase(ColRotation, Langue.T("Rotation 90°"), 58, Langue.T("Le colis peut être tourné de 90° sur la palette."));
            ColonneCase(ColCouchage, Langue.T("Couchage"), 62, Langue.T("Le colis peut être posé sur une autre face (couché sur le dos ou sur le côté).\n")
                + Langue.T("L'add-in essaie alors les 3 sens et garde celui qui en met le plus (debout à égalité).\n")
                + Langue.T("À laisser décoché pour un meuble qui doit rester debout."));
            ColonneGrille(ColNiveaux, Langue.T("Gerbage (niveaux max)"), 68, Langue.T("Facultatif. Nombre de niveaux empilables. Vide = illimité, 1 = non gerbable."));
            ColonneGrille(ColCdg, Langue.T("CdG haut. (mm)"), 62, Langue.T("Facultatif. Hauteur du centre de gravité depuis le dessous du colis. Vide = mi-hauteur."));
            ColonneGrille(ColFichier, Langue.T("Fichier SolidWorks"), 160, Langue.T("Fichier du meuble, rempli par « Ajouter le modèle actif »."));
            _grille.Columns[ColFichier].ReadOnly = true;
            _grille.Columns[ColFichier].DefaultCellStyle.ForeColor = Theme.TexteDoux;
            _grille.Columns[ColMax].HeaderCell.Style.ForeColor = Theme.Rouge;

            _grille.CellValidating += Grille_CellValidating;
            _grille.CellEndEdit += Grille_CellEndEdit;
            _grille.DataError += delegate(object s, DataGridViewDataErrorEventArgs e) { e.ThrowException = false; };
            Ajustement.Colonnes(_grille, false);
        }

        // ------------------------------------------------------------------ Onglet Cornière

        private Control ConstruirePageCorniere()
        {
            TableLayoutPanel col;
            Panel page = PageDefilante(out col);
            Ajouter(col, BoutonEffacer(Langue.T("Cornière"), OngletCorniere));

            TableLayoutPanel emplacements = Colonne1();
            _schema = new SchemaCornieres();
            _schema.Dock = DockStyle.Fill;
            _schema.Margin = new Padding(0, 0, 0, 6);
            Ajouter(emplacements, _schema);
            _cornAngle = Case(Langue.T("Angle — les 4 arêtes verticales"), Langue.T("Cornières debout sur les 4 arêtes verticales, sur toute la hauteur."));
            _cornCote = Case(Langue.T("Côté — les 4 arêtes du bas"), Langue.T("Cornières sur les 4 arêtes du bas : une aile passe dessous, la charge est rehaussée de l'épaisseur."));
            _cornDessus = Case(Langue.T("Dessus — les 4 arêtes du haut"), Langue.T("Cornières sur les 4 arêtes du haut, sous le cerclage."));
            Ajouter(emplacements, _cornAngle);
            Ajouter(emplacements, _cornCote);
            Ajouter(emplacements, _cornDessus);
            Ajouter(col, Groupe(Langue.T("Emplacements"), emplacements,
                Langue.T("Cornières en L, créées à la bonne longueur ; leur épaisseur est comptée dans le calcul.")));

            FlowLayoutPanel choix = Flux();
            _cornCharge = Radio(Langue.T("Toute la charge"), Langue.T("Les cornières entourent le bloc de meubles posé sur la palette."));
            _cornCharge.Checked = true;
            _cornMeuble = Radio(Langue.T("Chaque meuble"), Langue.T("Chaque meuble reçoit ses propres cornières (12 au plus par meuble)."));
            _cornCharge.CheckedChanged += delegate { MettreAJourSchema(); };
            choix.Controls.Add(_cornCharge);
            choix.Controls.Add(_cornMeuble);
            Ajouter(col, Groupe(Langue.T("Protéger"), choix));

            TableLayoutPanel f = Formulaire();
            _cornAile = Nombre(500);
            _cornAile.Increment = 5;
            Ligne(f, Langue.T("Largeur d'aile (mm)"), _cornAile, Langue.T("Largeur de chaque aile du L."));
            _cornEpaisseur = Nombre(50);
            _cornEpaisseur.Increment = 1;
            Ligne(f, Langue.T("Épaisseur (mm)"), _cornEpaisseur, Langue.T("Épaisseur de la cornière, ajoutée autour de la charge (ou de chaque meuble)."));
            Ajouter(col, Groupe(Langue.T("Dimensions"), f));

            _cornDossier = Texte();
            Ajouter(col, Groupe(Langue.T("Pièces générées"), LigneFichier(_cornDossier, ChoisirDossierCornieres, Langue.T("Choisir le dossier des cornières")),
                Langue.T("Une pièce par longueur (« Corniere 50x50x5 L1644.SLDPRT ») ; une pièce de même nom est réutilisée.")));
            return page;
        }

        private CheckBox Case(string texte, string aide)
        {
            CheckBox c = new CasePM();
            c.UseCompatibleTextRendering = false;
            c.Text = texte;
            c.AutoSize = true;
            c.Font = Theme.Police;
            c.Margin = new Padding(3, 2, 3, 2);
            c.CheckedChanged += delegate { MettreAJourSchema(); };
            _aide.SetToolTip(c, aide);
            return c;
        }

        private RadioButton Radio(string texte, string aide)
        {
            RadioButton r = new RadioPM();
            r.UseCompatibleTextRendering = false;
            r.Text = texte;
            r.AutoSize = true;
            r.Font = Theme.Police;
            r.Margin = new Padding(3, 2, 12, 2);
            _aide.SetToolTip(r, aide);
            return r;
        }

        private void MettreAJourSchema()
        {
            if (_schema != null && _cornAngle != null && _cornCote != null && _cornDessus != null && _cornMeuble != null)
                _schema.Definir(_cornAngle.Checked, _cornCote.Checked, _cornDessus.Checked, _cornMeuble.Checked);
        }

        public static string DossierCornieresParDefaut
        {
            get { return Path.Combine(System.Environment.GetFolderPath(System.Environment.SpecialFolder.MyDocuments), "CalageMeubles", "Cornieres"); }
        }

        private CornieresSpec LireCornieres()
        {
            CornieresSpec c = new CornieresSpec();
            c.Angles = _cornAngle.Checked;
            c.Cotes = _cornCote.Checked;
            c.Dessus = _cornDessus.Checked;
            c.ParMeuble = _cornMeuble.Checked;
            c.Aile = Lire(_cornAile);
            c.Epaisseur = Lire(_cornEpaisseur);
            c.Dossier = Saisie.EstVide(_cornDossier.Text) ? null : _cornDossier.Text.Trim();
            return c;
        }

        private void AppliquerCornieres(CornieresSpec c)
        {
            c = c ?? new CornieresSpec();
            _cornAngle.Checked = c.Angles;
            _cornCote.Checked = c.Cotes;
            _cornDessus.Checked = c.Dessus;
            _cornMeuble.Checked = c.ParMeuble;
            _cornCharge.Checked = !c.ParMeuble;
            Valeur(_cornAile, c.Aile);
            Valeur(_cornEpaisseur, c.Epaisseur);
            _cornDossier.Text = string.IsNullOrWhiteSpace(c.Dossier) ? DossierCornieresParDefaut : c.Dossier;
            MettreAJourSchema();
        }

        private void ChoisirDossierCornieres()
        {
            string choisi = ChoisirDossier(Langue.T("Dossier où enregistrer les pièces de cornières"), _cornDossier.Text, DossierCornieresParDefaut);
            if (choisi != null)
                _cornDossier.Text = choisi;
        }

        // ------------------------------------------------------------------ Onglet Filmage

        private Control ConstruirePageFilmage()
        {
            TableLayoutPanel col;
            Panel page = PageDefilante(out col);
            Ajouter(col, BoutonEffacer(Langue.T("Filmage"), OngletFilmage));

            TableLayoutPanel emplacements = Colonne1();
            _schemaFilm = new SchemaFilmage();
            _schemaFilm.Dock = DockStyle.Fill;
            _schemaFilm.Margin = new Padding(0, 0, 0, 6);
            Ajouter(emplacements, _schemaFilm);
            _filmCotes = CaseFilm(Langue.T("Côtés — film étirable autour de la charge"),
                Langue.T("Film enroulé autour des meubles et de leurs cornières, du dessus de la palette jusqu'en haut de la charge."));
            _filmDessus = CaseFilm(Langue.T("Dessus — coiffe sur la charge"),
                Langue.T("Feuille de film posée sur le dessus de la charge ; son épaisseur est comptée dans la hauteur."));
            Ajouter(emplacements, _filmCotes);
            Ajouter(emplacements, _filmDessus);
            Ajouter(col, Groupe(Langue.T("Emplacements"), emplacements,
                Langue.T("Film plastique transparent qui protège les meubles. Il passe par-dessus les cornières ; le cerclage passe par-dessus le film.")));

            TableLayoutPanel f = Formulaire();
            _filmEpaisseur = Nombre((decimal)ValidationDonnees.MaxEpaisseurFilm);
            _filmEpaisseur.Increment = 1;
            Ligne(f, Langue.T("Épaisseur d'une couche (µm)"), _filmEpaisseur, Langue.T("Épaisseur du film, en micromètres (souvent 17 à 30 µm pour un film étirable)."));
            _filmCouchesCotes = CompteurFilm();
            Ligne(f, Langue.T("Couches sur les côtés"), _filmCouchesCotes, Langue.T("Nombre de tours de film autour de la charge."));
            _filmCouchesDessus = CompteurFilm();
            Ligne(f, Langue.T("Couches sur le dessus"), _filmCouchesDessus, Langue.T("Nombre de feuilles de film sur le dessus de la charge."));
            Ajouter(col, Groupe(Langue.T("Film"), f,
                Langue.T("Le rapport donne la surface et le poids de film d'une palette pleine.")));

            _filmDossier = Texte();
            Ajouter(col, Groupe(Langue.T("Pièces générées"), LigneFichier(_filmDossier, ChoisirDossierFilmage, Langue.T("Choisir le dossier du film")),
                Langue.T("Une pièce transparente par taille de charge (« Film 23um cotes3 dessus1 1210x810x1662.SLDPRT ») ; une pièce de même nom est réutilisée.")));
            return page;
        }

        private CheckBox CaseFilm(string texte, string aide)
        {
            CheckBox c = new CasePM();
            c.Text = texte;
            c.AutoSize = true;
            c.Font = Theme.Police;
            c.Margin = new Padding(3, 2, 3, 2);
            c.CheckedChanged += delegate { MettreAJourSchemaFilm(); };
            _aide.SetToolTip(c, aide);
            return c;
        }

        private NumericUpDown CompteurFilm()
        {
            NumericUpDown c = new NumericUpDown();
            c.Minimum = 1;
            c.Maximum = ValidationDonnees.MaxCouchesFilm;
            c.Width = 60;
            c.TextAlign = HorizontalAlignment.Right;
            c.Anchor = AnchorStyles.Left;
            StylePM.Champ(c);
            return c;
        }

        private void MettreAJourSchemaFilm()
        {
            if (_schemaFilm == null || _filmCotes == null || _filmDessus == null)
                return;
            _schemaFilm.Definir(_filmCotes.Checked, _filmDessus.Checked);
            if (_filmCouchesCotes != null && _filmCouchesDessus != null && _filmEpaisseur != null)
            {
                _filmCouchesCotes.Enabled = _filmCotes.Checked;
                _filmCouchesDessus.Enabled = _filmDessus.Checked;
                _filmEpaisseur.Enabled = _filmCotes.Checked || _filmDessus.Checked;
            }
        }

        public static string DossierFilmageParDefaut
        {
            get { return Path.Combine(System.Environment.GetFolderPath(System.Environment.SpecialFolder.MyDocuments), "CalageMeubles", Langue.T("Filmage")); }
        }

        private FilmageSpec LireFilmage()
        {
            FilmageSpec f = new FilmageSpec();
            f.Cotes = _filmCotes.Checked;
            f.Dessus = _filmDessus.Checked;
            f.Epaisseur = Lire(_filmEpaisseur);
            f.CouchesCotes = (int)_filmCouchesCotes.Value;
            f.CouchesDessus = (int)_filmCouchesDessus.Value;
            f.Dossier = Saisie.EstVide(_filmDossier.Text) ? null : _filmDossier.Text.Trim();
            return f;
        }

        private void AppliquerFilmage(FilmageSpec f)
        {
            f = f ?? new FilmageSpec();
            _filmCotes.Checked = f.Cotes;
            _filmDessus.Checked = f.Dessus;
            Valeur(_filmEpaisseur, f.Epaisseur);
            Valeur(_filmCouchesCotes, f.CouchesCotes);
            Valeur(_filmCouchesDessus, f.CouchesDessus);
            _filmDossier.Text = string.IsNullOrWhiteSpace(f.Dossier) ? DossierFilmageParDefaut : f.Dossier;
            MettreAJourSchemaFilm();
        }

        private void ChoisirDossierFilmage()
        {
            string choisi = ChoisirDossier(Langue.T("Dossier où enregistrer les pièces de film"), _filmDossier.Text, DossierFilmageParDefaut);
            if (choisi != null)
                _filmDossier.Text = choisi;
        }

        // ------------------------------------------------------------------ Onglet Cerclage

        private Control ConstruirePageCerclage()
        {
            TableLayoutPanel col;
            Panel page = PageDefilante(out col);
            Ajouter(col, BoutonEffacer(Langue.T("Cerclage"), OngletCerclage));

            _schemaCerclage = new SchemaCerclage();
            _schemaCerclage.Dock = DockStyle.Fill;
            Ajouter(col, Groupe(Langue.T("Aperçu"), _schemaCerclage,
                Langue.T("Les cercles verticaux passent par-dessus la charge et ses cornières, puis dans la palette ou dessous.")));

            TableLayoutPanel f = Formulaire();
            _cercLongueur = Compteur();
            Ligne(f, Langue.T("Sens de la longueur"), _cercLongueur, Langue.T("Cercles qui suivent la longueur de la palette (ils passent par les deux bouts), répartis sur la largeur de la charge."));
            _cercLargeur = Compteur();
            Ligne(f, Langue.T("Sens de la largeur"), _cercLargeur, Langue.T("Cercles qui suivent la largeur de la palette (ils passent par les deux côtés), répartis sur la longueur de la charge."));
            _cercHorizontal = Compteur();
            Ligne(f, Langue.T("Horizontal (ceinture)"), _cercHorizontal, Langue.T("Ceintures autour de la charge, réparties sur sa hauteur ; elles ne passent pas sous la palette."));
            Ajouter(col, Groupe(Langue.T("Nombre de cercles sur chaque axe"), f));

            TableLayoutPanel passage = Colonne1();
            passage.Dock = DockStyle.Top;
            FlowLayoutPanel choix = Flux();
            choix.FlowDirection = FlowDirection.TopDown;
            _cercSousPlateau = Radio(Langue.T("Dans la palette, sous les planches du dessus"),
                Langue.T("Le feuillard entre dans la palette par les ouvertures et passe juste sous les planches où sont posés les meubles."));
            _cercSousPalette = Radio(Langue.T("Sous toute la palette"),
                Langue.T("Le feuillard passe sous les patins de la palette, à même le sol."));
            _cercSousPlateau.Name = "PassageSousPlateau";
            _cercSousPalette.Name = "PassageSousPalette";
            _cercSousPlateau.Checked = true;
            _cercSousPlateau.CheckedChanged += delegate { MettreAJourSchemaCerclage(); };
            choix.Controls.Add(_cercSousPlateau);
            choix.Controls.Add(_cercSousPalette);
            Ajouter(passage, choix);
            f = Formulaire();
            f.Margin = new Padding(16, 2, 0, 0);
            _cercProfondeurLongueur = Nombre(500);
            _cercProfondeurLongueur.Increment = 1;
            Ligne(f, Langue.T("Sens longueur, sous le dessus (mm)"), _cercProfondeurLongueur,
                Langue.T("Distance entre le dessus de la palette et le dessus du feuillard, pour les cercles du sens de la longueur. ")
                + Langue.T("Palette Europe : 44 mm (planches 22 mm + traverses 22 mm), pour passer par les ouvertures des fourches."));
            _cercProfondeurLargeur = Nombre(500);
            _cercProfondeurLargeur.Increment = 1;
            Ligne(f, Langue.T("Sens largeur, sous le dessus (mm)"), _cercProfondeurLargeur,
                Langue.T("Distance entre le dessus de la palette et le dessus du feuillard, pour les cercles du sens de la largeur. ")
                + Langue.T("Palette Europe : 22 mm, juste sous les planches du dessus, entre les traverses."));
            Ajouter(passage, f);
            Ajouter(col, Groupe(Langue.T("Passage dans la palette"), passage,
                Langue.T("Palette Europe : 44 mm dans le sens de la longueur (sous les traverses), 22 mm dans le sens de la largeur.")));

            f = Formulaire();
            _cercLargeurFeuillard = Nombre(200);
            _cercLargeurFeuillard.Increment = 1;
            Ligne(f, Langue.T("Largeur (mm)"), _cercLargeurFeuillard, Langue.T("Largeur de la bande de cerclage (souvent 12 à 19 mm)."));
            _cercEpaisseur = Nombre(10);
            _cercEpaisseur.Increment = 0.1M;
            Ligne(f, Langue.T("Épaisseur (mm)"), _cercEpaisseur, Langue.T("Épaisseur du feuillard, comptée dans la hauteur de la palette (une fois par sens de cercles verticaux)."));
            Ajouter(col, Groupe(Langue.T("Feuillard"), f));

            _cercDossier = Texte();
            Ajouter(col, Groupe(Langue.T("Pièces générées"), LigneFichier(_cercDossier, ChoisirDossierCerclage, Langue.T("Choisir le dossier du cerclage")),
                Langue.T("Une pièce par taille de cercle (« Cerclage 16x1 1210x1660.SLDPRT ») ; une pièce de même nom est réutilisée.")));
            return page;
        }

        private NumericUpDown Compteur()
        {
            NumericUpDown c = new NumericUpDown();
            c.Minimum = 0;
            c.Maximum = ValidationDonnees.MaxCercles;
            c.Width = 60;
            c.TextAlign = HorizontalAlignment.Right;
            c.Anchor = AnchorStyles.Left;
            StylePM.Champ(c);
            c.ValueChanged += delegate { MettreAJourSchemaCerclage(); };
            return c;
        }

        private void MettreAJourSchemaCerclage()
        {
            if (_schemaCerclage != null && _cercLongueur != null && _cercLargeur != null && _cercHorizontal != null && _cercSousPlateau != null)
                _schemaCerclage.Definir((int)_cercLongueur.Value, (int)_cercLargeur.Value, (int)_cercHorizontal.Value, _cercSousPlateau.Checked);
            if (_cercSousPlateau != null && _cercProfondeurLongueur != null && _cercProfondeurLargeur != null)
            {
                _cercProfondeurLongueur.Enabled = _cercSousPlateau.Checked;
                _cercProfondeurLargeur.Enabled = _cercSousPlateau.Checked;
            }
        }

        public static string DossierCerclageParDefaut
        {
            get { return Path.Combine(System.Environment.GetFolderPath(System.Environment.SpecialFolder.MyDocuments), "CalageMeubles", Langue.T("Cerclage")); }
        }

        private CerclageSpec LireCerclage()
        {
            CerclageSpec c = new CerclageSpec();
            c.NombreLongueur = (int)_cercLongueur.Value;
            c.NombreLargeur = (int)_cercLargeur.Value;
            c.NombreHorizontal = (int)_cercHorizontal.Value;
            c.Largeur = Lire(_cercLargeurFeuillard);
            c.Epaisseur = Lire(_cercEpaisseur);
            c.Dossier = Saisie.EstVide(_cercDossier.Text) ? null : _cercDossier.Text.Trim();
            c.PassageSousPlateau = _cercSousPlateau.Checked;
            c.ProfondeurLongueur = Lire(_cercProfondeurLongueur);
            c.ProfondeurLargeur = Lire(_cercProfondeurLargeur);
            return c;
        }

        private void AppliquerCerclage(CerclageSpec c)
        {
            c = c ?? new CerclageSpec();
            _cercSousPlateau.Checked = c.PassageSousPlateau;
            _cercSousPalette.Checked = !c.PassageSousPlateau;
            Valeur(_cercProfondeurLongueur, c.ProfondeurLongueur);
            Valeur(_cercProfondeurLargeur, c.ProfondeurLargeur);
            Valeur(_cercLongueur, c.NombreLongueur);
            Valeur(_cercLargeur, c.NombreLargeur);
            Valeur(_cercHorizontal, c.NombreHorizontal);
            Valeur(_cercLargeurFeuillard, c.Largeur);
            Valeur(_cercEpaisseur, c.Epaisseur);
            _cercDossier.Text = string.IsNullOrWhiteSpace(c.Dossier) ? DossierCerclageParDefaut : c.Dossier;
            MettreAJourSchemaCerclage();
        }

        private void ChoisirDossierCerclage()
        {
            string choisi = ChoisirDossier(Langue.T("Dossier où enregistrer les pièces de cerclage"), _cercDossier.Text, DossierCerclageParDefaut);
            if (choisi != null)
                _cercDossier.Text = choisi;
        }

        private string ChoisirDossier(string description, string actuel, string parDefaut)
        {
            using (FolderBrowserDialog dialogue = new FolderBrowserDialog())
            {
                dialogue.Description = description;
                dialogue.ShowNewFolderButton = true;
                string depart = Saisie.EstVide(actuel) ? parDefaut : actuel;
                if (Directory.Exists(depart))
                    dialogue.SelectedPath = depart;
                return dialogue.ShowDialog(this) == DialogResult.OK ? dialogue.SelectedPath : null;
            }
        }

        // ------------------------------------------------------------------ Onglet Résultats

        private Control ConstruirePageResultats()
        {
            TableLayoutPanel page = Colonne1();
            page.AutoSize = false;
            page.RowStyles.Add(new RowStyle(SizeType.Percent, 38));
            page.RowStyles.Add(new RowStyle(SizeType.Percent, 62));
            page.RowStyles.Add(new RowStyle(SizeType.AutoSize));

            GroupePM synthese = GroupePM.Remplissant(Langue.T("Synthèse"));
            _synthese = new DataGridView();
            _synthese.Dock = DockStyle.Fill;
            _synthese.ReadOnly = true;
            _synthese.AllowUserToAddRows = false;
            _synthese.AllowUserToDeleteRows = false;
            _synthese.AllowUserToResizeRows = false;
            _synthese.RowHeadersVisible = false;
            _synthese.SelectionMode = DataGridViewSelectionMode.FullRowSelect;
            _synthese.MultiSelect = false;
            _synthese.AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.AllCells;
            _synthese.ColumnHeadersHeightSizeMode = DataGridViewColumnHeadersHeightSizeMode.AutoSize;
            StylePM.Grille(_synthese);
            _synthese.Columns.Add("Modele", Langue.T("Modèle"));
            _synthese.Columns.Add("Demande", Langue.T("Maximum demandé"));
            _synthese.Columns.Add("Possible", Langue.T("Maximum possible"));
            _synthese.Columns.Add("Retenu", Langue.T("Retenu par palette"));
            _synthese.Columns.Add("Contrainte", Langue.T("Contrainte limitante"));
            _synthese.Columns.Add("Palettes", Langue.T("Palettes"));
            _synthese.Columns.Add("Sens", Langue.T("Sens de pose"));
            foreach (DataGridViewColumn c in _synthese.Columns)
                c.SortMode = DataGridViewColumnSortMode.NotSortable;
            _synthese.SelectionChanged += delegate { SynchroniserModeleAGenerer(); };
            Ajustement.Colonnes(_synthese, true);
            synthese.Contenu.Controls.Add(_synthese);
            page.Controls.Add(synthese, 0, 0);

            GroupePM rapport = GroupePM.Remplissant(Langue.T("Rapport détaillé"));
            _rapport = new TextBox();
            _rapport.Dock = DockStyle.Fill;
            _rapport.Multiline = true;
            _rapport.ReadOnly = true;
            _rapport.ScrollBars = ScrollBars.Vertical;
            _rapport.WordWrap = true;
            _rapport.BackColor = Theme.Blanc;
            _rapport.BorderStyle = BorderStyle.FixedSingle;
            _rapport.Font = Theme.PoliceJournal;
            rapport.Contenu.Controls.Add(_rapport);
            page.Controls.Add(rapport, 0, 1);

            TableLayoutPanel generation = Colonne1();
            FlowLayoutPanel ligne = Flux();
            ligne.Controls.Add(Etiquette(Langue.T("Modèle")));
            _modeleAGenerer = ListeModeles();
            ligne.Controls.Add(_modeleAGenerer);
            Ajouter(generation, ligne);
            BoutonPM generer = Bouton(Langue.T("Générer une palette pleine"), Dessin.IconeAssemblage, GenererAssemblage,
                Langue.T("Crée un assemblage SolidWorks avec la palette (si son fichier est renseigné dans l'onglet Palette)\n")
                + Langue.T("et le nombre de meubles retenu par palette, posés à partir du coin choisi, avec cornières et cerclage.\n")
                + Langue.T("La quantité du tableau n'intervient pas : la palette est toujours pleine."));
            generer.Margin = new Padding(3, 4, 0, 0);
            Ajouter(generation, generer);
            GroupePM assemblage = Groupe(Langue.T("Assemblage SolidWorks"), generation);
            assemblage.Margin = new Padding(0);
            page.Controls.Add(assemblage, 0, 2);
            return page;
        }

        /// <summary>Liste des modèles qui tiennent sur la palette ; celle des Résultats et celle de la Mise en plan restent sur le même modèle.</summary>
        private ComboBox ListeModeles()
        {
            ComboBox c = new ComboBox();
            c.DropDownStyle = ComboBoxStyle.DropDownList;
            c.Font = Theme.Police;
            c.Width = 150;
            c.Margin = new Padding(3, 3, 6, 3);
            c.SelectedIndexChanged += delegate
            {
                foreach (ComboBox autre in new[] { _modeleAGenerer, _modelePlan, _modeleEtiquettes })
                    if (autre != null && autre != c && autre.SelectedIndex != c.SelectedIndex && c.SelectedIndex < autre.Items.Count)
                        autre.SelectedIndex = c.SelectedIndex;
                if (c == _modelePlan)
                    MettreAJourApercuPlan();
                if (c == _modeleEtiquettes)
                    MettreAJourEtiquettes(_etiqPalette);
            };
            return c;
        }

        // ------------------------------------------------------------------ Onglet Mise en plan

        private Control ConstruirePageMiseEnPlan()
        {
            TableLayoutPanel col;
            Panel page = PageDefilante(out col);
            Ajouter(col, BoutonEffacer(Langue.T("Mise en plan"), OngletMiseEnPlan));

            TableLayoutPanel creation = Colonne1();
            FlowLayoutPanel ligne = Flux();
            ligne.Controls.Add(Etiquette(Langue.T("Modèle")));
            _modelePlan = ListeModeles();
            ligne.Controls.Add(_modelePlan);
            Ajouter(creation, ligne);
            BoutonPM creer = Bouton(Langue.T("Créer la mise en plan"), Dessin.IconeMiseEnPlan, CreerMiseEnPlan,
                Langue.T("Crée dans SolidWorks l'assemblage d'une palette pleine du modèle, l'enregistre, puis sa mise en plan (.SLDDRW) :\n")
                + Langue.T("vues cotées, plan de chaque couche, étapes de préparation et nomenclature, selon le contenu coché."));
            creer.Margin = new Padding(3, 4, 0, 0);
            Ajouter(creation, creer);
            Ajouter(col, Groupe(Langue.T("Mise en plan SolidWorks"), creation,
                Langue.T("Document pour l'atelier : comment préparer une palette pleine du modèle choisi, étape par étape.")));

            _apercuPlan = new ApercuMiseEnPlan();
            _apercuPlan.Dock = DockStyle.Fill;
            _apercuPlan.Margin = new Padding(3, 0, 3, 3);
            _aide.SetToolTip(_apercuPlan, Langue.T("Flèches : feuille précédente ou suivante. Double-clic : agrandir."));
            Ajouter(col, Groupe(Langue.T("Aperçu"), _apercuPlan,
                Langue.T("Vues simplifiées ici : SolidWorks y met les vraies vues de l'assemblage. Double-clic pour agrandir.")));

            TableLayoutPanel contenu = Colonne1();
            _planVues = CasePlan(Langue.T("Vues d'ensemble cotées"), Langue.T("Vues de face, de gauche, de dessus et en 3D de la palette pleine, avec ses dimensions hors tout."));
            _planCouches = CasePlan(Langue.T("Plan de chaque couche"), Langue.T("Vue de dessus de chaque couche : meubles numérotés dans l'ordre de pose, face avant, coin de départ."));
            _planEtapes = CasePlan(Langue.T("Étapes de préparation"), Langue.T("Palette, cornières, couches, filmage, cerclage puis contrôle, dans l'ordre, avec les quantités et les cotes."));
            _planEclate = CasePlan(Langue.T("Vue éclatée avec repères"), Langue.T("Vue 3D de la palette avec les pièces écartées dans l'ordre de montage, et des repères qui renvoient à la nomenclature."));
            _planNomenclature = CasePlan(Langue.T("Nomenclature"), Langue.T("Palette, meubles, cornières par longueur, film et cercles, avec leurs quantités. Avec la vue éclatée, elle est mise à côté de ses repères."));
            foreach (CheckBox c in new[] { _planVues, _planEclate, _planCouches, _planEtapes, _planNomenclature })
                Ajouter(contenu, c);
            Ajouter(col, Groupe(Langue.T("Contenu"), contenu));

            TableLayoutPanel f = Formulaire();
            _planFormat = new ComboBox();
            _planFormat.DropDownStyle = ComboBoxStyle.DropDownList;
            _planFormat.Font = Theme.Police;
            _planFormat.Items.AddRange(new object[] { Langue.T("A3 paysage"), Langue.T("A4 paysage"), Langue.T("Fond de plan par défaut") });
            _planFormat.Width = 170;
            _planFormat.Anchor = AnchorStyles.Left;
            _planFormat.SelectedIndexChanged += delegate { ActiverFondPlan(); MettreAJourApercuPlan(); };
            Ligne(f, Langue.T("Format"), _planFormat,
                Langue.T("A3 ou A4 : feuille avec le cadre et le cartouche de l'add-in, ou avec le fond de plan importé ci-dessous.\n")
                + Langue.T("Fond de plan par défaut : celui du modèle de mise en plan par défaut de SolidWorks (son cartouche reçoit le titre par les propriétés)."));
            _planFond = Texte();
            _planFond.TextChanged += delegate { ActiverFondPlan(); MettreAJourApercuPlan(); };
            Ligne(f, Langue.T("Fond de plan"), LigneFichier(_planFond, ChoisirFondPlan, Langue.T("Importer un fond de plan SolidWorks (.slddrt)")),
                Langue.T("Fond de plan SolidWorks de votre entreprise (.slddrt), mis à la taille A3 ou A4 choisie. Vide : cadre et cartouche de l'add-in.\n")
                + Langue.T("Son cartouche peut reprendre les propriétés du document : $PRP:\"Titre\", \"Modèle\", \"Palette\", \"Nombre de meubles\", \"DessinePar\"."));
            _planCartoucheL = Nombre((decimal)ValidationDonnees.MaxLargeurCartouche);
            _planCartoucheL.Minimum = (decimal)ValidationDonnees.MinLargeurCartouche;
            _planCartoucheL.DecimalPlaces = 0;
            _planCartoucheL.Increment = 5;
            _planCartoucheL.Width = 60;
            _planCartoucheH = Nombre((decimal)ValidationDonnees.MaxHauteurCartouche);
            _planCartoucheH.Minimum = (decimal)ValidationDonnees.MinHauteurCartouche;
            _planCartoucheH.DecimalPlaces = 0;
            _planCartoucheH.Increment = 5;
            _planCartoucheH.Width = 60;
            _planCartoucheL.ValueChanged += delegate { MettreAJourApercuPlan(); };
            _planCartoucheH.ValueChanged += delegate { MettreAJourApercuPlan(); };
            FlowLayoutPanel zone = Flux();
            zone.WrapContents = false;
            Label fois = new EtiquettePM();
            fois.Text = "×";
            fois.AutoSize = true;
            fois.Font = Theme.Police;
            fois.Margin = new Padding(2, 6, 2, 0);
            Label mm = new EtiquettePM();
            mm.Text = "mm";
            mm.AutoSize = true;
            mm.Font = Theme.Police;
            mm.Margin = new Padding(3, 6, 0, 0);
            zone.Controls.Add(_planCartoucheL);
            zone.Controls.Add(fois);
            zone.Controls.Add(_planCartoucheH);
            zone.Controls.Add(mm);
            Ligne(f, Langue.T("Cartouche"), zone,
                Langue.T("Largeur × hauteur du cartouche du fond, mesurées depuis le coin bas droit de la feuille (marge comprise) : ")
                + Langue.T("l'add-in ne dessine rien dans cette zone. Sert au fond importé et au fond de plan par défaut."));
            _planTitre = Texte();
            _planTitre.TextChanged += delegate { MettreAJourApercuPlan(); };
            Ligne(f, Langue.T("Titre"), _planTitre, Langue.T("Vide : « Préparation de palette — modèle (nombre de meubles) »."));
            _planDessinePar = Texte();
            _planDessinePar.TextChanged += delegate { MettreAJourApercuPlan(); };
            Ligne(f, Langue.T("Dessiné par"), _planDessinePar, Langue.T("Nom inscrit dans le cartouche et les propriétés du document (facultatif)."));
            Ajouter(col, Groupe(Langue.T("Feuille"), f));

            _planDossier = Texte();
            Ajouter(col, Groupe(Langue.T("Fichiers"), LigneFichier(_planDossier, ChoisirDossierPlans, Langue.T("Choisir le dossier des mises en plan")),
                Langue.T("L'assemblage de la palette pleine, celui de la vue éclatée et la mise en plan y sont enregistrés (« Palette Commode 20 meubles.SLDASM », « … éclaté.SLDASM » et « .SLDDRW ») ; ")
                + Langue.T("si le nom est pris, un numéro est ajouté : rien n'est écrasé.")));
            return page;
        }

        private CheckBox CasePlan(string texte, string aide)
        {
            CheckBox c = new CasePM();
            c.Text = texte;
            c.AutoSize = true;
            c.Font = Theme.Police;
            c.Margin = new Padding(3, 2, 3, 2);
            c.CheckedChanged += delegate { MettreAJourApercuPlan(); };
            _aide.SetToolTip(c, aide);
            return c;
        }

        public static string DossierMiseEnPlanParDefaut
        {
            get { return Path.Combine(System.Environment.GetFolderPath(System.Environment.SpecialFolder.MyDocuments), "CalageMeubles", "Mises en plan"); }
        }

        private MiseEnPlanSpec LireMiseEnPlan()
        {
            MiseEnPlanSpec s = new MiseEnPlanSpec();
            s.VuesEnsemble = _planVues.Checked;
            s.VueEclatee = _planEclate.Checked;
            s.PlanCouches = _planCouches.Checked;
            s.Etapes = _planEtapes.Checked;
            s.Nomenclature = _planNomenclature.Checked;
            s.Format = (FormatFeuille)Math.Max(0, _planFormat.SelectedIndex);
            s.Titre = Saisie.EstVide(_planTitre.Text) ? null : _planTitre.Text.Trim();
            s.DessinePar = Saisie.EstVide(_planDessinePar.Text) ? null : _planDessinePar.Text.Trim();
            s.Dossier = Saisie.EstVide(_planDossier.Text) ? null : _planDossier.Text.Trim();
            s.FondDePlan = Saisie.EstVide(_planFond.Text) ? null : _planFond.Text.Trim();
            s.LargeurCartouche = Lire(_planCartoucheL);
            s.HauteurCartouche = Lire(_planCartoucheH);
            return s;
        }

        private void AppliquerMiseEnPlan(MiseEnPlanSpec s)
        {
            s = s ?? new MiseEnPlanSpec();
            _planPret = false;
            _planVues.Checked = s.VuesEnsemble;
            _planEclate.Checked = s.VueEclatee;
            _planCouches.Checked = s.PlanCouches;
            _planEtapes.Checked = s.Etapes;
            _planNomenclature.Checked = s.Nomenclature;
            int format = (int)s.Format;
            _planFormat.SelectedIndex = format >= 0 && format < _planFormat.Items.Count ? format : 0;
            _planTitre.Text = s.Titre ?? "";
            _planDessinePar.Text = s.DessinePar ?? "";
            _planDossier.Text = string.IsNullOrWhiteSpace(s.Dossier) ? DossierMiseEnPlanParDefaut : s.Dossier;
            _planFond.Text = s.FondDePlan ?? "";
            _planCartoucheL.Value = Borne(s.LargeurCartouche, _planCartoucheL);
            _planCartoucheH.Value = Borne(s.HauteurCartouche, _planCartoucheH);
            ActiverFondPlan();
            _planPret = true;
            MettreAJourApercuPlan();
        }

        private static decimal Borne(double v, NumericUpDown n)
        {
            if (double.IsNaN(v) || double.IsInfinity(v))
                return n.Minimum;
            return Math.Max(n.Minimum, Math.Min(n.Maximum, (decimal)v));
        }

        /// <summary>Le fond importé ne sert qu'en A3 ou A4 ; la zone du cartouche, seulement sans le cadre de l'add-in.</summary>
        private void ActiverFondPlan()
        {
            if (_planFond == null || _planFormat == null)
                return;
            bool modele = _planFormat.SelectedIndex == (int)FormatFeuille.Modele;
            _planFond.Enabled = !modele;
            bool zone = modele || !Saisie.EstVide(_planFond.Text);
            _planCartoucheL.Enabled = zone;
            _planCartoucheH.Enabled = zone;
        }

        private void ChoisirFondPlan()
        {
            using (OpenFileDialog dialogue = new OpenFileDialog())
            {
                dialogue.Title = Langue.T("Fond de plan SolidWorks à importer");
                dialogue.Filter = Langue.T("Fonds de plan SolidWorks (*.slddrt)|*.slddrt");
                string actuel = _planFond.Text.Trim();
                if (File.Exists(actuel))
                    dialogue.FileName = actuel;
                else
                {
                    string fonds = Path.Combine(System.Environment.GetFolderPath(System.Environment.SpecialFolder.CommonApplicationData),
                        "SOLIDWORKS", "SOLIDWORKS 2026", "lang", "french", "sheetformat");
                    if (Directory.Exists(fonds))
                        dialogue.InitialDirectory = fonds;
                }
                if (dialogue.ShowDialog(this) == DialogResult.OK)
                    _planFond.Text = dialogue.FileName;
            }
        }

        private void ChoisirDossierPlans()
        {
            string choisi = ChoisirDossier(Langue.T("Dossier où enregistrer l'assemblage et la mise en plan"), _planDossier.Text, DossierMiseEnPlanParDefaut);
            if (choisi != null)
                _planDossier.Text = choisi;
        }

        /// <summary>Redessine l'aperçu des feuilles : modèle choisi, contenu coché, format, titre.</summary>
        private void MettreAJourApercuPlan()
        {
            if (!_planPret || _apercuPlan == null)
                return;
            if (_resultat == null || _donnees == null)
            {
                _apercuPlan.Vider(Langue.T("Calculez le colisage (bouton « Calculer ») pour voir l'aperçu de la mise en plan."));
                return;
            }
            int i = _modelePlan.SelectedIndex;
            if (i < 0 || i >= _generables.Count)
            {
                _apercuPlan.Vider(Langue.T("Aucun modèle ne tient sur la palette : il n'y a rien à mettre en plan."));
                return;
            }
            MiseEnPlanSpec spec = LireMiseEnPlan();
            if (!spec.Actif)
            {
                _apercuPlan.Vider(Langue.T("Cochez au moins un contenu à mettre dans la mise en plan."));
                return;
            }
            DossierPreparation dossier = DossierPalette(_generables[i], spec.Titre);
            if (dossier == null)
                _apercuPlan.Vider(Langue.T("Ce modèle ne tient pas sur la palette."));
            else
                _apercuPlan.Definir(dossier, _donnees.Cornieres, spec);
        }

        /// <summary>Images des feuilles de l'aperçu (CalageMeubles.Apercu.exe --capture) ; retourne le nombre de feuilles.</summary>
        public int ExporterApercuMiseEnPlan(string dossier, string prefixe, int largeurPixels)
        {
            for (int i = 0; i < _apercuPlan.NombreFeuilles; i++)
                using (Bitmap image = _apercuPlan.Image(i, largeurPixels))
                    image.Save(Path.Combine(dossier, string.Format("{0}{1}.png", prefixe, i + 1)), System.Drawing.Imaging.ImageFormat.Png);
            return _apercuPlan.NombreFeuilles;
        }

        // ------------------------------------------------------------------ Message et état

        private void Statut(string texte)
        {
            Statut(TypeMessage.Info, texte);
        }

        private void Statut(TypeMessage type, string texte)
        {
            if (_zoneMessage != null)
                _zoneMessage.Afficher(type, texte);
        }

        private Label Message()
        {
            Label l = new EtiquettePM();
            l.AutoSize = true;
            l.ForeColor = Theme.Rouge;
            l.Font = Theme.Police;
            l.Visible = false;
            l.Margin = new Padding(3, 2, 3, 4);
            _messages.Add(l);
            return l;
        }

        private void AfficherMessage(Label l, string texte)
        {
            l.Text = texte ?? "";
            l.Visible = !string.IsNullOrEmpty(texte);
            AjusterMessages();
        }

        /// <summary>Les messages passent à la ligne selon la largeur du volet.</summary>
        private void AjusterMessages()
        {
            int largeur = Math.Max(120, ClientSize.Width - 56);
            // Seulement si la largeur change : chaque affectation relance la mise en page de tout le panneau.
            foreach (Label l in _messages)
                if (l.MaximumSize.Width != largeur)
                    l.MaximumSize = new Size(largeur, 0);
        }

        // ------------------------------------------------------------------ Briques de mise en page

        private static TableLayoutPanel Colonne1()
        {
            TableLayoutPanel t = new TableLayoutPanel();
            t.ColumnCount = 1;
            t.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
            t.AutoSize = true;
            t.AutoSizeMode = AutoSizeMode.GrowAndShrink;
            t.Dock = DockStyle.Fill;
            t.Margin = new Padding(0);
            t.Padding = new Padding(0);
            return t;
        }

        private static void Ajouter(TableLayoutPanel t, Control c)
        {
            int ligne = t.RowCount;
            t.RowCount = ligne + 1;
            if (t.RowStyles.Count < t.RowCount)
                t.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            t.Controls.Add(c, 0, ligne);
        }

        /// <summary>Page qui défile : une colonne de groupes en haut d'un panneau à barre de défilement.</summary>
        private static Panel PageDefilante(out TableLayoutPanel colonne)
        {
            Panel page = new Panel();
            page.AutoScroll = true;
            page.BackColor = Theme.FondContenu;
            colonne = Colonne1();
            colonne.Dock = DockStyle.Top;
            page.Controls.Add(colonne);
            return page;
        }

        /// <summary>Groupe repliable dont le contenu est « controle », avec éventuellement une note grise en tête.</summary>
        private GroupePM Groupe(string titre, Control controle, string note = null)
        {
            GroupePM g = GroupePM.Auto(titre, true);
            g.Dock = DockStyle.Fill;
            TableLayoutPanel t = Colonne1();
            t.Dock = DockStyle.Top;
            if (!string.IsNullOrEmpty(note))
            {
                Label l = Etiquette(note);
                l.ForeColor = Theme.TexteDoux;
                l.Font = Theme.PolicePetite;
                l.Margin = new Padding(3, 0, 3, 4);
                _messages.Add(l);
                Ajouter(t, l);
            }
            Ajouter(t, controle);
            g.Contenu.Controls.Add(t);
            return g;
        }

        private static TableLayoutPanel Formulaire()
        {
            TableLayoutPanel t = new TableLayoutPanel();
            t.ColumnCount = 2;
            t.AutoSize = true;
            t.AutoSizeMode = AutoSizeMode.GrowAndShrink;
            t.Dock = DockStyle.Top;
            t.Margin = new Padding(0);
            t.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
            t.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
            return t;
        }

        private void Ligne(TableLayoutPanel t, string libelle, Control champ, string aide)
        {
            int ligne = t.RowCount;
            t.RowCount = ligne + 1;
            t.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            Label etiquette = Etiquette(Unites.Libelle(libelle, _courant.Longueur, _courant.Masse));
            t.Controls.Add(etiquette, 0, ligne);
            t.Controls.Add(champ, 1, ligne);
            if (aide != null)
            {
                _aide.SetToolTip(etiquette, aide);
                _aide.SetToolTip(champ, aide);
            }
        }

        /// <summary>Champ texte et petit bouton dossier, sur une ligne.</summary>
        private TableLayoutPanel LigneFichier(TextBox champ, Action choisir, string aide)
        {
            TableLayoutPanel t = new TableLayoutPanel();
            t.ColumnCount = 2;
            t.AutoSize = true;
            t.Dock = DockStyle.Top;
            t.Margin = new Padding(0);
            t.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
            t.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
            champ.Dock = DockStyle.Fill;
            champ.Margin = new Padding(3, 2, 0, 2);
            t.Controls.Add(champ, 0, 0);
            t.Controls.Add(BoutonCarre(Dessin.IconeDossier, choisir, aide), 1, 0);
            return t;
        }

        /// <summary>
        /// Ligne de contrôles côte à côte. Sans retour à la ligne : avec, Windows calcule la hauteur comme si
        /// tout passait à la ligne et réserve de la place vide sous la ligne.
        /// </summary>
        private static FlowLayoutPanel Flux()
        {
            FlowLayoutPanel f = new FlowLayoutPanel();
            f.Dock = DockStyle.Fill;
            f.AutoSize = true;
            f.AutoSizeMode = AutoSizeMode.GrowAndShrink;
            f.WrapContents = false;
            f.Margin = new Padding(0);
            return f;
        }

        private static Label Etiquette(string texte)
        {
            Label l = new EtiquettePM();
            l.UseCompatibleTextRendering = false;
            l.Text = texte;
            l.AutoSize = true;
            l.Font = Theme.Police;
            l.ForeColor = Theme.Texte;
            l.Anchor = AnchorStyles.Left;
            l.Margin = new Padding(3, 6, 6, 3);
            return l;
        }

        private static TextBox Texte()
        {
            TextBox t = new TextBox();
            t.Dock = DockStyle.Fill;
            t.Margin = new Padding(3, 3, 3, 3);
            StylePM.Champ(t);
            return t;
        }

        private static NumericUpDown Nombre(decimal maximum)
        {
            NumericUpDown n = new NumericUpDown();
            n.Minimum = 0;
            n.Maximum = maximum;
            n.DecimalPlaces = 1;
            n.Increment = 10;
            n.Width = 90;
            n.TextAlign = HorizontalAlignment.Right;
            n.Anchor = AnchorStyles.Left;
            StylePM.Champ(n);
            return n;
        }

        private static void Valeur(NumericUpDown n, double valeur)
        {
            // Champs de longueur et de masse : valeur reçue en mm ou en kg, affichée dans l'unité choisie.
            if (_champsLongueur.Contains(n))
                valeur = Unites.Arrondi(Unites.VersSaisie(valeur, _courant.Longueur), n.DecimalPlaces);
            else if (_champsMasse.Contains(n))
                valeur = Unites.Arrondi(Unites.VersSaisie(valeur, _courant.Masse), n.DecimalPlaces);
            decimal v = double.IsNaN(valeur) ? 0 : (decimal)Math.Max(-1e9, Math.Min(1e9, valeur));
            n.Value = Math.Max(n.Minimum, Math.Min(n.Maximum, v));
        }

        private void ColonneGrille(string nom, string titre, int largeur, string aide)
        {
            DataGridViewTextBoxColumn c = new DataGridViewTextBoxColumn();
            c.Name = nom;
            c.HeaderText = Unites.Libelle(titre, _courant.Longueur, _courant.Masse);
            c.Width = largeur;
            c.ToolTipText = aide;
            c.SortMode = DataGridViewColumnSortMode.NotSortable;
            if (nom != ColNom && nom != ColFichier)
                c.DefaultCellStyle.Alignment = DataGridViewContentAlignment.MiddleRight;
            _grille.Columns.Add(c);
        }

        private void ColonneCase(string nom, string titre, int largeur, string aide)
        {
            DataGridViewCheckBoxColumn c = new DataGridViewCheckBoxColumn();
            c.Name = nom;
            c.HeaderText = Unites.Libelle(titre, _courant.Longueur, _courant.Masse);
            c.Width = largeur;
            c.ToolTipText = aide;
            c.SortMode = DataGridViewColumnSortMode.NotSortable;
            _grille.Columns.Add(c);
        }

        private static string Texte(DataGridViewRow ligne, string colonne)
        {
            return Convert.ToString(ligne.Cells[colonne].Value) ?? "";
        }

        private static double Nombre(DataGridViewRow ligne, string colonne)
        {
            double v;
            Saisie.LireNombre(Texte(ligne, colonne), out v);
            return v;
        }

        private static int? EntierFacultatif(DataGridViewRow ligne, string colonne)
        {
            string texte = Texte(ligne, colonne);
            int v;
            if (Saisie.EstVide(texte) || !Saisie.LireEntier(texte, out v))
                return null;
            return v;
        }

        /// <summary>Remet les réglages d'un onglet (Cornière, Filmage, Cerclage ou Mise en plan) à leurs valeurs par défaut.</summary>
        public void EffacerOnglet(int onglet)
        {
            switch (onglet)
            {
                case OngletCorniere: AppliquerCornieres(new CornieresSpec()); break;
                case OngletFilmage: AppliquerFilmage(new FilmageSpec()); break;
                case OngletCerclage: AppliquerCerclage(new CerclageSpec()); break;
                case OngletMiseEnPlan: AppliquerMiseEnPlan(new MiseEnPlanSpec()); break;
                case OngletEtiquettes: AppliquerEtiquettes(_etiqPalette, new EtiquettesSpec()); break;
                case OngletExport: EffacerExport(_exportPalette); break;
                case EffacerKitExport: EffacerExport(_exportKit); break;
                case EffacerKitPanneaux:
                case EffacerKitMousse:
                case EffacerKitCarton:
                case EffacerKitCerclage:
                case EffacerKitMiseEnPlan:
                case EffacerKitEtiquettes: EffacerKit(onglet); break;
            }
        }

        /// <summary>Bouton « Effacer » en tête d'un onglet : remet ses réglages aux valeurs par défaut, après confirmation.</summary>
        private Control BoutonEffacer(string nom, int onglet)
        {
            BoutonPM b = Bouton(Langue.T("Effacer l'onglet"), (g, r) => Dessin.Corbeille(g, r, Theme.Rouge), delegate
            {
                if (MessageBox.Show(this, string.Format(Langue.T("Effacer toutes les données de l'onglet « {0} » ?\n\nSes réglages reviennent aux valeurs par défaut. Le profil enregistré ne change pas tant que vous ne l'enregistrez pas."), nom),
                    Langue.T(Titre), MessageBoxButtons.YesNo, MessageBoxIcon.Question) != DialogResult.Yes)
                    return;
                EffacerOnglet(onglet);
                Statut(TypeMessage.Succes, string.Format(Langue.T("Onglet « {0} » effacé. Cliquez sur « Calculer » pour mettre les résultats à jour."), nom));
            }, string.Format(Langue.T("Remet tous les réglages de l'onglet « {0} » à leurs valeurs par défaut (une confirmation est demandée)."), nom));
            b.Anchor = AnchorStyles.Right;
            b.Margin = new Padding(3, 0, 3, 6);
            return b;
        }

        private BoutonPM Bouton(string texte, Action<Graphics, RectangleF> icone, Action action, string aide)
        {
            BoutonPM b = new BoutonPM(texte, icone);
            b.MinimumSize = new Size(0, 30);
            b.Click += delegate { Executer(action); };
            if (aide != null)
                _aide.SetToolTip(b, aide);
            return b;
        }

        private BoutonIcone BoutonCarre(Action<Graphics, RectangleF> icone, Action action, string aide)
        {
            BoutonIcone b = new BoutonIcone(icone);
            b.Click += delegate { Executer(action); };
            _aide.SetToolTip(b, aide);
            return b;
        }
    }
}
