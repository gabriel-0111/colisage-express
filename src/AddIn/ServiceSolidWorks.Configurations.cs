using System;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.InteropServices;
using CalageMeubles.Core;
using SolidWorks.Interop.sldworks;
using SolidWorks.Interop.swconst;

namespace CalageMeubles.AddIn
{
    /// <summary>
    /// Configurations ajoutées aux assemblages générés, pour voir l'intérieur des colis (liste calculée par ConfigurationsColis).
    /// Dans chaque configuration, les composants à cacher sont supprimés : l'état est propre à la configuration,
    /// et la configuration d'origine (le colis complet) est réactivée à la fin.
    /// </summary>
    public partial class ServiceSolidWorks
    {
        /// <summary>Configurations « voir l'intérieur » ajoutées aux assemblages (réglage des Paramètres ; les désactiver accélère la génération).</summary>
        public static bool ConfigurationsActives = true;
        /// <summary>Crée les configurations ; retourne le nombre créé. Une erreur SolidWorks n'arrête que les configurations.</summary>
        private int AjouterConfigurations(ModelDoc2 doc, IList<Component2> composants, IList<ConfigurationColis> configurations)
        {
            if (configurations == null || configurations.Count == 0 || composants == null)
                return 0;
            ConfigurationManager gestionnaire = doc.ConfigurationManager;
            Configuration active = gestionnaire == null ? null : gestionnaire.ActiveConfiguration;
            if (active == null)
                return 0;
            string origine = active.Name;
            try
            {
                active.Description = Langue.T("Colis complet");
            }
            catch (COMException ex)
            {
                Journal.Erreur("description de la configuration d'origine", ex);
            }

            int creees = 0;
            HashSet<int> dejaSupprimes = new HashSet<int>();
            Figer(doc, true);
            try
            {
                foreach (ConfigurationColis c in configurations)
                {
                    // Une nouvelle configuration part de la configuration active : on refait l'état de chaque composant touché.
                    Configuration cfg = gestionnaire.AddConfiguration2(c.Nom, c.Description, "", 0, "", c.Description, false);
                    if (cfg == null)
                    {
                        Journal.Ecrire("Configuration refusée par SolidWorks : " + c.Nom);
                        continue;
                    }
                    HashSet<int> supprimes = new HashSet<int>(c.Supprimes.Where(i => i >= 0 && i < composants.Count));
                    foreach (int i in dejaSupprimes.Where(x => !supprimes.Contains(x)))
                        Etat(composants[i], false);
                    foreach (int i in supprimes)
                        Etat(composants[i], true);
                    dejaSupprimes.UnionWith(supprimes);
                    creees++;
                }
            }
            catch (COMException ex)
            {
                Journal.Erreur("création des configurations", ex);
            }
            finally
            {
                // Retour au colis complet encore figé : l'affichage n'est recalculé qu'une fois, au dégel.
                try
                {
                    doc.ShowConfiguration2(origine);
                }
                catch (COMException ex)
                {
                    Journal.Erreur("retour à la configuration d'origine", ex);
                }
                Figer(doc, false);
            }
            Journal.Ecrire(string.Format("{0} configuration(s) créée(s) : {1}", creees, string.Join(", ", configurations.Select(c => c.Nom))));
            return creees;
        }

        private static void Etat(Component2 c, bool supprime)
        {
            if (c == null)
                return;
            c.SetSuppression2((int)(supprime ? swComponentSuppressionState_e.swComponentSuppressed : swComponentSuppressionState_e.swComponentFullyResolved));
        }

        /// <summary>Texte ajouté au message de fin de génération.</summary>
        private static string TexteConfigurations(int nombre)
        {
            return nombre > 0 ? string.Format(Langue.T(" {0} configuration(s) ajoutée(s) pour voir l'intérieur du colis (onglet ConfigurationManager)."), nombre) : "";
        }
    }
}
