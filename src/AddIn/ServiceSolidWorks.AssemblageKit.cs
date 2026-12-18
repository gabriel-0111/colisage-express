using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using CalageMeubles.Core;
using SolidWorks.Interop.sldworks;
using SolidWorks.Interop.swconst;

namespace CalageMeubles.AddIn
{
    /// <summary>
    /// Assemblage SolidWorks du colis en kit, comme celui de la palette : une pièce en volume par sorte de pièce (panneaux,
    /// intercalaires, mousse, sachet, cales, carton, feuillards), créée dans le dossier choisi ou réutilisée si elle y est déjà,
    /// puis tous les composants insérés en un seul appel à leur place calculée (AssemblageKit, testé sans SolidWorks).
    /// </summary>
    public partial class ServiceSolidWorks
    {
        /// <summary>Un ou plusieurs cartons (kit partagé) dans le même assemblage, espacés selon les réglages du kit.</summary>
        public bool GenererAssemblageKit(KitSpec kit, IList<CartonDuKit> cartons, string dossier, out string message)
        {
            message = null;
            Stopwatch chrono = Stopwatch.StartNew();
            List<DossierKit> dossiers = cartons.Select(c => PreparationKit.Pour(c.Spec, c.Resultat, null)).ToList();
            if (cartons.Count > 1)
                for (int i = 0; i < dossiers.Count; i++)
                    if (dossiers[i] != null && dossiers[i].Kit.NombreCartons <= 1)
                    {
                        // Carton venu d'ailleurs que du partage : numéroté ici pour son étiquette d'expédition.
                        dossiers[i].Kit = dossiers[i].Kit.Copier();
                        dossiers[i].Kit.NumeroCarton = i + 1;
                        dossiers[i].Kit.NombreCartons = cartons.Count;
                        PreparationKit.Etiqueter(dossiers[i]);
                    }
            if (dossiers.Count == 0 || dossiers.Any(x => x == null))
            {
                message = Langue.T("Le carton n'est pas calculé : vérifiez les panneaux (fenêtre Panneaux).");
                return false;
            }
            List<PieceKit> pieces = dossiers.Count == 1 ? AssemblageKit.Pieces(dossiers[0]) : AssemblageKit.Pieces(dossiers, kit.EspacementCartons, kit.Disposition);
            Journal.Ecrire(string.Format("Génération du kit : {0} pièce(s), {1} composant(s), dossier {2}", pieces.Count, AssemblageKit.NombreComposants(pieces), dossier));

            string gabaritAssemblage = _app.GetUserPreferenceStringValue((int)swUserPreferenceStringValue_e.swDefaultTemplateAssembly);
            if (string.IsNullOrEmpty(gabaritAssemblage) || !File.Exists(gabaritAssemblage))
            {
                message = Langue.T("Aucun gabarit d'assemblage par défaut n'est défini (Outils > Options > Options du système > Modèles par défaut).");
                return false;
            }
            string commande = CommandeEnCours();
            if (commande != null)
            {
                message = string.Format(Langue.T("Une commande SolidWorks est en cours (« {0} »). Terminez-la ou annulez-la (Échap), puis relancez la génération."), commande);
                return false;
            }
            try
            {
                Directory.CreateDirectory(dossier);
            }
            catch (Exception ex)
            {
                if (!(ex is IOException) && !(ex is UnauthorizedAccessException) && !(ex is ArgumentException) && !(ex is NotSupportedException))
                    throw;
                message = string.Format(Langue.T("Impossible de créer le dossier des pièces « {0} » : {1}\nChoisissez un autre dossier dans l'onglet Carton."), dossier, ex.Message);
                return false;
            }

            List<ModelDoc2> chargesParNous = new List<ModelDoc2>();
            bool commandeSignalee = false;
            try
            {
                _app.CommandInProgress = true;
                commandeSignalee = true;

                // Pièces : créées si le fichier n'existe pas encore, puis chargées sans fenêtre pour lire leur boîte réelle.
                int creees;
                Dictionary<PieceKit, double[]> boites = new Dictionary<PieceKit, double[]>();
                if (!PreparerPieces(pieces, dossier, chargesParNous, boites, out creees, out message))
                    return false;
                Journal.Ecrire(Etape(pieces.Count + " pièce(s) prêtes, " + creees + " créée(s)", chrono));

                ModelDoc2 docAssemblage = _app.NewDocument(gabaritAssemblage, 0, 0, 0) as ModelDoc2;
                if (docAssemblage == null)
                {
                    message = Langue.T("SolidWorks n'a pas pu créer l'assemblage.");
                    return false;
                }
                chargesParNous.Clear();

                List<string> fichiers = new List<string>();
                List<double> transformations = new List<double>();
                List<Cible> cibles = new List<Cible>();
                foreach (PieceKit p in pieces)
                    foreach (PoseKit pose in p.Poses)
                    {
                        double[] b = pose.Boite;
                        Cible c = new Cible((b[0] + b[1]) / 2000, (b[2] + b[3]) / 2000, (b[4] + b[5]) / 2000, false, 0);
                        fichiers.Add(Path.Combine(dossier, p.Fichier));
                        transformations.AddRange(Transformation(AssemblageKit.Rotation(pose.Tourne), boites[p], c));
                        cibles.Add(c);
                    }

                MathUtility math = (MathUtility)_app.GetMathUtility();
                int places, recales = 0;
                List<Component2> inseres = null;
                Figer(docAssemblage, true);
                try
                {
                    object[] resultatAjout = ((AssemblyDoc)docAssemblage).AddComponents3(
                        fichiers.ToArray(), transformations.ToArray(), fichiers.Select(f => "").ToArray()) as object[];
                    List<Component2> composants = resultatAjout == null ? new List<Component2>() : resultatAjout.Select(o => o as Component2).ToList();
                    inseres = composants;
                    places = composants.Count(c => c != null);
                    Journal.Ecrire(Etape(places + " composant(s) insérés sur " + fichiers.Count, chrono));
                    if (places == 0)
                    {
                        message = Langue.T("SolidWorks n'a inséré aucun composant (fichier introuvable ou illisible ?).");
                        return false;
                    }
                    // Contrôle de chaque composant d'après sa boîte réelle ; recalage de la translation si besoin.
                    if (composants.Count == cibles.Count)
                        for (int i = 0; i < composants.Count; i++)
                        {
                            if (composants[i] == null)
                                continue;
                            double ecart = Ecart(composants[i], cibles[i]);
                            if (!double.IsNaN(ecart) && ecart > 0.001 && Recaler(composants[i], cibles[i], math))
                                recales++;
                        }
                }
                finally
                {
                    Figer(docAssemblage, false);
                }

                // Reconstruction de ce qui a changé seulement (les pièces insérées sont déjà à jour) : bien plus rapide qu'une reconstruction forcée.
                docAssemblage.EditRebuild3();
                Signer(docAssemblage);
                Journal.Ecrire(Etape("reconstruction", chrono));
                // Configurations pour voir l'intérieur du colis (carton retiré, couche par couche…).
                int configurations = 0;
                List<ComposantColis> descriptions = ConfigurationsColis.DuKit(pieces);
                if (ConfigurationsActives && inseres != null && inseres.Count == descriptions.Count)
                {
                    configurations = AjouterConfigurations(docAssemblage, inseres, ConfigurationsColis.Kit(descriptions));
                    Journal.Ecrire(Etape(configurations + " configuration(s)", chrono));
                }
                docAssemblage.ShowNamedView2("*Isometric", (int)swStandardViews_e.swIsometricView);
                docAssemblage.ViewZoomtofit2();
                docAssemblage.GraphicsRedraw2();
                Journal.Ecrire(Etape("terminé" + (recales > 0 ? ", " + recales + " composant(s) recalé(s)" : ""), chrono));

                int panneaux = pieces.Where(p => p.Type == TypeElementKit.Panneau).Sum(p => p.Poses.Count);
                if (dossiers.Count > 1)
                    message = string.Format(Langue.T("Assemblage des {0} cartons créé, {1} : {2} mm entre deux cartons. "), dossiers.Count,
                        AssemblageKit.NomDisposition(kit.Disposition).ToLowerInvariant(), CouleursKit.Nb(kit.EspacementCartons));
                message += string.Format(Langue.T("Assemblage du colis créé en {0:0.0} s : {1} composant(s), dont {2} panneau(x) et le carton {3}. ")
                    + Langue.T("Pièces dans « {4} » ({5} créée(s), {6} réutilisée(s)). Il n'est pas encore enregistré."),
                    chrono.Elapsed.TotalSeconds, places, panneaux, TexteKit.NomStyle(kit.Style), dossier, creees, pieces.Count - creees);
                message += TexteConfigurations(configurations);
                return true;
            }
            catch (COMException ex)
            {
                Journal.Erreur("génération du kit", ex);
                message = Langue.T("SolidWorks a refusé une opération pendant la génération : ") + ex.Message + Langue.T("\nDétails : ") + Journal.Chemin;
                return false;
            }
            finally
            {
                if (commandeSignalee)
                    _app.CommandInProgress = false;
                foreach (ModelDoc2 doc in chargesParNous)
                    Fermer(doc);
            }
        }
    }
}
