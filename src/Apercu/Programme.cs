using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Imaging;
using System.IO;
using System.Linq;
using System.Windows.Forms;
using CalageMeubles.AddIn;
using CalageMeubles.Core;

namespace CalageMeubles.Apercu
{
    /// <summary>
    /// Ouvre le panneau de l'add-in dans une fenêtre, sans SolidWorks, pour essayer le calcul.
    ///   CalageMeubles.Apercu.exe            panneau vide (profils partagés avec l'add-in)
    ///   CalageMeubles.Apercu.exe --demo     panneau rempli avec un exemple
    ///   CalageMeubles.Apercu.exe --capture DOSSIER   enregistre une image de chaque onglet puis quitte
    /// </summary>
    internal static class Programme
    {
        [STAThread]
        private static int Main(string[] args)
        {
            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);

            ColisagePanel panneau = new ColisagePanel(null, new GestionnaireProfils(GestionnaireProfils.DossierParDefaut));
            panneau.Dock = DockStyle.Fill;
            Form fenetre = new Form();
            fenetre.Text = "Colisage Express — aperçu sans SolidWorks";
            fenetre.ClientSize = new Size(470, 720);
            fenetre.StartPosition = FormStartPosition.CenterScreen;
            fenetre.Controls.Add(panneau);

            if (args.Length >= 2 && args[0] == "--capture")
            {
                // Largeur facultative, pour vérifier l'affichage dans un volet étroit.
                int largeur;
                if (args.Length >= 3 && int.TryParse(args[2], out largeur))
                    fenetre.ClientSize = new Size(largeur, 720);
                return Capturer(fenetre, panneau, args[1]);
            }

            if (args.Contains("--demo"))
                panneau.AppliquerProfil(Demo());
            Application.Run(fenetre);
            return 0;
        }

        private static ProfilColisage Demo()
        {
            ProfilColisage p = new ProfilColisage();
            p.Nom = "Démo";
            p.MaximumGlobalParPalette = 8;
            p.Palette.HauteurMaxCdg = 900;
            p.Modeles.Add(Meuble("Commode", 600, 400, 500, 30, 20, null, 5));
            p.Modeles.Add(Meuble("Chevet", 450, 400, 450, 12, 20, null, null));
            p.Modeles.Add(Meuble("Buffet", 600, 400, 500, 150, 10, null, null));
            p.Modeles.Add(Meuble("Armoire", 1100, 600, 1300, 95, 3, 1, null));
            p.Cornieres.Angles = true;
            p.Cornieres.Dessus = true;
            p.Cerclage.NombreLongueur = 1;
            p.Cerclage.NombreLargeur = 2;
            p.Cerclage.NombreHorizontal = 1;
            p.Filmage.Cotes = true;
            p.Filmage.Dessus = true;
            // Armoire en kit (espace Colisage carton).
            p.Kit.Nom = "Armoire 2 portes";
            p.Kit.Panneaux.Add(Panneau("Côté", 1800, 500, 18, 2, 12));
            p.Kit.Panneaux.Add(Panneau("Dos", 1790, 790, 3, 1, 3.5));
            p.Kit.Panneaux.Add(Panneau("Porte", 1780, 395, 18, 2, 9));
            p.Kit.Panneaux.Add(Panneau("Dessus", 800, 500, 18, 2, 5.5));
            p.Kit.Panneaux.Add(Panneau("Étagère", 764, 480, 18, 3, 5));
            p.Kit.Panneaux.Add(Panneau("Socle", 764, 80, 18, 2, 0.8));
            p.Kit.SachetEpaisseur = 18;
            p.Kit.PoidsMax = 0;
            p.Kit.CalesSachet = true;
            p.Kit.Mousse = true;
            p.Kit.MousseEpaisseur = 5;
            p.Kit.MousseDensite = 25;
            p.Kit.MousseChants = 10;
            p.Kit.Cerclage.NombreLargeur = 3;
            p.Kit.Cerclage.NombreLongueur = 1;
            p.Kit.Cerclage.ProtegeCoins = true;
            // Étiquettes : adresses fictives, envoi vers la Suisse.
            foreach (EtiquettesSpec e in new[] { p.Etiquettes, p.Kit.Etiquettes })
            {
                e.Expediteur = "Atelier Démo\n12 rue des Artisans\n69000 Lyon";
                e.Destinataire = "Client Exemple SA\nService réception\n45 avenue du Lac\n1201 Genève";
                e.PaysDestination = "Suisse";
                e.Commande = "CMD-2026-0042";
                e.CodeSH = "9403 60";
                e.Incoterm = "DAP Genève";
            }
            p.Etiquettes.Nimp15 = true;
            p.Etiquettes.NePasGerber = true;
            p.Kit.Etiquettes.GerbageMax = 80;
            return p;
        }

        private static List<PieceExtraite> PiecesArmoire()
        {
            List<PieceExtraite> l = new List<PieceExtraite>();
            for (int i = 0; i < 2; i++) l.Add(new PieceExtraite("Côté", 18, 1800, 500, 12, false));
            l.Add(new PieceExtraite("Dos", 1790, 3, 790, 3.5, false));
            for (int i = 0; i < 2; i++) l.Add(new PieceExtraite("Porte", 1780, 395, 18, 9, false));
            for (int i = 0; i < 2; i++) l.Add(new PieceExtraite("Dessus", 800, 18, 500, 5.5, false));
            for (int i = 0; i < 3; i++) l.Add(new PieceExtraite("Étagère", 764, 18, 480, 5, false));
            for (int i = 0; i < 2; i++) l.Add(new PieceExtraite("Socle", 764, 80, 18, 0.8, false));
            for (int i = 0; i < 24; i++) l.Add(new PieceExtraite("Vis 4x16", 4, 4, 16, 0.002, true));
            for (int i = 0; i < 12; i++) l.Add(new PieceExtraite("Tourillon 8x30", 8, 8, 30, 0.0012, false));
            for (int i = 0; i < 4; i++) l.Add(new PieceExtraite("Charnière", 110, 50, 15, 0.06, false));
            for (int i = 0; i < 2; i++) l.Add(new PieceExtraite("Poignée", 192, 30, 25, 0.09, false));
            for (int i = 0; i < 2; i++) l.Add(new PieceExtraite("Pied tourné", 70, 70, 320, 0.6, false));
            return l;
        }

        private static PanneauKit Panneau(string nom, double l, double w, double t, int q, double poids)
        {
            return new PanneauKit { Nom = nom, Longueur = l, Largeur = w, Epaisseur = t, Quantite = q, Poids = poids };
        }

        private static ModeleMeuble Meuble(string nom, double l, double w, double h, double poids, int quantite, int? niveaux, int? maximum)
        {
            ModeleMeuble m = new ModeleMeuble();
            m.Nom = nom;
            m.Longueur = l;
            m.Largeur = w;
            m.Hauteur = h;
            m.Poids = poids;
            m.Quantite = quantite;
            m.NiveauxMax = niveaux;
            m.MaximumParPalette = maximum;
            return m;
        }

        private static int Capturer(Form fenetre, ColisagePanel panneau, string dossier)
        {
            Directory.CreateDirectory(dossier);
            fenetre.StartPosition = FormStartPosition.Manual;
            fenetre.Location = new Point(-3000, -3000);
            fenetre.ShowInTaskbar = false;
            fenetre.Show();
            panneau.AppliquerProfil(Demo());

            Image(fenetre, panneau, ColisagePanel.OngletPalette, Path.Combine(dossier, "1_palette.png"));
            Image(fenetre, panneau, ColisagePanel.OngletColisage, Path.Combine(dossier, "2_colisage.png"));
            // Colisage carton : panneaux (haut, puis bas de la page avec les couches), carton (haut, puis patron et rapport).
            panneau.OngletKitActif = ColisagePanel.OngletKitPanneaux;
            // Extraction simulée : les corps d'un assemblage d'armoire, comme SolidWorks les donnerait.
            panneau.ImporterPiecesKit("Armoire 2 portes", PiecesArmoire(), string.Format(Langue.T("{0} composant(s) supprimé(s), caché(s) ou exclu(s) de la nomenclature ignoré(s)."), 1), true);
            ImageTelle(fenetre, Path.Combine(dossier, "39_kit_extraction.png"));
            Defiler(panneau, 330);
            ImageTelle(fenetre, Path.Combine(dossier, "40_kit_panneaux.png"));
            Defiler(panneau, 0);
            Defiler(panneau, 900);
            ImageTelle(fenetre, Path.Combine(dossier, "41_kit_empilage.png"));
            Defiler(panneau, 10000);
            ImageTelle(fenetre, Path.Combine(dossier, "42_kit_couches.png"));
            Defiler(panneau, 0);
            panneau.OngletKitActif = ColisagePanel.OngletKitMousse;
            ImageTelle(fenetre, Path.Combine(dossier, "46_kit_mousse.png"));
            Defiler(panneau, 10000);
            ImageTelle(fenetre, Path.Combine(dossier, "47_kit_mousse_pile.png"));
            Defiler(panneau, 0);
            panneau.OngletKitActif = ColisagePanel.OngletKitCerclage;
            ImageTelle(fenetre, Path.Combine(dossier, "48_kit_cerclage.png"));
            Defiler(panneau, 380);
            ImageTelle(fenetre, Path.Combine(dossier, "49_kit_cerclage_nombre.png"));
            Defiler(panneau, 10000);
            ImageTelle(fenetre, Path.Combine(dossier, "50_kit_cerclage_bas.png"));
            Defiler(panneau, 0);
            panneau.OngletKitActif = ColisagePanel.OngletKitMiseEnPlan;
            ImageTelle(fenetre, Path.Combine(dossier, "51_kit_mise_en_plan.png"));
            Defiler(panneau, 10000);
            ImageTelle(fenetre, Path.Combine(dossier, "52_kit_mise_en_plan_bas.png"));
            Defiler(panneau, 0);
            panneau.ExporterApercuMiseEnPlanKit(dossier, "kit_feuille_", 1600);
            panneau.OngletKitActif = ColisagePanel.OngletKitEtiquettes;
            ImageTelle(fenetre, Path.Combine(dossier, "53_kit_etiquettes.png"));
            Defiler(panneau, 10000);
            ImageTelle(fenetre, Path.Combine(dossier, "54_kit_etiquettes_bas.png"));
            Defiler(panneau, 0);
            panneau.ExporterApercuEtiquettes(false, dossier, "etiquette_kit_");
            panneau.OngletKitActif = ColisagePanel.OngletKitCarton;
            ImageTelle(fenetre, Path.Combine(dossier, "43_kit_carton.png"));
            Defiler(panneau, 420);
            ImageTelle(fenetre, Path.Combine(dossier, "44_kit_carton_patron.png"));
            Defiler(panneau, 10000);
            ImageTelle(fenetre, Path.Combine(dossier, "45_kit_rapport.png"));
            Defiler(panneau, 0);
            File.WriteAllText(Path.Combine(dossier, "rapport_kit.txt"), panneau.TexteRapportKit);
            // Autres styles d'emballage : boîte à couvercle (couvercle de 60 mm) et portefeuille.
            foreach (StyleCarton style in new[] { StyleCarton.Couvercle, StyleCarton.Livre, StyleCarton.RabatsRecouvrants })
            {
                ProfilColisage autre = Demo();
                autre.Kit.Style = style;
                autre.Kit.HauteurCouvercle = 60;
                panneau.AppliquerProfil(autre);
                string nom = style.ToString().ToLowerInvariant();
                panneau.OngletKitActif = ColisagePanel.OngletKitCarton;
                ImageTelle(fenetre, Path.Combine(dossier, "70_carton_" + nom + ".png"));
                Defiler(panneau, 560);
                ImageTelle(fenetre, Path.Combine(dossier, "71_carton_" + nom + "_patron.png"));
                Defiler(panneau, 0);
                File.WriteAllText(Path.Combine(dossier, "rapport_kit_" + nom + ".txt"), panneau.TexteRapportKit);
                panneau.OngletKitActif = ColisagePanel.OngletKitMiseEnPlan;
                panneau.ExporterApercuMiseEnPlanKit(dossier, "kit_" + nom + "_feuille_", 1600);
            }
            // Sachet de 40 mm, plus épais qu'une couche de 18 mm : il traverse plusieurs couches.
            ProfilColisage epais = Demo();
            epais.Kit.SachetEpaisseur = 40;
            epais.Kit.CalesSachet = true;
            panneau.AppliquerProfil(epais);
            panneau.OngletKitActif = ColisagePanel.OngletKitPanneaux;
            Defiler(panneau, 330);
            ImageTelle(fenetre, Path.Combine(dossier, "72_sachet_couches_reglage.png"));
            Defiler(panneau, 900);
            ImageTelle(fenetre, Path.Combine(dossier, "73_sachet_couches_pile.png"));
            Defiler(panneau, 0);
            File.WriteAllText(Path.Combine(dossier, "rapport_kit_sachet.txt"), panneau.TexteRapportKit);
            panneau.OngletKitActif = ColisagePanel.OngletKitMiseEnPlan;
            panneau.ExporterApercuMiseEnPlanKit(dossier, "kit_sachet_feuille_", 1600);
            // Carton envoyé vers Colisage palette : nouvelle ligne du tableau des modèles.
            panneau.MenuActif = ColisagePanel.MenuCarton;
            panneau.EnvoyerKitVersPalette();
            ImageTelle(fenetre, Path.Combine(dossier, "74_kit_vers_palette.png"));
            // Export Excel : onglet Export des deux menus, et les deux classeurs.
            panneau.MenuActif = ColisagePanel.MenuCarton;
            panneau.OngletKitActif = ColisagePanel.OngletKitExport;
            ImageTelle(fenetre, Path.Combine(dossier, "76_kit_export.png"));
            File.WriteAllText(Path.Combine(dossier, "export_kit.txt"), panneau.ExporterExcel(false, Path.Combine(dossier, "export_kit.xlsx")).ToString());
            panneau.MenuActif = ColisagePanel.MenuPalette;
            Image(fenetre, panneau, ColisagePanel.OngletExport, Path.Combine(dossier, "75_palette_export.png"));
            File.WriteAllText(Path.Combine(dossier, "export_palette.txt"), panneau.ExporterExcel(true, Path.Combine(dossier, "export_palette.xlsx")).ToString());
            // Kit plus lourd que 30 kg : réparti en plusieurs cartons.
            ProfilColisage lourd = Demo();
            lourd.Kit.PoidsMax = 30;
            panneau.AppliquerProfil(lourd);
            panneau.OngletKitActif = ColisagePanel.OngletKitPanneaux;
            ImageTelle(fenetre, Path.Combine(dossier, "77_kit_cartons.png"));
            panneau.CartonKitAffiche = 1;
            panneau.OngletKitActif = ColisagePanel.OngletKitCarton;
            ImageTelle(fenetre, Path.Combine(dossier, "78_kit_carton2.png"));
            File.WriteAllText(Path.Combine(dossier, "rapport_kit_cartons.txt"), panneau.TexteRapportKit);
            panneau.ExporterExcel(false, Path.Combine(dossier, "export_kit_cartons.xlsx"));
            // Mise en plan des colis : ensemble des colis, nomenclature de toutes les pièces, une feuille par colis.
            panneau.OngletKitActif = ColisagePanel.OngletKitMiseEnPlan;
            panneau.ExporterApercuMiseEnPlanKit(dossier, "kit_colis_feuille_", 1600);
            panneau.OngletKitActif = ColisagePanel.OngletKitCarton;
            // Tous les cartons dans le même assemblage : pièces placées, vues de dessus et de face (contrôle sans SolidWorks).
            Defiler(panneau, 700);
            ImageTelle(fenetre, Path.Combine(dossier, "79_kit_assemblage_reglages.png"));
            Defiler(panneau, 0);
            DessinerAssemblage(panneau.PiecesAssemblageKit(), Path.Combine(dossier, "80_kit_assemblage_cartons.png"));
            panneau.AppliquerProfil(Demo());
            panneau.AppliquerProfil(Demo());

            // Saisie refusée : 0 dans le champ global.
            TextBox max = (TextBox)panneau.Controls.Find("MaximumGlobal", true).Single();
            max.Text = "0";
            Image(fenetre, panneau, ColisagePanel.OngletColisage, Path.Combine(dossier, "3_colisage_refus.png"));
            max.Text = "8";

            Image(fenetre, panneau, ColisagePanel.OngletCorniere, Path.Combine(dossier, "5_corniere.png"));
            Image(fenetre, panneau, ColisagePanel.OngletFilmage, Path.Combine(dossier, "9_filmage.png"));
            Image(fenetre, panneau, ColisagePanel.OngletCerclage, Path.Combine(dossier, "6_cerclage.png"));
            Defiler(panneau, 10000);
            Image(fenetre, panneau, ColisagePanel.OngletCerclage, Path.Combine(dossier, "7_cerclage_bas.png"));
            Defiler(panneau, 0);
            RadioButton dessous = (RadioButton)panneau.Controls.Find("PassageSousPalette", true).Single();
            dessous.Checked = true;
            Image(fenetre, panneau, ColisagePanel.OngletCerclage, Path.Combine(dossier, "8_cerclage_sous_palette.png"));
            ((RadioButton)panneau.Controls.Find("PassageSousPlateau", true).Single()).Checked = true;

            panneau.Calculer();
            Image(fenetre, panneau, ColisagePanel.OngletResultats, Path.Combine(dossier, "4_resultats.png"));
            Image(fenetre, panneau, ColisagePanel.OngletMiseEnPlan, Path.Combine(dossier, "10_mise_en_plan.png"));
            Defiler(panneau, 10000);
            Image(fenetre, panneau, ColisagePanel.OngletMiseEnPlan, Path.Combine(dossier, "11_mise_en_plan_bas.png"));
            Defiler(panneau, 0);
            Image(fenetre, panneau, ColisagePanel.OngletEtiquettes, Path.Combine(dossier, "55_etiquettes.png"));
            Defiler(panneau, 10000);
            Image(fenetre, panneau, ColisagePanel.OngletEtiquettes, Path.Combine(dossier, "56_etiquettes_bas.png"));
            Defiler(panneau, 0);
            panneau.ExporterApercuEtiquettes(true, dossier, "etiquette_palette_");
            // Feuilles de la mise en plan, en grand, pour vérifier la mise en page.
            panneau.ExporterApercuMiseEnPlan(dossier, "feuille_", 1600);

            // Cornières de chaque meuble, en A4 : l'éclaté écarte aussi les meubles d'une couche.
            ProfilColisage parMeuble = Demo();
            parMeuble.Cornieres.ParMeuble = true;
            parMeuble.Cornieres.Cotes = true;
            parMeuble.MiseEnPlan.Format = FormatFeuille.A4Paysage;
            panneau.AppliquerProfil(parMeuble);
            panneau.Calculer();
            panneau.ExporterApercuMiseEnPlan(dossier, "a4_par_meuble_", 1600);

            // Fond de plan importé (le fichier n'est pas lu par l'aperçu) avec un cartouche de 180 × 55 mm.
            ProfilColisage fond = Demo();
            fond.MiseEnPlan.FondDePlan = @"C:\Fonds de plan\Mon entreprise A3.slddrt";
            fond.MiseEnPlan.LargeurCartouche = 180;
            fond.MiseEnPlan.HauteurCartouche = 55;
            panneau.AppliquerProfil(fond);
            panneau.Calculer();
            Image(fenetre, panneau, ColisagePanel.OngletMiseEnPlan, Path.Combine(dossier, "12_mise_en_plan_fond.png"));
            Defiler(panneau, 10000);
            Image(fenetre, panneau, ColisagePanel.OngletMiseEnPlan, Path.Combine(dossier, "12_mise_en_plan_fond.png"));
            panneau.ExporterApercuMiseEnPlan(dossier, "fond_importe_", 1600);

            // Boutons « Effacer l'onglet » : cerclage rempli, puis effacé ; la démo est ensuite rechargée.
            panneau.AppliquerProfil(Demo());
            Image(fenetre, panneau, ColisagePanel.OngletCerclage, Path.Combine(dossier, "27_cerclage_avant_effacer.png"));
            foreach (int o in new[] { ColisagePanel.OngletCorniere, ColisagePanel.OngletFilmage, ColisagePanel.OngletCerclage, ColisagePanel.OngletMiseEnPlan })
                panneau.EffacerOnglet(o);
            Image(fenetre, panneau, ColisagePanel.OngletCerclage, Path.Combine(dossier, "28_cerclage_efface.png"));
            Image(fenetre, panneau, ColisagePanel.OngletCorniere, Path.Combine(dossier, "29_corniere_effacee.png"));
            Image(fenetre, panneau, ColisagePanel.OngletFilmage, Path.Combine(dossier, "30_filmage_efface.png"));
            Image(fenetre, panneau, ColisagePanel.OngletMiseEnPlan, Path.Combine(dossier, "31_mise_en_plan_effacee.png"));

            // Paramètres : la fenêtre, puis le panneau en thème sombre avec des pouces et des livres, et en contraste élevé.
            // Le calcul doit donner le même rapport, quelles que soient les unités de saisie.
            panneau.AppliquerProfil(Demo());
            panneau.Calculer();
            string rapportMm = panneau.TexteRapport;
            using (Form f = panneau.CreerFenetreParametres())
            {
                f.StartPosition = FormStartPosition.Manual;
                f.Location = new Point(-3000, -3000);
                f.Show();
                Application.DoEvents();
                using (Bitmap bmp = new Bitmap(f.Width, f.Height))
                {
                    f.DrawToBitmap(bmp, new Rectangle(0, 0, f.Width, f.Height));
                    bmp.Save(Path.Combine(dossier, "13_parametres.png"), ImageFormat.Png);
                }
                f.Close();
            }
            ParametresAffichage origine = panneau.Parametres;
            panneau.AppliquerParametres(new ParametresAffichage { Theme = ThemeAffichage.Sombre, Longueur = UniteLongueur.Pouce, Masse = UniteMasse.Livre });
            Image(fenetre, panneau, ColisagePanel.OngletPalette, Path.Combine(dossier, "14_sombre_pouces_palette.png"));
            Image(fenetre, panneau, ColisagePanel.OngletColisage, Path.Combine(dossier, "15_sombre_pouces_colisage.png"));
            Image(fenetre, panneau, ColisagePanel.OngletResultats, Path.Combine(dossier, "16_sombre_resultats_gardes.png"));
            panneau.Calculer();
            string rapportPouces = panneau.TexteRapport;
            panneau.AppliquerParametres(new ParametresAffichage { Theme = ThemeAffichage.ContrasteEleve, Taille = TailleTexte.Grande, Longueur = UniteLongueur.Centimetre });
            Image(fenetre, panneau, ColisagePanel.OngletPalette, Path.Combine(dossier, "17_contraste_cm.png"));
            panneau.Calculer();
            string rapportCm = panneau.TexteRapport;

            // Anglais : le panneau, la fenêtre Paramètres, le rapport et les feuilles.
            panneau.AppliquerParametres(new ParametresAffichage { LangueInterface = LangueAffichage.Anglais });
            Image(fenetre, panneau, ColisagePanel.OngletResultats, Path.Combine(dossier, "18_en_resultats.png"));
            panneau.Calculer();
            Image(fenetre, panneau, ColisagePanel.OngletPalette, Path.Combine(dossier, "19_en_palette.png"));
            Image(fenetre, panneau, ColisagePanel.OngletColisage, Path.Combine(dossier, "20_en_colisage.png"));
            Image(fenetre, panneau, ColisagePanel.OngletCorniere, Path.Combine(dossier, "21_en_corniere.png"));
            Image(fenetre, panneau, ColisagePanel.OngletFilmage, Path.Combine(dossier, "22_en_filmage.png"));
            Image(fenetre, panneau, ColisagePanel.OngletCerclage, Path.Combine(dossier, "23_en_cerclage.png"));
            Image(fenetre, panneau, ColisagePanel.OngletResultats, Path.Combine(dossier, "24_en_resultats_calcules.png"));
            Image(fenetre, panneau, ColisagePanel.OngletMiseEnPlan, Path.Combine(dossier, "25_en_mise_en_plan.png"));
            File.WriteAllText(Path.Combine(dossier, "rapport_en.txt"), panneau.TexteRapport);
            panneau.ExporterApercuMiseEnPlan(dossier, "en_feuille_", 1600);
            using (Form f = panneau.CreerFenetreParametres())
            {
                f.StartPosition = FormStartPosition.Manual;
                f.Location = new Point(-3000, -3000);
                f.Show();
                Application.DoEvents();
                using (Bitmap bmp = new Bitmap(f.Width, f.Height))
                {
                    f.DrawToBitmap(bmp, new Rectangle(0, 0, f.Width, f.Height));
                    bmp.Save(Path.Combine(dossier, "26_en_parametres.png"), ImageFormat.Png);
                }
                f.Close();
            }
            panneau.AppliquerParametres(origine);

            // Volet élargi : tableaux, aperçus, schémas et listes suivent la largeur.
            Size taille = fenetre.ClientSize;
            panneau.AppliquerProfil(Demo());
            panneau.Calculer();
            fenetre.ClientSize = new Size(1000, 900);
            Application.DoEvents();
            Image(fenetre, panneau, ColisagePanel.OngletColisage, Path.Combine(dossier, "60_large_colisage.png"));
            Image(fenetre, panneau, ColisagePanel.OngletResultats, Path.Combine(dossier, "61_large_resultats.png"));
            Image(fenetre, panneau, ColisagePanel.OngletCerclage, Path.Combine(dossier, "62_large_cerclage.png"));
            Image(fenetre, panneau, ColisagePanel.OngletMiseEnPlan, Path.Combine(dossier, "63_large_mise_en_plan.png"));
            Image(fenetre, panneau, ColisagePanel.OngletEtiquettes, Path.Combine(dossier, "64_large_etiquettes.png"));
            panneau.MenuActif = 1;
            panneau.OngletKitActif = ColisagePanel.OngletKitPanneaux;
            panneau.ImporterPiecesKit("Armoire 2 portes", PiecesArmoire(), null, true);
            ImageTelle(fenetre, Path.Combine(dossier, "65_large_kit_panneaux.png"));
            panneau.OngletKitActif = ColisagePanel.OngletKitCerclage;
            ImageTelle(fenetre, Path.Combine(dossier, "66_large_kit_cerclage.png"));
            panneau.MenuActif = 0;
            fenetre.ClientSize = taille;
            Application.DoEvents();
            Image(fenetre, panneau, ColisagePanel.OngletColisage, Path.Combine(dossier, "67_etroit_colisage.png"));
            fenetre.Close();
            if (rapportPouces != rapportMm || rapportCm != rapportMm)
            {
                Console.Error.WriteLine("Le rapport change avec les unités de saisie.");
                File.WriteAllText(Path.Combine(dossier, "rapport_mm.txt"), rapportMm);
                File.WriteAllText(Path.Combine(dossier, "rapport_pouces.txt"), rapportPouces);
                File.WriteAllText(Path.Combine(dossier, "rapport_cm.txt"), rapportCm);
                return 2;
            }
            return 0;
        }

        /// <summary>Fait défiler les pages visibles du panneau (position verticale en pixels).</summary>
        /// <summary>Vue de dessus (X, Z) et vue de face (X, Y) des pièces de l'assemblage du kit, pour vérifier leur place.</summary>
        private static void DessinerAssemblage(List<PieceKit> pieces, string chemin)
        {
            List<KeyValuePair<PieceKit, double[]>> poses = pieces.SelectMany(p => p.Poses.Select(x => new KeyValuePair<PieceKit, double[]>(p, x.Boite))).ToList();
            if (poses.Count == 0)
                return;
            double[] t = DossierKit.Englober(poses.Select(x => x.Value).ToList());
            int largeur = 1100, marge = 30;
            double echelle = (largeur - 2 * marge) / (t[1] - t[0]);
            int hDessus = (int)((t[5] - t[4]) * echelle), hFace = (int)((t[3] - t[2]) * echelle);
            using (Bitmap bmp = new Bitmap(largeur, hDessus + hFace + 4 * marge + 20))
            using (Graphics g = Graphics.FromImage(bmp))
            using (Font police = new Font("Segoe UI", 10))
            {
                g.Clear(Color.White);
                g.DrawString("Dessus (X vers la droite, avant en haut)", police, Brushes.Black, marge, 4);
                g.DrawString("Face (Y vers le haut)", police, Brushes.Black, marge, hDessus + 2 * marge + 4);
                foreach (KeyValuePair<PieceKit, double[]> p in poses.OrderBy(x => x.Key.Type == TypeElementKit.Etiquette ? 2 : x.Key.Type == TypeElementKit.Carton ? 1 : 0))
                {
                    double[] b = p.Value;
                    Color c = Color.FromArgb(p.Key.Type == TypeElementKit.Carton ? 60 : 160,
                        (int)(p.Key.Couleur[0] * 255), (int)(p.Key.Couleur[1] * 255), (int)(p.Key.Couleur[2] * 255));
                    float x = (float)(marge + (b[0] - t[0]) * echelle), l = (float)((b[1] - b[0]) * echelle);
                    RectangleF dessus = new RectangleF(x, (float)(2 * marge + (t[5] - b[5]) * echelle - marge + 20), l, (float)((b[5] - b[4]) * echelle));
                    RectangleF face = new RectangleF(x, (float)(hDessus + 3 * marge + 20 + (t[3] - b[3]) * echelle), l, (float)((b[3] - b[2]) * echelle));
                    using (Brush br = new SolidBrush(c))
                    using (Pen pen = new Pen(Color.FromArgb(120, 60, 40)))
                        foreach (RectangleF r in new[] { dessus, face })
                        {
                            g.FillRectangle(br, r);
                            g.DrawRectangle(pen, r.X, r.Y, Math.Max(1, r.Width), Math.Max(1, r.Height));
                        }
                }
                bmp.Save(chemin, ImageFormat.Png);
            }
        }

        private static void Defiler(Control parent, int y)
        {
            foreach (Control c in parent.Controls)
            {
                ScrollableControl s = c as ScrollableControl;
                if (s != null && s.AutoScroll && s.Visible)
                    s.AutoScrollPosition = new Point(0, y);
                Defiler(c, y);
            }
        }

        private static void Image(Form fenetre, ColisagePanel panneau, int onglet, string chemin)
        {
            panneau.OngletActif = onglet;
            ImageTelle(fenetre, chemin);
        }

        /// <summary>Capture de la fenêtre telle qu'elle est affichée.</summary>
        private static void ImageTelle(Form fenetre, string chemin)
        {
            Application.DoEvents();
            using (Bitmap bmp = new Bitmap(fenetre.Width, fenetre.Height))
            {
                fenetre.DrawToBitmap(bmp, new Rectangle(0, 0, fenetre.Width, fenetre.Height));
                bmp.Save(chemin, ImageFormat.Png);
            }
        }
    }
}
