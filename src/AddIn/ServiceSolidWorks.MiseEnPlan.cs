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
    /// Mise en plan de préparation d'une palette pleine : l'assemblage est créé et enregistré, puis la mise en plan.
    /// Toute la mise en page vient de MiseEnPage (Core) : vues placées et mises à l'échelle, puis cotes, tableaux,
    /// plan des couches, étapes, cadre et cartouche dessinés en esquisse de feuille et en notes.
    /// </summary>
    public partial class ServiceSolidWorks
    {
        public bool CreerMiseEnPlan(ModeleMeuble modele, PaletteSpec palette, DossierPreparation dossier,
            CornieresSpec reglages, FilmageSpec filmage, CerclageSpec cerclage, MiseEnPlanSpec spec, out string message)
        {
            message = null;
            Stopwatch chrono = Stopwatch.StartNew();
            Journal.Ecrire(string.Format("Mise en plan : « {0} », {1} meuble(s), format {2}, contenu {3}{4}{5}{6}{7}",
                modele.Nom, dossier.NombreMeubles, spec.Format, spec.VuesEnsemble ? "V" : "-", spec.VueEclatee ? "X" : "-", spec.PlanCouches ? "C" : "-",
                spec.Etapes ? "E" : "-", spec.Nomenclature ? "N" : "-"));

            string gabarit = _app.GetUserPreferenceStringValue((int)swUserPreferenceStringValue_e.swDefaultTemplateDrawing);
            if (string.IsNullOrEmpty(gabarit) || !File.Exists(gabarit))
            {
                message = Langue.T("Aucun modèle de mise en plan par défaut n'est défini (Outils > Options > Options du système > Modèles par défaut).");
                return false;
            }
            if (spec.FondImporte && !File.Exists(spec.FondDePlan.Trim()))
            {
                message = string.Format(Langue.T("Le fond de plan « {0} » est introuvable. Choisissez-le de nouveau dans l'onglet Mise en plan, ou videz le champ ")
                    + Langue.T("pour utiliser le cadre et le cartouche de l'add-in."), spec.FondDePlan.Trim());
                return false;
            }
            string dossierPlans = string.IsNullOrWhiteSpace(spec.Dossier) ? ColisagePanel.DossierMiseEnPlanParDefaut : spec.Dossier.Trim();
            string erreurDossier = null;
            try
            {
                Directory.CreateDirectory(dossierPlans);
            }
            catch (IOException ex) { erreurDossier = ex.Message; }
            catch (UnauthorizedAccessException ex) { erreurDossier = ex.Message; }
            catch (ArgumentException ex) { erreurDossier = ex.Message; }
            catch (NotSupportedException ex) { erreurDossier = ex.Message; }
            if (erreurDossier != null)
            {
                message = string.Format(Langue.T("Impossible d'utiliser le dossier « {0} » : {1}"), dossierPlans, erreurDossier);
                return false;
            }

            bool avecEclate = spec.VueEclatee && dossier.Eclate != null;
            string nom = NomLibre(dossierPlans, string.Format(CultureInfo.InvariantCulture, "Palette {0} {1} meubles", NomDeFichier(modele.Nom), dossier.NombreMeubles));
            string cheminAssemblage = Path.Combine(dossierPlans, nom + ".SLDASM");
            string cheminEclate = avecEclate ? Path.Combine(dossierPlans, nom + SuffixeEclate + ".SLDASM") : null;
            string cheminDessin = Path.Combine(dossierPlans, nom + ".SLDDRW");

            // 1. L'assemblage de la palette pleine, enregistré : la mise en plan en a besoin.
            PalettePleine c = dossier.Contenu;
            ModelDoc2 assemblage;
            string messageAssemblage;
            if (!Assembler(modele, palette, c.Positions, c.Cornieres, reglages, c.Film, filmage, c.Cercles, cerclage, dossier.Etiquettes, cheminAssemblage, true,
                    out assemblage, out messageAssemblage))
            {
                message = messageAssemblage;
                return false;
            }

            // 2. L'assemblage éclaté : les mêmes pièces, écartées dans l'ordre de montage (couches, cornières, film, cercles).
            if (avecEclate)
            {
                PalettePleine e = dossier.Eclate;
                ModelDoc2 eclate;
                if (!Assembler(modele, palette, e.Positions, e.Cornieres, reglages, e.Film, filmage, e.Cercles, cerclage, null, cheminEclate, false,
                        out eclate, out messageAssemblage))
                {
                    message = Langue.T("L'assemblage de la palette pleine est enregistré sous « ") + cheminAssemblage + Langue.T(" », mais pas celui de la vue éclatée :\n")
                        + messageAssemblage + Langue.T("\n\nDécochez « Vue éclatée avec repères » pour faire la mise en plan sans elle.");
                    return false;
                }
            }

            // 3. La mise en plan.
            bool commandeSignalee = false;
            try
            {
                _app.CommandInProgress = true;
                commandeSignalee = true;
                List<string> remarques = new List<string>();
                List<FeuillePlan> feuilles;
                MiseEnPlanSpec specVues = spec;
                if (cheminEclate == null)
                {
                    specVues = spec.Copier();
                    specVues.VueEclatee = false;
                }
                if (!Dessiner(gabarit, cheminAssemblage, cheminEclate, cheminDessin, specVues, (w, h) => MiseEnPage.Feuilles(dossier, specVues, w, h),
                        doc => Proprietes(doc, dossier, specVues), chrono, remarques, out feuilles, out message))
                    return false;
                message = string.Format(Langue.T("Mise en plan créée en {0:0.0} s : {1} feuille(s) ({2}).\n\nMise en plan : « {3} »\nAssemblage : « {4} »{5}{6}"),
                    chrono.Elapsed.TotalSeconds, feuilles.Count, string.Join(", ", feuilles.Select(f => f.Nom)), cheminDessin, cheminAssemblage,
                    cheminEclate != null ? Langue.T("\nAssemblage éclaté : « ") + cheminEclate + Langue.T(" »") : "",
                    remarques.Count > 0 ? Langue.T("\n\nÀ vérifier :\n– ") + string.Join("\n– ", remarques) : "");
                return true;
            }
            catch (COMException ex)
            {
                Journal.Erreur("mise en plan", ex);
                message = Langue.T("SolidWorks a refusé une opération pendant la création de la mise en plan : ") + ex.Message
                    + Langue.T("\nL'assemblage est enregistré sous « ") + cheminAssemblage + Langue.T(" ».\nDétails : ") + Journal.Chemin;
                return false;
            }
            finally
            {
                if (commandeSignalee)
                    _app.CommandInProgress = false;
            }
        }

        private const string SuffixeEclate = " éclaté";

        /// <param name="cheminEclate">Assemblage éclaté des vues marquées « Eclatee », ou null.</param>
        /// <param name="mettreEnPage">Feuilles pour une feuille de largeur × hauteur (mm).</param>
        /// <param name="remplirProprietes">Propriétés du document (titre, dessinateur…).</param>
        private bool Dessiner(string gabarit, string cheminAssemblage, string cheminEclate, string cheminDessin, MiseEnPlanSpec spec,
            Func<double, double, List<FeuillePlan>> mettreEnPage, Action<ModelDoc2> remplirProprietes,
            Stopwatch chrono, List<string> remarques, out List<FeuillePlan> feuilles, out string message)
        {
            feuilles = null;
            message = null;
            _vuesDuModele.Clear();
            bool cadreAddIn = spec.CadreAddIn;
            string fond = spec.FondImporte ? spec.FondDePlan.Trim() : null;
            bool a4 = spec.Format == FormatFeuille.A4Paysage;
            int papier = a4 ? (int)swDwgPaperSizes_e.swDwgPaperA4size : (int)swDwgPaperSizes_e.swDwgPaperA3size;
            double largeur = a4 ? 0.297 : 0.420, hauteur = a4 ? 0.210 : 0.297;

            ModelDoc2 doc = _app.NewDocument(gabarit, papier, largeur, hauteur) as ModelDoc2;
            DrawingDoc dessin = doc as DrawingDoc;
            if (dessin == null)
            {
                message = Langue.T("SolidWorks n'a pas pu créer la mise en plan (modèle « ") + gabarit + Langue.T(" »).");
                return false;
            }
            Sheet premiere = (Sheet)dessin.GetCurrentSheet();
            string fondModele = premiere.GetTemplateName() ?? "";
            double lm = 0, hm = 0;
            int papierModele = premiere.GetSize(ref lm, ref hm);
            double[] proprietes = premiere.GetProperties2() as double[];
            bool premierDiedre = proprietes == null || proprietes.Length < 5 || proprietes[4] != 0;
            Journal.Ecrire(string.Format(CultureInfo.InvariantCulture, "Mise en plan : modèle {0}, feuille {1:0} × {2:0} mm, fond « {3} »",
                gabarit, lm * 1000, hm * 1000, fondModele));

            if (cadreAddIn)
            {
                // Feuille A3 ou A4 sans fond de plan : le cadre et le cartouche sont ceux de l'add-in.
                if (!dessin.SetupSheet5(premiere.GetName(), papier, (int)swDwgTemplates_e.swDwgTemplateNone, 1, 1, true, "", largeur, hauteur, "Default", true))
                    Journal.Ecrire("SetupSheet5 refusé : la feuille garde son format.");
                MasquerFond(premiere);
            }
            else if (fond != null)
            {
                // Fond de plan importé, à la taille A3 ou A4 choisie : son cadre et son cartouche remplacent ceux de l'add-in.
                if (!dessin.SetupSheet5(premiere.GetName(), papier, (int)swDwgTemplates_e.swDwgTemplateCustom, 1, 1, true, fond, largeur, hauteur, "Default", true))
                {
                    _app.CloseDoc(doc.GetTitle());
                    message = string.Format(Langue.T("SolidWorks a refusé le fond de plan « {0} ». Vérifiez qu'il s'ouvre dans SolidWorks ")
                        + Langue.T("(Propriétés de la feuille > Format de feuille personnalisé), ou videz le champ « Fond de plan »."), fond);
                    Journal.Ecrire(message);
                    return false;
                }
                AfficherFond(premiere);
                string charge = premiere.GetTemplateName() ?? "";
                Journal.Ecrire("Fond de plan importé : « " + fond + " », feuille : « " + charge + " »");
                if (!string.Equals(Path.GetFileName(charge), Path.GetFileName(fond), StringComparison.OrdinalIgnoreCase))
                    remarques.Add(Langue.T("la feuille n'indique pas le fond de plan importé (« ") + charge + Langue.T(" ») : vérifiez son format dans ses propriétés"));
            }
            // Taille réelle, une fois le format appliqué (un fond de plan peut imposer la sienne) : toute la mise en page en dépend.
            doc.EditRebuild3();
            premiere = (Sheet)dessin.GetCurrentSheet();
            double w = 0, h = 0;
            premiere.GetSize(ref w, ref h);
            if (w <= 0 || h <= 0)
            {
                w = largeur;
                h = hauteur;
            }
            Journal.Ecrire(string.Format(CultureInfo.InvariantCulture, "Feuille mise en page : {0:0} × {1:0} mm", w * 1000, h * 1000));
            if (fond != null && (Math.Abs(w - largeur) > 0.001 || Math.Abs(h - hauteur) > 0.001))
                remarques.Add(string.Format(CultureInfo.InvariantCulture, Langue.T("le fond de plan donne une feuille de {0:0} × {1:0} mm (et non {2:0} × {3:0} mm) : la mise en page suit cette taille"),
                    w * 1000, h * 1000, largeur * 1000, hauteur * 1000));
            else if (cadreAddIn && (Math.Abs(w - largeur) > 0.001 || Math.Abs(h - hauteur) > 0.001))
                remarques.Add(string.Format(CultureInfo.InvariantCulture, Langue.T("la feuille mesure {0:0} × {1:0} mm au lieu de {2:0} × {3:0} mm"), w * 1000, h * 1000, largeur * 1000, hauteur * 1000));

            feuilles = mettreEnPage(w * 1000, h * 1000);
            if (feuilles.Count == 0)
            {
                message = Langue.T("Rien à mettre en plan : cochez au moins un contenu.");
                return false;
            }

            for (int i = 0; i < feuilles.Count; i++)
            {
                FeuillePlan f = feuilles[i];
                if (i == 0)
                {
                    premiere.SetName(f.Nom);
                }
                else
                {
                    bool ajoutee = cadreAddIn
                        ? dessin.NewSheet3(f.Nom, papier, (int)swDwgTemplates_e.swDwgTemplateNone, 1, 1, true, "", w, h, "Default")
                        : fond != null
                        ? dessin.NewSheet3(f.Nom, papier, (int)swDwgTemplates_e.swDwgTemplateCustom, 1, 1, true, fond, w, h, "Default")
                        : dessin.NewSheet3(f.Nom, papierModele, fondModele.Length > 0 ? (int)swDwgTemplates_e.swDwgTemplateCustom : (int)swDwgTemplates_e.swDwgTemplateNone,
                            1, 1, premierDiedre, fondModele, lm, hm, "Default");
                    if (!ajoutee || !dessin.ActivateSheet(f.Nom))
                    {
                        remarques.Add(string.Format(Langue.T("SolidWorks a refusé d'ajouter la feuille « {0} » : la mise en plan s'arrête à la feuille {1}"), f.Nom, i));
                        feuilles = feuilles.Take(i).ToList();
                        break;
                    }
                    if (cadreAddIn)
                        MasquerFond((Sheet)dessin.GetCurrentSheet());
                    else if (fond != null)
                        AfficherFond((Sheet)dessin.GetCurrentSheet());
                }
                RemplirFeuille(doc, dessin, f, cheminAssemblage, cheminEclate, remarques);
                Journal.Ecrire(Etape(string.Format("feuille « {0} » : {1} vue(s), {2} trait(s), {3} texte(s)", f.Nom, f.Vues.Count,
                    f.Dessin.Traits.Count + f.Dessin.TraitsEpais.Count + f.Cadre.Traits.Count + f.Cadre.TraitsEpais.Count,
                    f.TousLesTextes.Count() + f.Cadre.Textes.Count), chrono));
            }

            remplirProprietes(doc);
            dessin.ActivateSheet(feuilles[0].Nom);
            // Chaque feuille a été reconstruite en la remplissant : on ne reconstruit que ce qui a changé depuis.
            doc.EditRebuild3();
            Journal.Ecrire(Etape("reconstruction de la mise en plan", chrono));
            int erreurs = 0, avertissements = 0;
            if (!doc.Extension.SaveAs(cheminDessin, (int)swSaveAsVersion_e.swSaveAsCurrentVersion, (int)swSaveAsOptions_e.swSaveAsOptions_Silent,
                    null, ref erreurs, ref avertissements))
            {
                message = string.Format(Langue.T("La mise en plan est créée (fenêtre ouverte) mais SolidWorks a refusé de l'enregistrer sous « {0} » (code d'erreur {1})."),
                    cheminDessin, erreurs);
                Journal.Ecrire(message);
                return false;
            }
            doc.ViewZoomtofit2();
            doc.GraphicsRedraw2();
            Journal.Ecrire(Etape("mise en plan enregistrée : " + cheminDessin, chrono));
            return true;
        }

        private static void AfficherFond(Sheet feuille)
        {
            try
            {
                feuille.SheetFormatVisible = true;
            }
            catch (COMException ex)
            {
                Journal.Erreur("affichage du fond de plan", ex);
            }
        }

        private static void MasquerFond(Sheet feuille)
        {
            try
            {
                feuille.SheetFormatVisible = false;
            }
            catch (COMException ex)
            {
                Journal.Erreur("masquage du fond de plan", ex);
            }
        }

        /// <summary>Vues, puis esquisse de feuille (traits, cercles) et notes.</summary>
        private void RemplirFeuille(ModelDoc2 doc, DrawingDoc dessin, FeuillePlan f, string cheminAssemblage, string cheminEclate, List<string> remarques)
        {
            // La feuille à jour (taille et fond appliqués) avant d'y placer quoi que ce soit.
            Stopwatch chrono = Stopwatch.StartNew();
            Sheet active = dessin.GetCurrentSheet() as Sheet;
            if (active == null || active.GetName() != f.Nom)
                dessin.ActivateSheet(f.Nom);
            dessin.EditSheet();
            doc.EditRebuild3();

            MathUtility math = (MathUtility)_app.GetMathUtility();
            foreach (VuePlan v in f.Vues)
            {
                string chemin = v.Eclatee ? cheminEclate : cheminAssemblage;
                PlacerVue(doc, dessin, v, chemin, NomsDeVue(chemin, v.Vue), math, remarques);
            }

            // SolidWorks règle l'échelle de la feuille à la pose de la première vue. On lui donne celle des vues de la feuille
            // (le cartouche l'affiche), puis on la lit : l'esquisse de la feuille est tracée à cette échelle.
            Sheet feuille = (Sheet)dessin.GetCurrentSheet();
            int echelle = f.Vues.Count > 0 ? f.Vues[0].Echelle : 1;
            double facteur = 1;
            try
            {
                if (!feuille.SetScale(1, echelle, false, false))
                    Journal.Ecrire("Échelle de la feuille refusée : 1:" + echelle);
                double[] p = feuille.GetProperties2() as double[];
                if (p != null && p.Length >= 4 && p[2] > 0 && p[3] > 0)
                    facteur = p[3] / p[2];
            }
            catch (COMException ex)
            {
                Journal.Erreur("échelle de la feuille", ex);
            }
            Journal.Ecrire(string.Format(CultureInfo.InvariantCulture, "Feuille « {0} » : échelle 1:{1:0.###} (voulue 1:{2}) ; feuille prête et vues placées en {3} ms",
                f.Nom, facteur, echelle, chrono.ElapsedMilliseconds));
            chrono.Restart();

            dessin.EditSheet();
            dessin.ActivateView(feuille.GetName());
            doc.ClearSelection2(true);
            Figer(doc, true);
            try
            {
                SketchManager esquisse = doc.SketchManager;
                esquisse.AddToDB = true;
                esquisse.DisplayWhenAdded = false;
                try
                {
                    List<DessinPlan> dessins = new List<DessinPlan> { f.Cadre, f.Dessin };
                    dessins.AddRange(f.Vues.Select(v => v.Habillage));
                    // Traits alignés réunis, doublons ôtés : autant d'appels à SolidWorks en moins, même dessin.
                    int otes = dessins.Sum(d => d.Simplifier());
                    if (otes > 0)
                        Journal.Ecrire(string.Format("Feuille « {0} » : {1} trait(s) réunis ou en double ôtés", f.Nom, otes));
                    double k = facteur / 1000;
                    foreach (DessinPlan d in dessins)
                    {
                        foreach (double[] t in d.Traits)
                            Trait(esquisse, t, k, (int)swLineWeights_e.swLW_THIN);
                        foreach (double[] t in d.TraitsEpais)
                            Trait(esquisse, t, k, (int)swLineWeights_e.swLW_THICK);
                        foreach (double[] c in d.Cercles)
                            esquisse.CreateCircleByRadius(c[0] * k, c[1] * k, 0, c[2] * k);
                    }
                }
                finally
                {
                    esquisse.AddToDB = false;
                    esquisse.DisplayWhenAdded = true;
                }
                long msTraits = chrono.ElapsedMilliseconds;
                chrono.Restart();

                List<KeyValuePair<Note, TextePlan>> notes = new List<KeyValuePair<Note, TextePlan>>();
                foreach (TextePlan t in f.Cadre.Textes.Concat(f.TousLesTextes))
                {
                    Note n = Noter(doc, t);
                    if (n != null)
                        notes.Add(new KeyValuePair<Note, TextePlan>(n, t));
                }
                doc.GraphicsRedraw2();
                int recalees = 0, ignorees = 0;
                foreach (KeyValuePair<Note, TextePlan> n in notes)
                {
                    int r = Ajuster(n.Key, n.Value);
                    if (r > 0)
                        recalees++;
                    else if (r < 0)
                        ignorees++;
                }
                Journal.Ecrire(string.Format("Notes : {0} créée(s) sur {1}, {2} recalée(s) d'après leur encombrement réel, {3} écart(s) invraisemblable(s) ignoré(s) ; traits {4} ms, notes {5} ms",
                    notes.Count, f.Cadre.Textes.Count + f.TousLesTextes.Count(), recalees, ignorees, msTraits, chrono.ElapsedMilliseconds));
                if (ignorees > notes.Count / 2)
                    remarques.Add(string.Format(Langue.T("feuille « {0} » : SolidWorks a donné un encombrement inattendu pour {1} note(s) ; elles sont laissées à leur place prévue"), f.Nom, ignorees));
            }
            finally
            {
                Figer(doc, false);
                doc.ClearSelection2(true);
            }
        }

        /// <param name="k">mm de la feuille → unités de l'esquisse de la feuille (m, à l'échelle de la feuille).</param>
        private static void Trait(SketchManager esquisse, double[] t, double k, int epaisseur)
        {
            SketchSegment s = esquisse.CreateLine(t[0] * k, t[1] * k, 0, t[2] * k, t[3] * k, 0);
            if (s != null)
                s.Width = epaisseur;
        }

        private static string NomVue(VueStandard v)
        {
            switch (v)
            {
                case VueStandard.Face: return "*Front";
                case VueStandard.Dessus: return "*Top";
                case VueStandard.Gauche: return "*Left";
                default: return "*Isometric";
            }
        }

        /// <summary>Noms possibles d'une vue standard selon la langue de SolidWorks (anglais, français, allemand, espagnol, italien).</summary>
        private static string[] NomsConnus(VueStandard v)
        {
            switch (v)
            {
                case VueStandard.Face: return new[] { "*Front", "*Face", "*Vorne", "*Frontal", "*Anteriore" };
                case VueStandard.Dessus: return new[] { "*Top", "*Dessus", "*Oben", "*Superior", "*Superiore" };
                case VueStandard.Gauche: return new[] { "*Left", "*Gauche", "*Links", "*Izquierda", "*Sinistra" };
                default: return new[] { "*Isometric", "*Isométrique", "*Isometrisch", "*Isométrica", "*Isometrica" };
            }
        }

        /// <summary>Rang de la vue standard dans la liste des vues du modèle (avant, arrière, gauche, droite, dessus, dessous, isométrique).</summary>
        private static int Rang(VueStandard v)
        {
            switch (v)
            {
                case VueStandard.Face: return 0;
                case VueStandard.Gauche: return 2;
                case VueStandard.Dessus: return 4;
                default: return 6;
            }
        }

        /// <summary>
        /// Noms à essayer pour une vue standard, dans l'ordre : ceux du modèle (dans la langue de SolidWorks) qui correspondent à un nom connu,
        /// celui de même rang parmi ses vues standard, puis les noms connus. Les noms des vues standard changent avec la langue de SolidWorks.
        /// </summary>
        /// <summary>Noms des vues de chaque modèle déjà lus pendant cette mise en plan (lus une seule fois par modèle).</summary>
        private readonly Dictionary<string, string[]> _vuesDuModele = new Dictionary<string, string[]>(StringComparer.OrdinalIgnoreCase);

        private List<string> NomsDeVue(string chemin, VueStandard v)
        {
            List<string> essais = new List<string>();
            string[] connus = NomsConnus(v);
            try
            {
                string[] noms;
                if (!_vuesDuModele.TryGetValue(chemin ?? "", out noms))
                {
                    ModelDoc2 modele = _app.GetOpenDocumentByName(chemin) as ModelDoc2;
                    object[] brut = modele == null ? null : modele.GetModelViewNames() as object[];
                    noms = brut == null ? new string[0] : brut.Select(o => o as string).Where(s => !string.IsNullOrEmpty(s)).ToArray();
                    if (noms.Length > 0)
                    {
                        _vuesDuModele[chemin ?? ""] = noms;
                        Journal.Ecrire("Vues du modèle : " + string.Join(", ", noms.Take(12)));
                    }
                }
                essais.AddRange(noms.Where(n => connus.Any(c => string.Equals(c, n, StringComparison.OrdinalIgnoreCase))));
                string[] standard = noms.Where(n => n.StartsWith("*")).ToArray();
                if (standard.Length > Rang(v))
                    essais.Add(standard[Rang(v)]);
            }
            catch (COMException ex)
            {
                Journal.Erreur("lecture des vues du modèle", ex);
            }
            essais.AddRange(connus);
            return essais.Distinct().ToList();
        }

        private static string Libelle(VuePlan v)
        {
            switch (v.Vue)
            {
                case VueStandard.Face: return Langue.T("de face");
                case VueStandard.Dessus: return Langue.T("de dessus");
                case VueStandard.Gauche: return Langue.T("de gauche");
                default: return v.Eclatee ? Langue.T("éclatée") : "3D";
            }
        }

        /// <summary>Vue du modèle, à l'échelle prévue, ombrée avec arêtes (le film transparent laisse voir les meubles), centrée où prévu.</summary>
        private static void PlacerVue(ModelDoc2 doc, DrawingDoc dessin, VuePlan v, string cheminAssemblage, List<string> noms, MathUtility math, List<string> remarques)
        {
            View vue = null;
            foreach (string nom in noms)
            {
                vue = dessin.CreateDrawViewFromModelView3(cheminAssemblage, nom, v.X / 1000, v.Y / 1000, 0);
                if (vue != null)
                {
                    Journal.Ecrire("Vue créée : " + nom);
                    break;
                }
            }
            if (vue == null)
            {
                remarques.Add(Langue.T("la vue ") + Libelle(v) + Langue.T(" n'a pas pu être créée"));
                Journal.Ecrire("Vue refusée : " + string.Join(", ", noms) + " ; modèle « " + cheminAssemblage + " »");
                return;
            }
            try
            {
                vue.UseSheetScale = 0;
                vue.ScaleRatio = new double[] { 1, v.Echelle };
                vue.SetDisplayMode3(false, (int)swDisplayMode_e.swSHADED_EDGES, false, true);
                doc.EditRebuild3();

                // Le centre du contour réel de la vue sur le centre prévu : les cotes dessinées autour tombent juste.
                double[] contour = vue.GetOutline() as double[];
                double[] position = vue.Position as double[];
                if (contour != null && contour.Length >= 4 && position != null && position.Length >= 2)
                {
                    double cx = (contour[0] + contour[2]) / 2, cy = (contour[1] + contour[3]) / 2;
                    vue.Position = new double[] { position[0] + v.X / 1000 - cx, position[1] + v.Y / 1000 - cy };
                    double lr = (contour[2] - contour[0]) * 1000, hr = (contour[3] - contour[1]) * 1000;
                    Journal.Ecrire(string.Format(CultureInfo.InvariantCulture, "Vue {0}{6} 1:{1} : {2:0.0} × {3:0.0} mm (prévu {4:0.0} × {5:0.0})",
                        NomVue(v.Vue), v.Echelle, lr, hr, v.Largeur, v.Hauteur, v.Eclatee ? " éclatée" : ""));
                    if (v.Vue != VueStandard.Isometrique && (Math.Abs(lr - v.Largeur) > 3 || Math.Abs(hr - v.Hauteur) > 3))
                        remarques.Add(string.Format(CultureInfo.InvariantCulture,
                            Langue.T("la vue {0} mesure {1:0} × {2:0} mm sur la feuille au lieu de {3:0} × {4:0} mm : la palette du fichier n'a sans doute pas les dimensions de l'onglet Palette, les cotes donnent les dimensions calculées"),
                            Libelle(v), lr, hr, v.Largeur, v.Hauteur));
                }
                if (v.Eclatee && v.HorsTout != null && math != null && !RecentrerSurModele(vue, v, math))
                    remarques.Add(Langue.T("la vue éclatée est centrée sur son contour : ses repères peuvent tomber un peu à côté de leurs pièces"));
            }
            catch (COMException ex)
            {
                Journal.Erreur("réglage de la vue " + NomVue(v.Vue), ex);
                remarques.Add(Langue.T("la vue ") + Libelle(v) + Langue.T(" n'a pas pu être mise à l'échelle 1:") + v.Echelle);
            }
        }

        /// <summary>
        /// Place la vue pour que le centre de l'encombrement du modèle tombe au centre prévu (transformation modèle → feuille de la vue) :
        /// les repères, calculés sur ce centre, visent alors leurs pièces même si le contour réel n'est pas celui des boîtes.
        /// Faux si la transformation est illisible ou donne un écart invraisemblable (la vue reste centrée sur son contour).
        /// </summary>
        private static bool RecentrerSurModele(View vue, VuePlan v, MathUtility math)
        {
            try
            {
                double[] h = v.HorsTout;
                MathTransform t = vue.ModelToViewTransform;
                MathPoint p = math.CreatePoint(new[] { (h[0] + h[1]) / 2000, (h[2] + h[3]) / 2000, (h[4] + h[5]) / 2000 }) as MathPoint;
                MathPoint q = t == null || p == null ? null : p.MultiplyTransform(t) as MathPoint;
                double[] c = q == null ? null : q.ArrayData as double[];
                double[] position = vue.Position as double[];
                if (c == null || c.Length < 2 || position == null || position.Length < 2)
                    return false;
                double dx = v.X / 1000 - c[0], dy = v.Y / 1000 - c[1];
                Journal.Ecrire(string.Format(CultureInfo.InvariantCulture, "Vue éclatée : centre du modèle à {0:0.0} ; {1:0.0} mm du centre prévu", dx * 1000, dy * 1000));
                if (Math.Abs(dx) * 1000 > 0.15 * v.Largeur || Math.Abs(dy) * 1000 > 0.15 * v.Hauteur)
                    return false;
                vue.Position = new double[] { position[0] + dx, position[1] + dy };
                return true;
            }
            catch (COMException ex)
            {
                Journal.Erreur("centrage de la vue éclatée", ex);
                return false;
            }
        }

        /// <summary>Note au texte, à la hauteur et à la graisse voulus ; placée d'après une estimation de sa taille, ajustée ensuite.</summary>
        private static Note Noter(ModelDoc2 doc, TextePlan t)
        {
            Note n = doc.InsertNote(t.Texte) as Note;
            if (n == null)
                return null;
            Annotation a = n.GetAnnotation() as Annotation;
            if (a == null)
                return n;
            TextFormat format = a.GetTextFormat(0) as TextFormat;
            if (format != null)
            {
                format.TypeFaceName = "Arial";
                format.CharHeight = t.Hauteur / 1000;
                format.Bold = t.Gras;
                format.Italic = false;
                a.SetTextFormat(0, false, format);
            }
            n.SetTextJustification(t.Alignement == Alignement.Centre ? (int)swTextJustification_e.swTextJustificationCenter
                : (int)swTextJustification_e.swTextJustificationLeft);
            if (t.Angle != 0)
                n.Angle = t.Angle;
            // Position d'une note = coin haut gauche de son texte (avant rotation).
            double[] e = t.Emprise();
            bool vertical = Math.Abs(Math.Sin(t.Angle)) > 0.5;
            a.SetPosition2(e[0] / 1000, (vertical ? e[1] : e[3]) / 1000, 0);
            return n;
        }

        /// <summary>Recale la note d'après son encombrement réel (police réelle) ; vrai si elle a bougé.</summary>
        /// <summary>
        /// Recale la note d'après son encombrement réel (police réelle) : 1 si elle a bougé, 0 sinon, −1 si l'encombrement donné par
        /// SolidWorks est invraisemblable (taille ou écart sans rapport avec le texte) : la note reste alors à sa place prévue.
        /// </summary>
        private static int Ajuster(Note n, TextePlan t)
        {
            try
            {
                double[] e = n.GetExtent() as double[];
                Annotation a = n.GetAnnotation() as Annotation;
                double[] p = a == null ? null : a.GetPosition() as double[];
                if (e == null || e.Length < 6 || p == null || p.Length < 2 || e[3] - e[0] <= 0 || e[4] - e[1] <= 0)
                    return 0;
                bool vertical = Math.Abs(Math.Sin(t.Angle)) > 0.5;
                double longueur = (vertical ? e[4] - e[1] : e[3] - e[0]) * 1000, epaisseur = (vertical ? e[3] - e[0] : e[4] - e[1]) * 1000;
                double x = t.Alignement == Alignement.Centre || vertical ? (e[0] + e[3]) / 2 : e[0];
                double dx = t.X / 1000 - x, dy = t.Y / 1000 - (e[1] + e[4]) / 2;
                double ecartPermis = (vertical ? t.Hauteur * 1.5 + 3 : t.Largeur * 0.5 + 4) / 1000, ecartPermisY = (vertical ? t.Largeur * 0.5 + 4 : t.Hauteur * 1.5 + 3) / 1000;
                if (longueur > t.Largeur * 3 + 10 || longueur < t.Largeur * 0.25 || epaisseur > t.Hauteur * 4 + 3
                    || Math.Abs(dx) > ecartPermis || Math.Abs(dy) > ecartPermisY)
                {
                    Journal.Ecrire(string.Format(CultureInfo.InvariantCulture,
                        "Note « {0} » : encombrement {1:0.0} × {2:0.0} mm, écart {3:0.0} ; {4:0.0} mm : ignoré", t.Texte.Length > 30 ? t.Texte.Substring(0, 30) + "…" : t.Texte,
                        (e[3] - e[0]) * 1000, (e[4] - e[1]) * 1000, dx * 1000, dy * 1000));
                    return -1;
                }
                if (Math.Abs(dx) < 0.0002 && Math.Abs(dy) < 0.0002)
                    return 0;
                a.SetPosition2(p[0] + dx, p[1] + dy, 0);
                return 1;
            }
            catch (COMException ex)
            {
                Journal.Erreur("recalage d'une note", ex);
                return 0;
            }
        }
        /// <summary>Titre et dessinateur dans les propriétés : un fond de plan de SolidWorks les reprend dans son cartouche.</summary>
        private static void Proprietes(ModelDoc2 doc, DossierPreparation dossier, MiseEnPlanSpec spec)
        {
            try
            {
                doc.set_SummaryInfo((int)swSummInfoField_e.swSumInfoTitle, dossier.Titre);
                doc.set_SummaryInfo((int)swSummInfoField_e.swSumInfoSubject, "Préparation de palette");
                CustomPropertyManager proprietes = doc.Extension.CustomPropertyManager[""];
                Dictionary<string, string> valeurs = new Dictionary<string, string>
                {
                    { "Titre", dossier.Titre },
                    { "Description", dossier.Titre },
                    { "Modèle", dossier.Modele.Nom },
                    { "Palette", dossier.Palette.Nom },
                    { "Nombre de meubles", dossier.NombreMeubles.ToString(CultureInfo.InvariantCulture) },
                    { "Créé avec", Auteur.Signature },
                    { "Copyright", Auteur.DroitsReserves }
                };
                if (!string.IsNullOrWhiteSpace(spec.DessinePar))
                {
                    valeurs["DessinePar"] = spec.DessinePar.Trim();
                    valeurs["DrawnBy"] = spec.DessinePar.Trim();
                    doc.set_SummaryInfo((int)swSummInfoField_e.swSumInfoAuthor, spec.DessinePar.Trim());
                }
                foreach (KeyValuePair<string, string> v in valeurs)
                    proprietes.Add3(v.Key, (int)swCustomInfoType_e.swCustomInfoText, v.Value, (int)swCustomPropertyAddOption_e.swCustomPropertyReplaceValue);
            }
            catch (COMException ex)
            {
                Journal.Erreur("propriétés de la mise en plan", ex);
            }
        }

        /// <summary>
        /// Nom de base libre : ni « nom.SLDASM », ni « nom éclaté.SLDASM », ni « nom.SLDDRW » n'existe ni n'est ouvert
        /// (sinon « nom (2) », « nom (3) »…) : rien n'est écrasé.
        /// </summary>
        private string NomLibre(string dossier, string nom)
        {
            string essai = nom;
            for (int k = 2; k < 1000; k++)
            {
                string[] fichiers = { essai + ".SLDASM", essai + SuffixeEclate + ".SLDASM", essai + ".SLDDRW" };
                if (fichiers.All(f => !File.Exists(Path.Combine(dossier, f)) && _app.GetOpenDocumentByName(f) == null))
                    return essai;
                essai = string.Format(CultureInfo.InvariantCulture, "{0} ({1})", nom, k);
            }
            return nom + " " + DateTime.Now.ToString("yyyyMMdd-HHmmss", CultureInfo.InvariantCulture);
        }

        private static string NomDeFichier(string nom)
        {
            char[] interdits = Path.GetInvalidFileNameChars();
            string propre = new string((nom ?? "").Select(ch => interdits.Contains(ch) ? '_' : ch).ToArray()).Trim();
            return propre.Length == 0 ? "meuble" : propre;
        }
    }
}
