using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Diagnostics;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Reflection;
using Microsoft.Win32;

namespace CalageMeubles.Installateur
{
    public class ErreurInstallation : Exception
    {
        public ErreurInstallation(string message) : base(message) { }
        public ErreurInstallation(string message, Exception interne) : base(message, interne) { }
    }

    /// <summary>
    /// Installation et désinstallation de l'add-in. Les fichiers sont embarqués dans l'exécutable,
    /// compressés (ressources « CalageMeubles.Fichier.&lt;nom&gt;.gz »).
    /// </summary>
    public class Installation
    {
        public const string Guid = "{8AEAE7AD-C4F8-4459-B437-E4C0B4BD0A27}";
        public const string ProgId = "CalageMeubles.AddIn";
        public const string TypeAddIn = "CalageMeubles.AddIn.CalageAddin";
        public const string NomProduit = "Colisage Express (add-in SolidWorks)";
        public const string Version = "1.47.0";
        public const string DllAddIn = "CalageMeubles.AddIn.dll";
        public const string NomExecutable = "Installer-ColisageExpress.exe";
        private const string AncienExecutable = "Installer-CalageMeubles.exe";

        private const string PrefixeRessource = "CalageMeubles.Fichier.";
        private const string CleDesinstallation = @"SOFTWARE\Microsoft\Windows\CurrentVersion\Uninstall\CalageMeubles";

        /// <summary>Étapes signalées par Installer() (indices 0 à 3, puis 4 = terminé).</summary>
        public static readonly string[] EtapesInstallation = { "Vérifications", "Copie des fichiers", "Enregistrement dans SolidWorks", "Ajout aux applications Windows" };

        /// <summary>Étapes signalées par Desinstaller() (indices 0 à 2, puis 3 = terminé).</summary>
        public static readonly string[] EtapesDesinstallation = { "Vérifications", "Retrait de SolidWorks", "Suppression des fichiers" };

        private readonly Action<string> _journal;
        private readonly Action<int> _etape;

        public Installation(Action<string> journal) : this(journal, null)
        {
        }

        /// <param name="etape">Appelée au début de chaque étape avec son indice, puis avec le nombre d'étapes à la fin.</param>
        public Installation(Action<string> journal, Action<int> etape)
        {
            _journal = journal ?? (s => { });
            _etape = etape ?? (i => { });
        }

        /// <summary>Version de l'add-in installé (ex. « 1.2.0 »), ou null.</summary>
        public static string VersionInstallee
        {
            get
            {
                string dll = Path.Combine(Dossier, DllAddIn);
                if (!File.Exists(dll))
                    return null;
                FileVersionInfo info = FileVersionInfo.GetVersionInfo(dll);
                return string.Format("{0}.{1}.{2}", info.FileMajorPart, info.FileMinorPart, info.FileBuildPart);
            }
        }

        /// <summary>
        /// SolidWorks réellement installé : la version la plus récente dont le dossier contient SLDWORKS.exe
        /// (le registre garde aussi des clés de versions absentes). Exemple : « SOLIDWORKS 2026 », « 34.5.2 ».
        /// </summary>
        public static bool DetecterSolidWorks(out string nom, out string version)
        {
            nom = null;
            version = null;
            using (RegistryKey cle = Registry.LocalMachine.OpenSubKey(@"SOFTWARE\SolidWorks"))
            {
                if (cle == null)
                    return false;
                foreach (string sousCle in cle.GetSubKeyNames()
                    .Where(n => n.StartsWith("SOLIDWORKS 20", StringComparison.OrdinalIgnoreCase))
                    .OrderByDescending(n => n, StringComparer.OrdinalIgnoreCase))
                {
                    using (RegistryKey setup = cle.OpenSubKey(sousCle + @"\Setup"))
                    {
                        string dossier = setup == null ? null : setup.GetValue("SolidWorks Folder") as string;
                        if (string.IsNullOrEmpty(dossier))
                            continue;
                        string exe = Path.Combine(dossier, "SLDWORKS.exe");
                        if (!File.Exists(exe))
                            continue;
                        FileVersionInfo info = FileVersionInfo.GetVersionInfo(exe);
                        nom = string.IsNullOrEmpty(info.ProductName) ? sousCle : info.ProductName;
                        version = string.Format("{0}.{1}.{2}", info.FileMajorPart, info.FileMinorPart, info.FileBuildPart);
                        return true;
                    }
                }
            }
            return false;
        }

        /// <summary>Après une désinstallation lancée depuis le dossier installé, le dossier est supprimé à la fermeture.</summary>
        public static bool SuppressionDiffereeDemandee { get; private set; }

        public static string Dossier
        {
            get { return Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles), "CalageMeubles"); }
        }

        public static bool EstInstalle
        {
            get { return File.Exists(Path.Combine(Dossier, DllAddIn)); }
        }

        public static bool SolidWorksOuvert
        {
            get
            {
                Process[] processus = Process.GetProcessesByName("SLDWORKS");
                foreach (Process p in processus)
                    p.Dispose();
                return processus.Length > 0;
            }
        }

        public static bool SolidWorksPresent
        {
            get
            {
                using (RegistryKey cle = Registry.LocalMachine.OpenSubKey(@"SOFTWARE\SolidWorks"))
                    return cle != null;
            }
        }

        public static string CheminExecutable
        {
            get { return Path.GetFullPath(Assembly.GetEntryAssembly().Location); }
        }

        public static IList<string> FichiersEmbarques()
        {
            return Assembly.GetExecutingAssembly().GetManifestResourceNames()
                .Where(n => n.StartsWith(PrefixeRessource, StringComparison.Ordinal) && n.EndsWith(".gz", StringComparison.Ordinal))
                .Select(n => n.Substring(PrefixeRessource.Length, n.Length - PrefixeRessource.Length - 3))
                .OrderBy(n => n, StringComparer.OrdinalIgnoreCase)
                .ToList();
        }

        // ------------------------------------------------------------------ Installation

        public void Installer()
        {
            _etape(0);
            _journal("Vérifications…");
            if (SolidWorksOuvert)
                throw new ErreurInstallation("SolidWorks est ouvert. Fermez-le, puis relancez l'installation.");
            string regasm = CheminRegAsm();
            if (!SolidWorksPresent)
                _journal("Attention : SolidWorks ne semble pas installé sur ce poste. L'add-in est installé quand même.");

            string dll = Path.Combine(Dossier, DllAddIn);
            if (File.Exists(dll))
            {
                _journal("Version précédente trouvée : retrait de l'ancien enregistrement...");
                ExecuterRegAsm(regasm, "/unregister", dll, false);
            }

            _etape(1);
            _journal("Copie des fichiers dans " + Dossier + " :");
            try
            {
                Extraire(Dossier);
                CopierExecutable();
            }
            catch (IOException ex)
            {
                throw new ErreurInstallation("Copie impossible (un fichier est-il utilisé ? fermez SolidWorks) : " + ex.Message, ex);
            }
            catch (UnauthorizedAccessException ex)
            {
                throw new ErreurInstallation("Copie refusée : " + ex.Message, ex);
            }

            _etape(2);
            _journal("Enregistrement de l'add-in dans SolidWorks…");
            ExecuterRegAsm(regasm, "/codebase", dll, true);

            _etape(3);
            _journal("Ajout dans « Programmes et fonctionnalités »…");
            EcrireEntreeDesinstallation();
            _journal("Installation terminée.");
            _etape(EtapesInstallation.Length);
        }

        public List<string> Extraire(string dossier)
        {
            IList<string> fichiers = FichiersEmbarques();
            if (!fichiers.Contains(DllAddIn))
                throw new ErreurInstallation("Ce programme d'installation est incomplet (add-in absent). Recompilez-le avec build.ps1.");

            Directory.CreateDirectory(dossier);
            Assembly moi = Assembly.GetExecutingAssembly();
            List<string> chemins = new List<string>();
            foreach (string nom in fichiers)
            {
                string cible = Path.Combine(dossier, nom);
                if (File.Exists(cible))
                    File.SetAttributes(cible, FileAttributes.Normal);
                using (Stream ressource = moi.GetManifestResourceStream(PrefixeRessource + nom + ".gz"))
                using (GZipStream decompression = new GZipStream(ressource, CompressionMode.Decompress))
                using (FileStream sortie = File.Create(cible))
                    decompression.CopyTo(sortie);
                _journal("  " + nom);
                chemins.Add(cible);
            }
            return chemins;
        }

        private void CopierExecutable()
        {
            string cible = Path.Combine(Dossier, NomExecutable);
            if (!string.Equals(Path.GetFullPath(cible), CheminExecutable, StringComparison.OrdinalIgnoreCase))
            {
                try
                {
                    RemplacerFichier(CheminExecutable, cible);
                    _journal("  " + NomExecutable + " (pour la désinstallation)");
                }
                catch (Exception ex)
                {
                    if (!(ex is IOException || ex is UnauthorizedAccessException))
                        throw;
                    // L'add-in est déjà copié : la copie de l'installateur ne sert qu'à la désinstallation, et l'ancienne reste utilisable.
                    _journal("  Attention : " + NomExecutable + " n'a pas pu être remplacé (" + ex.Message + "). L'ancienne copie sert à la désinstallation.");
                }
            }
            // Avant la version 1.19, le programme d'installation s'appelait autrement : sa copie n'a plus d'usage.
            string ancien = Path.Combine(Dossier, AncienExecutable);
            if (File.Exists(ancien) && !string.Equals(Path.GetFullPath(ancien), CheminExecutable, StringComparison.OrdinalIgnoreCase))
            {
                try { File.Delete(ancien); }
                catch (IOException) { }
                catch (UnauthorizedAccessException) { }
            }
        }

        /// <summary>
        /// Remplace <paramref name="cible"/> par une copie de <paramref name="source"/>, même si l'ancien fichier est en lecture seule,
        /// caché ou encore ouvert (un programme en cours d'exécution ne peut pas être écrasé, mais il peut être renommé).
        /// La copie n'hérite pas de l'attribut lecture seule de la source (fichier extrait d'un zip ou d'un dossier synchronisé).
        /// </summary>
        public static void RemplacerFichier(string source, string cible)
        {
            SupprimerAnciennesCopies(cible);
            if (File.Exists(cible))
            {
                File.SetAttributes(cible, FileAttributes.Normal);
                try
                {
                    File.Delete(cible);
                }
                catch (IOException)
                {
                    // Fichier ouvert : on l'écarte sous un autre nom ; il sera supprimé à la prochaine installation.
                    File.Move(cible, cible + "." + DateTime.Now.ToString("yyyyMMddHHmmss") + ".old");
                }
                catch (UnauthorizedAccessException)
                {
                    File.Move(cible, cible + "." + DateTime.Now.ToString("yyyyMMddHHmmss") + ".old");
                }
            }
            File.Copy(source, cible, false);
            File.SetAttributes(cible, FileAttributes.Normal);
        }

        private static void SupprimerAnciennesCopies(string cible)
        {
            string dossier = Path.GetDirectoryName(cible);
            if (!Directory.Exists(dossier))
                return;
            foreach (string f in Directory.GetFiles(dossier, Path.GetFileName(cible) + ".*.old"))
            {
                try
                {
                    File.SetAttributes(f, FileAttributes.Normal);
                    File.Delete(f);
                }
                catch (IOException) { }
                catch (UnauthorizedAccessException) { }
            }
        }

        private void EcrireEntreeDesinstallation()
        {
            string exe = Path.Combine(Dossier, NomExecutable);
            long taille = new DirectoryInfo(Dossier).GetFiles().Sum(f => f.Length);
            using (RegistryKey cle = Registry.LocalMachine.CreateSubKey(CleDesinstallation))
            {
                cle.SetValue("DisplayName", NomProduit);
                cle.SetValue("DisplayVersion", Version);
                cle.SetValue("InstallLocation", Dossier);
                cle.SetValue("DisplayIcon", exe);
                cle.SetValue("UninstallString", "\"" + exe + "\" /desinstaller");
                cle.SetValue("QuietUninstallString", "\"" + exe + "\" /desinstaller /silencieux");
                cle.SetValue("InstallDate", DateTime.Now.ToString("yyyyMMdd"));
                cle.SetValue("EstimatedSize", (int)(taille / 1024), RegistryValueKind.DWord);
                cle.SetValue("NoModify", 1, RegistryValueKind.DWord);
                cle.SetValue("NoRepair", 1, RegistryValueKind.DWord);
            }
        }

        // ------------------------------------------------------------------ Désinstallation

        public void Desinstaller()
        {
            _etape(0);
            _journal("Vérifications…");
            if (SolidWorksOuvert)
                throw new ErreurInstallation("SolidWorks est ouvert. Fermez-le, puis relancez la désinstallation.");

            string dll = Path.Combine(Dossier, DllAddIn);
            _etape(1);
            _journal("Retrait de l'add-in de SolidWorks…");
            if (File.Exists(dll))
                ExecuterRegAsm(CheminRegAsm(), "/unregister", dll, false);
            NettoyerRegistre();

            _etape(2);
            _journal("Suppression des fichiers…");
            SupprimerFichiers();
            _journal("Vos profils (%APPDATA%\\CalageMeubles\\Profils) sont conservés.");
            _journal("Désinstallation terminée.");
            _etape(EtapesDesinstallation.Length);
        }

        /// <summary>Retire les clés de l'add-in, même si les fichiers ont déjà disparu.</summary>
        private void NettoyerRegistre()
        {
            Registry.LocalMachine.DeleteSubKeyTree(@"SOFTWARE\SolidWorks\Addins\" + Guid, false);
            Registry.CurrentUser.DeleteSubKeyTree(@"Software\SolidWorks\AddInsStartup\" + Guid, false);
            Registry.ClassesRoot.DeleteSubKeyTree(@"CLSID\" + Guid, false);
            Registry.ClassesRoot.DeleteSubKeyTree(ProgId, false);
            Registry.LocalMachine.DeleteSubKeyTree(CleDesinstallation, false);
        }

        private void SupprimerFichiers()
        {
            if (!Directory.Exists(Dossier))
                return;
            string dossier = Path.GetFullPath(Dossier).TrimEnd('\\') + "\\";
            bool lanceDepuisLeDossier = CheminExecutable.StartsWith(dossier, StringComparison.OrdinalIgnoreCase);

            foreach (string fichier in Directory.GetFiles(Dossier))
            {
                if (lanceDepuisLeDossier && string.Equals(Path.GetFullPath(fichier), CheminExecutable, StringComparison.OrdinalIgnoreCase))
                    continue;
                try
                {
                    File.SetAttributes(fichier, FileAttributes.Normal);
                    File.Delete(fichier);
                }
                catch (Exception ex)
                {
                    if (!(ex is IOException) && !(ex is UnauthorizedAccessException))
                        throw;
                    _journal("  Impossible de supprimer " + Path.GetFileName(fichier) + " : " + ex.Message);
                }
            }

            if (lanceDepuisLeDossier)
            {
                // Le programme ne peut pas s'effacer lui-même : le dossier sera supprimé juste après sa fermeture.
                SuppressionDiffereeDemandee = true;
            }
            else
            {
                try
                {
                    Directory.Delete(Dossier, true);
                }
                catch (IOException ex)
                {
                    _journal("  Le dossier " + Dossier + " n'a pas pu être supprimé : " + ex.Message);
                }
            }
        }

        public static void LancerSuppressionDifferee()
        {
            ProcessStartInfo info = new ProcessStartInfo("cmd.exe",
                "/c ping 127.0.0.1 -n 4 > nul & rmdir /s /q \"" + Dossier + "\"");
            info.UseShellExecute = false;
            info.CreateNoWindow = true;
            info.WorkingDirectory = Path.GetTempPath();
            using (Process.Start(info)) { }
        }

        // ------------------------------------------------------------------ RegAsm

        private static string CheminRegAsm()
        {
            string chemin = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Windows),
                @"Microsoft.NET\Framework64\v4.0.30319\RegAsm.exe");
            if (!File.Exists(chemin))
                throw new ErreurInstallation(".NET Framework 4.8 (64 bits) est introuvable sur ce poste (RegAsm.exe absent).");
            return chemin;
        }

        private bool ExecuterRegAsm(string regasm, string option, string dll, bool obligatoire)
        {
            ProcessStartInfo info = new ProcessStartInfo(regasm, option + " /nologo \"" + dll + "\"");
            info.UseShellExecute = false;
            info.CreateNoWindow = true;
            info.RedirectStandardOutput = true;
            info.RedirectStandardError = true;
            try
            {
                using (Process p = Process.Start(info))
                {
                    string sortie = p.StandardOutput.ReadToEnd() + p.StandardError.ReadToEnd();
                    p.WaitForExit();
                    if (p.ExitCode == 0)
                        return true;
                    string message = string.Format("RegAsm {0} a échoué (code {1}) : {2}", option, p.ExitCode, sortie.Trim());
                    if (obligatoire)
                        throw new ErreurInstallation(message);
                    _journal("  " + message);
                    return false;
                }
            }
            catch (Win32Exception ex)
            {
                throw new ErreurInstallation("Impossible de lancer RegAsm : " + ex.Message, ex);
            }
        }
    }
}
