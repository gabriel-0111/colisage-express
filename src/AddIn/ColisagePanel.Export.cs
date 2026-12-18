using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Windows.Forms;
using CalageMeubles.Commun;
using CalageMeubles.Core;

namespace CalageMeubles.AddIn
{
    /// <summary>
    /// Fenêtre « Export » des deux menus : toutes les données (saisies, résultats, plan de pose, protections, nomenclature, étapes)
    /// vers un classeur Excel (.xlsx), une feuille par sujet. Le fichier est écrit sans Excel ; il s'ouvre dans Excel ou LibreOffice.
    /// </summary>
    public partial class ColisagePanel
    {
        private class PageExport
        {
            public bool Palette;
            public CheckBox Saisies, Resultats, Positions, Protections, Nomenclature, Etapes, Ouvrir;
            public Label Message;
            public string DernierDossier;
        }

        private PageExport _exportPalette, _exportKit;

        private Control ConstruirePageExportPalette()
        {
            _exportPalette = new PageExport { Palette = true };
            return ConstruirePageExport(_exportPalette, OngletExport);
        }

        private Control ConstruirePageExportKit()
        {
            _exportKit = new PageExport { Palette = false };
            return ConstruirePageExport(_exportKit, EffacerKitExport);
        }

        private Control ConstruirePageExport(PageExport p, int codeEffacer)
        {
            TableLayoutPanel col;
            Panel page = PageDefilante(out col);
            Ajouter(col, BoutonEffacer(Langue.T("Export"), codeEffacer));

            TableLayoutPanel export = Colonne1();
            BoutonPM bouton = Bouton(Langue.T("Exporter vers Excel…"), Dessin.IconeTableur, () => Exporter(p),
                Langue.T("Choisit où enregistrer le classeur (.xlsx), puis l'écrit avec le contenu coché."));
            bouton.MettreEnAvant();
            bouton.Margin = new Padding(3, 4, 0, 6);
            FlowLayoutPanel ligne = Flux();
            ligne.Controls.Add(bouton);
            Ajouter(export, ligne);
            p.Ouvrir = Case(Langue.T("Ouvrir le classeur après l'export"), Langue.T("Ouvre le fichier avec le tableur de Windows (Excel, LibreOffice…)."));
            p.Ouvrir.Checked = true;
            Ajouter(export, p.Ouvrir);
            p.Message = Message();
            Ajouter(export, p.Message);
            Ajouter(col, Groupe(Langue.T("Tableau Excel"), export,
                p.Palette ? Langue.T("Les données du colisage palette, une feuille par sujet. Longueurs en mm, poids en kg ; les nombres restent des nombres.")
                          : Langue.T("Les données du colis en kit, une feuille par sujet. Longueurs en mm, poids en kg ; les nombres restent des nombres.")));

            TableLayoutPanel contenu = Colonne1();
            if (p.Palette)
            {
                p.Saisies = Case(Langue.T("Données saisies : palette et tableau des meubles"), null);
                p.Resultats = Case(Langue.T("Résultats : par modèle et par palette"), null);
                p.Positions = Case(Langue.T("Plan de pose : position de chaque meuble"), null);
                p.Protections = Case(Langue.T("Protections : cornières, cerclage et film"), null);
                p.Nomenclature = Case(Langue.T("Nomenclature de chaque palette pleine"), null);
                p.Etapes = Case(Langue.T("Étapes de préparation"), null);
            }
            else
            {
                p.Saisies = Case(Langue.T("Données saisies : panneaux et réglages"), null);
                p.Resultats = Case(Langue.T("Poids du colis, élément par élément"), null);
                p.Positions = Case(Langue.T("Empilage : position de chaque pièce, couche par couche"), null);
                p.Protections = Case(Langue.T("Carton (dimensions, feuilles à plat) et cerclage"), null);
                p.Nomenclature = Case(Langue.T("Nomenclature du colis"), null);
                p.Etapes = Case(Langue.T("Étapes de préparation"), null);
            }
            foreach (CheckBox c in Cases(p))
            {
                c.Checked = true;
                Ajouter(contenu, c);
            }
            Ajouter(col, Groupe(Langue.T("Contenu"), contenu, Langue.T("La feuille « Résumé » est toujours exportée.")));
            return page;
        }

        private static CheckBox[] Cases(PageExport p)
        {
            return new[] { p.Saisies, p.Resultats, p.Positions, p.Protections, p.Nomenclature, p.Etapes };
        }

        private static ExportSpec LireExport(PageExport p)
        {
            return new ExportSpec
            {
                Saisies = p.Saisies.Checked, Resultats = p.Resultats.Checked, Positions = p.Positions.Checked,
                Protections = p.Protections.Checked, Nomenclature = p.Nomenclature.Checked, Etapes = p.Etapes.Checked
            };
        }

        private void EffacerExport(PageExport p)
        {
            foreach (CheckBox c in Cases(p))
                c.Checked = true;
            p.Ouvrir.Checked = true;
            AfficherMessage(p.Message, null);
        }

        /// <summary>Classeur du colisage palette : données lues dans le panneau, calcul refait pour être à jour.</summary>
        private Classeur ClasseurPalette(ExportSpec s, out List<string> erreurs)
        {
            DonneesColisage donnees;
            if (!LireDonnees(out donnees, out erreurs))
                return null;
            ResultatColisage r = MoteurColisage.Calculer(donnees);
            string titre = string.IsNullOrWhiteSpace(donnees.Palette.Nom) ? Langue.T("Colisage palette") : Langue.T("Colisage palette — ") + donnees.Palette.Nom.Trim();
            return ExportExcel.Palette(donnees, r, s, titre, DateTime.Now);
        }

        private Classeur ClasseurKit(ExportSpec s, out List<string> erreurs)
        {
            erreurs = new List<string>();
            RecalculerKit();
            return ExportExcel.Kit(LireKit(), _kitPartage, s, DateTime.Now);
        }

        private void Exporter(PageExport p)
        {
            List<string> erreurs;
            Classeur c = p.Palette ? ClasseurPalette(LireExport(p), out erreurs) : ClasseurKit(LireExport(p), out erreurs);
            if (c == null)
            {
                Avertir(Langue.T("Export impossible"), erreurs);
                return;
            }
            string nom = p.Palette ? Langue.T("Colisage palette") : TransfertKit.NomModele(LireKit());
            using (SaveFileDialog dialogue = new SaveFileDialog())
            {
                dialogue.Title = Langue.T("Enregistrer le classeur Excel");
                dialogue.Filter = Langue.T("Classeur Excel (*.xlsx)|*.xlsx");
                dialogue.DefaultExt = "xlsx";
                dialogue.AddExtension = true;
                dialogue.OverwritePrompt = true;
                dialogue.FileName = AssemblageKit.NomFichier(nom + " " + DateTime.Now.ToString("yyyy-MM-dd")).Replace(".SLDPRT", ".xlsx");
                dialogue.InitialDirectory = p.DernierDossier ?? Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments);
                if (dialogue.ShowDialog(this) != DialogResult.OK)
                    return;
                string chemin = dialogue.FileName;
                string erreur = ExporterVers(c, chemin);
                if (erreur != null)
                {
                    AfficherMessage(p.Message, erreur);
                    p.Message.ForeColor = Theme.Rouge;
                    Avertir(erreur);
                    return;
                }
                p.DernierDossier = Path.GetDirectoryName(chemin);
                AfficherMessage(p.Message, string.Format(Langue.T("Exporté : {0} ({1} feuilles)."), chemin, c.Feuilles.Count));
                p.Message.ForeColor = Theme.Vert;
                Statut(TypeMessage.Succes, string.Format(Langue.T("Classeur Excel enregistré : {0}"), Path.GetFileName(chemin)));
                if (p.Ouvrir.Checked)
                    try
                    {
                        Process.Start(new ProcessStartInfo(chemin) { UseShellExecute = true });
                    }
                    catch (Exception ex)
                    {
                        if (!(ex is System.ComponentModel.Win32Exception) && !(ex is InvalidOperationException))
                            throw;
                        Informer(string.Format(Langue.T("Le classeur est enregistré, mais aucun tableur ne l'a ouvert : {0}"), ex.Message));
                    }
            }
        }

        /// <summary>Écrit le classeur ; rend null, ou le message d'erreur (fichier ouvert dans Excel, dossier protégé…).</summary>
        private static string ExporterVers(Classeur c, string chemin)
        {
            try
            {
                c.Enregistrer(chemin);
                return null;
            }
            catch (Exception ex)
            {
                if (!(ex is IOException) && !(ex is UnauthorizedAccessException) && !(ex is System.Security.SecurityException))
                    throw;
                return string.Format(Langue.T("Impossible d'enregistrer « {0} » : {1}\nLe fichier est peut-être ouvert dans Excel : fermez-le, puis recommencez."), chemin, ex.Message);
            }
        }

        /// <summary>Export sans boîte de dialogue (CalageMeubles.Apercu.exe --capture).</summary>
        public int ExporterExcel(bool palette, string chemin)
        {
            List<string> erreurs;
            PageExport p = palette ? _exportPalette : _exportKit;
            Classeur c = palette ? ClasseurPalette(LireExport(p), out erreurs) : ClasseurKit(LireExport(p), out erreurs);
            if (c == null || ExporterVers(c, chemin) != null)
                return 0;
            return c.Feuilles.Count;
        }
    }
}
