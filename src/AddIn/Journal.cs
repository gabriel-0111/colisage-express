using System;
using System.IO;
using System.Text;

namespace CalageMeubles.AddIn
{
    /// <summary>
    /// Journal de diagnostic : %LOCALAPPDATA%\CalageMeubles\journal.log.
    /// Chaque étape de la génération y est notée avec sa durée, ainsi que toute erreur et sa pile d'appels.
    /// Le journal ne doit jamais faire échouer l'add-in : toute erreur d'écriture est ignorée.
    /// </summary>
    public static class Journal
    {
        private const long TailleMax = 1024 * 1024;
        private static readonly object Verrou = new object();

        public static string Chemin
        {
            get
            {
                return Path.Combine(System.Environment.GetFolderPath(System.Environment.SpecialFolder.LocalApplicationData),
                    "CalageMeubles", "journal.log");
            }
        }

        public static void Ecrire(string message)
        {
            try
            {
                lock (Verrou)
                {
                    string chemin = Chemin;
                    Directory.CreateDirectory(Path.GetDirectoryName(chemin));
                    FileInfo info = new FileInfo(chemin);
                    if (info.Exists && info.Length > TailleMax)
                    {
                        string ancien = chemin + ".old";
                        if (File.Exists(ancien))
                            File.Delete(ancien);
                        File.Move(chemin, ancien);
                    }
                    File.AppendAllText(chemin, DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss.fff") + "  " + message + System.Environment.NewLine, Encoding.UTF8);
                }
            }
            catch (Exception)
            {
                // Le diagnostic ne doit pas gêner l'utilisateur.
            }
        }

        public static void Erreur(string contexte, Exception ex)
        {
            Ecrire("ERREUR " + contexte + " : " + ex);
        }
    }
}
