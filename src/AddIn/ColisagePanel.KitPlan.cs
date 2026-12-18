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
    /// Espace « Colisage carton », fenêtre Mise en plan : la même que celle de la palette (contenu, format, fond de plan,
    /// cartouche, aperçu), pour le colis en kit. La mise en plan est entièrement dessinée : pas d'assemblage à créer.
    /// </summary>
    public partial class ColisagePanel
    {
        private CheckBox _kitPlanVues, _kitPlanEclate, _kitPlanCouches, _kitPlanEtapes, _kitPlanNomenclature;
        private ComboBox _kitPlanFormat;
        private TextBox _kitPlanFond, _kitPlanTitre, _kitPlanDessinePar, _kitPlanDossier;
        private NumericUpDown _kitPlanCartoucheL, _kitPlanCartoucheH;
        private ApercuMiseEnPlan _kitApercuPlan;
        private bool _kitPlanPret, _kitPlanAJour;

        private Control ConstruirePageKitMiseEnPlan()
        {
            TableLayoutPanel col;
            Panel page = PageDefilante(out col);
            Ajouter(col, BoutonEffacer(Langue.T("Mise en plan"), EffacerKitMiseEnPlan));

            TableLayoutPanel creation = Colonne1();
            BoutonPM creer = Bouton(Langue.T("Créer la mise en plan"), Dessin.IconeMiseEnPlan, CreerMiseEnPlanKit,
                Langue.T("Crée dans SolidWorks la mise en plan du colis (.SLDDRW) : vues cotées du carton, vue éclatée, plan de chaque couche, ")
                + Langue.T("étapes de préparation et nomenclature, selon le contenu coché."));
            creer.MettreEnAvant();
            creer.Margin = new Padding(3, 4, 0, 0);
            FlowLayoutPanel ligne = Flux();
            ligne.Controls.Add(creer);
            Ajouter(creation, ligne);
            Ajouter(col, Groupe(Langue.T("Mise en plan SolidWorks"), creation,
                Langue.T("Document pour l'atelier : comment emballer le meuble en kit, couche par couche, puis fermer et cercler le carton.")));

            _kitApercuPlan = new ApercuMiseEnPlan();
            _kitApercuPlan.Dock = DockStyle.Fill;
            _kitApercuPlan.Margin = new Padding(3, 0, 3, 3);
            _aide.SetToolTip(_kitApercuPlan, Langue.T("Flèches : feuille précédente ou suivante. Double-clic : agrandir."));
            Ajouter(col, Groupe(Langue.T("Aperçu"), _kitApercuPlan,
                Langue.T("Les feuilles telles qu'elles seront créées : tout est dessiné, les panneaux du kit n'étant pas des pièces SolidWorks. Double-clic pour agrandir.")));

            TableLayoutPanel contenu = Colonne1();
            _kitPlanVues = CaseKitPlan(Langue.T("Vues d'ensemble cotées"), Langue.T("Vues de face, de gauche, de dessus et en 3D du carton cerclé, avec ses dimensions et ses caractéristiques."));
            _kitPlanEclate = CaseKitPlan(Langue.T("Vue éclatée avec repères"), Langue.T("Vue 3D de la pile avec les couches et les séparations écartées dans l'ordre de pose, et des repères qui renvoient à la nomenclature."));
            _kitPlanCouches = CaseKitPlan(Langue.T("Plan de chaque couche"), Langue.T("Vue de dessus cotée de chaque couche : panneaux numérotés, sachet, cales et zones à caler ; vue 3D de la pile et position de chaque pièce."));
            _kitPlanEtapes = CaseKitPlan(Langue.T("Étapes de préparation"), Langue.T("Carton, couches, séparations, sachet, fermeture, cerclage puis contrôle, dans l'ordre, avec une vignette 3D."));
            _kitPlanNomenclature = CaseKitPlan(Langue.T("Nomenclature"), Langue.T("Panneaux, intercalaires, mousse, sachet, cales, carton, cercles et protège-coins, avec leurs quantités."));
            foreach (CheckBox c in new[] { _kitPlanVues, _kitPlanEclate, _kitPlanCouches, _kitPlanEtapes, _kitPlanNomenclature })
                Ajouter(contenu, c);
            Ajouter(col, Groupe(Langue.T("Contenu"), contenu));

            TableLayoutPanel f = Formulaire();
            _kitPlanFormat = new ComboBox();
            _kitPlanFormat.DropDownStyle = ComboBoxStyle.DropDownList;
            _kitPlanFormat.Font = Theme.Police;
            _kitPlanFormat.Items.AddRange(new object[] { Langue.T("A3 paysage"), Langue.T("A4 paysage"), Langue.T("Fond de plan par défaut") });
            _kitPlanFormat.Width = 170;
            _kitPlanFormat.Anchor = AnchorStyles.Left;
            _kitPlanFormat.SelectedIndexChanged += delegate { ActiverFondPlanKit(); MettreAJourApercuPlanKit(); };
            Ligne(f, Langue.T("Format"), _kitPlanFormat,
                Langue.T("A3 ou A4 : feuille avec le cadre et le cartouche de l'add-in, ou avec le fond de plan importé ci-dessous.\n")
                + Langue.T("Fond de plan par défaut : celui du modèle de mise en plan par défaut de SolidWorks (son cartouche reçoit le titre par les propriétés)."));
            _kitPlanFond = Texte();
            _kitPlanFond.TextChanged += delegate { ActiverFondPlanKit(); MettreAJourApercuPlanKit(); };
            Ligne(f, Langue.T("Fond de plan"), LigneFichier(_kitPlanFond, ChoisirFondPlanKit, Langue.T("Importer un fond de plan SolidWorks (.slddrt)")),
                Langue.T("Fond de plan SolidWorks de votre entreprise (.slddrt), mis à la taille A3 ou A4 choisie. Vide : cadre et cartouche de l'add-in.\n")
                + Langue.T("Son cartouche peut reprendre les propriétés du document : $PRP:\"Titre\", \"Meuble\", \"Nombre de panneaux\", \"Carton\", \"Poids\", \"DessinePar\"."));
            _kitPlanCartoucheL = Nombre((decimal)ValidationDonnees.MaxLargeurCartouche);
            _kitPlanCartoucheL.Minimum = (decimal)ValidationDonnees.MinLargeurCartouche;
            _kitPlanCartoucheL.DecimalPlaces = 0;
            _kitPlanCartoucheL.Increment = 5;
            _kitPlanCartoucheL.Width = 60;
            _kitPlanCartoucheH = Nombre((decimal)ValidationDonnees.MaxHauteurCartouche);
            _kitPlanCartoucheH.Minimum = (decimal)ValidationDonnees.MinHauteurCartouche;
            _kitPlanCartoucheH.DecimalPlaces = 0;
            _kitPlanCartoucheH.Increment = 5;
            _kitPlanCartoucheH.Width = 60;
            _kitPlanCartoucheL.ValueChanged += delegate { MettreAJourApercuPlanKit(); };
            _kitPlanCartoucheH.ValueChanged += delegate { MettreAJourApercuPlanKit(); };
            FlowLayoutPanel zone = Flux();
            zone.WrapContents = false;
            zone.Controls.Add(_kitPlanCartoucheL);
            zone.Controls.Add(PetitTexte("×", new Padding(2, 6, 2, 0)));
            zone.Controls.Add(_kitPlanCartoucheH);
            zone.Controls.Add(PetitTexte("mm", new Padding(3, 6, 0, 0)));
            Ligne(f, Langue.T("Cartouche"), zone,
                Langue.T("Largeur × hauteur du cartouche du fond, mesurées depuis le coin bas droit de la feuille (marge comprise) : ")
                + Langue.T("l'add-in ne dessine rien dans cette zone. Sert au fond importé et au fond de plan par défaut."));
            _kitPlanTitre = Texte();
            _kitPlanTitre.TextChanged += delegate { MettreAJourApercuPlanKit(); };
            Ligne(f, Langue.T("Titre"), _kitPlanTitre, Langue.T("Vide : « Colisage en kit — meuble (nombre de panneaux) »."));
            _kitPlanDessinePar = Texte();
            _kitPlanDessinePar.TextChanged += delegate { MettreAJourApercuPlanKit(); };
            Ligne(f, Langue.T("Dessiné par"), _kitPlanDessinePar, Langue.T("Nom inscrit dans le cartouche et les propriétés du document (facultatif)."));
            Ajouter(col, Groupe(Langue.T("Feuille"), f));

            _kitPlanDossier = Texte();
            Ajouter(col, Groupe(Langue.T("Fichiers"), LigneFichier(_kitPlanDossier, ChoisirDossierPlansKit, Langue.T("Choisir le dossier des mises en plan")),
                Langue.T("La mise en plan y est enregistrée (« Kit Armoire 12 panneaux.SLDDRW ») ; si le nom est pris, un numéro est ajouté : rien n'est écrasé.")));
            page.VisibleChanged += delegate
            {
                if (page.Visible && !_kitPlanAJour)
                    MettreAJourApercuPlanKit();
            };
            return page;
        }

        private static Label PetitTexte(string texte, Padding marge)
        {
            Label l = new EtiquettePM();
            l.Text = texte;
            l.AutoSize = true;
            l.Font = Theme.Police;
            l.Margin = marge;
            return l;
        }

        private CheckBox CaseKitPlan(string texte, string aide)
        {
            CheckBox c = new CasePM();
            c.Text = texte;
            c.AutoSize = true;
            c.Font = Theme.Police;
            c.Margin = new Padding(3, 2, 3, 2);
            c.CheckedChanged += delegate { MettreAJourApercuPlanKit(); };
            _aide.SetToolTip(c, aide);
            return c;
        }

        private MiseEnPlanSpec LireMiseEnPlanKit()
        {
            MiseEnPlanSpec s = new MiseEnPlanSpec();
            s.VuesEnsemble = _kitPlanVues.Checked;
            s.VueEclatee = _kitPlanEclate.Checked;
            s.PlanCouches = _kitPlanCouches.Checked;
            s.Etapes = _kitPlanEtapes.Checked;
            s.Nomenclature = _kitPlanNomenclature.Checked;
            s.Format = (FormatFeuille)Math.Max(0, _kitPlanFormat.SelectedIndex);
            s.Titre = Saisie.EstVide(_kitPlanTitre.Text) ? null : _kitPlanTitre.Text.Trim();
            s.DessinePar = Saisie.EstVide(_kitPlanDessinePar.Text) ? null : _kitPlanDessinePar.Text.Trim();
            s.Dossier = Saisie.EstVide(_kitPlanDossier.Text) ? null : _kitPlanDossier.Text.Trim();
            s.FondDePlan = Saisie.EstVide(_kitPlanFond.Text) ? null : _kitPlanFond.Text.Trim();
            s.LargeurCartouche = Lire(_kitPlanCartoucheL);
            s.HauteurCartouche = Lire(_kitPlanCartoucheH);
            return s;
        }

        private void AppliquerMiseEnPlanKit(MiseEnPlanSpec s)
        {
            s = s ?? new MiseEnPlanSpec();
            _kitPlanPret = false;
            _kitPlanVues.Checked = s.VuesEnsemble;
            _kitPlanEclate.Checked = s.VueEclatee;
            _kitPlanCouches.Checked = s.PlanCouches;
            _kitPlanEtapes.Checked = s.Etapes;
            _kitPlanNomenclature.Checked = s.Nomenclature;
            int format = (int)s.Format;
            _kitPlanFormat.SelectedIndex = format >= 0 && format < _kitPlanFormat.Items.Count ? format : 0;
            _kitPlanTitre.Text = s.Titre ?? "";
            _kitPlanDessinePar.Text = s.DessinePar ?? "";
            _kitPlanDossier.Text = string.IsNullOrWhiteSpace(s.Dossier) ? DossierMiseEnPlanParDefaut : s.Dossier;
            _kitPlanFond.Text = s.FondDePlan ?? "";
            _kitPlanCartoucheL.Value = Borne(s.LargeurCartouche, _kitPlanCartoucheL);
            _kitPlanCartoucheH.Value = Borne(s.HauteurCartouche, _kitPlanCartoucheH);
            ActiverFondPlanKit();
            _kitPlanPret = true;
            MettreAJourApercuPlanKit();
        }

        private void ActiverFondPlanKit()
        {
            if (_kitPlanFond == null || _kitPlanFormat == null)
                return;
            bool modele = _kitPlanFormat.SelectedIndex == (int)FormatFeuille.Modele;
            _kitPlanFond.Enabled = !modele;
            bool zone = modele || !Saisie.EstVide(_kitPlanFond.Text);
            _kitPlanCartoucheL.Enabled = zone;
            _kitPlanCartoucheH.Enabled = zone;
        }

        private void ChoisirFondPlanKit()
        {
            using (OpenFileDialog dialogue = new OpenFileDialog())
            {
                dialogue.Title = Langue.T("Fond de plan SolidWorks à importer");
                dialogue.Filter = Langue.T("Fonds de plan SolidWorks (*.slddrt)|*.slddrt");
                string actuel = _kitPlanFond.Text.Trim();
                if (File.Exists(actuel))
                    dialogue.FileName = actuel;
                if (dialogue.ShowDialog(this) == DialogResult.OK)
                    _kitPlanFond.Text = dialogue.FileName;
            }
        }

        private void ChoisirDossierPlansKit()
        {
            string choisi = ChoisirDossier(Langue.T("Dossier où enregistrer la mise en plan"), _kitPlanDossier.Text, DossierMiseEnPlanParDefaut);
            if (choisi != null)
                _kitPlanDossier.Text = choisi;
        }

        /// <summary>Redessine l'aperçu (seulement si la fenêtre Mise en plan est affichée : la mise en page prend un peu de temps).</summary>
        private void MettreAJourApercuPlanKit()
        {
            _kitPlanAJour = false;
            if (!_kitPlanPret || _kitApercuPlan == null || _pagesKit == null || !_pagesKit[OngletKitMiseEnPlan].Visible)
                return;
            _kitPlanAJour = true;
            if (_kitResultat == null || !_kitResultat.Valide)
            {
                _kitApercuPlan.Vider(Langue.T("Le colis sera mis en plan quand les panneaux seront valides (fenêtre Panneaux)."));
                return;
            }
            MiseEnPlanSpec spec = LireMiseEnPlanKit();
            if (!spec.Actif)
            {
                _kitApercuPlan.Vider(Langue.T("Cochez au moins un contenu à mettre dans la mise en plan."));
                return;
            }
            double l = spec.Format == FormatFeuille.A4Paysage ? 297 : 420, h = spec.Format == FormatFeuille.A4Paysage ? 210 : 297;
            PlanColisKit plan = PlanColisKit.Pour(CartonsDuPlan(), LireKit(), spec.Titre);
            if (plan == null)
            {
                _kitApercuPlan.Vider(Langue.T("Le colis sera mis en plan quand les panneaux seront valides (fenêtre Panneaux)."));
                return;
            }
            _kitApercuPlan.DefinirFeuilles(MiseEnPage.FeuillesColisKit(plan, spec, l, h), spec);
        }

        /// <summary>Colis de la mise en plan : tous les cartons d'un kit partagé, sinon le seul carton.</summary>
        private List<CartonDuKit> CartonsDuPlan()
        {
            if (_kitPartage != null && _kitPartage.Partage && _kitPartage.Valide)
                return _kitPartage.Cartons.ToList();
            return new List<CartonDuKit> { new CartonDuKit { Numero = 1, Spec = KitCarton(), Resultat = _kitResultat } };
        }

        /// <summary>Images des feuilles de l'aperçu de la mise en plan du kit (CalageMeubles.Apercu.exe --capture).</summary>
        public int ExporterApercuMiseEnPlanKit(string dossier, string prefixe, int largeurPixels)
        {
            MettreAJourApercuPlanKit();
            for (int i = 0; i < _kitApercuPlan.NombreFeuilles; i++)
                using (Bitmap image = _kitApercuPlan.Image(i, largeurPixels))
                    image.Save(Path.Combine(dossier, string.Format("{0}{1}.png", prefixe, i + 1)), System.Drawing.Imaging.ImageFormat.Png);
            return _kitApercuPlan.NombreFeuilles;
        }

        private void CreerMiseEnPlanKit()
        {
            if (_solidWorks == null)
            {
                Informer(Langue.T("La création de la mise en plan n'est disponible que dans SolidWorks."));
                return;
            }
            RecalculerKit();
            if (_kitResultat == null || !_kitResultat.Valide)
            {
                Avertir(Langue.T("Mise en plan impossible"), _kitResultat == null ? new List<string> { Langue.T("Ajoutez au moins un panneau dans le tableau de l'onglet Panneaux.") } : _kitResultat.Erreurs);
                return;
            }
            MiseEnPlanSpec spec = LireMiseEnPlanKit();
            List<string> erreurs = ValidationDonnees.VerifierMiseEnPlan(spec);
            if (!spec.Actif)
                erreurs.Insert(0, Langue.T("Cochez au moins un contenu dans le groupe « Contenu » de l'onglet Mise en plan."));
            if (erreurs.Count > 0)
            {
                Avertir(Langue.T("Mise en plan impossible"), erreurs);
                return;
            }
            if (string.IsNullOrEmpty(spec.Dossier))
                spec.Dossier = DossierMiseEnPlanParDefaut;
            Statut(Langue.T("Création de la mise en plan du kit…"));
            Refresh();
            string message;
            bool ok = _solidWorks.CreerMiseEnPlanKit(LireKit(), CartonsDuPlan(), spec, out message);
            Statut(ok ? TypeMessage.Succes : TypeMessage.Avertissement, ok ? Langue.T("Mise en plan créée dans SolidWorks.") : Langue.T("Mise en plan interrompue : ") + message);
            if (ok)
                Informer(message);
            else
                Avertir(message);
        }
    }
}
