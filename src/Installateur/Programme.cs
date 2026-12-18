using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Imaging;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Security.Principal;
using System.Text;
using System.Windows.Forms;

namespace CalageMeubles.Installateur
{
    /// <summary>
    /// Installer-ColisageExpress.exe
    ///   (sans argument)               fenêtre d'installation (demande les droits administrateur)
    ///   /desinstaller                 fenêtre, désinstallation proposée directement
    ///   /silencieux                   installation sans fenêtre (journal dans %TEMP%\CalageMeubles-installation.log)
    ///   /desinstaller /silencieux     désinstallation sans fenêtre
    ///   /verifier DOSSIER             extrait les fichiers dans DOSSIER et contrôle l'add-in, sans rien installer
    /// </summary>
    internal static class Programme
    {
        [STAThread]
        private static int Main(string[] args)
        {
            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);

            int i = Index(args, "/verifier");
            if (i >= 0)
                return Verifier(i + 1 < args.Length ? args[i + 1] : Path.Combine(Path.GetTempPath(), "CalageMeubles-verification"));
            i = Index(args, "/capture");
            if (i >= 0 && i + 1 < args.Length)
                return Capturer(args[i + 1]);

            if (!EstAdministrateur())
                return RelancerEnAdministrateur(args);

            bool desinstaller = Index(args, "/desinstaller") >= 0;
            int code = 0;
            if (Index(args, "/silencieux") >= 0)
                code = Silencieux(desinstaller);
            else
                Application.Run(new FenetreInstallation(desinstaller));

            if (Installation.SuppressionDiffereeDemandee)
                Installation.LancerSuppressionDifferee();
            return code;
        }

        private static int Index(string[] args, string option)
        {
            return Array.FindIndex(args, a => string.Equals(a, option, StringComparison.OrdinalIgnoreCase));
        }

        private static bool EstAdministrateur()
        {
            using (WindowsIdentity identite = WindowsIdentity.GetCurrent())
                return new WindowsPrincipal(identite).IsInRole(WindowsBuiltInRole.Administrator);
        }

        private static int RelancerEnAdministrateur(string[] args)
        {
            ProcessStartInfo info = new ProcessStartInfo(Installation.CheminExecutable,
                string.Join(" ", args.Select(a => "\"" + a.Replace("\"", "\\\"") + "\"")));
            info.UseShellExecute = true;
            info.Verb = "runas";
            try
            {
                using (Process.Start(info)) { }
                return 0;
            }
            catch (Win32Exception ex)
            {
                string message = ex.NativeErrorCode == 1223
                    ? "Installation annulée : les droits administrateur sont nécessaires pour installer l'add-in dans SolidWorks."
                    : "Impossible d'obtenir les droits administrateur : " + ex.Message;
                MessageBox.Show(message, "Colisage Express", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return 1;
            }
        }

        private static int Silencieux(bool desinstaller)
        {
            string chemin = Path.Combine(Path.GetTempPath(), "CalageMeubles-installation.log");
            using (StreamWriter journal = new StreamWriter(chemin, true, Encoding.UTF8))
            {
                journal.WriteLine("=== " + DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss") + (desinstaller ? " désinstallation" : " installation"));
                try
                {
                    Installation installation = new Installation(journal.WriteLine);
                    if (desinstaller)
                        installation.Desinstaller();
                    else
                        installation.Installer();
                    return 0;
                }
                catch (Exception ex)
                {
                    journal.WriteLine("ÉCHEC : " + ex.Message);
                    return Installation.SolidWorksOuvert ? 2 : 1;
                }
            }
        }

        /// <summary>Contrôle du paquet sans installation : extraction, chargement de l'add-in, cohérence du GUID.</summary>
        private static int Verifier(string dossier)
        {
            List<string> rapport = new List<string>();
            bool ok = true;
            try
            {
                Installation installation = new Installation(rapport.Add);
                rapport.Add("Fichiers embarqués :");
                installation.Extraire(dossier);

                Assembly addin = Assembly.LoadFrom(Path.Combine(dossier, Installation.DllAddIn));
                Type type = addin.GetType(Installation.TypeAddIn, true);
                string guid = "{" + type.GUID.ToString().ToUpperInvariant() + "}";
                rapport.Add("Classe de l'add-in : " + type.FullName + " " + guid);
                if (guid != Installation.Guid)
                {
                    ok = false;
                    rapport.Add("ERREUR : GUID différent de celui de l'installateur (" + Installation.Guid + ").");
                }
                if (!type.GetInterfaces().Any(t => t.Name == "ISwAddin"))
                {
                    ok = false;
                    rapport.Add("ERREUR : la classe n'implémente pas ISwAddin.");
                }
                if (!VerifierRemplacement(Path.Combine(dossier, "remplacement"), rapport))
                    ok = false;
                rapport.Add(ok ? "RÉSULTAT : OK" : "RÉSULTAT : ÉCHEC");
            }
            catch (Exception ex)
            {
                ok = false;
                rapport.Add("ÉCHEC : " + ex);
            }
            Directory.CreateDirectory(dossier);
            File.WriteAllLines(Path.Combine(dossier, "verification.txt"), rapport, Encoding.UTF8);
            return ok ? 0 : 1;
        }

        /// <summary>
        /// Remplacement de la copie de l'installateur dans un dossier d'essai : ancienne copie en lecture seule,
        /// puis ancienne copie ouverte (comme un installateur encore lancé), puis nettoyage des copies écartées.
        /// </summary>
        private static bool VerifierRemplacement(string dossier, List<string> rapport)
        {
            Directory.CreateDirectory(dossier);
            foreach (string f in Directory.GetFiles(dossier))
            {
                File.SetAttributes(f, FileAttributes.Normal);
                File.Delete(f);
            }
            string source = Path.Combine(dossier, "source.exe"), cible = Path.Combine(dossier, Installation.NomExecutable);
            File.WriteAllText(source, "nouvelle");
            File.SetAttributes(source, FileAttributes.ReadOnly);
            bool ok = true;

            File.WriteAllText(cible, "ancienne");
            File.SetAttributes(cible, FileAttributes.ReadOnly | FileAttributes.Hidden);
            Installation.RemplacerFichier(source, cible);
            ok &= File.ReadAllText(cible) == "nouvelle" && (File.GetAttributes(cible) & FileAttributes.ReadOnly) == 0;
            rapport.Add("Remplacement d'une copie en lecture seule : " + (ok ? "OK" : "ERREUR"));

            // Copie en cours d'exécution : un petit programme de Windows (ping) lancé sous le nom de l'installateur.
            File.Copy(Path.Combine(Environment.SystemDirectory, "PING.EXE"), cible, true);
            ProcessStartInfo info = new ProcessStartInfo(cible, "-n 4 127.0.0.1") { CreateNoWindow = true, UseShellExecute = false, RedirectStandardOutput = true };
            bool ouvert;
            using (Process p = Process.Start(info))
            {
                File.WriteAllText(source + ".2", "troisième");
                Installation.RemplacerFichier(source + ".2", cible);
                ouvert = !p.HasExited && File.ReadAllText(cible) == "troisième" && Directory.GetFiles(dossier, "*.old").Length == 1;
                p.StandardOutput.ReadToEnd();
                p.WaitForExit();
            }
            rapport.Add("Remplacement d'une copie en cours d'exécution : " + (ouvert ? "OK" : "ERREUR"));
            Installation.RemplacerFichier(source, cible);
            bool nettoye = Directory.GetFiles(dossier, "*.old").Length == 0;
            rapport.Add("Nettoyage des copies écartées : " + (nettoye ? "OK" : "ERREUR"));
            return ok && ouvert && nettoye;
        }

        /// <summary>Image de la fenêtre, pour contrôler sa mise en page.</summary>
        private static int Capturer(string fichier)
        {
            using (FenetreInstallation fenetre = new FenetreInstallation(false))
            {
                fenetre.StartPosition = FormStartPosition.Manual;
                fenetre.Location = new Point(-3000, -3000);
                fenetre.ShowInTaskbar = false;
                fenetre.Show();
                Application.DoEvents();
                Photographier(fenetre, fichier);
                fenetre.ApercuProgression();
                Application.DoEvents();
                Photographier(fenetre, Path.Combine(Path.GetDirectoryName(Path.GetFullPath(fichier)),
                    Path.GetFileNameWithoutExtension(fichier) + "_progression.png"));
            }
            return 0;
        }

        private static void Photographier(Form fenetre, string fichier)
        {
            using (Bitmap image = new Bitmap(fenetre.Width, fenetre.Height))
            {
                fenetre.DrawToBitmap(image, new Rectangle(0, 0, fenetre.Width, fenetre.Height));
                image.Save(fichier, ImageFormat.Png);
            }
        }
    }
}
