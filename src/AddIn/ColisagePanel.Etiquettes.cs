using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Printing;
using System.IO;
using System.Linq;
using System.Windows.Forms;
using CalageMeubles.Commun;
using CalageMeubles.Core;

namespace CalageMeubles.AddIn
{
    /// <summary>
    /// Onglet Étiquettes, le même dans les deux espaces : pictogrammes de manutention (fragile, haut, humidité, gerbage)
    /// et étiquette d'expédition avec les informations d'exportation ; aperçu, impression et images PNG.
    /// </summary>
    public partial class ColisagePanel
    {
        /// <summary>Les champs d'un onglet Étiquettes (palette ou carton).</summary>
        private class PageEtiquettes
        {
            public bool Palette;
            public Func<List<InfosColis>> Colis;
            public Func<string> PasDeColis;
            public CheckBox Fragile, Haut, Humidite, NePasGerber, Expedition, Nimp15, Bilingue, SurColis;
            public ComboBox Face;
            public Label Place;
            /// <summary>Étiquettes posées sur le colis affiché (null si rien n'est calculé).</summary>
            public Func<EtiquettesSpec, EtiquettesColis> SurLeColis;
            public NumericUpDown Gerbage, Exemplaires;
            public TextBox Expediteur, Destinataire, PaysDestination, PaysOrigine, Commande, Reference, CodeSH, Remarque;
            public ComboBox Incoterm, Format, Modele;
            public ApercuEtiquettes Apercu;
            public Label Resume, Remarques;
            public Control Page;
            public bool Pret, AJour;
        }

        private PageEtiquettes _etiqPalette, _etiqKit;
        private ComboBox _modeleEtiquettes;

        private Control ConstruirePageEtiquettesPalette()
        {
            _etiqPalette = new PageEtiquettes { Palette = true };
            _etiqPalette.Colis = () =>
            {
                int i = _modeleEtiquettes.SelectedIndex;
                return _resultat == null || _donnees == null || i < 0 || i >= _generables.Count
                    ? new List<InfosColis>() : CalculEtiquettes.Palettes(_generables[i], _donnees.Palette);
            };
            _etiqPalette.PasDeColis = () => _resultat == null
                ? Langue.T("Calculez le colisage pour remplir l'étiquette d'expédition (poids, dimensions, nombre de palettes).")
                : Langue.T("Aucune palette pour ce modèle : vérifiez la quantité dans l'onglet Colisage.");
            _etiqPalette.SurLeColis = s =>
            {
                int i = _modeleEtiquettes.SelectedIndex;
                return _resultat == null || _donnees == null || i < 0 || i >= _generables.Count ? null
                    : EtiquettesPalette(_generables[i], CalculPreparation.Contenu(_generables[i], _donnees), s);
            };
            return ConstruirePageEtiquettes(_etiqPalette, OngletEtiquettes);
        }

        private Control ConstruirePageEtiquettesKit()
        {
            _etiqKit = new PageEtiquettes { Palette = false };
            _etiqKit.Colis = () => _kitPartage != null && _kitPartage.Partage ? CalculEtiquettes.Kit(_kitPartage) : CalculEtiquettes.Kit(KitCarton(), _kitResultat);
            _etiqKit.PasDeColis = () => Langue.T("L'étiquette d'expédition sera remplie quand les panneaux seront valides (fenêtre Panneaux).");
            _etiqKit.SurLeColis = s =>
            {
                KitSpec k = KitCarton().Copier();
                k.Etiquettes = s;
                DossierKit d = PreparationKit.Pour(k, _kitResultat, null);
                return d == null ? null : d.Etiquettes;
            };
            return ConstruirePageEtiquettes(_etiqKit, EffacerKitEtiquettes);
        }

        /// <summary>Étiquettes de l'onglet Étiquettes de la palette, posées sur la charge de la palette pleine n° 1 du modèle.</summary>
        private EtiquettesColis EtiquettesPalette(ResultatModele r, PalettePleine c, EtiquettesSpec s = null)
        {
            if (r == null || c == null || c.Positions.Count == 0)
                return null;
            s = s ?? LireEtiquettes(_etiqPalette);
            List<InfosColis> colis = CalculEtiquettes.Palettes(r, _donnees.Palette);
            double[] charge = CalculEtiquettes.Charge(c, r.Modele, _donnees.Palette, _donnees.Cornieres);
            return CalculEtiquettes.SurColis(s, colis.Count > 0 ? colis[0] : null, charge);
        }

        /// <summary>Dossier de préparation de la palette pleine du modèle, avec ses étiquettes posées sur la charge.</summary>
        private DossierPreparation DossierPalette(ResultatModele r, string titre)
        {
            DossierPreparation d = CalculPreparation.Pour(r, _donnees, titre);
            if (d != null)
            {
                List<InfosColis> colis = CalculEtiquettes.Palettes(r, _donnees.Palette);
                CalculPreparation.Etiqueter(d, LireEtiquettes(_etiqPalette), colis.Count > 0 ? colis[0] : null);
            }
            return d;
        }

        private Control ConstruirePageEtiquettes(PageEtiquettes p, int codeEffacer)
        {
            TableLayoutPanel col;
            Panel page = PageDefilante(out col);
            p.Page = page;
            Ajouter(col, BoutonEffacer(Langue.T("Étiquettes"), codeEffacer));

            // Impression et images.
            TableLayoutPanel actions = Colonne1();
            if (p.Palette)
            {
                FlowLayoutPanel choix = Flux();
                Label l = Etiquette(Langue.T("Modèle"));
                l.Margin = new Padding(3, 7, 3, 3);
                choix.Controls.Add(l);
                _modeleEtiquettes = ListeModeles();
                p.Modele = _modeleEtiquettes;
                _aide.SetToolTip(_modeleEtiquettes, Langue.T("Une étiquette d'expédition par palette de ce modèle (numérotées 1 / N)."));
                choix.Controls.Add(_modeleEtiquettes);
                Ajouter(actions, choix);
            }
            FlowLayoutPanel boutons = Flux();
            BoutonPM imprimer = Bouton(Langue.T("Imprimer"), Dessin.IconeEtiquette, () => ImprimerEtiquettes(p),
                Langue.T("Imprime chaque étiquette autant de fois que d'exemplaires par colis, à la taille réelle (une étiquette par page).\n")
                + Langue.T("Choisissez une imprimante d'étiquettes, une imprimante de bureau ou « Microsoft Print to PDF »."));
            imprimer.MettreEnAvant();
            imprimer.Margin = new Padding(3, 4, 6, 0);
            boutons.Controls.Add(imprimer);
            BoutonPM images = Bouton(Langue.T("Images PNG"), Dessin.IconeDossier, () => EnregistrerEtiquettes(p),
                Langue.T("Enregistre chaque étiquette en image PNG à 300 points par pouce, dans le dossier choisi."));
            images.Margin = new Padding(0, 4, 0, 0);
            boutons.Controls.Add(images);
            Ajouter(actions, boutons);
            p.Resume = Etiquette("");
            p.Resume.ForeColor = Theme.TexteDoux;
            p.Resume.Margin = new Padding(3, 6, 3, 2);
            _messages.Add(p.Resume);
            Ajouter(actions, p.Resume);
            p.Remarques = Message();
            p.Remarques.ForeColor = Theme.Orange;
            Ajouter(actions, p.Remarques);
            Ajouter(col, Groupe(Langue.T("Étiquettes du colis"), actions,
                p.Palette ? Langue.T("Étiquettes à coller sur la palette filmée : manutention et expédition, une par palette.")
                    : Langue.T("Étiquettes à coller sur le carton : manutention et expédition.")));

            p.Apercu = new ApercuEtiquettes();
            p.Apercu.Dock = DockStyle.Fill;
            p.Apercu.Margin = new Padding(3, 0, 3, 3);
            _aide.SetToolTip(p.Apercu, Langue.T("Flèches : étiquette précédente ou suivante. Double-clic : agrandir."));
            Ajouter(col, Groupe(Langue.T("Aperçu"), p.Apercu));

            // Pictogrammes.
            TableLayoutPanel pictos = Colonne1();
            p.Fragile = CaseEtiquette(p, Langue.T("Fragile"), Langue.T("Verre fêlé : contenu fragile, à manipuler avec soin."));
            p.Haut = CaseEtiquette(p, Langue.T("Haut (deux flèches)"), Langue.T("Les flèches indiquent le haut : le colis ne doit pas être renversé."));
            p.Humidite = CaseEtiquette(p, Langue.T("Craint l'humidité"), Langue.T("Parapluie : à garder au sec."));
            p.NePasGerber = CaseEtiquette(p, Langue.T("Ne pas gerber"), Langue.T("Rien ne doit être posé sur le colis."));
            foreach (CheckBox c in new[] { p.Fragile, p.Haut, p.Humidite, p.NePasGerber })
                Ajouter(pictos, c);
            TableLayoutPanel fg = Formulaire();
            p.Gerbage = Nombre((decimal)EtiquettesSpec.MaxGerbage);
            p.Gerbage.DecimalPlaces = 0;
            p.Gerbage.Width = 80;
            p.Gerbage.ValueChanged += delegate { MettreAJourEtiquettes(p); };
            Ligne(fg, Langue.T("Limite de gerbage (kg)"), p.Gerbage, Langue.T("Charge maximale que l'on peut poser sur le colis. 0 : pas de pictogramme."));
            Ajouter(pictos, fg);
            Ajouter(col, Groupe(Langue.T("Pictogrammes de manutention"), pictos,
                Langue.T("Symboles normalisés (ISO 780), sur une étiquette de manutention et en pied de l'étiquette d'expédition.")));

            // Expédition et exportation.
            TableLayoutPanel f = Formulaire();
            p.Expedition = CaseEtiquette(p, Langue.T("Étiquette d'expédition"), Langue.T("Expéditeur, destinataire, poids, dimensions et informations d'exportation."));
            Ajouter(f, p.Expedition);
            f.SetColumnSpan(p.Expedition, 2);
            p.Expediteur = TexteEtiquette(p, true);
            Ligne(f, Langue.T("Expéditeur"), p.Expediteur, Langue.T("Nom et adresse de l'expéditeur, sur plusieurs lignes."));
            p.Destinataire = TexteEtiquette(p, true);
            Ligne(f, Langue.T("Destinataire"), p.Destinataire, Langue.T("Nom et adresse de livraison, sur plusieurs lignes (écrits en grand)."));
            p.PaysDestination = TexteEtiquette(p, false);
            Ligne(f, Langue.T("Pays de destination"), p.PaysDestination, Langue.T("Écrit en majuscules sous l'adresse du destinataire."));
            p.Commande = TexteEtiquette(p, false);
            Ligne(f, Langue.T("N° de commande"), p.Commande, null);
            p.Reference = TexteEtiquette(p, false);
            Ligne(f, Langue.T("Référence"), p.Reference, Langue.T("Référence de l'envoi, du client ou de la livraison (facultatif)."));
            Ajouter(col, Groupe(Langue.T("Expédition"), f,
                p.Palette ? Langue.T("Contenu, poids brut et net, dimensions et numéro de palette viennent du calcul.")
                    : Langue.T("Contenu, poids brut et net et dimensions du colis viennent du calcul.")));

            TableLayoutPanel ex = Formulaire();
            p.PaysOrigine = TexteEtiquette(p, false);
            Ligne(ex, Langue.T("Pays d'origine"), p.PaysOrigine, Langue.T("Pays de fabrication de la marchandise."));
            p.CodeSH = TexteEtiquette(p, false);
            Ligne(ex, Langue.T("Code SH"), p.CodeSH, Langue.T("Code du système harmonisé des douanes. Meubles en bois : 9403 30 (bureau), 9403 40 (cuisine), 9403 50 (chambre), 9403 60 (autres)."));
            p.Incoterm = new ComboBox();
            p.Incoterm.DropDownStyle = ComboBoxStyle.DropDown;
            p.Incoterm.Font = Theme.Police;
            p.Incoterm.Width = 110;
            p.Incoterm.Anchor = AnchorStyles.Left;
            p.Incoterm.Items.AddRange(CalculEtiquettes.Incoterms.Cast<object>().ToArray());
            p.Incoterm.TextChanged += delegate { MettreAJourEtiquettes(p); };
            Ligne(ex, Langue.T("Incoterm"), p.Incoterm, Langue.T("Conditions de vente internationales (Incoterms 2020), par exemple EXW, FCA, DAP, DDP. Vous pouvez ajouter le lieu : « DAP Lyon »."));
            if (p.Palette)
            {
                p.Nimp15 = CaseEtiquette(p, Langue.T("Palette traitée NIMP 15"), Langue.T("Mention de la norme phytosanitaire des emballages en bois (ISPM 15), souvent exigée hors de l'Union européenne.\n")
                    + Langue.T("La palette elle-même doit porter le marquage officiel de son fabricant."));
                Ajouter(ex, p.Nimp15);
                ex.SetColumnSpan(p.Nimp15, 2);
            }
            p.Remarque = TexteEtiquette(p, false);
            Ligne(ex, Langue.T("Remarque"), p.Remarque, Langue.T("Texte libre imprimé sous le tableau (consignes, numéro de dossier…)."));
            Ajouter(col, Groupe(Langue.T("Exportation"), ex));

            TableLayoutPanel fe = Formulaire();
            p.Format = new ComboBox();
            p.Format.DropDownStyle = ComboBoxStyle.DropDownList;
            p.Format.Font = Theme.Police;
            p.Format.Width = 150;
            p.Format.Anchor = AnchorStyles.Left;
            p.Format.Items.AddRange(new object[] { Langue.T("100 × 150 mm"), Langue.T("A6 (105 × 148 mm)"), Langue.T("A5 (148 × 210 mm)") });
            p.Format.SelectedIndexChanged += delegate { MettreAJourEtiquettes(p); };
            Ligne(fe, Langue.T("Format"), p.Format, Langue.T("100 × 150 mm : imprimantes d'étiquettes. A6 ou A5 : planches autocollantes ou feuilles à glisser dans une pochette."));
            p.Exemplaires = Nombre(EtiquettesSpec.MaxExemplaires);
            p.Exemplaires.Minimum = 1;
            p.Exemplaires.DecimalPlaces = 0;
            p.Exemplaires.Increment = 1;
            p.Exemplaires.Width = 60;
            p.Exemplaires.ValueChanged += delegate { MettreAJourEtiquettes(p); };
            Ligne(fe, Langue.T("Exemplaires par colis"), p.Exemplaires, Langue.T("2 : une étiquette sur deux faces opposées, pour qu'elle se voie de chaque côté."));
            p.Bilingue = CaseEtiquette(p, Langue.T("Libellés en français et en anglais"), Langue.T("Pour l'exportation : « FRAGILE / FRAGILE », « Poids brut / Gross weight »…"));
            Ajouter(fe, p.Bilingue);
            fe.SetColumnSpan(p.Bilingue, 2);
            Ajouter(col, Groupe(Langue.T("Impression"), fe));

            // Étiquettes sur le colis : assemblage 3D et mise en plan.
            TableLayoutPanel fc = Formulaire();
            p.SurColis = CaseEtiquette(p, Langue.T("Placer les étiquettes sur le colis (assemblage 3D et mise en plan)"),
                Langue.T("Chaque étiquette devient une plaque collée sur le colis dans l'assemblage SolidWorks, avec son image en décalque.\n")
                + Langue.T("La mise en plan montre leur place sur les vues (repères M et E) et ajoute une feuille « Étiquettes »."));
            Ajouter(fc, p.SurColis);
            fc.SetColumnSpan(p.SurColis, 2);
            p.Face = new ComboBox();
            p.Face.DropDownStyle = ComboBoxStyle.DropDownList;
            p.Face.Font = Theme.Police;
            p.Face.Width = 170;
            p.Face.Anchor = AnchorStyles.Left;
            p.Face.Items.AddRange(CalculEtiquettes.ToutesLesFaces.Select(x => (object)CalculEtiquettes.NomChoixFace(x)).ToArray());
            p.Face.SelectedIndexChanged += delegate { MettreAJourEtiquettes(p); };
            Ligne(fc, Langue.T("Face"), p.Face, Langue.T("Face du premier exemplaire. Avec 2 exemplaires, le second va sur la face opposée ; avec 3 ou 4, sur les deux autres côtés.\n")
                + Langue.T("Avant : la face vue sur la vue de face de la mise en plan. Une face trop petite renvoie ses étiquettes sur le dessus."));
            p.Place = Etiquette("");
            p.Place.ForeColor = Theme.TexteDoux;
            p.Place.Margin = new Padding(3, 4, 3, 2);
            _messages.Add(p.Place);
            Ajouter(fc, p.Place);
            fc.SetColumnSpan(p.Place, 2);
            Ajouter(col, Groupe(Langue.T("Sur le colis"), fc,
                p.Palette ? Langue.T("Sur la charge de la palette pleine, au-dessus du plateau.") : Langue.T("Sur les faces du carton, sous les feuillards.")));

            page.VisibleChanged += delegate
            {
                if (page.Visible && !p.AJour)
                    MettreAJourEtiquettes(p);
            };
            p.Pret = true;
            return page;
        }

        private CheckBox CaseEtiquette(PageEtiquettes p, string texte, string aide)
        {
            CheckBox c = Case(texte, aide);
            c.CheckedChanged += delegate { MettreAJourEtiquettes(p); };
            return c;
        }

        private TextBox TexteEtiquette(PageEtiquettes p, bool plusieursLignes)
        {
            TextBox t = Texte();
            if (plusieursLignes)
            {
                t.Multiline = true;
                t.AcceptsReturn = true;
                t.ScrollBars = ScrollBars.Vertical;
                t.Height = 58;
            }
            t.TextChanged += delegate { MettreAJourEtiquettes(p); };
            return t;
        }

        private static string Saisi(TextBox t)
        {
            return Saisie.EstVide(t.Text) ? null : t.Text.Trim();
        }

        private EtiquettesSpec LireEtiquettes(PageEtiquettes p)
        {
            EtiquettesSpec s = new EtiquettesSpec();
            s.Fragile = p.Fragile.Checked;
            s.Haut = p.Haut.Checked;
            s.Humidite = p.Humidite.Checked;
            s.NePasGerber = p.NePasGerber.Checked;
            s.GerbageMax = Lire(p.Gerbage);
            s.Expedition = p.Expedition.Checked;
            s.Expediteur = Saisi(p.Expediteur);
            s.Destinataire = Saisi(p.Destinataire);
            s.PaysDestination = Saisi(p.PaysDestination);
            s.PaysOrigine = Saisi(p.PaysOrigine);
            s.Commande = Saisi(p.Commande);
            s.Reference = Saisi(p.Reference);
            s.CodeSH = Saisi(p.CodeSH);
            s.Incoterm = Saisie.EstVide(p.Incoterm.Text) ? null : p.Incoterm.Text.Trim();
            s.Remarque = Saisi(p.Remarque);
            s.Nimp15 = p.Nimp15 != null && p.Nimp15.Checked;
            s.Format = (FormatEtiquette)Math.Max(0, p.Format.SelectedIndex);
            s.Exemplaires = (int)p.Exemplaires.Value;
            s.Bilingue = p.Bilingue.Checked;
            s.SurColis = p.SurColis.Checked;
            s.Face = (FaceEtiquette)Math.Max(0, p.Face.SelectedIndex);
            return s;
        }

        private void AppliquerEtiquettes(PageEtiquettes p, EtiquettesSpec s)
        {
            s = s ?? new EtiquettesSpec();
            p.Pret = false;
            p.Fragile.Checked = s.Fragile;
            p.Haut.Checked = s.Haut;
            p.Humidite.Checked = s.Humidite;
            p.NePasGerber.Checked = s.NePasGerber;
            Valeur(p.Gerbage, s.GerbageMax);
            p.Expedition.Checked = s.Expedition;
            p.Expediteur.Text = (s.Expediteur ?? "").Replace("\r\n", "\n").Replace("\n", Environment.NewLine);
            p.Destinataire.Text = (s.Destinataire ?? "").Replace("\r\n", "\n").Replace("\n", Environment.NewLine);
            p.PaysDestination.Text = s.PaysDestination ?? "";
            p.PaysOrigine.Text = s.PaysOrigine ?? "";
            p.Commande.Text = s.Commande ?? "";
            p.Reference.Text = s.Reference ?? "";
            p.CodeSH.Text = s.CodeSH ?? "";
            p.Incoterm.Text = s.Incoterm ?? "";
            p.Remarque.Text = s.Remarque ?? "";
            if (p.Nimp15 != null)
                p.Nimp15.Checked = s.Nimp15;
            int format = (int)s.Format;
            p.Format.SelectedIndex = format >= 0 && format < p.Format.Items.Count ? format : 0;
            p.Exemplaires.Value = Math.Max(p.Exemplaires.Minimum, Math.Min(p.Exemplaires.Maximum, s.Exemplaires));
            p.Bilingue.Checked = s.Bilingue;
            p.SurColis.Checked = s.SurColis;
            int face = (int)s.Face;
            p.Face.SelectedIndex = face >= 0 && face < p.Face.Items.Count ? face : 0;
            p.Pret = true;
            MettreAJourEtiquettes(p);
        }

        /// <summary>Redessine les étiquettes (seulement si l'onglet est affiché).</summary>
        private void MettreAJourEtiquettes(PageEtiquettes p)
        {
            if (p == null)
                return;
            p.AJour = false;
            if (!p.Pret || p.Page == null || !p.Page.Visible)
                return;
            p.AJour = true;
            EtiquettesSpec s = LireEtiquettes(p);
            p.Gerbage.Enabled = !s.NePasGerber;
            foreach (Control c in new Control[] { p.Expediteur, p.Destinataire, p.PaysDestination, p.Commande, p.Reference })
                c.Enabled = s.Expedition;
            List<InfosColis> colis = p.Colis();
            List<EtiquettePlan> etiquettes = CalculEtiquettes.Dessiner(s, colis);
            string vide = !s.Actif ? Langue.T("Cochez un pictogramme ou l'étiquette d'expédition.") : p.PasDeColis();
            p.Apercu.Definir(etiquettes, vide);
            p.Resume.Text = CalculEtiquettes.Resume(s, etiquettes.Count);
            List<string> remarques = CalculEtiquettes.Remarques(s);
            if (s.Expedition && colis.Count == 0)
                remarques.Insert(0, p.PasDeColis());
            p.Face.Enabled = s.SurColis;
            EtiquettesColis place = s.SurColis && s.Actif && p.SurLeColis != null ? p.SurLeColis(s) : null;
            p.Place.Text = !s.SurColis || !s.Actif ? Langue.T("Les étiquettes ne sont pas posées sur le colis.")
                : place == null ? Langue.T("Leur place sera calculée avec le colis.")
                : place.Poses.Count == 0 ? Langue.T("Aucune étiquette ne tient sur le colis.")
                : Langue.T("Sur le colis : ") + place.Resume() + ".";
            if (place != null)
                remarques.AddRange(place.Remarques);
            AfficherMessage(p.Remarques, remarques.Count > 0 ? "• " + string.Join("\n• ", remarques) : null);
        }

        private bool EtiquettesPretes(PageEtiquettes p, out EtiquettesSpec s, out List<EtiquettePlan> etiquettes)
        {
            s = LireEtiquettes(p);
            etiquettes = CalculEtiquettes.Dessiner(s, p.Colis());
            List<string> erreurs = CalculEtiquettes.Verifier(s);
            if (erreurs.Count > 0)
            {
                Avertir(Langue.T("Étiquettes impossibles"), erreurs);
                return false;
            }
            if (etiquettes.Count == 0)
            {
                Avertir(Langue.T("Aucune étiquette"), new List<string> { s.Actif ? p.PasDeColis() : Langue.T("Cochez un pictogramme ou l'étiquette d'expédition.") });
                return false;
            }
            return true;
        }

        private void ImprimerEtiquettes(PageEtiquettes p)
        {
            EtiquettesSpec s;
            List<EtiquettePlan> etiquettes;
            if (!EtiquettesPretes(p, out s, out etiquettes))
                return;
            using (PrintDocument doc = ApercuEtiquettes.Document(etiquettes, s.Exemplaires, Langue.T("Étiquettes Colisage Express")))
            using (PrintDialog dialogue = new PrintDialog())
            {
                dialogue.Document = doc;
                dialogue.UseEXDialog = true;
                dialogue.AllowSomePages = false;
                if (dialogue.ShowDialog(this) != DialogResult.OK)
                    return;
                try
                {
                    doc.Print();
                    Statut(TypeMessage.Succes, string.Format(Langue.T("{0} étiquette(s) envoyée(s) à l'imprimante."), etiquettes.Count * s.Exemplaires));
                }
                catch (Exception ex)
                {
                    if (!(ex is InvalidPrinterException || ex is System.ComponentModel.Win32Exception))
                        throw;
                    Avertir(Langue.T("Impression impossible : ") + ex.Message);
                }
            }
        }

        private void EnregistrerEtiquettes(PageEtiquettes p)
        {
            EtiquettesSpec s;
            List<EtiquettePlan> etiquettes;
            if (!EtiquettesPretes(p, out s, out etiquettes))
                return;
            string parDefaut = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments), "CalageMeubles", "Etiquettes");
            string dossier = ChoisirDossier(Langue.T("Dossier où enregistrer les étiquettes"), parDefaut, parDefaut);
            if (dossier == null)
                return;
            try
            {
                Directory.CreateDirectory(dossier);
                List<string> fichiers = ExporterEtiquettes(etiquettes, dossier, "", 300);
                Informer(string.Format(Langue.T("{0} étiquette(s) enregistrée(s) dans « {1} » :\n{2}"), fichiers.Count, dossier, string.Join("\n", fichiers.Select(Path.GetFileName))));
            }
            catch (Exception ex)
            {
                if (!(ex is IOException || ex is UnauthorizedAccessException || ex is ArgumentException || ex is NotSupportedException || ex is System.Runtime.InteropServices.ExternalException))
                    throw;
                Avertir(Langue.T("Enregistrement impossible : ") + ex.Message);
            }
        }

        /// <summary>Images PNG des étiquettes ; un nom pris reçoit un numéro, rien n'est écrasé.</summary>
        private static List<string> ExporterEtiquettes(List<EtiquettePlan> etiquettes, string dossier, string prefixe, int dpi)
        {
            List<string> fichiers = new List<string>();
            char[] interdits = Path.GetInvalidFileNameChars();
            foreach (EtiquettePlan e in etiquettes)
            {
                string nom = prefixe + new string(e.Nom.Replace(" / ", "-").Select(ch => interdits.Contains(ch) || ch == ' ' ? '_' : ch).ToArray());
                string chemin = Path.Combine(dossier, nom + ".png");
                for (int k = 2; File.Exists(chemin); k++)
                    chemin = Path.Combine(dossier, nom + "_" + k + ".png");
                using (Bitmap b = ApercuEtiquettes.Image(e, dpi))
                    b.Save(chemin, System.Drawing.Imaging.ImageFormat.Png);
                fichiers.Add(chemin);
            }
            return fichiers;
        }

        /// <summary>Images des étiquettes de l'onglet (CalageMeubles.Apercu.exe --capture).</summary>
        public int ExporterApercuEtiquettes(bool palette, string dossier, string prefixe)
        {
            PageEtiquettes p = palette ? _etiqPalette : _etiqKit;
            return ExporterEtiquettes(CalculEtiquettes.Dessiner(LireEtiquettes(p), p.Colis()), dossier, prefixe, 150).Count;
        }
    }
}
