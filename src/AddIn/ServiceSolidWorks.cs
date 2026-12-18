using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using CalageMeubles.Core;
using SolidWorks.Interop.sldworks;
using SolidWorks.Interop.swconst;

namespace CalageMeubles.AddIn
{
    /// <summary>
    /// Accès à SolidWorks : lecture du modèle actif et génération de l'assemblage d'une palette.
    /// Repère supposé du meuble : X = longueur, Y = hauteur (vertical), Z = largeur.
    ///
    /// Règles suivies pour ne pas déstabiliser SolidWorks (appels depuis un volet non modal) :
    ///  - CommandInProgress = true pendant toute la génération : SolidWorks suspend ses traitements
    ///    d'arrière-plan (mise à jour des barres d'outils, etc.) entre deux appels ;
    ///  - aucune fenêtre n'est ouverte : un document déjà chargé est réutilisé, sinon il est chargé invisible ;
    ///  - tous les composants sont insérés en un seul appel (AddComponents3), affichage et arbre figés ;
    ///  - aucune sélection ni commande d'interface (pas de « Libérer le composant »).
    /// </summary>
    public partial class ServiceSolidWorks : IServiceSolidWorks
    {
        private readonly ISldWorks _app;

        public ServiceSolidWorks(ISldWorks app)
        {
            _app = app;
        }

        // ------------------------------------------------------------------ Modèle actif

        public bool LireModeleActif(out InfosModeleSolidWorks infos, out string erreur)
        {
            infos = null;
            erreur = null;

            ModelDoc2 doc = _app.ActiveDoc as ModelDoc2;
            if (doc == null)
            {
                erreur = Langue.T("Aucun document actif. Ouvrez la pièce ou l'assemblage du meuble dans SolidWorks, puis recommencez.");
                return false;
            }

            int type = doc.GetType();
            if (type != (int)swDocumentTypes_e.swDocPART && type != (int)swDocumentTypes_e.swDocASSEMBLY)
            {
                erreur = Langue.T("Le document actif n'est ni une pièce ni un assemblage. Activez la fenêtre du meuble.");
                return false;
            }

            double[] boite = Boite(doc);
            if (boite == null)
            {
                erreur = Langue.T("Impossible de lire l'encombrement du modèle (modèle vide, ou assemblage chargé en mode allégé : résolvez-le puis recommencez).");
                return false;
            }

            infos = new InfosModeleSolidWorks();
            infos.Fichier = doc.GetPathName();
            infos.Nom = string.IsNullOrEmpty(infos.Fichier) ? doc.GetTitle() : Path.GetFileNameWithoutExtension(infos.Fichier);
            infos.LongueurX = (boite[3] - boite[0]) * 1000;
            infos.HauteurY = (boite[4] - boite[1]) * 1000;
            infos.LargeurZ = (boite[5] - boite[2]) * 1000;

            try
            {
                MassProperty masse = doc.Extension.CreateMassProperty();
                if (masse != null)
                {
                    infos.MasseKg = masse.Mass;
                    double[] cdg = masse.CenterOfMass as double[];
                    if (cdg != null && cdg.Length >= 3 && infos.MasseKg > 0)
                        infos.CdgDepuisBas = Math.Max(0, Math.Min(infos.HauteurY, (cdg[1] - boite[1]) * 1000));
                }
            }
            catch (COMException ex)
            {
                Journal.Erreur("lecture de la masse", ex);
            }

            Journal.Ecrire(string.Format("Import : « {0} » {1:0} × {2:0} × {3:0} mm, {4:0.##} kg ({5})",
                infos.Nom, infos.LongueurX, infos.LargeurZ, infos.HauteurY, infos.MasseKg, infos.Fichier));
            return true;
        }

        // ------------------------------------------------------------------ Génération de l'assemblage

        public bool GenererAssemblage(ModeleMeuble modele, PaletteSpec palette, IList<PositionMeuble> positions,
            IList<CorniereCalculee> cornieres, CornieresSpec reglages,
            FilmCalcule film, FilmageSpec filmage,
            IList<CerclageCalcule> cercles, CerclageSpec cerclage, EtiquettesColis etiquettes, out string message)
        {
            ModelDoc2 assemblage;
            return Assembler(modele, palette, positions, cornieres, reglages, film, filmage, cercles, cerclage, etiquettes, null, true, out assemblage, out message);
        }

        /// <param name="enregistrerSous">Chemin du .SLDASM à enregistrer (seul l'assemblage est enregistré), ou null pour le laisser non enregistré.</param>
        /// <param name="avecConfigurations">Ajoute les configurations qui montrent l'intérieur du colis (pas pour l'éclaté de la mise en plan).</param>
        /// <param name="assemblage">L'assemblage créé (resté ouvert), ou null.</param>
        private bool Assembler(ModeleMeuble modele, PaletteSpec palette, IList<PositionMeuble> positions,
            IList<CorniereCalculee> cornieres, CornieresSpec reglages,
            FilmCalcule film, FilmageSpec filmage,
            IList<CerclageCalcule> cercles, CerclageSpec cerclage, EtiquettesColis etiquettes, string enregistrerSous, bool avecConfigurations,
            out ModelDoc2 assemblage, out string message)
        {
            message = null;
            assemblage = null;
            Stopwatch chrono = Stopwatch.StartNew();
            if (cornieres == null)
                cornieres = new List<CorniereCalculee>();
            if (cercles == null)
                cercles = new List<CerclageCalcule>();
            Journal.Ecrire(string.Format("Génération : « {0} », {1} meuble(s), {2} cornière(s), {3}, {4} cercle(s), meuble = {5}, palette = {6}",
                modele.Nom, positions == null ? 0 : positions.Count, cornieres.Count, film != null ? "film" : "sans film", cercles.Count,
                modele.FichierSolidWorks, palette.FichierSolidWorks ?? "(aucune)"));

            if (positions == null || positions.Count == 0)
            {
                message = Langue.T("Aucun meuble à placer.");
                return false;
            }
            if (string.IsNullOrEmpty(modele.FichierSolidWorks) || !File.Exists(modele.FichierSolidWorks))
            {
                message = string.Format(Langue.T("Le modèle « {0} » n'a pas de fichier SolidWorks. Ouvrez le meuble enregistré et ajoutez-le avec « Ajouter le modèle actif »."), modele.Nom);
                return false;
            }
            string gabarit = _app.GetUserPreferenceStringValue((int)swUserPreferenceStringValue_e.swDefaultTemplateAssembly);
            if (string.IsNullOrEmpty(gabarit) || !File.Exists(gabarit))
            {
                message = Langue.T("Aucun gabarit d'assemblage par défaut n'est défini (Outils > Options > Options du système > Modèles par défaut).");
                return false;
            }
            string commande = CommandeEnCours();
            if (commande != null)
            {
                message = string.Format(Langue.T("Une commande SolidWorks est en cours (« {0} »). Terminez-la ou annulez-la (Échap), puis relancez la génération."), commande);
                Journal.Ecrire("Génération refusée : commande en cours « " + commande + " »");
                return false;
            }

            bool avecPalette = !string.IsNullOrEmpty(palette.FichierSolidWorks) && File.Exists(palette.FichierSolidWorks);
            if (avecPalette && string.Equals(Path.GetFullPath(palette.FichierSolidWorks), Path.GetFullPath(modele.FichierSolidWorks), StringComparison.OrdinalIgnoreCase))
            {
                message = string.Format(Langue.T("Le « Fichier de la palette » (onglet Palette) est le fichier du meuble « {0} ».\n")
                    + Langue.T("Choisissez le fichier de la palette elle-même, par exemple « PALETTE 800x1200.SLDPRT », ou videz le champ."), modele.Nom);
                Journal.Ecrire("Génération refusée : fichier palette = fichier meuble");
                return false;
            }
            List<ModelDoc2> chargesParNous = new List<ModelDoc2>();
            bool commandeSignalee = false;
            try
            {
                _app.CommandInProgress = true;
                commandeSignalee = true;

                string erreur;
                ModelDoc2 docMeuble = Charger(modele.FichierSolidWorks, chargesParNous, out erreur);
                if (docMeuble == null)
                {
                    message = erreur;
                    return false;
                }
                ModelDoc2 docPalette = null;
                if (avecPalette)
                {
                    docPalette = Charger(palette.FichierSolidWorks, chargesParNous, out erreur);
                    if (docPalette == null)
                    {
                        message = erreur;
                        return false;
                    }
                }
                double[] boiteMeuble = Boite(docMeuble);
                double[] boitePalette = docPalette != null ? Boite(docPalette) : null;

                // Palette réelle : son grand côté va dans la longueur (X), et les meubles sont posés sur son dessus réel.
                bool palettePivotee = false;
                double decalageY = 0;
                string remarque = null;
                if (boitePalette != null)
                {
                    double px = (boitePalette[3] - boitePalette[0]) * 1000, py = (boitePalette[4] - boitePalette[1]) * 1000, pz = (boitePalette[5] - boitePalette[2]) * 1000;
                    palettePivotee = Math.Abs(palette.Longueur - palette.Largeur) > 1 && (px >= pz) != (palette.Longueur >= palette.Largeur);
                    double longueurReelle = palettePivotee ? pz : px, largeurReelle = palettePivotee ? px : pz;
                    decalageY = py - palette.HauteurPalette;
                    Journal.Ecrire(string.Format("Palette du fichier : {0:0} × {1:0} × {2:0} mm{3}", longueurReelle, largeurReelle, py, palettePivotee ? " (tournée de 90°)" : ""));
                    if (Math.Abs(longueurReelle - palette.Longueur) > 5 || Math.Abs(largeurReelle - palette.Largeur) > 5 || Math.Abs(decalageY) > 2)
                        remarque = string.Format(Langue.T("\n\nAttention : le fichier de la palette mesure {0:0} × {1:0} × {2:0} mm, l'onglet Palette indique {3:0} × {4:0} × {5:0} mm. ")
                            + Langue.T("Les meubles sont posés sur le dessus réel de la palette ; corrigez l'onglet Palette pour que le calcul soit exact."),
                            longueurReelle, largeurReelle, py, palette.Longueur, palette.Largeur, palette.HauteurPalette);
                }
                Journal.Ecrire(Etape("documents prêts", chrono));

                // Cornières : une pièce par longueur, créée ou réutilisée, avant de créer l'assemblage.
                List<PoseCorniere> poses = new List<PoseCorniere>();
                string dossierCornieres = null;
                if (cornieres.Count > 0)
                {
                    dossierCornieres = string.IsNullOrWhiteSpace(reglages == null ? null : reglages.Dossier)
                        ? ColisagePanel.DossierCornieresParDefaut : reglages.Dossier;
                    Dictionary<int, PieceCorniere> pieces = PreparerCornieres(reglages, dossierCornieres, cornieres, chargesParNous, out erreur);
                    if (pieces == null)
                    {
                        message = erreur;
                        return false;
                    }
                    foreach (CorniereCalculee c in cornieres)
                        poses.Add(new PoseCorniere(c, pieces[Cle(c)], decalageY));
                    Journal.Ecrire(Etape(pieces.Count + " pièce(s) de cornière prêtes dans " + dossierCornieres, chrono));
                }

                // Film : une pièce transparente à la taille de la charge, créée ou réutilisée.
                PoseFilm poseFilm = null;
                string dossierFilm = null;
                if (film != null)
                {
                    // Sur le dessus réel de la palette, comme les meubles.
                    if (Math.Abs(decalageY) > 1e-6)
                        film = CalculFilmage.Recaler(film, decalageY);
                    dossierFilm = string.IsNullOrWhiteSpace(filmage == null ? null : filmage.Dossier)
                        ? ColisagePanel.DossierFilmageParDefaut : filmage.Dossier;
                    PieceCorniere pieceFilm = PreparerFilm(dossierFilm, film, chargesParNous, out erreur);
                    if (pieceFilm == null)
                    {
                        message = erreur;
                        return false;
                    }
                    poseFilm = new PoseFilm(film, pieceFilm);
                    Journal.Ecrire(Etape("pièce de film prête dans " + dossierFilm, chrono));
                }

                // Cerclage : une pièce par taille de cercle, créée ou réutilisée.
                List<PoseCercle> posesCercles = new List<PoseCercle>();
                string dossierCerclage = null;
                if (cercles.Count > 0)
                {
                    // Sur le dessus réel de la palette, comme les meubles.
                    if (Math.Abs(decalageY) > 1e-6)
                        cercles = CalculCerclage.Recaler(cercles, decalageY, cerclage == null || cerclage.PassageSousPlateau);
                    dossierCerclage = string.IsNullOrWhiteSpace(cerclage == null ? null : cerclage.Dossier)
                        ? ColisagePanel.DossierCerclageParDefaut : cerclage.Dossier;
                    Dictionary<string, PieceCorniere> piecesCercles = PreparerCerclages(cerclage, dossierCerclage, cercles, chargesParNous, out erreur);
                    if (piecesCercles == null)
                    {
                        message = erreur;
                        return false;
                    }
                    foreach (CerclageCalcule c in cercles)
                        posesCercles.Add(new PoseCercle(c, piecesCercles[CleCercle(c)]));
                    Journal.Ecrire(Etape(piecesCercles.Count + " pièce(s) de cerclage prêtes dans " + dossierCerclage, chrono));
                }

                // Étiquettes : une plaque par étiquette et par face, avec son image en décalque, sur le dessus réel de la palette.
                List<PieceKit> piecesEtiquettes = CalculEtiquettes.Pieces(etiquettes);
                Dictionary<PieceKit, double[]> boitesEtiquettes = new Dictionary<PieceKit, double[]>();
                string dossierEtiquettes = null;
                if (piecesEtiquettes.Count > 0)
                {
                    foreach (PoseKit pose in piecesEtiquettes.SelectMany(p => p.Poses))
                    {
                        pose.Boite[2] += decalageY;
                        pose.Boite[3] += decalageY;
                    }
                    dossierEtiquettes = DossierEtiquettes(reglages);
                    Directory.CreateDirectory(dossierEtiquettes);
                    int creees;
                    if (!PreparerPieces(piecesEtiquettes, dossierEtiquettes, chargesParNous, boitesEtiquettes, out creees, out erreur))
                    {
                        message = erreur;
                        return false;
                    }
                    Journal.Ecrire(Etape(piecesEtiquettes.Count + " pièce(s) d'étiquette prêtes dans " + dossierEtiquettes, chrono));
                }

                ModelDoc2 docAssemblage = _app.NewDocument(gabarit, 0, 0, 0) as ModelDoc2;
                if (docAssemblage == null)
                {
                    message = Langue.T("SolidWorks n'a pas pu créer l'assemblage.");
                    return false;
                }
                // Les documents chargés sont désormais utilisés par l'assemblage : on ne les ferme plus.
                chargesParNous.Clear();
                assemblage = docAssemblage;
                Journal.Ecrire(Etape("assemblage créé", chrono));

                // Une ligne par composant : fichier, cible et groupe (0 = palette, 1 = meuble, 2 = meuble pivoté).
                List<string> fichiers = new List<string>();
                List<double> transformations = new List<double>();
                List<Cible> cibles = new List<Cible>();
                // Sorte et place de chaque composant, dans l'ordre d'insertion : pour les configurations.
                List<ComposantColis> descriptions = new List<ComposantColis>();
                if (avecPalette)
                {
                    Cible c = new Cible(0, 0, 0, true, 0);
                    fichiers.Add(palette.FichierSolidWorks);
                    transformations.AddRange(Transformation(Orientations.Rotation(OrientationMeuble.Debout, palettePivotee), boitePalette, c));
                    cibles.Add(c);
                    descriptions.Add(new ComposantColis(FamilleComposant.Palette, 0, palette.HauteurPalette, 0, 0));
                }
                foreach (PositionMeuble pos in positions)
                {
                    // Groupe de contrôle : un par couple (face de pose, pivot).
                    double hauteurPosee = Orientations.Dimensions(modele, pos.Orientation)[2];
                    int groupe = 1 + 2 * (int)pos.Orientation + (pos.Pivote ? 1 : 0);
                    Cible c = new Cible(pos.X / 1000, (pos.Y + decalageY + hauteurPosee / 2) / 1000, pos.Z / 1000, false, groupe);
                    fichiers.Add(modele.FichierSolidWorks);
                    transformations.AddRange(Transformation(Orientations.Rotation(pos.Orientation, pos.Pivote), boiteMeuble, c));
                    cibles.Add(c);
                    descriptions.Add(new ComposantColis(FamilleComposant.Meuble, pos.Y + decalageY, pos.Y + decalageY + hauteurPosee, pos.Z, 0));
                }
                foreach (PoseCorniere pose in poses)
                {
                    fichiers.Add(pose.Fichier);
                    transformations.AddRange(pose.Transformation(false));
                    descriptions.Add(new ComposantColis(FamilleComposant.Corniere, 0, 0, 0, 0));
                }
                int nombreFilms = poseFilm != null ? 1 : 0;
                if (poseFilm != null)
                {
                    fichiers.Add(poseFilm.Fichier);
                    transformations.AddRange(poseFilm.Transformation());
                    descriptions.Add(new ComposantColis(FamilleComposant.Film, 0, 0, 0, 0));
                }
                foreach (PoseCercle pose in posesCercles)
                {
                    fichiers.Add(pose.Fichier);
                    transformations.AddRange(pose.Transformation());
                    descriptions.Add(new ComposantColis(FamilleComposant.Cerclage, 0, 0, 0, 0));
                }
                int debutEtiquettes = fichiers.Count;
                List<Cible> ciblesEtiquettes = new List<Cible>();
                foreach (PieceKit p in piecesEtiquettes)
                    foreach (PoseKit pose in p.Poses)
                    {
                        double[] b = pose.Boite;
                        Cible c = new Cible((b[0] + b[1]) / 2000, (b[2] + b[3]) / 2000, (b[4] + b[5]) / 2000, false, 0);
                        fichiers.Add(Path.Combine(dossierEtiquettes, p.Fichier));
                        transformations.AddRange(Transformation(AssemblageKit.Rotation(false), boitesEtiquettes[p], c));
                        ciblesEtiquettes.Add(c);
                        descriptions.Add(new ComposantColis(FamilleComposant.Etiquette, b[2], b[3], (b[4] + b[5]) / 2, 0));
                    }

                MathUtility math = (MathUtility)_app.GetMathUtility();
                int places, recales;
                List<Component2> inseres = null;
                Figer(docAssemblage, true);
                try
                {
                    object[] resultat = ((AssemblyDoc)docAssemblage).AddComponents3(
                        fichiers.ToArray(), transformations.ToArray(), fichiers.Select(f => "").ToArray()) as object[];
                    List<Component2> composants = resultat == null ? new List<Component2>() : resultat.Select(o => o as Component2).ToList();
                    inseres = composants;
                    places = composants.Count(c => c != null);
                    Journal.Ecrire(Etape(places + " composant(s) insérés sur " + fichiers.Count, chrono));
                    if (places == 0)
                    {
                        message = Langue.T("SolidWorks n'a inséré aucun composant (fichier introuvable ou illisible ?).");
                        return false;
                    }
                    recales = 0;
                    if (composants.Count == fichiers.Count)
                    {
                        recales = ControlerPlacement(composants.Take(cibles.Count).ToList(), cibles, boiteMeuble, boitePalette, math);
                        ControlerCornieres(composants.Skip(cibles.Count).Take(poses.Count).ToList(), poses, math);
                        if (poseFilm != null && ControlerFilm(composants[cibles.Count + poses.Count], poseFilm, math))
                            recales++;
                        recales += ControlerCercles(composants.Skip(cibles.Count + poses.Count + nombreFilms).Take(posesCercles.Count).ToList(), posesCercles, math);
                        for (int i = 0; i < ciblesEtiquettes.Count; i++)
                        {
                            Component2 composant = composants[debutEtiquettes + i];
                            if (composant == null)
                                continue;
                            double ecart = Ecart(composant, ciblesEtiquettes[i]);
                            if (!double.IsNaN(ecart) && ecart > 0.001 && Recaler(composant, ciblesEtiquettes[i], math))
                                recales++;
                        }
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
                // Configurations pour voir l'intérieur : seulement si chaque composant correspond à sa description.
                int configurations = 0;
                if (avecConfigurations && ConfigurationsActives && inseres != null && inseres.Count == descriptions.Count)
                {
                    configurations = AjouterConfigurations(docAssemblage, inseres, ConfigurationsColis.Palette(descriptions));
                    Journal.Ecrire(Etape(configurations + " configuration(s)", chrono));
                }
                docAssemblage.ViewZoomtofit2();
                docAssemblage.GraphicsRedraw2();
                Journal.Ecrire(Etape("terminé" + (recales > 0 ? ", " + recales + " composant(s) recalé(s)" : ""), chrono));

                string etat = Langue.T("Il n'est pas encore enregistré.");
                if (enregistrerSous != null)
                {
                    // Seul l'assemblage est enregistré : les fichiers du meuble et de la palette ne sont pas touchés.
                    int erreurs = 0, avertissements = 0;
                    if (!docAssemblage.Extension.SaveAs(enregistrerSous, (int)swSaveAsVersion_e.swSaveAsCurrentVersion,
                            (int)swSaveAsOptions_e.swSaveAsOptions_Silent, null, ref erreurs, ref avertissements))
                    {
                        message = string.Format(Langue.T("L'assemblage a été créé mais SolidWorks a refusé de l'enregistrer sous « {0} » (code d'erreur {1}). ")
                            + Langue.T("Vérifiez le dossier de l'onglet Mise en plan."), enregistrerSous, erreurs);
                        Journal.Ecrire(message);
                        return false;
                    }
                    etat = string.Format(Langue.T("Enregistré sous « {0} »."), enregistrerSous);
                    Journal.Ecrire(Etape("assemblage enregistré : " + enregistrerSous, chrono));
                }

                int meubles = Math.Min(positions.Count, places - (avecPalette ? 1 : 0));
                string texteCornieres = poses.Count > 0
                    ? string.Format(Langue.T(", {0} cornière(s) (pièces dans « {1} »)"), poses.Count, dossierCornieres)
                    : "";
                if (poseFilm != null)
                    texteCornieres += string.Format(Langue.T(", le film (pièce dans « {0} »)"), dossierFilm);
                if (posesCercles.Count > 0)
                    texteCornieres += string.Format(Langue.T(", {0} cercle(s) de cerclage (pièces dans « {1} »)"), posesCercles.Count, dossierCerclage);
                if (ciblesEtiquettes.Count > 0)
                    texteCornieres += string.Format(Langue.T(", {0} étiquette(s), {1} (pièces dans « {2} »)"), ciblesEtiquettes.Count, CalculEtiquettes.NomFaces(etiquettes.Faces), dossierEtiquettes);
                message = string.Format(Langue.T("Assemblage créé en {0:0.0} s : {1} « {2} » placé(s){3}{4}, départ {5}. {6}{7}"),
                    chrono.Elapsed.TotalSeconds, meubles, modele.Nom,
                    avecPalette ? Langue.T(" sur la palette") : Langue.T(" (aucun fichier de palette renseigné)"),
                    texteCornieres, TexteResultats.NomDepart(palette.Depart), etat, remarque ?? "") + TexteConfigurations(configurations);
                return true;
            }
            catch (COMException ex)
            {
                Journal.Erreur("génération", ex);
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

        /// <summary>Titre de la commande (PropertyManager) en cours dans SolidWorks, ou null.</summary>
        private string CommandeEnCours()
        {
            try
            {
                int id = 0;
                string titre = "";
                bool interfaceActive = false;
                _app.GetRunningCommandInfo(out id, out titre, out interfaceActive);
                if (!string.IsNullOrWhiteSpace(titre))
                {
                    Journal.Ecrire(string.Format("Commande en cours : id {0}, « {1} », interface {2}", id, titre, interfaceActive));
                    return titre.Trim();
                }
            }
            catch (COMException ex)
            {
                Journal.Erreur("GetRunningCommandInfo", ex);
            }
            return null;
        }

        /// <summary>Réutilise le document s'il est déjà ouvert ; sinon le charge sans ouvrir de fenêtre.</summary>
        private ModelDoc2 Charger(string fichier, List<ModelDoc2> chargesParNous, out string erreur)
        {
            erreur = null;
            ModelDoc2 doc = _app.GetOpenDocumentByName(fichier) as ModelDoc2;
            if (doc != null)
            {
                Journal.Ecrire("Déjà ouvert : " + fichier);
                return doc;
            }

            string extension = Path.GetExtension(fichier).ToLowerInvariant();
            int type;
            if (extension == ".sldprt")
                type = (int)swDocumentTypes_e.swDocPART;
            else if (extension == ".sldasm")
                type = (int)swDocumentTypes_e.swDocASSEMBLY;
            else
            {
                erreur = string.Format(Langue.T("« {0} » n'est ni une pièce (.sldprt) ni un assemblage (.sldasm)."), fichier);
                return null;
            }

            int erreurs = 0, avertissements = 0;
            Stopwatch chrono = Stopwatch.StartNew();
            _app.DocumentVisible(false, type);
            try
            {
                doc = _app.OpenDoc6(fichier, type, (int)swOpenDocOptions_e.swOpenDocOptions_Silent, "", ref erreurs, ref avertissements);
            }
            finally
            {
                _app.DocumentVisible(true, type);
            }
            if (doc == null)
            {
                erreur = string.Format(Langue.T("Impossible de charger « {0} » (code d'erreur SolidWorks {1})."), fichier, erreurs);
                Journal.Ecrire(erreur);
                return null;
            }
            chargesParNous.Add(doc);
            Journal.Ecrire(string.Format("Chargé sans fenêtre en {0} ms : {1}", chrono.ElapsedMilliseconds, fichier));
            return doc;
        }

        private void Fermer(ModelDoc2 doc)
        {
            try
            {
                _app.CloseDoc(doc.GetTitle());
            }
            catch (COMException ex)
            {
                Journal.Erreur("fermeture d'un document chargé", ex);
            }
        }

        /// <summary>Propriétés « Créé avec » et « Copyright » du document (auteur et droits de Colisage Express).</summary>
        internal static void Signer(ModelDoc2 doc)
        {
            try
            {
                CustomPropertyManager p = doc.Extension.CustomPropertyManager[""];
                p.Add3("Créé avec", (int)swCustomInfoType_e.swCustomInfoText, Auteur.Signature, (int)swCustomPropertyAddOption_e.swCustomPropertyReplaceValue);
                p.Add3("Copyright", (int)swCustomInfoType_e.swCustomInfoText, Auteur.DroitsReserves, (int)swCustomPropertyAddOption_e.swCustomPropertyReplaceValue);
            }
            catch (COMException ex)
            {
                Journal.Erreur("propriétés d'auteur du document", ex);
            }
        }

        /// <summary>Boîte englobante du document dans son propre repère (m), ou null.</summary>
        private static double[] Boite(ModelDoc2 doc)
        {
            try
            {
                int type = doc.GetType();
                double[] b = null;
                if (type == (int)swDocumentTypes_e.swDocPART)
                    b = ((PartDoc)doc).GetPartBox(true) as double[];
                else if (type == (int)swDocumentTypes_e.swDocASSEMBLY)
                    b = ((AssemblyDoc)doc).GetBox(0) as double[];
                if (b == null || b.Length < 6 || b[3] - b[0] <= 0 || b[4] - b[1] <= 0 || b[5] - b[2] <= 0)
                    return null;
                return b;
            }
            catch (COMException ex)
            {
                Journal.Erreur("lecture de la boîte englobante", ex);
                return null;
            }
        }

        /// <summary>Fige l'affichage et l'arbre de création pendant l'insertion (beaucoup plus rapide).</summary>
        private static void Figer(ModelDoc2 doc, bool figer)
        {
            try
            {
                ModelView vue = doc.ActiveView as ModelView;
                FeatureManager arbre = doc.FeatureManager;
                if (figer)
                {
                    if (vue != null) vue.EnableGraphicsUpdate = false;
                    if (arbre != null) { arbre.EnableFeatureTree = false; arbre.EnableFeatureTreeWindow = false; }
                }
                else
                {
                    if (arbre != null) { arbre.EnableFeatureTreeWindow = true; arbre.EnableFeatureTree = true; }
                    if (vue != null) vue.EnableGraphicsUpdate = true;
                }
            }
            catch (COMException ex)
            {
                Journal.Erreur(figer ? "gel de l'affichage" : "réactivation de l'affichage", ex);
            }
        }

        /// <summary>
        /// Transformation d'un composant (16 réels) : rotation donnée (face de pose puis pivot, voir Orientations.Rotation),
        /// puis translation pour amener le centre de sa boîte englobante sur la cible. Convention SolidWorks : p' = p·R + T.
        /// Pour une cible « YEstLeBas » (la palette), seule une rotation autour de la verticale est permise.
        /// </summary>
        private static double[] Transformation(double[] rotation, double[] boite, Cible cible)
        {
            double[] d = new double[16];
            Array.Copy(rotation, d, 9);
            d[12] = 1;

            if (boite == null)
            {
                d[9] = cible.X; d[10] = cible.Y; d[11] = cible.Z;
                return d;
            }
            double mx = (boite[0] + boite[3]) / 2, my = (boite[1] + boite[4]) / 2, mz = (boite[2] + boite[5]) / 2;
            double rx = mx * d[0] + my * d[3] + mz * d[6];
            double ry = mx * d[1] + my * d[4] + mz * d[7];
            double rz = mx * d[2] + my * d[5] + mz * d[8];
            double cy = cible.YEstLeBas ? cible.Y + (boite[4] - boite[1]) / 2 : cible.Y;
            d[9] = cible.X - rx;
            d[10] = cy - ry;
            d[11] = cible.Z - rz;
            return d;
        }

        /// <summary>
        /// Vérifie un composant de chaque groupe d'après sa boîte réelle ; si l'écart est important
        /// (ou si la boîte du modèle était inconnue), recale tout le groupe. Retourne le nombre de composants recalés.
        /// </summary>
        private static int ControlerPlacement(List<Component2> composants, List<Cible> cibles, double[] boiteMeuble, double[] boitePalette, MathUtility math)
        {
            int recales = 0;
            for (int groupe = 0; groupe <= 6; groupe++)
            {
                List<int> indices = Enumerable.Range(0, cibles.Count).Where(i => cibles[i].Groupe == groupe && composants[i] != null).ToList();
                if (indices.Count == 0)
                    continue;

                double[] boite = groupe == 0 ? boitePalette : boiteMeuble;
                bool recaler = boite == null;
                if (!recaler)
                {
                    double tolerance = Math.Max(0.005, 0.1 * Math.Min(boite[3] - boite[0], Math.Min(boite[4] - boite[1], boite[5] - boite[2])));
                    double ecart = Ecart(composants[indices[0]], cibles[indices[0]]);
                    recaler = !double.IsNaN(ecart) && ecart > tolerance;
                    Journal.Ecrire(string.Format("Contrôle du groupe {0} : écart {1:0.0} mm (tolérance {2:0.0} mm)", groupe, ecart * 1000, tolerance * 1000));
                }
                if (recaler)
                    recales += indices.Count(i => Recaler(composants[i], cibles[i], math));
            }
            return recales;
        }

        private static double Ecart(Component2 composant, Cible cible)
        {
            double[] b = composant.GetBox(false, false) as double[];
            if (b == null || b.Length < 6)
                return double.NaN;
            double dy = cible.YEstLeBas ? b[1] - cible.Y : (b[1] + b[4]) / 2 - cible.Y;
            return Math.Max(Math.Abs((b[0] + b[3]) / 2 - cible.X), Math.Max(Math.Abs(dy), Math.Abs((b[2] + b[5]) / 2 - cible.Z)));
        }

        /// <summary>Corrige la translation d'un composant d'après sa boîte réelle (la rotation est conservée).</summary>
        private static bool Recaler(Component2 composant, Cible cible, MathUtility math)
        {
            try
            {
                MathTransform actuelle = composant.Transform2;
                double[] d = actuelle == null ? null : actuelle.ArrayData as double[];
                double[] b = composant.GetBox(false, false) as double[];
                if (d == null || d.Length < 16 || b == null || b.Length < 6)
                    return false;
                d[9] += cible.X - (b[0] + b[3]) / 2;
                d[10] += cible.YEstLeBas ? cible.Y - b[1] : cible.Y - (b[1] + b[4]) / 2;
                d[11] += cible.Z - (b[2] + b[5]) / 2;
                composant.Transform2 = (MathTransform)math.CreateTransform(d);
                return true;
            }
            catch (COMException ex)
            {
                Journal.Erreur("recalage d'un composant", ex);
                return false;
            }
        }

        // ------------------------------------------------------------------ Cornières

        private static int Cle(CorniereCalculee c)
        {
            return (int)Math.Round(c.Longueur);
        }

        private static string NomPiece(CornieresSpec r, int longueur)
        {
            CultureInfo ci = CultureInfo.InvariantCulture;
            return string.Format(ci, "Corniere {0}x{0}x{1} L{2}.SLDPRT", r.Aile.ToString("0.##", ci), r.Epaisseur.ToString("0.##", ci), longueur);
        }

        /// <summary>Une pièce par longueur : réutilisée si le fichier existe déjà, sinon créée. Retourne null en cas d'échec.</summary>
        private Dictionary<int, PieceCorniere> PreparerCornieres(CornieresSpec reglages, string dossier, IList<CorniereCalculee> cornieres,
            List<ModelDoc2> chargesParNous, out string erreur)
        {
            erreur = null;
            try
            {
                Directory.CreateDirectory(dossier);
            }
            catch (Exception ex)
            {
                if (!(ex is IOException) && !(ex is UnauthorizedAccessException) && !(ex is ArgumentException) && !(ex is NotSupportedException))
                    throw;
                erreur = string.Format(Langue.T("Impossible de créer le dossier des cornières « {0} » : {1}\nChoisissez un autre dossier dans l'onglet Cornière."), dossier, ex.Message);
                return null;
            }

            Dictionary<int, PieceCorniere> pieces = new Dictionary<int, PieceCorniere>();
            foreach (int longueur in cornieres.Select(Cle).Distinct().OrderBy(x => x))
            {
                string chemin = Path.Combine(dossier, NomPiece(reglages, longueur));
                ModelDoc2 doc = File.Exists(chemin)
                    ? Charger(chemin, chargesParNous, out erreur)
                    : CreerCorniere(chemin, reglages, longueur, chargesParNous, out erreur);
                if (doc == null)
                    return null;
                double[] boite = Boite(doc);
                if (boite == null)
                {
                    erreur = string.Format(Langue.T("Impossible de lire l'encombrement de la cornière « {0} »."), chemin);
                    return null;
                }
                pieces[longueur] = new PieceCorniere(chemin, boite);
            }
            return pieces;
        }

        /// <summary>Crée et enregistre une cornière, puis la recharge sans fenêtre pour l'assemblage.</summary>
        private ModelDoc2 CreerCorniere(string chemin, CornieresSpec r, int longueur, List<ModelDoc2> chargesParNous, out string erreur)
        {
            erreur = null;
            string gabarit = _app.GetUserPreferenceStringValue((int)swUserPreferenceStringValue_e.swDefaultTemplatePart);
            if (string.IsNullOrEmpty(gabarit) || !File.Exists(gabarit))
            {
                erreur = Langue.T("Aucun gabarit de pièce par défaut n'est défini (Outils > Options > Options du système > Modèles par défaut).");
                return null;
            }

            Stopwatch chrono = Stopwatch.StartNew();
            string detail;
            if (!CreerPieceCorniere(gabarit, chemin, r, longueur, out detail))
            {
                erreur = Langue.T("Création de la cornière impossible : ") + detail + Langue.T("\nDétails : ") + Journal.Chemin;
                return null;
            }
            Journal.Ecrire(string.Format("Cornière créée en {0} ms ({1}) : {2}", chrono.ElapsedMilliseconds, detail, chemin));

            // La pièce a été fermée ; on la recharge sans fenêtre pour l'insérer dans l'assemblage.
            return Charger(chemin, chargesParNous, out erreur);
        }

        /// <summary>
        /// Crée et enregistre une cornière en L de « longueur » mm : talon à l'origine, ailes vers +X et +Y, longueur selon Z.
        /// La pièce est créée dans une fenêtre (l'esquisse a besoin d'une vue), puis fermée.
        /// Méthode 1 : esquisse du L sur le plan de face et extrusion. Méthode 2, si la première échoue :
        /// deux plaques en volume réunies, sans esquisse ni sélection. Les dimensions sont contrôlées avant l'enregistrement.
        /// En cas de réussite, « detail » indique la méthode employée ; sinon, la raison de l'échec.
        /// </summary>
        public bool CreerPieceCorniere(string gabarit, string chemin, CornieresSpec r, int longueur, out string detail)
        {
            double a = r.Aile / 1000, t = r.Epaisseur / 1000, l = longueur / 1000.0;
            double[][] profil =
            {
                new[] { 0, 0, a, 0 }, new[] { a, 0, a, t }, new[] { a, t, t, t },
                new[] { t, t, t, a }, new[] { t, a, 0, a }, new[] { 0, a, 0, 0 }
            };
            double[][] plaques = { new[] { 0, a, 0, t, 0, l }, new[] { 0, t, 0, a, 0, l } };
            return CreerPiece(gabarit, chemin, profil, l, plaques, new[] { a, a, l },
                new double[] { 0.80, 0.62, 0.40, 1, 1, 0.3, 0.3, 0, 0 },
                string.Format(CultureInfo.InvariantCulture, Langue.T("Cornière de protection {0:0.##} x {0:0.##} x {1:0.##} mm, longueur {2} mm"), r.Aile, r.Epaisseur, longueur),
                out detail);
        }

        /// <summary>
        /// Crée et enregistre un cercle de cerclage : cadre rectangulaire de feuillard dans le plan XY
        /// (intérieur « u × v » mm, épaisseur « e »), extrudé selon Z sur la largeur « w ».
        /// </summary>
        public bool CreerPieceCerclage(string gabarit, string chemin, double u, double v, double w, double e, out string detail)
        {
            double U = (u + 2 * e) / 1000, V = (v + 2 * e) / 1000, E = e / 1000, W = w / 1000;
            double[][] profil =
            {
                new[] { 0, 0, U, 0 }, new[] { U, 0, U, V }, new[] { U, V, 0, V }, new[] { 0, V, 0, 0 },
                new[] { E, E, U - E, E }, new[] { U - E, E, U - E, V - E }, new[] { U - E, V - E, E, V - E }, new[] { E, V - E, E, E }
            };
            // Ordre choisi pour que chaque plaque touche les précédentes : dessous, côtés, puis dessus.
            double[][] plaques =
            {
                new[] { 0, U, 0, E, 0, W }, new[] { 0, E, E, V - E, 0, W },
                new[] { U - E, U, E, V - E, 0, W }, new[] { 0, U, V - E, V, 0, W }
            };
            return CreerPiece(gabarit, chemin, profil, W, plaques, new[] { U, V, W },
                new double[] { 0.12, 0.43, 0.78, 1, 1, 0.5, 0.4, 0, 0 },
                string.Format(CultureInfo.InvariantCulture, Langue.T("Cercle de cerclage, feuillard {0:0.##} x {1:0.##} mm, intérieur {2:0} x {3:0} mm"), w, e, u, v),
                out detail);
        }

        /// <summary>
        /// Crée et enregistre la pièce de film : plaques minces (coiffe et côtés) réunies en un volume, origine au centre
        /// du dessous de la charge, bleutée et transparente. Une enveloppe ouverte en dessous ne s'obtient pas d'une seule
        /// extrusion : la pièce est construite directement en volume.
        /// </summary>
        public bool CreerPieceFilm(string gabarit, string chemin, FilmCalcule film, out string detail)
        {
            double[][] plaques = CalculFilmage.PlaquesPiece(film);
            double[] dimensions =
            {
                plaques.Max(p => p[1]) - plaques.Min(p => p[0]),
                plaques.Max(p => p[3]) - plaques.Min(p => p[2]),
                plaques.Max(p => p[5]) - plaques.Min(p => p[4])
            };
            List<string> ou = new List<string>();
            if (film.Cotes) ou.Add(film.CouchesCotes + Langue.T(" couche(s) sur les côtés"));
            if (film.Dessus) ou.Add(film.CouchesDessus + Langue.T(" couche(s) sur le dessus"));
            return CreerPiece(gabarit, chemin, null, 0, plaques, dimensions,
                new double[] { 0.78, 0.88, 0.96, 1, 1, 0.9, 0.8, 0.7, 0 },
                string.Format(CultureInfo.InvariantCulture, Langue.T("Film de protection {0:0.#} µm, {1}, autour de {2:0.#} x {3:0.#} x {4:0.#} mm"),
                    film.EpaisseurCouche, string.Join(", ", ou), film.Longueur, film.Largeur, film.Hauteur),
                out detail);
        }

        /// <summary>
        /// Création commune des pièces générées. La pièce est créée dans une fenêtre (l'esquisse a besoin d'une vue), puis fermée.
        /// Méthode 1 : esquisse du profil sur le plan de face et extrusion selon Z. Méthode 2, si la première échoue :
        /// plaques en volume réunies, sans esquisse ni sélection. Les dimensions sont contrôlées avant l'enregistrement.
        /// En cas de réussite, « detail » indique la méthode employée ; sinon, la raison de l'échec.
        /// </summary>
        /// <param name="profil">Segments du profil {x1, y1, x2, y2} (m) ; plusieurs contours fermés sont permis. null = construction en volume directement.</param>
        /// <param name="profondeur">Extrusion selon Z (m).</param>
        /// <param name="plaques">Méthode de secours : plaques {x0, x1, y0, y1, z0, z1} (m) à réunir.</param>
        /// <param name="dimensions">Dimensions attendues de la pièce selon X, Y, Z (m).</param>
        private bool CreerPiece(string gabarit, string chemin, double[][] profil, double profondeur, double[][] plaques,
            double[] dimensions, double[] couleur, string description, out string detail, Action<ModelDoc2> finition = null)
        {
            ModelDoc2 doc = _app.NewDocument(gabarit, 0, 0, 0) as ModelDoc2;
            if (doc == null)
            {
                detail = Langue.T("SolidWorks n'a pas pu créer la pièce.");
                return false;
            }
            try
            {
                string raisonEsquisse = Langue.T("pas de profil à esquisser"), raisonVolume;
                bool parEsquisse = profil != null && ConstruireParEsquisse(doc, profil, profondeur, out raisonEsquisse);
                if (!parEsquisse)
                {
                    if (profil != null)
                        Journal.Ecrire("Pièce par esquisse impossible (" + raisonEsquisse + ") : construction en volume.");
                    if (!ConstruireParVolume(doc, plaques, out raisonVolume))
                    {
                        detail = profil != null ? raisonEsquisse + Langue.T(" ; puis ") + raisonVolume : raisonVolume;
                        return false;
                    }
                }
                doc.ForceRebuild3(false);

                double[] b = Boite(doc);
                double tolerance = 0.0001;
                if (b == null || Math.Abs(b[3] - b[0] - dimensions[0]) > tolerance || Math.Abs(b[4] - b[1] - dimensions[1]) > tolerance
                    || Math.Abs(b[5] - b[2] - dimensions[2]) > tolerance)
                {
                    detail = b == null ? Langue.T("la pièce créée est vide")
                        : string.Format(CultureInfo.InvariantCulture, Langue.T("la pièce créée mesure {0:0.#} × {1:0.#} × {2:0.#} mm au lieu de {3:0.#} × {4:0.#} × {5:0.#} mm"),
                            (b[3] - b[0]) * 1000, (b[4] - b[1]) * 1000, (b[5] - b[2]) * 1000, dimensions[0] * 1000, dimensions[1] * 1000, dimensions[2] * 1000);
                    return false;
                }

                try
                {
                    doc.MaterialPropertyValues = couleur;
                    doc.Extension.CustomPropertyManager[""].Add3("Description", (int)swCustomInfoType_e.swCustomInfoText,
                        description, (int)swCustomPropertyAddOption_e.swCustomPropertyReplaceValue);
                }
                catch (COMException ex)
                {
                    Journal.Erreur("couleur ou description de la pièce", ex);
                }
                Signer(doc);
                if (finition != null)
                    finition(doc);

                int erreurs = 0, avertissements = 0;
                if (!doc.Extension.SaveAs(chemin, (int)swSaveAsVersion_e.swSaveAsCurrentVersion, (int)swSaveAsOptions_e.swSaveAsOptions_Silent,
                        null, ref erreurs, ref avertissements))
                {
                    detail = string.Format(Langue.T("enregistrement de « {0} » refusé (code d'erreur SolidWorks {1})"), chemin, erreurs);
                    return false;
                }
                detail = parEsquisse ? Langue.T("esquisse et extrusion") : Langue.T("volume");
                return true;
            }
            finally
            {
                Fermer(doc);
            }
        }

        /// <summary>Méthode 1 : esquisse du profil sur le plan de face, puis extrusion selon Z.</summary>
        private static bool ConstruireParEsquisse(ModelDoc2 doc, double[][] profil, double profondeur, out string raison)
        {
            raison = null;
            try
            {
                Feature plan = PremierPlan(doc);
                if (plan == null)
                {
                    raison = Langue.T("plan de face introuvable dans le gabarit de pièce");
                    return false;
                }
                doc.ClearSelection2(true);
                if (!plan.Select2(false, 0) && !doc.Extension.SelectByID2(plan.Name, "PLANE", 0, 0, 0, false, 0, null, 0))
                {
                    raison = Langue.T("le plan de face n'a pas pu être sélectionné");
                    return false;
                }

                SketchManager esquisses = doc.SketchManager;
                esquisses.InsertSketch(true);
                Sketch active = esquisses.ActiveSketch;
                if (active == null)
                {
                    doc.ClearSelection2(true);
                    raison = Langue.T("SolidWorks n'a pas ouvert l'esquisse");
                    return false;
                }
                esquisses.AddToDB = true;
                foreach (double[] s in profil)
                    esquisses.CreateLine(s[0], s[1], 0, s[2], s[3], 0);
                esquisses.AddToDB = false;
                esquisses.InsertSketch(true);

                // L'esquisse est la dernière fonction de l'arbre.
                Feature esquisse = doc.FeatureByPositionReverse(0) as Feature;
                if (esquisse == null || esquisse.GetTypeName2() != "ProfileFeature")
                    esquisse = active as Feature;
                doc.ClearSelection2(true);
                if (esquisse == null || !esquisse.Select2(false, 0))
                {
                    raison = Langue.T("l'esquisse du profil n'a pas pu être sélectionnée");
                    return false;
                }
                Feature extrusion = doc.FeatureManager.FeatureExtrusion2(true, false, false,
                    (int)swEndConditions_e.swEndCondBlind, 0, profondeur, 0,
                    false, false, false, false, 0, 0, false, false, false, false, true, true, true, 0, 0, false);
                doc.ClearSelection2(true);
                if (extrusion == null)
                {
                    raison = Langue.T("l'extrusion du profil a été refusée");
                    return false;
                }
                return true;
            }
            catch (COMException ex)
            {
                Journal.Erreur("pièce par esquisse", ex);
                raison = Langue.T("erreur SolidWorks pendant l'esquisse (") + ex.Message + ")";
                return false;
            }
        }

        /// <summary>Méthode 2 : plaques en volume réunies en un seul corps, sans esquisse.</summary>
        private bool ConstruireParVolume(ModelDoc2 doc, double[][] plaques, out string raison)
        {
            raison = null;
            try
            {
                Modeler modeleur = (Modeler)_app.GetModeler();
                // Corps obtenus : normalement un seul ; si une plaque ne touche pas encore les autres,
                // la réunion rend plusieurs corps et on les garde tous.
                List<Body2> corps = new List<Body2>();
                foreach (double[] p in plaques)
                {
                    Body2 plaque = Plaque(modeleur, p[0], p[1], p[2], p[3], p[4], p[5]);
                    if (plaque == null)
                    {
                        raison = Langue.T("une plaque n'a pas pu être créée");
                        return false;
                    }
                    if (corps.Count == 0)
                    {
                        corps.Add(plaque);
                        continue;
                    }
                    int code;
                    object[] resultat = corps[corps.Count - 1].Operations2((int)swBodyOperationType_e.SWBODYADD, plaque, out code) as object[];
                    List<Body2> reunis = resultat == null ? new List<Body2>() : resultat.OfType<Body2>().ToList();
                    if (reunis.Count == 0)
                    {
                        raison = Langue.T("la réunion des plaques a échoué (code ") + code + ")";
                        return false;
                    }
                    corps.RemoveAt(corps.Count - 1);
                    corps.AddRange(reunis);
                }
                foreach (Body2 c in corps)
                {
                    if (((PartDoc)doc).CreateFeatureFromBody3(c, false, (int)swCreateFeatureBodyOpts_e.swCreateFeatureBodyCheck) == null)
                    {
                        raison = Langue.T("le volume n'a pas pu être ajouté à la pièce");
                        return false;
                    }
                }
                return true;
            }
            catch (COMException ex)
            {
                Journal.Erreur("pièce en volume", ex);
                raison = Langue.T("erreur SolidWorks pendant la construction en volume (") + ex.Message + ")";
                return false;
            }
        }

        /// <summary>
        /// Plaque [x0, x1] × [y0, y1] × [z0, z1] (m). La documentation de CreateBodyFromBox3 ne précise pas quel côté
        /// suit X : on essaie les variantes et on garde celle dont la boîte réelle est la bonne.
        /// </summary>
        private static Body2 Plaque(Modeler modeleur, double x0, double x1, double y0, double y1, double z0, double z1)
        {
            double dx = x1 - x0, dy = y1 - y0, dz = z1 - z0;
            foreach (bool baseAuCentre in new[] { false, true })
                foreach (bool inverser in new[] { false, true })
                {
                    double[] dimensions =
                    {
                        (x0 + x1) / 2, (y0 + y1) / 2, baseAuCentre ? (z0 + z1) / 2 : z0,
                        0, 0, 1,
                        inverser ? dy : dx, inverser ? dx : dy, dz
                    };
                    Body2 plaque = modeleur.CreateBodyFromBox3(dimensions);
                    if (plaque == null)
                        continue;
                    double[] b = plaque.GetBodyBox() as double[];
                    if (b != null && b.Length >= 6
                        && Math.Abs(b[0] - x0) < 1e-6 && Math.Abs(b[3] - x1) < 1e-6
                        && Math.Abs(b[1] - y0) < 1e-6 && Math.Abs(b[4] - y1) < 1e-6
                        && Math.Abs(b[2] - z0) < 1e-6 && Math.Abs(b[5] - z1) < 1e-6)
                        return plaque;
                }
            return null;
        }

        /// <summary>Premier plan de l'arbre de création : le plan de face (XY), quelle que soit la langue de SolidWorks.</summary>
        private static Feature PremierPlan(ModelDoc2 doc)
        {
            Feature f = doc.FirstFeature() as Feature;
            while (f != null)
            {
                if (f.GetTypeName2() == "RefPlane")
                    return f;
                f = f.GetNextFeature() as Feature;
            }
            return null;
        }

        /// <summary>
        /// Vérifie la première cornière d'après sa boîte réelle. Si elle ne correspond pas, essaie la convention
        /// de matrice inverse et garde la meilleure des deux (garde-fou : l'orientation d'un L compte).
        /// </summary>
        private static void ControlerCornieres(List<Component2> composants, List<PoseCorniere> poses, MathUtility math)
        {
            int i0 = composants.FindIndex(c => c != null);
            if (i0 < 0 || composants.Count != poses.Count)
                return;
            double ecart = EcartBoites(composants[i0].GetBox(false, false) as double[], poses[i0].BoiteAttendue());
            Journal.Ecrire(string.Format("Contrôle des cornières : écart {0:0.0} mm", ecart * 1000));
            if (double.IsNaN(ecart) || ecart <= 0.003)
                return;

            AppliquerCornieres(composants, poses, math, true);
            double ecartTransposee = EcartBoites(composants[i0].GetBox(false, false) as double[], poses[i0].BoiteAttendue());
            Journal.Ecrire(string.Format("Cornières, convention inverse : écart {0:0.0} mm", ecartTransposee * 1000));
            if (double.IsNaN(ecartTransposee) || ecartTransposee >= ecart)
                AppliquerCornieres(composants, poses, math, false);
        }

        private static void AppliquerCornieres(List<Component2> composants, List<PoseCorniere> poses, MathUtility math, bool transposer)
        {
            for (int i = 0; i < composants.Count; i++)
            {
                if (composants[i] == null)
                    continue;
                try
                {
                    composants[i].Transform2 = (MathTransform)math.CreateTransform(poses[i].Transformation(transposer));
                }
                catch (COMException ex)
                {
                    Journal.Erreur("orientation d'une cornière", ex);
                }
            }
        }

        private static double EcartBoites(double[] reelle, double[] attendue)
        {
            if (reelle == null || reelle.Length < 6)
                return double.NaN;
            double ecart = 0;
            for (int i = 0; i < 6; i++)
                ecart = Math.Max(ecart, Math.Abs(reelle[i] - attendue[i]));
            return ecart;
        }

        private class PieceCorniere
        {
            public PieceCorniere(string fichier, double[] boite)
            {
                Fichier = fichier;
                Boite = boite;
            }

            public string Fichier { get; private set; }
            /// <summary>Boîte de la pièce dans son repère (m) : talon en (min X, min Y), longueur selon Z.</summary>
            public double[] Boite { get; private set; }
        }

        // ------------------------------------------------------------------ Cerclage

        /// <summary>Taille intérieure arrondie au mm supérieur : le cercle n'est jamais trop petit.</summary>
        private static int[] TailleCercle(CerclageCalcule c)
        {
            return new[] { (int)Math.Ceiling(c.LongueurU - 1e-6), (int)Math.Ceiling(c.LongueurV - 1e-6) };
        }

        private static string CleCercle(CerclageCalcule c)
        {
            int[] t = TailleCercle(c);
            return t[0] + "x" + t[1];
        }

        /// <summary>Une pièce par taille de cercle : réutilisée si le fichier existe déjà, sinon créée. Retourne null en cas d'échec.</summary>
        private Dictionary<string, PieceCorniere> PreparerCerclages(CerclageSpec r, string dossier, IList<CerclageCalcule> cercles,
            List<ModelDoc2> chargesParNous, out string erreur)
        {
            erreur = null;
            try
            {
                Directory.CreateDirectory(dossier);
            }
            catch (Exception ex)
            {
                if (!(ex is IOException) && !(ex is UnauthorizedAccessException) && !(ex is ArgumentException) && !(ex is NotSupportedException))
                    throw;
                erreur = string.Format(Langue.T("Impossible de créer le dossier du cerclage « {0} » : {1}\nChoisissez un autre dossier dans l'onglet Cerclage."), dossier, ex.Message);
                return null;
            }

            string gabarit = _app.GetUserPreferenceStringValue((int)swUserPreferenceStringValue_e.swDefaultTemplatePart);
            CultureInfo ci = CultureInfo.InvariantCulture;
            Dictionary<string, PieceCorniere> pieces = new Dictionary<string, PieceCorniere>();
            foreach (CerclageCalcule c in cercles)
            {
                string cle = CleCercle(c);
                if (pieces.ContainsKey(cle))
                    continue;
                int[] taille = TailleCercle(c);
                string chemin = Path.Combine(dossier, string.Format(ci, "Cerclage {0}x{1} {2}x{3}.SLDPRT",
                    r.Largeur.ToString("0.##", ci), r.Epaisseur.ToString("0.##", ci), taille[0], taille[1]));
                if (!File.Exists(chemin))
                {
                    if (string.IsNullOrEmpty(gabarit) || !File.Exists(gabarit))
                    {
                        erreur = Langue.T("Aucun gabarit de pièce par défaut n'est défini (Outils > Options > Options du système > Modèles par défaut).");
                        return null;
                    }
                    Stopwatch chrono = Stopwatch.StartNew();
                    string detail;
                    if (!CreerPieceCerclage(gabarit, chemin, taille[0], taille[1], r.Largeur, r.Epaisseur, out detail))
                    {
                        erreur = Langue.T("Création du cercle de cerclage impossible : ") + detail + Langue.T("\nDétails : ") + Journal.Chemin;
                        return null;
                    }
                    Journal.Ecrire(string.Format("Cercle créé en {0} ms ({1}) : {2}", chrono.ElapsedMilliseconds, detail, chemin));
                }
                ModelDoc2 doc = Charger(chemin, chargesParNous, out erreur);
                if (doc == null)
                    return null;
                double[] boite = Boite(doc);
                if (boite == null)
                {
                    erreur = string.Format(Langue.T("Impossible de lire l'encombrement du cercle « {0} »."), chemin);
                    return null;
                }
                pieces[cle] = new PieceCorniere(chemin, boite);
            }
            return pieces;
        }

        /// <summary>Vérifie un cercle de chaque sens d'après sa boîte réelle et recale la translation du sens si besoin.</summary>
        private static int ControlerCercles(List<Component2> composants, List<PoseCercle> poses, MathUtility math)
        {
            if (composants.Count != poses.Count)
                return 0;
            int recales = 0;
            foreach (IGrouping<SensCerclage, int> sens in Enumerable.Range(0, poses.Count).Where(i => composants[i] != null).GroupBy(i => poses[i].Sens))
            {
                int i0 = sens.First();
                double ecart = EcartBoites(composants[i0].GetBox(false, false) as double[], poses[i0].BoiteAttendue());
                Journal.Ecrire(string.Format("Contrôle du cerclage ({0}) : écart {1:0.0} mm", CalculCerclage.NomSens(sens.Key), ecart * 1000));
                if (double.IsNaN(ecart) || ecart <= 0.002)
                    continue;
                foreach (int i in sens)
                {
                    double[] attendue = poses[i].BoiteAttendue();
                    Cible cible = new Cible((attendue[0] + attendue[3]) / 2, (attendue[1] + attendue[4]) / 2, (attendue[2] + attendue[5]) / 2, false, 0);
                    if (Recaler(composants[i], cible, math))
                        recales++;
                }
            }
            return recales;
        }

        // ------------------------------------------------------------------ Filmage

        /// <summary>Pièce de film : réutilisée si le fichier existe déjà, sinon créée. Retourne null en cas d'échec.</summary>
        private PieceCorniere PreparerFilm(string dossier, FilmCalcule film, List<ModelDoc2> chargesParNous, out string erreur)
        {
            erreur = null;
            try
            {
                Directory.CreateDirectory(dossier);
            }
            catch (Exception ex)
            {
                if (!(ex is IOException) && !(ex is UnauthorizedAccessException) && !(ex is ArgumentException) && !(ex is NotSupportedException))
                    throw;
                erreur = string.Format(Langue.T("Impossible de créer le dossier du film « {0} » : {1}\nChoisissez un autre dossier dans l'onglet Filmage."), dossier, ex.Message);
                return null;
            }

            CultureInfo ci = CultureInfo.InvariantCulture;
            string chemin = Path.Combine(dossier, string.Format(ci, "Film {0}um cotes{1} dessus{2} {3}x{4}x{5}.SLDPRT",
                film.EpaisseurCouche.ToString("0.#", ci), film.CouchesCotes, film.CouchesDessus,
                film.Longueur.ToString("0.#", ci), film.Largeur.ToString("0.#", ci), film.Hauteur.ToString("0.#", ci)));
            if (!File.Exists(chemin))
            {
                string gabarit = _app.GetUserPreferenceStringValue((int)swUserPreferenceStringValue_e.swDefaultTemplatePart);
                if (string.IsNullOrEmpty(gabarit) || !File.Exists(gabarit))
                {
                    erreur = Langue.T("Aucun gabarit de pièce par défaut n'est défini (Outils > Options > Options du système > Modèles par défaut).");
                    return null;
                }
                Stopwatch chrono = Stopwatch.StartNew();
                string detail;
                if (!CreerPieceFilm(gabarit, chemin, film, out detail))
                {
                    erreur = Langue.T("Création du film impossible : ") + detail + Langue.T("\nDétails : ") + Journal.Chemin;
                    return null;
                }
                Journal.Ecrire(string.Format("Film créé en {0} ms ({1}) : {2}", chrono.ElapsedMilliseconds, detail, chemin));
            }
            ModelDoc2 doc = Charger(chemin, chargesParNous, out erreur);
            if (doc == null)
                return null;
            double[] boite = Boite(doc);
            if (boite == null)
            {
                erreur = string.Format(Langue.T("Impossible de lire l'encombrement du film « {0} »."), chemin);
                return null;
            }
            return new PieceCorniere(chemin, boite);
        }

        /// <summary>Vérifie le film d'après sa boîte réelle et le recale si besoin. Retourne true s'il a été recalé.</summary>
        private static bool ControlerFilm(Component2 composant, PoseFilm pose, MathUtility math)
        {
            if (composant == null)
                return false;
            double[] attendue = pose.BoiteAttendue();
            double ecart = EcartBoites(composant.GetBox(false, false) as double[], attendue);
            Journal.Ecrire(string.Format("Contrôle du film : écart {0:0.0} mm", ecart * 1000));
            if (double.IsNaN(ecart) || ecart <= 0.002)
                return false;
            Cible cible = new Cible((attendue[0] + attendue[3]) / 2, (attendue[1] + attendue[4]) / 2, (attendue[2] + attendue[5]) / 2, false, 0);
            return Recaler(composant, cible, math);
        }

        /// <summary>Placement du film (calcul dans CalculFilmage.Transformation, testé sans SolidWorks).</summary>
        private class PoseFilm
        {
            private readonly FilmCalcule _film;
            private readonly double[] _boitePiece;

            public PoseFilm(FilmCalcule film, PieceCorniere piece)
            {
                _film = film;
                _boitePiece = piece.Boite;
                Fichier = piece.Fichier;
            }

            public string Fichier { get; private set; }

            public double[] Transformation()
            {
                return CalculFilmage.Transformation(_film, _boitePiece);
            }

            public double[] BoiteAttendue()
            {
                return CalculCornieres.BoiteTransformee(_boitePiece, Transformation());
            }
        }

        /// <summary>Placement d'un cercle (calcul dans CalculCerclage.Transformation, testé sans SolidWorks).</summary>
        private class PoseCercle
        {
            private readonly CerclageCalcule _cercle;
            private readonly double[] _boitePiece;

            public PoseCercle(CerclageCalcule c, PieceCorniere piece)
            {
                _cercle = c;
                _boitePiece = piece.Boite;
                Fichier = piece.Fichier;
            }

            public string Fichier { get; private set; }

            public SensCerclage Sens
            {
                get { return _cercle.Sens; }
            }

            public double[] Transformation()
            {
                return CalculCerclage.Transformation(_cercle, _boitePiece);
            }

            public double[] BoiteAttendue()
            {
                return CalculCornieres.BoiteTransformee(_boitePiece, Transformation());
            }
        }

        /// <summary>Placement d'une cornière (calcul dans CalculCornieres.Transformation, testé sans SolidWorks).</summary>
        private class PoseCorniere
        {
            private readonly CorniereCalculee _corniere;
            private readonly double[] _boitePiece;
            private readonly double _decalageY;

            public PoseCorniere(CorniereCalculee c, PieceCorniere piece, double decalageY)
            {
                _corniere = c;
                _boitePiece = piece.Boite;
                _decalageY = decalageY;
                Fichier = piece.Fichier;
            }

            public string Fichier { get; private set; }

            public double[] Transformation(bool transposer)
            {
                return CalculCornieres.Transformation(_corniere, _boitePiece, _decalageY, transposer);
            }

            /// <summary>Boîte attendue dans l'assemblage, au format de GetBox.</summary>
            public double[] BoiteAttendue()
            {
                return CalculCornieres.BoiteTransformee(_boitePiece, Transformation(false));
            }
        }

        private static string Etape(string libelle, Stopwatch chrono)
        {
            return string.Format("  … {0} ({1} ms)", libelle, chrono.ElapsedMilliseconds);
        }

        /// <summary>Position visée pour un composant (m). YEstLeBas : Y désigne le dessous du composant, sinon son centre.</summary>
        private struct Cible
        {
            public readonly double X, Y, Z;
            public readonly bool YEstLeBas;
            public readonly int Groupe;

            public Cible(double x, double y, double z, bool yEstLeBas, int groupe)
            {
                X = x; Y = y; Z = z; YEstLeBas = yEstLeBas; Groupe = groupe;
            }
        }
    }
}
