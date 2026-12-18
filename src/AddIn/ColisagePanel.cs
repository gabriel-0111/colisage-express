using System;
using System.Collections.Generic;
using System.Drawing;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Windows.Forms;
using CalageMeubles.Commun;
using CalageMeubles.Core;

namespace CalageMeubles.AddIn
{
    /// <summary>
    /// Panneau de l'add-in (volet des tâches SolidWorks) : logique (saisie, calcul, profils, génération).
    /// L'interface, dans le style du PropertyManager de SolidWorks, est construite dans ColisagePanel.Interface.cs.
    /// </summary>
    public partial class ColisagePanel : UserControl
    {
        public const string Titre = "Colisage Express";

        /// <summary>Au-delà, une confirmation est demandée avant d'insérer les meubles dans SolidWorks.</summary>
        private const int SeuilConfirmation = 60;

        private const string ColNom = "Nom";
        private const string ColLongueur = "Longueur";
        private const string ColLargeur = "Largeur";
        private const string ColHauteur = "Hauteur";
        private const string ColPoids = "Poids";
        private const string ColQuantite = "Quantite";
        private const string ColRotation = "Rotation";
        private const string ColCouchage = "Couchage";
        private const string ColNiveaux = "Niveaux";
        private const string ColMax = "MaximumParPalette";
        private const string ColCdg = "HauteurCdg";
        private const string ColFichier = "Fichier";

        private static readonly string[] ColonnesSaisies = { ColNom, ColLongueur, ColLargeur, ColHauteur, ColPoids, ColQuantite, ColNiveaux, ColMax, ColCdg };

        private readonly IServiceSolidWorks _solidWorks;
        private readonly GestionnaireProfils _profils;
        private readonly ToolTip _aide = new ToolTip();
        private readonly ErrorProvider _erreurs = new ErrorProvider();
        private readonly List<Label> _messages = new List<Label>();

        private ComboBox _profil;
        private TextBox _paletteNom, _fichierPalette, _maxGlobal, _rapport;
        private NumericUpDown _longueur, _largeur, _hauteurPlateau, _poidsPalette, _hauteurMax, _chargeMax, _debord, _hauteurMaxCdg, _decalageMaxCdg, _jeu;
        private Label _messageMaxGlobal, _messageGrille;
        private DataGridView _grille, _synthese;
        private ComboBox _modeleAGenerer, _depart;
        private CheckBox _cornAngle, _cornCote, _cornDessus;
        private RadioButton _cornCharge, _cornMeuble;
        private NumericUpDown _cornAile, _cornEpaisseur;
        private TextBox _cornDossier;
        private SchemaCornieres _schema;
        private NumericUpDown _cercLongueur, _cercLargeur, _cercHorizontal, _cercLargeurFeuillard, _cercEpaisseur;
        private TextBox _cercDossier;
        private RadioButton _cercSousPlateau, _cercSousPalette;
        private NumericUpDown _cercProfondeurLongueur, _cercProfondeurLargeur;
        private SchemaCerclage _schemaCerclage;
        private CheckBox _filmCotes, _filmDessus;
        private NumericUpDown _filmEpaisseur, _filmCouchesCotes, _filmCouchesDessus;
        private TextBox _filmDossier;
        private SchemaFilmage _schemaFilm;
        private ComboBox _modelePlan, _planFormat;
        private CheckBox _planVues, _planEclate, _planCouches, _planEtapes, _planNomenclature;
        private TextBox _planFond;
        private NumericUpDown _planCartoucheL, _planCartoucheH;
        private TextBox _planTitre, _planDessinePar, _planDossier;
        private ApercuMiseEnPlan _apercuPlan;
        /// <summary>Faux pendant que l'onglet Mise en plan se remplit : l'aperçu n'est redessiné qu'une fois, à la fin.</summary>
        private bool _planPret;

        private ResultatColisage _resultat;
        private DonneesColisage _donnees;
        private bool _occupe;
        private List<ResultatModele> _generables = new List<ResultatModele>();

        /// <param name="solidWorks">null hors de SolidWorks (aperçu) : l'import et la génération sont alors indisponibles.</param>
        public ColisagePanel(IServiceSolidWorks solidWorks, GestionnaireProfils profils)
        {
            _solidWorks = solidWorks;
            _profils = profils;
            _courant = ParametresAffichage.Charger(ParametresAffichage.FichierParDefaut);
            Theme.Appliquer((int)_courant.Theme, _courant.Points);
            Langue.Courante = _courant.LangueInterface;
            ServiceSolidWorks.ConfigurationsActives = !_courant.SansConfigurations;
            Font = Theme.Police;
            _erreurs.BlinkStyle = ErrorBlinkStyle.NeverBlink;
            _aide.AutoPopDelay = 20000;

            Construire();
            ConfigurerUnites();
            AppliquerProfil(new ProfilColisage());
            RafraichirProfils(null);
            Resize += delegate { AjusterMessages(); };
        }

        // ------------------------------------------------------------------ Nombre maximum de meubles par palette

        private bool VerifierMaxGlobal()
        {
            int? valeur;
            string erreur;
            bool ok = ValidationMaximum.Analyser(_maxGlobal.Text, ValidationMaximum.LibelleGlobal, out valeur, out erreur);
            _erreurs.SetError(_maxGlobal, ok ? "" : erreur);
            AfficherMessage(_messageMaxGlobal, ok ? null : erreur);
            return ok;
        }

        // ------------------------------------------------------------------ Tableau des meubles

        private void Grille_CellValidating(object sender, DataGridViewCellValidatingEventArgs e)
        {
            // On ne contrôle que ce que l'utilisateur vient de saisir : traverser une cellule vide ne bloque pas.
            if (e.RowIndex < 0 || !_grille.IsCurrentCellInEditMode)
                return;
            string colonne = _grille.Columns[e.ColumnIndex].Name;
            if (colonne == ColRotation || colonne == ColCouchage || colonne == ColFichier)
                return;

            DataGridViewRow ligne = _grille.Rows[e.RowIndex];
            string texte = Convert.ToString(e.FormattedValue);
            string nom = colonne == ColNom ? texte : Texte(ligne, ColNom);
            string erreur = ValiderCellule(colonne, texte, nom);
            if (erreur != null)
            {
                e.Cancel = true;
                ligne.ErrorText = erreur;
                AfficherMessage(_messageGrille, erreur + Langue.T(" (Échap pour annuler la saisie.)"));
            }
            else
            {
                ligne.ErrorText = "";
                AfficherMessage(_messageGrille, null);
            }
        }

        /// <summary>Après Échap (saisie annulée), l'ancienne valeur revient : on retire le message si elle est valide.</summary>
        private void Grille_CellEndEdit(object sender, DataGridViewCellEventArgs e)
        {
            if (e.RowIndex < 0)
                return;
            DataGridViewRow ligne = _grille.Rows[e.RowIndex];
            string colonne = _grille.Columns[e.ColumnIndex].Name;
            if (ValiderCellule(colonne, Texte(ligne, colonne), Texte(ligne, ColNom)) == null)
            {
                ligne.ErrorText = "";
                AfficherMessage(_messageGrille, null);
            }
        }

        private static string ValiderCellule(string colonne, string texte, string nomModele)
        {
            double nombre;
            int entier;
            switch (colonne)
            {
                case ColNom:
                    return Saisie.EstVide(texte) ? Langue.T("Modèle : le nom est obligatoire.") : null;
                case ColLongueur:
                case ColLargeur:
                case ColHauteur:
                    if (!Saisie.LireNombre(texte, out nombre) || nombre <= 0)
                        return Unites.Libelle(string.Format(Langue.T("{0} : saisissez un nombre supérieur à 0, en mm."), NomColonne(colonne)), _courant.Longueur, _courant.Masse);
                    return null;
                case ColPoids:
                    if (!Saisie.LireNombre(texte, out nombre) || nombre < 0)
                        return Unites.Libelle(Langue.T("Poids (kg) : saisissez un nombre positif (0 si inconnu)."), _courant.Longueur, _courant.Masse);
                    return null;
                case ColQuantite:
                    if (!Saisie.LireEntier(texte, out entier) || entier < 0)
                        return Langue.T("Quantité : saisissez un nombre entier positif ou nul.");
                    return null;
                case ColNiveaux:
                    if (Saisie.EstVide(texte))
                        return null;
                    if (!Saisie.LireEntier(texte, out entier) || entier < 1)
                        return Langue.T("Gerbage (niveaux max) : saisissez un nombre entier, au moins 1 (1 = non gerbable), ou laissez vide pour illimité.");
                    return null;
                case ColMax:
                {
                    int? valeur;
                    string erreur;
                    return ValidationMaximum.Analyser(texte, ValidationMaximum.LibelleModele(nomModele), out valeur, out erreur) ? null : erreur;
                }
                case ColCdg:
                    if (Saisie.EstVide(texte))
                        return null;
                    if (!Saisie.LireNombre(texte, out nombre) || nombre < 0)
                        return Unites.Libelle(Langue.T("CdG haut. (mm) : saisissez un nombre positif, ou laissez vide (mi-hauteur)."), _courant.Longueur, _courant.Masse);
                    return null;
                default:
                    return null;
            }
        }

        private static string NomColonne(string colonne)
        {
            switch (colonne)
            {
                case ColLongueur: return Unites.Libelle(Langue.T("Long. (mm)"), _courant.Longueur, _courant.Masse);
                case ColLargeur: return Unites.Libelle(Langue.T("Larg. (mm)"), _courant.Longueur, _courant.Masse);
                case ColHauteur: return Unites.Libelle(Langue.T("Haut. (mm)"), _courant.Longueur, _courant.Masse);
                default: return colonne;
            }
        }

        private void AjouterLigne(ModeleMeuble m)
        {
            DataGridViewRow ligne = _grille.Rows[_grille.Rows.Add()];
            ligne.Cells[ColNom].Value = m.Nom;
            ligne.Cells[ColQuantite].Value = m.Quantite.ToString(CultureInfo.InvariantCulture);
            ligne.Cells[ColMax].Value = Saisie.Entier(m.MaximumParPalette);
            ligne.Cells[ColLongueur].Value = m.Longueur > 0 ? Saisie.Nombre(VersSaisieL(m.Longueur)) : "";
            ligne.Cells[ColLargeur].Value = m.Largeur > 0 ? Saisie.Nombre(VersSaisieL(m.Largeur)) : "";
            ligne.Cells[ColHauteur].Value = m.Hauteur > 0 ? Saisie.Nombre(VersSaisieL(m.Hauteur)) : "";
            ligne.Cells[ColPoids].Value = Saisie.Nombre(VersSaisieM(m.Poids));
            ligne.Cells[ColRotation].Value = m.RotationAutorisee;
            ligne.Cells[ColCouchage].Value = m.CouchageAutorise;
            ligne.Cells[ColNiveaux].Value = Saisie.Entier(m.NiveauxMax);
            ligne.Cells[ColCdg].Value = m.HauteurCdg.HasValue ? Saisie.Nombre(VersSaisieL(m.HauteurCdg.Value)) : "";
            ligne.Cells[ColFichier].Value = m.FichierSolidWorks ?? "";
        }

        private void AjouterLigneVide()
        {
            ModeleMeuble m = new ModeleMeuble();
            m.Nom = Langue.T("Meuble ") + (_grille.Rows.Count + 1);
            AjouterLigne(m);
            _grille.CurrentCell = _grille.Rows[_grille.Rows.Count - 1].Cells[ColLongueur];
            _grille.Focus();
        }

        private void SupprimerLignes()
        {
            List<int> lignes = _grille.SelectedCells.Cast<DataGridViewCell>().Select(c => c.RowIndex).Distinct().OrderByDescending(i => i).ToList();
            if (lignes.Count == 0)
            {
                Informer(Langue.T("Sélectionnez une cellule de la ligne à supprimer."));
                return;
            }
            _grille.CancelEdit();
            foreach (int i in lignes)
                _grille.Rows.RemoveAt(i);
            AfficherMessage(_messageGrille, null);
        }

        private void AjouterModeleActif()
        {
            if (_solidWorks == null)
            {
                Informer(Langue.T("L'import du modèle actif n'est disponible que dans SolidWorks."));
                return;
            }
            InfosModeleSolidWorks infos;
            string erreur;
            if (!_solidWorks.LireModeleActif(out infos, out erreur))
            {
                Avertir(erreur);
                return;
            }

            double jeu = Lire(_jeu);
            ModeleMeuble m = new ModeleMeuble();
            m.Nom = infos.Nom;
            m.Longueur = Math.Round(infos.LongueurX + 2 * jeu, 1);
            m.Largeur = Math.Round(infos.LargeurZ + 2 * jeu, 1);
            m.Hauteur = Math.Round(infos.HauteurY + 2 * jeu, 1);
            m.Poids = Math.Round(infos.MasseKg, 2);
            m.Quantite = 1;
            m.HauteurCdg = infos.CdgDepuisBas.HasValue ? (double?)Math.Round(infos.CdgDepuisBas.Value + jeu, 1) : null;
            m.FichierSolidWorks = infos.Fichier;
            AjouterLigne(m);

            List<string> remarques = new List<string>();
            if (infos.MasseKg <= 0)
                remarques.Add(Langue.T("aucune masse lue (matériau non défini ?) : saisissez le poids du colis"));
            else
                remarques.Add(Langue.T("le poids lu est celui du meuble, sans l'emballage"));
            if (string.IsNullOrEmpty(infos.Fichier))
                remarques.Add(Langue.T("document non enregistré : l'assemblage ne pourra pas être généré pour ce modèle"));
            Statut(string.Format(Langue.T("« {0} » ajouté : {1}."), m.Nom, string.Join(" ; ", remarques)));
        }

        private List<ModeleMeuble> LireModeles(List<string> erreurs)
        {
            List<ModeleMeuble> modeles = new List<ModeleMeuble>();
            foreach (DataGridViewRow ligne in _grille.Rows)
            {
                if (ligne.IsNewRow)
                    continue;
                string nom = Texte(ligne, ColNom);
                string prefixe = string.Format(Langue.T("Ligne {0}{1} : "), ligne.Index + 1, Saisie.EstVide(nom) ? "" : " (" + nom.Trim() + ")");
                List<string> erreursLigne = new List<string>();
                foreach (string colonne in ColonnesSaisies)
                {
                    string erreur = ValiderCellule(colonne, Texte(ligne, colonne), nom);
                    if (erreur != null)
                        erreursLigne.Add(erreur);
                }
                ligne.ErrorText = erreursLigne.Count > 0 ? string.Join("\n", erreursLigne) : "";
                if (erreursLigne.Count > 0)
                {
                    erreurs.AddRange(erreursLigne.Select(e => prefixe + e));
                    continue;
                }

                ModeleMeuble m = new ModeleMeuble();
                m.Nom = nom.Trim();
                m.Longueur = Unites.DepuisSaisie(Nombre(ligne, ColLongueur), _courant.Longueur);
                m.Largeur = Unites.DepuisSaisie(Nombre(ligne, ColLargeur), _courant.Longueur);
                m.Hauteur = Unites.DepuisSaisie(Nombre(ligne, ColHauteur), _courant.Longueur);
                m.Poids = Unites.DepuisSaisie(Nombre(ligne, ColPoids), _courant.Masse);
                int quantite;
                Saisie.LireEntier(Texte(ligne, ColQuantite), out quantite);
                m.Quantite = quantite;
                object rotation = ligne.Cells[ColRotation].Value;
                m.RotationAutorisee = rotation is bool && (bool)rotation;
                object couchage = ligne.Cells[ColCouchage].Value;
                m.CouchageAutorise = couchage is bool && (bool)couchage;
                m.NiveauxMax = EntierFacultatif(ligne, ColNiveaux);
                int? maximum;
                string ignore;
                ValidationMaximum.Analyser(Texte(ligne, ColMax), ValidationMaximum.LibelleModele(nom), out maximum, out ignore);
                m.MaximumParPalette = maximum;
                m.HauteurCdg = Saisie.EstVide(Texte(ligne, ColCdg)) ? (double?)null : Unites.DepuisSaisie(Nombre(ligne, ColCdg), _courant.Longueur);
                string fichier = Texte(ligne, ColFichier);
                m.FichierSolidWorks = Saisie.EstVide(fichier) ? null : fichier;
                modeles.Add(m);
            }
            return modeles;
        }

        // ------------------------------------------------------------------ Lecture / écriture de la saisie

        private bool TerminerSaisieGrille(List<string> erreurs)
        {
            if (_grille.IsCurrentCellInEditMode && !_grille.EndEdit())
            {
                string detail = _grille.CurrentRow != null ? _grille.CurrentRow.ErrorText : "";
                erreurs.Add(Langue.T("La cellule en cours de saisie contient une valeur refusée. ") + detail);
                return false;
            }
            return true;
        }

        private PaletteSpec LirePalette()
        {
            PaletteSpec p = new PaletteSpec();
            p.Nom = _paletteNom.Text.Trim();
            p.Longueur = Lire(_longueur);
            p.Largeur = Lire(_largeur);
            p.HauteurPalette = Lire(_hauteurPlateau);
            p.PoidsPalette = Lire(_poidsPalette);
            p.HauteurMaxTotale = Lire(_hauteurMax);
            p.ChargeMax = Lire(_chargeMax);
            p.DebordMax = Lire(_debord);
            p.HauteurMaxCdg = Lire(_hauteurMaxCdg);
            p.ExcentrationMaxCdg = Lire(_decalageMaxCdg);
            p.Depart = _depart.SelectedIndex >= 0 ? (DepartPose)_depart.SelectedIndex : DepartPose.CoinAvantGauche;
            p.FichierSolidWorks = Saisie.EstVide(_fichierPalette.Text) ? null : _fichierPalette.Text.Trim();
            return p;
        }

        private int? LireMaxGlobal(List<string> erreurs)
        {
            int? valeur;
            string erreur;
            if (!ValidationMaximum.Analyser(_maxGlobal.Text, ValidationMaximum.LibelleGlobal, out valeur, out erreur))
                erreurs.Add(erreur);
            return valeur;
        }

        private bool LireDonnees(out DonneesColisage donnees, out List<string> erreurs)
        {
            erreurs = new List<string>();
            donnees = new DonneesColisage();
            if (!TerminerSaisieGrille(erreurs))
                return false;
            donnees.Palette = LirePalette();
            donnees.MaximumGlobalParPalette = LireMaxGlobal(erreurs);
            donnees.Modeles = LireModeles(erreurs);
            donnees.Cornieres = LireCornieres();
            donnees.Cerclage = LireCerclage();
            donnees.Filmage = LireFilmage();
            if (erreurs.Count == 0)
                erreurs.AddRange(ValidationDonnees.Verifier(donnees));
            return erreurs.Count == 0;
        }

        private bool LireProfil(string nom, out ProfilColisage profil, out List<string> erreurs)
        {
            erreurs = new List<string>();
            profil = new ProfilColisage();
            if (!TerminerSaisieGrille(erreurs))
                return false;
            profil.Nom = nom;
            profil.Palette = LirePalette();
            profil.MaximumGlobalParPalette = LireMaxGlobal(erreurs);
            profil.JeuEmballage = Lire(_jeu);
            profil.Modeles = LireModeles(erreurs);
            profil.Cornieres = LireCornieres();
            erreurs.AddRange(ValidationDonnees.VerifierCornieres(profil.Cornieres));
            profil.Cerclage = LireCerclage();
            erreurs.AddRange(ValidationDonnees.VerifierCerclage(profil.Cerclage));
            profil.Filmage = LireFilmage();
            erreurs.AddRange(ValidationDonnees.VerifierFilmage(profil.Filmage));
            profil.MiseEnPlan = LireMiseEnPlan();
            profil.Kit = LireKit();
            profil.Etiquettes = LireEtiquettes(_etiqPalette);
            erreurs.AddRange(CalculEtiquettes.Verifier(profil.Etiquettes));
            erreurs.AddRange(CalculEtiquettes.Verifier(profil.Kit.Etiquettes));
            erreurs.AddRange(ValidationDonnees.VerifierMiseEnPlan(profil.MiseEnPlan));
            return erreurs.Count == 0;
        }

        /// <summary>Remplit le panneau avec un profil (palette, maximum global, jeu, tableau des meubles).</summary>
        public void AppliquerProfil(ProfilColisage profil)
        {
            PaletteSpec p = profil.Palette ?? new PaletteSpec();
            _paletteNom.Text = p.Nom ?? "";
            Valeur(_longueur, p.Longueur);
            Valeur(_largeur, p.Largeur);
            Valeur(_hauteurPlateau, p.HauteurPalette);
            Valeur(_poidsPalette, p.PoidsPalette);
            Valeur(_hauteurMax, p.HauteurMaxTotale);
            Valeur(_chargeMax, p.ChargeMax);
            Valeur(_debord, p.DebordMax);
            Valeur(_hauteurMaxCdg, p.HauteurMaxCdg);
            Valeur(_decalageMaxCdg, p.ExcentrationMaxCdg);
            int depart = (int)p.Depart;
            _depart.SelectedIndex = depart >= 0 && depart < _depart.Items.Count ? depart : (int)DepartPose.CoinAvantGauche;
            _fichierPalette.Text = p.FichierSolidWorks ?? "";

            _maxGlobal.Text = Saisie.Entier(profil.MaximumGlobalParPalette);
            Valeur(_jeu, profil.JeuEmballage);
            AppliquerCornieres(profil.Cornieres);
            AppliquerCerclage(profil.Cerclage);
            AppliquerFilmage(profil.Filmage);
            AppliquerMiseEnPlan(profil.MiseEnPlan);
            AppliquerKit(profil.Kit);
            AppliquerEtiquettes(_etiqPalette, profil.Etiquettes);

            _grille.CancelEdit();
            _grille.Rows.Clear();
            if (profil.Modeles != null)
                foreach (ModeleMeuble m in profil.Modeles)
                    if (m != null)
                        AjouterLigne(m);
            AfficherMessage(_messageGrille, null);

            ViderResultats();
            if (!string.IsNullOrWhiteSpace(profil.Nom))
                _profil.Text = profil.Nom;
        }

        // ------------------------------------------------------------------ Calcul et résultats

        public void Calculer()
        {
            DonneesColisage donnees;
            List<string> erreurs;
            if (!LireDonnees(out donnees, out erreurs))
            {
                Statut(TypeMessage.Erreur, Langue.T("Calcul impossible : ") + (erreurs.Count > 0 ? erreurs[0] : Langue.T("données incomplètes."))
                    + (erreurs.Count > 1 ? string.Format(Langue.T(" (+ {0} autre(s) point(s))"), erreurs.Count - 1) : ""));
                Avertir(Langue.T("Calcul impossible"), erreurs);
                if (!VerifierMaxGlobal())
                {
                    OngletActif = OngletColisage;
                    _maxGlobal.Focus();
                }
                return;
            }

            _donnees = donnees;
            _resultat = MoteurColisage.Calculer(donnees);
            AfficherResultats();
            OngletActif = OngletResultats;
            Statut(TypeMessage.Succes, string.Format(Langue.T("Calcul terminé : {0} palette(s) au total. Détail dans l'onglet Résultats."), _resultat.NombreTotalPalettes));
        }

        private void AfficherResultats()
        {
            _synthese.Rows.Clear();
            _modeleAGenerer.Items.Clear();
            _modelePlan.Items.Clear();
            _generables = new List<ResultatModele>();

            foreach (ResultatModele r in _resultat.Modeles)
            {
                int i = _synthese.Rows.Add(
                    r.Modele.Nom,
                    r.MaximumDemande.HasValue ? r.MaximumDemande.Value.ToString(CultureInfo.InvariantCulture) : Langue.T("aucun"),
                    r.MaximumPossible,
                    r.RetenuParPalette,
                    r.ContraintesLimitantes.Count > 0 ? TexteResultats.ListeContraintes(r) : "—",
                    r.Erreur != null ? Langue.T("impossible") : r.NombrePalettes.ToString(CultureInfo.InvariantCulture),
                    Orientations.Nom(r.Orientation));
                DataGridViewRow ligne = _synthese.Rows[i];
                foreach (DataGridViewCell c in ligne.Cells)
                    c.ToolTipText = r.Synthese + (r.Erreur != null ? "\n" + r.Erreur : "");
                if (r.Erreur != null)
                    ligne.DefaultCellStyle.ForeColor = Color.Firebrick;
                else if (r.Avertissements.Count > 0)
                    ligne.DefaultCellStyle.ForeColor = Color.DarkOrange;

                // Une palette pleine se génère dès que le modèle tient sur la palette, quelle que soit la quantité.
                if (r.Erreur == null && r.RetenuParPalette > 0)
                {
                    _generables.Add(r);
                    _modeleAGenerer.Items.Add(r.Modele.Nom);
                    _modelePlan.Items.Add(r.Modele.Nom);
                    _modeleEtiquettes.Items.Add(r.Modele.Nom);
                }
            }
            if (_modeleAGenerer.Items.Count > 0)
                _modeleAGenerer.SelectedIndex = 0;
            _rapport.Text = TexteResultats.Rapport(_resultat, _donnees);
            MettreAJourApercuPlan();
            MettreAJourEtiquettes(_etiqPalette);
        }

        private void ViderResultats()
        {
            _resultat = null;
            _donnees = null;
            _generables = new List<ResultatModele>();
            if (_synthese != null)
                _synthese.Rows.Clear();
            if (_modeleAGenerer != null)
                _modeleAGenerer.Items.Clear();
            if (_modelePlan != null)
                _modelePlan.Items.Clear();
            if (_modeleEtiquettes != null)
                _modeleEtiquettes.Items.Clear();
            MettreAJourEtiquettes(_etiqPalette);
            if (_rapport != null)
                _rapport.Text = Langue.T("Saisissez les meubles dans l'onglet Colisage puis cliquez sur « Calculer ».");
            MettreAJourApercuPlan();
        }

        private void SynchroniserModeleAGenerer()
        {
            if (_resultat == null || _synthese.CurrentRow == null)
                return;
            int index = _synthese.CurrentRow.Index;
            if (index < 0 || index >= _resultat.Modeles.Count)
                return;
            int position = _generables.IndexOf(_resultat.Modeles[index]);
            if (position >= 0)
                _modeleAGenerer.SelectedIndex = position;
        }

        private void GenererAssemblage()
        {
            if (_solidWorks == null)
            {
                Informer(Langue.T("La génération de l'assemblage n'est disponible que dans SolidWorks."));
                return;
            }
            if (_resultat == null || _modeleAGenerer.SelectedIndex < 0 || _modeleAGenerer.SelectedIndex >= _generables.Count)
            {
                Informer(Langue.T("Lancez d'abord le calcul, puis choisissez un modèle."));
                return;
            }

            // Palette pleine : le nombre retenu par palette (maximum possible, plafonné par le maximum saisi).
            ResultatModele r = _generables[_modeleAGenerer.SelectedIndex];
            PalettePleine c = CalculPreparation.Contenu(r, _donnees);
            CornieresSpec reglages;
            FilmageSpec filmage;
            CerclageSpec cerclage;
            if (!PreparerGeneration(r, c, out reglages, out filmage, out cerclage))
                return;
            Statut(string.Format(Langue.T("Génération de l'assemblage ({0} meubles, {1} cornières{2}, {3} cercles)…"),
                c.Positions.Count, c.Cornieres.Count, c.Film != null ? Langue.T(", le film") : "", c.Cercles.Count));
            Refresh();
            string message;
            bool ok = _solidWorks.GenererAssemblage(r.Modele, _donnees.Palette, c.Positions, c.Cornieres, reglages, c.Film, filmage, c.Cercles, cerclage, EtiquettesPalette(r, c), out message);
            Statut(ok ? TypeMessage.Succes : TypeMessage.Avertissement, ok ? Langue.T("Assemblage généré dans SolidWorks.") : Langue.T("Génération interrompue : ") + message);
            if (ok)
                Informer(message);
            else
                Avertir(message);
        }

        /// <summary>
        /// Avant d'insérer une palette pleine dans SolidWorks : confirmation si elle compte beaucoup de pièces,
        /// et dossiers par défaut des pièces générées. Faux si l'utilisateur renonce.
        /// </summary>
        private bool PreparerGeneration(ResultatModele r, PalettePleine c, out CornieresSpec reglages, out FilmageSpec filmage, out CerclageSpec cerclage)
        {
            reglages = _donnees.Cornieres ?? new CornieresSpec();
            filmage = _donnees.Filmage ?? new FilmageSpec();
            cerclage = _donnees.Cerclage ?? new CerclageSpec();
            int nombre = c.Positions.Count;
            if (nombre + c.Cornieres.Count + c.Cercles.Count > SeuilConfirmation && MessageBox.Show(this,
                    string.Format(Langue.T("La palette compte {0} « {1} »{2}{3} : leur insertion peut prendre un moment. Continuer ?"),
                        nombre, r.Modele.Nom, c.Cornieres.Count > 0 ? ", " + c.Cornieres.Count + Langue.T(" cornières") : "",
                        c.Cercles.Count > 0 ? ", " + c.Cercles.Count + Langue.T(" cercles") : ""),
                    Langue.T(Titre), MessageBoxButtons.YesNo, MessageBoxIcon.Question) != DialogResult.Yes)
                return false;

            if (c.Cornieres.Count > 0 && string.IsNullOrEmpty(reglages.Dossier))
            {
                reglages = reglages.Copier();
                reglages.Dossier = DossierCornieresParDefaut;
            }
            if (c.Cercles.Count > 0 && string.IsNullOrEmpty(cerclage.Dossier))
            {
                cerclage = cerclage.Copier();
                cerclage.Dossier = DossierCerclageParDefaut;
            }
            if (c.Film != null && string.IsNullOrEmpty(filmage.Dossier))
            {
                filmage = filmage.Copier();
                filmage.Dossier = DossierFilmageParDefaut;
            }
            return true;
        }

        private void CreerMiseEnPlan()
        {
            if (_solidWorks == null)
            {
                Informer(Langue.T("La création de la mise en plan n'est disponible que dans SolidWorks."));
                return;
            }
            if (_resultat == null || _modelePlan.SelectedIndex < 0 || _modelePlan.SelectedIndex >= _generables.Count)
            {
                Informer(Langue.T("Lancez d'abord le calcul, puis choisissez un modèle."));
                return;
            }
            MiseEnPlanSpec spec = LireMiseEnPlan();
            List<string> erreurs = ValidationDonnees.VerifierMiseEnPlan(spec);
            if (!spec.Actif)
                erreurs.Insert(0, Langue.T("Cochez au moins un contenu dans le groupe « Contenu » de l'onglet Mise en plan."));
            if (erreurs.Count > 0)
            {
                Avertir(Langue.T("Mise en plan impossible"), erreurs);
                return;
            }

            ResultatModele r = _generables[_modelePlan.SelectedIndex];
            DossierPreparation dossier = DossierPalette(r, spec.Titre);
            CornieresSpec reglages;
            FilmageSpec filmage;
            CerclageSpec cerclage;
            if (dossier == null || !PreparerGeneration(r, dossier.Contenu, out reglages, out filmage, out cerclage))
                return;
            if (string.IsNullOrEmpty(spec.Dossier))
                spec.Dossier = DossierMiseEnPlanParDefaut;
            Statut(string.Format(Langue.T("Création de la mise en plan : assemblage de {0} « {1} », puis les feuilles…"), dossier.NombreMeubles, r.Modele.Nom));
            Refresh();
            string message;
            bool ok = _solidWorks.CreerMiseEnPlan(r.Modele, _donnees.Palette, dossier, reglages, filmage, cerclage, spec, out message);
            Statut(ok ? TypeMessage.Succes : TypeMessage.Avertissement, ok ? Langue.T("Mise en plan créée dans SolidWorks.") : Langue.T("Mise en plan interrompue : ") + message);
            if (ok)
                Informer(message);
            else
                Avertir(message);
        }

        // ------------------------------------------------------------------ Profils

        private void RafraichirProfils(string selection)
        {
            _profil.Items.Clear();
            try
            {
                foreach (string nom in _profils.Lister())
                    _profil.Items.Add(nom);
            }
            catch (Exception ex)
            {
                if (!(ex is IOException) && !(ex is UnauthorizedAccessException))
                    throw;
                Statut(TypeMessage.Erreur, Langue.T("Liste des profils illisible : ") + ex.Message);
            }
            if (selection != null)
                _profil.Text = selection;
        }

        private void Charger()
        {
            string nom = _profil.Text.Trim();
            if (nom.Length == 0)
            {
                Informer(Langue.T("Choisissez un profil dans la liste « Profil »."));
                return;
            }
            try
            {
                AppliquerProfil(_profils.Charger(nom));
                Statut(TypeMessage.Succes, string.Format(Langue.T("Profil « {0} » chargé."), nom));
            }
            catch (ProfilInvalideException ex)
            {
                Avertir(ex.Message);
            }
            catch (IOException ex)
            {
                Avertir(Langue.T("Lecture du profil impossible : ") + ex.Message);
            }
            catch (UnauthorizedAccessException ex)
            {
                Avertir(Langue.T("Lecture du profil impossible : ") + ex.Message);
            }
        }

        private void Enregistrer()
        {
            string nom = _profil.Text.Trim();
            try
            {
                GestionnaireProfils.VerifierNom(nom);
            }
            catch (ProfilInvalideException ex)
            {
                Avertir(ex.Message + Langue.T(" Tapez-le dans la liste « Profil »."));
                return;
            }

            ProfilColisage profil;
            List<string> erreurs;
            if (!LireProfil(nom, out profil, out erreurs))
            {
                Avertir(Langue.T("Le profil n'a pas été enregistré"), erreurs);
                return;
            }
            if (_profils.Existe(nom) && MessageBox.Show(this, string.Format(Langue.T("Remplacer le profil « {0} » ?"), nom), Titre,
                    MessageBoxButtons.YesNo, MessageBoxIcon.Question) != DialogResult.Yes)
                return;

            try
            {
                _profils.Enregistrer(profil);
                RafraichirProfils(nom);
                Statut(TypeMessage.Succes, string.Format(Langue.T("Profil « {0} » enregistré."), nom));
            }
            catch (ProfilInvalideException ex)
            {
                Avertir(ex.Message);
            }
            catch (IOException ex)
            {
                Avertir(Langue.T("Enregistrement du profil impossible : ") + ex.Message);
            }
            catch (UnauthorizedAccessException ex)
            {
                Avertir(Langue.T("Enregistrement du profil impossible : ") + ex.Message);
            }
        }

        private void SupprimerProfil()
        {
            string nom = _profil.Text.Trim();
            if (nom.Length == 0 || !_profils.Existe(nom))
            {
                Informer(Langue.T("Choisissez un profil enregistré dans la liste « Profil »."));
                return;
            }
            if (MessageBox.Show(this, string.Format(Langue.T("Supprimer définitivement le profil « {0} » ?"), nom), Titre,
                    MessageBoxButtons.YesNo, MessageBoxIcon.Warning) != DialogResult.Yes)
                return;
            _profils.Supprimer(nom);
            RafraichirProfils("");
            Statut(string.Format(Langue.T("Profil « {0} » supprimé."), nom));
        }

        private void ChoisirFichierPalette()
        {
            using (OpenFileDialog dialogue = new OpenFileDialog())
            {
                dialogue.Title = Langue.T("Fichier SolidWorks de la palette");
                dialogue.Filter = Langue.T("Pièces et assemblages SolidWorks (*.sldprt;*.sldasm)|*.sldprt;*.sldasm|Tous les fichiers (*.*)|*.*");
                if (File.Exists(_fichierPalette.Text))
                    dialogue.FileName = _fichierPalette.Text;
                if (dialogue.ShowDialog(this) != DialogResult.OK)
                    return;
                bool estUnMeuble = _grille.Rows.Cast<DataGridViewRow>()
                    .Any(l => string.Equals(Texte(l, ColFichier), dialogue.FileName, StringComparison.OrdinalIgnoreCase));
                if (estUnMeuble)
                {
                    Avertir(Langue.T("Ce fichier est celui d'un meuble du tableau. Choisissez le fichier de la palette elle-même (par exemple « PALETTE 800x1200.SLDPRT »)."));
                    return;
                }
                _fichierPalette.Text = dialogue.FileName;
            }
        }

        /// <summary>
        /// Exécute l'action d'un bouton. Une seule action à la fois : pendant les appels à SolidWorks, celui-ci
        /// continue de traiter les clics, et une deuxième génération lancée au milieu de la première le déstabilise.
        /// Une erreur imprévue ne doit jamais remonter jusqu'à SolidWorks : elle est affichée et notée dans le journal.
        /// </summary>
        private void Executer(Action action)
        {
            if (_occupe)
                return;
            _occupe = true;
            Enabled = false;
            UseWaitCursor = true;
            try
            {
                action();
            }
            catch (Exception ex)
            {
                Journal.Erreur("action du panneau", ex);
                MessageBox.Show(this, Langue.T("Erreur inattendue : ") + ex.Message + Langue.T("\n\nDétails : ") + Journal.Chemin,
                    Langue.T(Titre), MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
            finally
            {
                UseWaitCursor = false;
                Enabled = true;
                _occupe = false;
            }
        }

        private void Informer(string texte)
        {
            MessageBox.Show(this, texte, Langue.T(Titre), MessageBoxButtons.OK, MessageBoxIcon.Information);
        }

        private void Avertir(string texte)
        {
            MessageBox.Show(this, texte, Langue.T(Titre), MessageBoxButtons.OK, MessageBoxIcon.Warning);
        }

        private void Avertir(string titre, IEnumerable<string> erreurs)
        {
            Avertir(titre + Langue.T(" :") + Environment.NewLine + Environment.NewLine
                + string.Join(Environment.NewLine + Environment.NewLine, erreurs.Select(e => "• " + e)));
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                _aide.Dispose();
                _erreurs.Dispose();
            }
            base.Dispose(disposing);
        }
    }
}
