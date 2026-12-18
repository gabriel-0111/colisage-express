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
    /// Espace « Colisage carton », fenêtres Mousse (mousse de protection entre les couches de panneaux et sur les chants)
    /// et Cerclage (feuillards autour du carton, comme pour la palette).
    /// </summary>
    public partial class ColisagePanel
    {
        private CheckBox _kitMousse, _kitMousseDessusDessous, _kitCerclageCoins;
        private ComboBox _kitMousseType, _kitCerclageMatiere;
        private NumericUpDown _kitMousseEpaisseur, _kitMousseDensite, _kitMousseChants,
            _kitCerclageLargeur, _kitCerclageLongueur, _kitCerclageHorizontal, _kitFeuillardLargeur, _kitFeuillardEpaisseur, _kitCerclageRecouvrement;
        private Label _kitResumeMousse, _kitResumeCerclage, _kitConseilCerclage, _kitDetailCerclage;
        private SchemaPileKit _kitPileMousse;
        private SchemaCerclageKit _kitSchemaCerclage;

        /// <summary>Mousses courantes : épaisseur (mm) et masse volumique (kg/m³).</summary>
        private static readonly double[][] Mousses =
        {
            new[] { 2.0, 30 }, new[] { 5.0, 25 }, new[] { 10.0, 25 }, new[] { 4.0, 18 }, new[] { 20.0, 20 }
        };

        private static string[] NomsMousses()
        {
            return new[]
            {
                Langue.T("Mousse polyéthylène 2 mm"), Langue.T("Mousse polyéthylène 5 mm"), Langue.T("Mousse polyéthylène 10 mm"),
                Langue.T("Papier bulle 4 mm"), Langue.T("Mousse polyuréthane 20 mm"), Langue.T("Personnalisé")
            };
        }

        private static void IconeMousse(Graphics g, RectangleF r)
        {
            g.SmoothingMode = System.Drawing.Drawing2D.SmoothingMode.AntiAlias;
            float h = r.Height / 16f;
            RectangleF bas = new RectangleF(r.X + 1, r.Y + 11 * h, r.Width - 2, 3 * h), mousse = new RectangleF(r.X + 1, r.Y + 7 * h, r.Width - 2, 3.5f * h),
                haut = new RectangleF(r.X + 1, r.Y + 3 * h, r.Width - 2, 3 * h);
            foreach (RectangleF p in new[] { bas, haut })
            {
                using (Brush b = new SolidBrush(CouleursKit.Panneau))
                    g.FillRectangle(b, p);
                using (Pen t = new Pen(CouleursKit.Assombrir(CouleursKit.Panneau, 0.5)))
                    g.DrawRectangle(t, p.X, p.Y, p.Width, p.Height);
            }
            using (Brush b = new SolidBrush(CouleursKit.Mousse))
                g.FillRectangle(b, mousse);
            using (Pen t = new Pen(CouleursKit.Assombrir(CouleursKit.Mousse, 0.55)))
            {
                g.DrawRectangle(t, mousse.X, mousse.Y, mousse.Width, mousse.Height);
                for (float x = mousse.X + 2; x < mousse.Right - 1; x += 3)
                    g.DrawEllipse(t, x, mousse.Y + mousse.Height / 2 - 0.6f, 1.2f, 1.2f);
            }
        }

        // ------------------------------------------------------------------ Fenêtre Mousse

        private Control ConstruirePageKitMousse()
        {
            TableLayoutPanel col;
            Panel page = PageDefilante(out col);
            Ajouter(col, BoutonEffacer(Langue.T("Mousse"), EffacerKitMousse));

            TableLayoutPanel couches = Colonne1();
            _kitMousse = Case(Langue.T("Mousse entre les couches de panneaux"),
                Langue.T("Une feuille de mousse de la taille de la pile, posée sur chaque couche, contre les panneaux (l'intercalaire en carton reste au-dessus ; mettez son épaisseur à 0 pour ne garder que la mousse)."));
            _kitMousse.Name = "KitMousse";
            Ajouter(couches, _kitMousse);
            TableLayoutPanel f = Formulaire();
            _kitMousseType = new ComboBox();
            _kitMousseType.DropDownStyle = ComboBoxStyle.DropDownList;
            _kitMousseType.Items.AddRange(NomsMousses());
            _kitMousseType.Width = 220;
            _kitMousseType.Anchor = AnchorStyles.Left;
            _kitMousseType.Font = Theme.Police;
            Ligne(f, Langue.T("Type de mousse"), _kitMousseType, Langue.T("Choisit l'épaisseur et la masse volumique courantes ; « Personnalisé » garde vos valeurs."));
            _kitMousseEpaisseur = Nombre(100);
            _kitMousseEpaisseur.Increment = 1;
            Ligne(f, Langue.T("Épaisseur (mm)"), _kitMousseEpaisseur, Langue.T("Épaisseur d'une feuille de mousse, comptée dans la hauteur de la pile."));
            _kitMousseDensite = Nombre(500);
            _kitMousseDensite.Increment = 5;
            _kitMousseDensite.DecimalPlaces = 0;
            Ligne(f, Langue.T("Masse volumique (kg/m³)"), _kitMousseDensite, Langue.T("Pour le poids du colis : mousse polyéthylène 20 à 35 kg/m³, polyuréthane 15 à 30 kg/m³."));
            Ajouter(couches, f);
            _kitMousseDessusDessous = Case(Langue.T("Aussi au fond du carton et sur le dessus"),
                Langue.T("Ajoute une feuille de mousse sous la première couche et une sur la dernière."));
            Ajouter(couches, _kitMousseDessusDessous);
            Ajouter(col, Groupe(Langue.T("Mousse entre les couches"), couches,
                Langue.T("Protège les faces des panneaux (mélaminé, laqué, verre) des frottements et des chocs pendant le transport.")));

            TableLayoutPanel fc = Formulaire();
            _kitMousseChants = Nombre(200);
            _kitMousseChants.Increment = 5;
            Ligne(fc, Langue.T("Épaisseur autour de la pile (mm)"), _kitMousseChants,
                Langue.T("Bande de mousse sur les quatre côtés de la pile, contre les chants des panneaux. Le carton est agrandi d'autant. 0 = sans."));
            Ajouter(col, Groupe(Langue.T("Protection des chants"), fc, Langue.T("Protège les bords et les angles des panneaux contre les chocs latéraux.")));

            TableLayoutPanel resultat = Colonne1();
            _kitResumeMousse = Etiquette("");
            _kitResumeMousse.Margin = new Padding(3, 0, 3, 6);
            _messages.Add(_kitResumeMousse);
            Ajouter(resultat, _kitResumeMousse);
            _kitPileMousse = new SchemaPileKit();
            _kitPileMousse.Dock = DockStyle.Fill;
            Ajouter(resultat, _kitPileMousse);
            Ajouter(col, Groupe(Langue.T("Pile protégée"), resultat, Langue.T("Mousse en vert, intercalaires en carton en brun, sachet en bleu.")));

            foreach (NumericUpDown n in new[] { _kitMousseEpaisseur, _kitMousseDensite })
                n.ValueChanged += delegate { SynchroniserTypeMousse(); RecalculerKit(); };
            _kitMousseChants.ValueChanged += delegate { RecalculerKit(); };
            _kitMousseDessusDessous.CheckedChanged += delegate { RecalculerKit(); };
            _kitMousse.CheckedChanged += delegate
            {
                ActiverMousse();
                RecalculerKit();
            };
            _kitMousseType.SelectedIndexChanged += delegate
            {
                if (_kitChargement || _kitMousseType.SelectedIndex < 0 || _kitMousseType.SelectedIndex >= Mousses.Length)
                    return;
                _kitChargement = true;
                Valeur(_kitMousseEpaisseur, Mousses[_kitMousseType.SelectedIndex][0]);
                _kitMousseDensite.Value = (decimal)Mousses[_kitMousseType.SelectedIndex][1];
                _kitChargement = false;
                RecalculerKit();
            };
            return page;
        }

        private void ActiverMousse()
        {
            foreach (Control c in new Control[] { _kitMousseType, _kitMousseEpaisseur, _kitMousseDessusDessous })
                c.Enabled = _kitMousse.Checked;
        }

        private void SynchroniserTypeMousse()
        {
            if (_kitChargement)
                return;
            double ep = Lire(_kitMousseEpaisseur), d = (double)_kitMousseDensite.Value;
            int i = Array.FindIndex(Mousses, m => Math.Abs(m[0] - ep) < 0.01 && Math.Abs(m[1] - d) < 0.5);
            _kitChargement = true;
            _kitMousseType.SelectedIndex = i >= 0 ? i : Mousses.Length;
            _kitChargement = false;        }

        private void AppliquerKitMousse(KitSpec k)
        {
            bool avant = _kitChargement;
            _kitChargement = true;
            _kitMousse.Checked = k.Mousse;
            Valeur(_kitMousseEpaisseur, k.MousseEpaisseur);
            _kitMousseDensite.Value = Borne(_kitMousseDensite, k.MousseDensite);
            _kitMousseDessusDessous.Checked = k.MousseDessusDessous;
            Valeur(_kitMousseChants, k.MousseChants);
            ActiverMousse();
            _kitChargement = false;
            SynchroniserTypeMousse();
            _kitChargement = avant;
        }

        // ------------------------------------------------------------------ Fenêtre Cerclage

        private Control ConstruirePageKitCerclage()
        {
            TableLayoutPanel col;
            Panel page = PageDefilante(out col);
            Ajouter(col, BoutonEffacer(Langue.T("Cerclage"), EffacerKitCerclage));

            TableLayoutPanel apercu = Colonne1();
            _kitResumeCerclage = Etiquette("");
            _kitResumeCerclage.Margin = new Padding(3, 0, 3, 6);
            _messages.Add(_kitResumeCerclage);
            Ajouter(apercu, _kitResumeCerclage);
            _kitSchemaCerclage = new SchemaCerclageKit();
            _kitSchemaCerclage.Dock = DockStyle.Fill;
            Ajouter(apercu, _kitSchemaCerclage);
            Ajouter(col, Groupe(Langue.T("Aperçu"), apercu,
                Langue.T("Les cercles du sens de la longueur passent par-dessus ceux du sens de la largeur ; les ceintures font le tour du carton à l'extérieur.")));

            TableLayoutPanel nombre = Colonne1();
            TableLayoutPanel f = Formulaire();
            _kitCerclageLargeur = CompteurKit();
            _kitCerclageLargeur.Name = "KitCerclageLargeur";
            Ligne(f, Langue.T("Sens de la largeur"), _kitCerclageLargeur, Langue.T("Cercles qui font le tour du carton par le dessus, les deux côtés et le dessous, répartis sur sa longueur. Ce sont les plus courants."));
            _kitCerclageLongueur = CompteurKit();
            Ligne(f, Langue.T("Sens de la longueur"), _kitCerclageLongueur, Langue.T("Cercles qui passent par les deux bouts du carton, répartis sur sa largeur : utiles pour un colis lourd."));
            _kitCerclageHorizontal = CompteurKit();
            Ligne(f, Langue.T("Horizontal (ceinture)"), _kitCerclageHorizontal, Langue.T("Ceintures autour du carton, réparties sur sa hauteur ; pour un carton haut."));
            Ajouter(nombre, f);
            _kitConseilCerclage = Message();
            Ajouter(nombre, _kitConseilCerclage);
            BoutonPM conseil = Bouton(Langue.T("Appliquer le conseil"), (g, r) => Dessin.Coche(g, r, Theme.Vert, 2.6f), AppliquerConseilCerclage,
                Langue.T("Met le nombre de cercles conseillé d'après la longueur et le poids du colis."));
            conseil.Margin = new Padding(0, 2, 0, 4);
            FlowLayoutPanel ligne = Flux();
            ligne.Controls.Add(conseil);
            Ajouter(nombre, ligne);
            Ajouter(col, Groupe(Langue.T("Nombre de cercles sur chaque axe"), nombre));

            TableLayoutPanel ff = Formulaire();
            _kitCerclageMatiere = new ComboBox();
            _kitCerclageMatiere.DropDownStyle = ComboBoxStyle.DropDownList;
            _kitCerclageMatiere.Items.AddRange(new object[] { CalculCerclageCarton.NomMatiere(MatiereFeuillard.Polypropylene), CalculCerclageCarton.NomMatiere(MatiereFeuillard.Polyester) });
            _kitCerclageMatiere.Width = 200;
            _kitCerclageMatiere.Anchor = AnchorStyles.Left;
            _kitCerclageMatiere.Font = Theme.Police;
            Ligne(ff, Langue.T("Matière"), _kitCerclageMatiere, Langue.T("Polypropylène : léger, pour les colis courants. Polyester : plus résistant, pour les colis lourds."));
            _kitFeuillardLargeur = Nombre(50);
            _kitFeuillardLargeur.Increment = 1;
            Ligne(ff, Langue.T("Largeur (mm)"), _kitFeuillardLargeur, Langue.T("Largeur du feuillard (souvent 9 à 16 mm pour un carton)."));
            _kitFeuillardEpaisseur = Nombre(5);
            _kitFeuillardEpaisseur.DecimalPlaces = 2;
            _kitFeuillardEpaisseur.Increment = 0.05m;
            Ligne(ff, Langue.T("Épaisseur (mm)"), _kitFeuillardEpaisseur, Langue.T("Épaisseur du feuillard (souvent 0,5 à 0,8 mm)."));
            _kitCerclageRecouvrement = Nombre(500);
            _kitCerclageRecouvrement.Increment = 5;
            Ligne(ff, Langue.T("Recouvrement (mm)"), _kitCerclageRecouvrement, Langue.T("Longueur ajoutée à chaque cercle pour la soudure ou la chape."));
            TableLayoutPanel feuillard = Colonne1();
            Ajouter(feuillard, ff);
            _kitCerclageCoins = Case(Langue.T("Protège-coins sous le feuillard"), Langue.T("Un protège-coins en plastique à chaque arête du carton franchie par un feuillard."));
            Ajouter(feuillard, _kitCerclageCoins);
            Ajouter(col, Groupe(Langue.T("Feuillard"), feuillard));

            _kitDetailCerclage = Etiquette("");
            _kitDetailCerclage.Margin = new Padding(3, 0, 3, 4);
            _messages.Add(_kitDetailCerclage);
            Ajouter(col, Groupe(Langue.T("Détail des cercles"), _kitDetailCerclage, Langue.T("Position du milieu de chaque feuillard depuis le coin arrière gauche du carton, et sa longueur.")));

            foreach (NumericUpDown n in new[] { _kitFeuillardLargeur, _kitFeuillardEpaisseur, _kitCerclageRecouvrement })
                n.ValueChanged += delegate { RecalculerKit(); };
            _kitCerclageMatiere.SelectedIndexChanged += delegate { RecalculerKit(); };
            _kitCerclageCoins.CheckedChanged += delegate { RecalculerKit(); };
            return page;
        }

        private NumericUpDown CompteurKit()
        {
            NumericUpDown c = new NumericUpDown();
            c.Minimum = 0;
            c.Maximum = CalculCerclageCarton.MaxCercles;
            c.Width = 60;
            c.TextAlign = HorizontalAlignment.Right;
            c.Anchor = AnchorStyles.Left;
            StylePM.Champ(c);
            c.ValueChanged += delegate { RecalculerKit(); };
            return c;
        }

        private void AppliquerConseilCerclage()
        {
            if (_kitResultat == null || !_kitResultat.Valide || _kitResultat.Cerclage == null)
            {
                Statut(TypeMessage.Avertissement, Langue.T("Le carton sera calculé quand les panneaux seront valides (fenêtre Panneaux)."));
                return;
            }
            ResultatCerclageCarton c = _kitResultat.Cerclage;
            _kitChargement = true;
            _kitCerclageLargeur.Value = c.ConseilLargeur;
            _kitCerclageLongueur.Value = c.ConseilLongueur;
            _kitCerclageHorizontal.Value = 0;
            _kitChargement = false;
            RecalculerKit();
            Statut(TypeMessage.Succes, CalculCerclageCarton.Resume(_kitResultat.Cerclage));
        }

        private void AppliquerKitCerclage(CerclageCartonSpec c)
        {
            c = c ?? new CerclageCartonSpec();
            bool avant = _kitChargement;
            _kitChargement = true;
            _kitCerclageLargeur.Value = Math.Max(0, Math.Min(CalculCerclageCarton.MaxCercles, c.NombreLargeur));
            _kitCerclageLongueur.Value = Math.Max(0, Math.Min(CalculCerclageCarton.MaxCercles, c.NombreLongueur));
            _kitCerclageHorizontal.Value = Math.Max(0, Math.Min(CalculCerclageCarton.MaxCercles, c.NombreHorizontal));
            _kitCerclageMatiere.SelectedIndex = c.Matiere == MatiereFeuillard.Polyester ? 1 : 0;
            Valeur(_kitFeuillardLargeur, c.Largeur);
            Valeur(_kitFeuillardEpaisseur, c.Epaisseur);
            Valeur(_kitCerclageRecouvrement, c.Recouvrement);
            _kitCerclageCoins.Checked = c.ProtegeCoins;
            _kitChargement = avant;
        }

        // ------------------------------------------------------------------ Lecture et affichage

        private void LireKitProtection(KitSpec k)
        {
            k.Mousse = _kitMousse.Checked;
            k.MousseEpaisseur = Lire(_kitMousseEpaisseur);
            k.MousseDensite = (double)_kitMousseDensite.Value;
            k.MousseDessusDessous = _kitMousseDessusDessous.Checked;
            k.MousseChants = Lire(_kitMousseChants);
            CerclageCartonSpec c = new CerclageCartonSpec();
            c.NombreLargeur = (int)_kitCerclageLargeur.Value;
            c.NombreLongueur = (int)_kitCerclageLongueur.Value;
            c.NombreHorizontal = (int)_kitCerclageHorizontal.Value;
            c.Matiere = _kitCerclageMatiere.SelectedIndex == 1 ? MatiereFeuillard.Polyester : MatiereFeuillard.Polypropylene;
            c.Largeur = Lire(_kitFeuillardLargeur);
            c.Epaisseur = Lire(_kitFeuillardEpaisseur);
            c.Recouvrement = Lire(_kitCerclageRecouvrement);
            c.ProtegeCoins = _kitCerclageCoins.Checked;
            k.Cerclage = c;
        }

        private void AfficherKitProtection(KitSpec k, ResultatKit r)
        {
            _kitPileMousse.Afficher(k, r);
            _kitSchemaCerclage.Afficher(k, r);
            if (!r.Valide)
            {
                _kitResumeMousse.Text = string.Join("\n", r.Erreurs);
                _kitResumeMousse.ForeColor = Theme.Rouge;
                _kitResumeCerclage.Text = Langue.T("Le carton sera calculé quand les panneaux seront valides (fenêtre Panneaux).");
                _kitResumeCerclage.ForeColor = Theme.Rouge;
                _kitDetailCerclage.Text = "";
                AfficherMessage(_kitConseilCerclage, null);
                return;
            }
            _kitResumeMousse.ForeColor = Theme.Texte;
            _kitResumeMousse.Text = TexteKit.ResumeMousse(k, r);
            _kitResumeCerclage.ForeColor = Theme.Texte;
            ResultatCerclageCarton c = r.Cerclage;
            _kitResumeCerclage.Text = CalculCerclageCarton.Resume(c) + string.Format(Langue.Culture, Langue.T(" — colis de {0:0.0} kg"), r.PoidsTotal);
            AfficherMessage(_kitConseilCerclage, string.Join("\n", c.Conseils));
            _kitConseilCerclage.ForeColor = c.Conseils.Count > 1 ? Theme.Orange : Theme.Texte;
            if (c.Cercles.Count == 0)
                _kitDetailCerclage.Text = Langue.T("Aucun cerclage.");
            else
            {
                List<string> lignes = c.Cercles.Select(x => string.Format(Langue.Culture, Langue.T("  {0} à {1} mm : {2} mm de feuillard"),
                    CalculCerclage.NomSens(x.Sens), CouleursKit.Nb(x.Position), CouleursKit.Nb(x.Developpe)).Trim())
                    .Select(t => t.Length > 0 ? char.ToUpper(t[0], Langue.Culture) + t.Substring(1) : t).ToList();
                lignes.Add(string.Format(Langue.Culture, Langue.T("  Total : {0:0.00} m, {1:0.000} kg{2} — colis cerclé {3} × {4} × {5} mm"), c.LongueurTotale, c.Poids,
                    c.ProtegeCoins > 0 ? string.Format(Langue.Culture, Langue.T(", {0} protège-coins"), c.ProtegeCoins) : "",
                    CouleursKit.Nb(c.ColisLongueur), CouleursKit.Nb(c.ColisLargeur), CouleursKit.Nb(c.ColisHauteur)).Trim());
                _kitDetailCerclage.Text = string.Join("\n", lignes);
            }
        }
    }
}
