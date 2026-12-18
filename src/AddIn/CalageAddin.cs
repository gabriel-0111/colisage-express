using System;
using System.Reflection;
using System.Drawing;
using System.Drawing.Imaging;
using System.IO;
using System.Runtime.InteropServices;
using System.Windows.Forms;
using CalageMeubles.Core;
using Microsoft.Win32;
using SolidWorks.Interop.sldworks;
using SolidWorks.Interop.swpublished;

namespace CalageMeubles.AddIn
{
    /// <summary>
    /// Point d'entrée de l'add-in SolidWorks : ajoute l'onglet « Colisage Express » au volet des tâches.
    /// Enregistrement : RegAsm /codebase (voir installer.ps1), qui appelle EnregistrerCom.
    /// </summary>
    // Classe appelée par SolidWorks et COM sous son nom : jamais obscurcie (voir obfuscar.xml).
    [Obfuscation(Exclude = true, ApplyToMembers = true)]
    [ComVisible(true)]
    [Guid("8AEAE7AD-C4F8-4459-B437-E4C0B4BD0A27")]
    [ProgId("CalageMeubles.AddIn")]
    public class CalageAddin : ISwAddin
    {
        public const string Version = "1.48.0";

        private const string Description = "Calcule le colisage de meubles sur palettes (surface, hauteur, gerbage, charge, centre de gravité, maximum par palette). " + Auteur.DroitsReservesFr;

        private ISldWorks _app;
        private TaskpaneView _vue;
        private ColisagePanel _panneau;

        public bool ConnectToSW(object ThisSW, int Cookie)
        {
            try
            {
                _app = (ISldWorks)ThisSW;
                Journal.Ecrire(string.Format("Démarrage de l'add-in {0} dans SolidWorks {1}", Version, _app.RevisionNumber()));
                _vue = _app.CreateTaskpaneView2(CreerIcone(), ColisagePanel.Titre);
                _panneau = new ColisagePanel(new ServiceSolidWorks(_app), new GestionnaireProfils(GestionnaireProfils.DossierParDefaut));
                _vue.DisplayWindowFromHandlex64(_panneau.Handle.ToInt64());
                return true;
            }
            catch (Exception ex)
            {
                Journal.Erreur("démarrage de l'add-in", ex);
                MessageBox.Show(Langue.T("Le complément « ") + ColisagePanel.Titre + Langue.T(" » n'a pas pu démarrer : ") + ex.Message,
                    ColisagePanel.Titre, MessageBoxButtons.OK, MessageBoxIcon.Error);
                return false;
            }
        }

        public bool DisconnectFromSW()
        {
            Journal.Ecrire("Arrêt de l'add-in");
            if (_vue != null)
            {
                _vue.DeleteView();
                Marshal.ReleaseComObject(_vue);
                _vue = null;
            }
            if (_panneau != null)
            {
                _panneau.Dispose();
                _panneau = null;
            }
            if (_app != null)
            {
                Marshal.ReleaseComObject(_app);
                _app = null;
            }
            GC.Collect();
            GC.WaitForPendingFinalizers();
            GC.Collect();
            GC.WaitForPendingFinalizers();
            return true;
        }

        /// <summary>Icône 16 × 18 de l'onglet du volet des tâches (une palette et un colis), créée au premier lancement.</summary>
        private static string CreerIcone()
        {
            try
            {
                string dossier = Path.Combine(System.Environment.GetFolderPath(System.Environment.SpecialFolder.LocalApplicationData), "CalageMeubles");
                string chemin = Path.Combine(dossier, "icone_volet.bmp");
                if (File.Exists(chemin))
                    return chemin;
                Directory.CreateDirectory(dossier);
                using (Bitmap bmp = new Bitmap(16, 18, PixelFormat.Format24bppRgb))
                using (Graphics g = Graphics.FromImage(bmp))
                {
                    g.Clear(Color.White);
                    using (Brush bois = new SolidBrush(Color.FromArgb(166, 112, 58)))
                    {
                        g.FillRectangle(bois, 0, 14, 16, 2);
                        g.FillRectangle(bois, 1, 16, 3, 2);
                        g.FillRectangle(bois, 7, 16, 2, 2);
                        g.FillRectangle(bois, 12, 16, 3, 2);
                    }
                    using (Brush carton = new SolidBrush(Color.FromArgb(205, 160, 90)))
                        g.FillRectangle(carton, 2, 4, 12, 10);
                    using (Pen trait = new Pen(Color.FromArgb(110, 70, 30)))
                    {
                        g.DrawRectangle(trait, 2, 4, 11, 9);
                        g.DrawLine(trait, 2, 8, 13, 8);
                    }
                    bmp.Save(chemin, ImageFormat.Bmp);
                }
                return chemin;
            }
            catch (Exception)
            {
                return "";
            }
        }

        [ComRegisterFunction]
        public static void EnregistrerCom(Type t)
        {
            string guid = "{" + t.GUID.ToString() + "}";
            using (RegistryKey cle = Registry.LocalMachine.CreateSubKey(@"SOFTWARE\SolidWorks\Addins\" + guid))
            {
                cle.SetValue(null, 0, RegistryValueKind.DWord);
                cle.SetValue("Description", Description);
                cle.SetValue("Title", ColisagePanel.Titre);
            }
            using (RegistryKey cle = Registry.CurrentUser.CreateSubKey(@"Software\SolidWorks\AddInsStartup\" + guid))
            {
                cle.SetValue(null, 1, RegistryValueKind.DWord);
            }
        }

        [ComUnregisterFunction]
        public static void DesinscrireCom(Type t)
        {
            string guid = "{" + t.GUID.ToString() + "}";
            Registry.LocalMachine.DeleteSubKey(@"SOFTWARE\SolidWorks\Addins\" + guid, false);
            Registry.CurrentUser.DeleteSubKey(@"Software\SolidWorks\AddInsStartup\" + guid, false);
        }
    }
}
