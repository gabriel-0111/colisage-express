using System;
using System.Collections.Generic;
using System.Linq;

namespace CalageMeubles.Core
{
    /// <summary>Contenu choisi pour l'export Excel (fenêtre Export des deux menus).</summary>
    public class ExportSpec
    {
        public ExportSpec()
        {
            Saisies = true;
            Resultats = true;
            Positions = true;
            Protections = true;
            Nomenclature = true;
            Etapes = true;
        }

        /// <summary>Données saisies : palette et modèles, ou panneaux et réglages du kit.</summary>
        public bool Saisies { get; set; }
        /// <summary>Résultats : par modèle et par palette, ou carton, poids et couches du kit.</summary>
        public bool Resultats { get; set; }
        /// <summary>Plan de pose : position de chaque meuble ou de chaque pièce du kit.</summary>
        public bool Positions { get; set; }
        /// <summary>Cornières, cerclage, film ; carton et cerclage du kit.</summary>
        public bool Protections { get; set; }
        public bool Nomenclature { get; set; }
        public bool Etapes { get; set; }

        public bool Actif
        {
            get { return Saisies || Resultats || Positions || Protections || Nomenclature || Etapes; }
        }
    }

    /// <summary>
    /// Export de toutes les données vers un classeur Excel : une feuille par sujet, longueurs en mm et masses en kg,
    /// nombres gardés en nombres. Colisage palette (Palette) et colisage carton (Kit).
    /// </summary>
    public static class ExportExcel
    {
        private static double Mm(double v)
        {
            return Math.Round(v, 1);
        }

        private static double Kg(double v)
        {
            return Math.Round(v, 3);
        }

        private static object Opt(int? v)
        {
            return v.HasValue ? (object)v.Value : null;
        }

        // ------------------------------------------------------------------ Colisage palette

        public static Classeur Palette(DonneesColisage d, ResultatColisage r, ExportSpec s, string titre, DateTime date)
        {
            s = s ?? new ExportSpec();
            Classeur c = new Classeur();
            PaletteSpec p = d.Palette ?? new PaletteSpec();
            bool calcule = r != null && r.Valide;

            FeuilleClasseur resume = c.Feuille(Langue.T("Résumé"));
            resume.Titre(string.IsNullOrWhiteSpace(titre) ? Langue.T("Colisage palette") : titre.Trim());
            resume.Valeur(Langue.T("Exporté le"), date.ToString("g", Langue.Culture));
            resume.Valeur(Langue.T("Créé avec"), Auteur.Signature);
            resume.Valeur(Langue.T("Modèles"), d.Modeles == null ? 0 : d.Modeles.Count);
            if (calcule)
                resume.Valeur(Langue.T("Palettes en tout"), r.NombreTotalPalettes);
            else
                resume.Valeur(Langue.T("Calcul"), r == null ? Langue.T("pas encore lancé") : string.Join(" ; ", r.Erreurs));

            if (s.Saisies)
            {
                resume.Vide().Entete(Langue.T("Palette"), Langue.T("Valeur"));
                resume.Valeur(Langue.T("Nom"), p.Nom);
                resume.Valeur(Langue.T("Longueur (mm)"), Mm(p.Longueur));
                resume.Valeur(Langue.T("Largeur (mm)"), Mm(p.Largeur));
                resume.Valeur(Langue.T("Hauteur de la palette (mm)"), Mm(p.HauteurPalette));
                resume.Valeur(Langue.T("Poids de la palette (kg)"), Kg(p.PoidsPalette));
                resume.Valeur(Langue.T("Hauteur maximale totale (mm)"), Mm(p.HauteurMaxTotale));
                resume.Valeur(Langue.T("Charge maximale (kg)"), Kg(p.ChargeMax));
                resume.Valeur(Langue.T("Débord maximal (mm)"), Mm(p.DebordMax));
                resume.Valeur(Langue.T("Hauteur maximale du centre de gravité (mm)"), Mm(p.HauteurMaxCdg));
                resume.Valeur(Langue.T("Excentration maximale du centre de gravité (mm)"), Mm(p.ExcentrationMaxCdg));
                resume.Valeur(Langue.T("Point de départ"), TexteResultats.NomDepart(p.Depart));
                resume.Valeur(Langue.T("Nombre maximum de meubles par palette"), Opt(d.MaximumGlobalParPalette));
                resume.Valeur(Langue.T("Cornières"), TexteResultats.TexteCornieres(d.Cornieres));

                FeuilleClasseur modeles = c.Feuille(Langue.T("Modèles"));
                modeles.Entete(Langue.T("Modèle"), Langue.T("Quantité"), Langue.T("Maximum par palette"), Langue.T("Longueur (mm)"), Langue.T("Largeur (mm)"),
                    Langue.T("Hauteur (mm)"), Langue.T("Poids (kg)"), Langue.T("Rotation"), Langue.T("Couchage"), Langue.T("Niveaux max"),
                    Langue.T("Hauteur du centre de gravité (mm)"), Langue.T("Fichier SolidWorks"));
                foreach (ModeleMeuble m in d.Modeles ?? new List<ModeleMeuble>())
                    modeles.Ligne(m.Nom, m.Quantite, Opt(m.MaximumParPalette), Mm(m.Longueur), Mm(m.Largeur), Mm(m.Hauteur), Kg(m.Poids),
                        m.RotationAutorisee, m.CouchageAutorise, Opt(m.NiveauxMax), m.HauteurCdg.HasValue ? (object)Mm(m.HauteurCdg.Value) : null, m.FichierSolidWorks);
            }
            if (!calcule)
                return c;

            if (s.Resultats)
            {
                FeuilleClasseur res = c.Feuille(Langue.T("Résultats"));
                res.Entete(Langue.T("Modèle"), Langue.T("Quantité"), Langue.T("Face de pose"), Langue.T("Par couche"), Langue.T("Couches"),
                    Langue.T("Capacité géométrique"), Langue.T("Capacité selon la charge"), Langue.T("Maximum demandé"), Langue.T("Maximum possible"),
                    Langue.T("Retenu par palette"), Langue.T("Contrainte limitante"), Langue.T("Palettes"), Langue.T("Remarques"));
                foreach (ResultatModele m in r.Modeles)
                    res.Ligne(m.Modele.Nom, m.Modele.Quantite, m.Erreur == null ? Orientations.Nom(m.Orientation) : null, m.ParCouche, m.Niveaux,
                        m.CapaciteGeometrique, Opt(m.CapaciteCharge), Opt(m.MaximumDemande), m.MaximumPossible, m.RetenuParPalette,
                        string.Join(", ", m.ContraintesLimitantes.Select(TexteResultats.NomContrainte)), m.NombrePalettes,
                        m.Erreur ?? string.Join(" ", m.Avertissements));

                FeuilleClasseur pal = c.Feuille(Langue.T("Palettes"));
                pal.Entete(Langue.T("N°"), Langue.T("Modèle"), Langue.T("Meubles"), Langue.T("Couches"), Langue.T("Hauteur totale (mm)"),
                    Langue.T("Poids total (kg)"), Langue.T("Hauteur du centre de gravité (mm)"), Langue.T("Excentration (mm)"), Langue.T("Centre de gravité conforme"));
                foreach (PaletteCalculee x in r.Modeles.SelectMany(m => m.Palettes))
                    pal.Ligne(x.Numero, x.NomModele, x.NombreMeubles, x.Couches, Mm(x.HauteurTotale), Kg(x.PoidsTotal), Mm(x.HauteurCdg), Mm(x.ExcentrationCdg), x.CdgConforme);
            }

            List<KeyValuePair<ResultatModele, DossierPreparation>> dossiers = r.Modeles
                .Select(m => new KeyValuePair<ResultatModele, DossierPreparation>(m, CalculPreparation.Pour(m, d)))
                .Where(x => x.Value != null).ToList();

            if (s.Positions && dossiers.Count > 0)
            {
                FeuilleClasseur pos = c.Feuille(Langue.T("Plan de pose"));
                pos.Titre(Langue.T("Palette pleine de chaque modèle : position des meubles (repère de la palette, coin avant gauche)"));
                pos.Entete(Langue.T("Modèle"), Langue.T("Couches"), Langue.T("Ordre"), Langue.T("X début (mm)"), Langue.T("X fin (mm)"),
                    Langue.T("Z début (mm)"), Langue.T("Z fin (mm)"), Langue.T("Hauteur (mm)"), Langue.T("Pivoté"), Langue.T("Face avant"),
                    Langue.T("Dessus de la couche (mm)"));
                foreach (KeyValuePair<ResultatModele, DossierPreparation> x in dossiers)
                    foreach (CouchePreparation cp in x.Value.Couches)
                        foreach (MeublePose mp in cp.Meubles)
                            pos.Ligne(x.Key.Modele.Nom, cp.Premiere == cp.Derniere ? cp.Premiere.ToString() : cp.Premiere + "–" + cp.Derniere, mp.Ordre,
                                Mm(mp.X0), Mm(mp.X1), Mm(mp.Z0), Mm(mp.Z1), Mm(mp.Hauteur), mp.Pivote, CalculPreparation.NomFace(mp.Face), Mm(cp.HauteurDessus));
            }

            if (s.Protections)
            {
                FeuilleClasseur prot = c.Feuille(Langue.T("Protections"));
                foreach (ResultatModele m in r.Modeles.Where(m => m.Erreur == null && m.RetenuParPalette > 0))
                {
                    prot.Titre(m.Modele.Nom);
                    if (m.Cornieres.Count > 0)
                    {
                        prot.Entete(Langue.T("Cornière"), Langue.T("Longueur (mm)"), Langue.T("Quantité"));
                        foreach (var g in m.Cornieres.GroupBy(x => new { x.Emplacement, L = Math.Round(x.Longueur) }).OrderBy(g => g.Key.Emplacement))
                            prot.Ligne(CalculCornieres.NomEmplacement(g.Key.Emplacement), g.Key.L, g.Count());
                    }
                    if (m.Cerclages.Count > 0)
                    {
                        prot.Entete(Langue.T("Cercle de cerclage"), Langue.T("Intérieur (mm)"), Langue.T("Développé (mm)"), Langue.T("Quantité"));
                        foreach (var g in m.Cerclages.GroupBy(x => new { x.Sens, U = Math.Round(x.LongueurU), V = Math.Round(x.LongueurV), D = Math.Round(x.Developpe) }))
                            prot.Ligne(CalculCerclage.NomSens(g.Key.Sens), g.Key.U + " × " + g.Key.V, g.Key.D, g.Count());
                    }
                    if (m.Film != null)
                    {
                        prot.Entete(Langue.T("Film"), Langue.T("Dimensions (mm)"), Langue.T("Couches côtés"), Langue.T("Couches dessus"), Langue.T("Surface (m²)"), Langue.T("Masse (kg)"));
                        prot.Ligne(Langue.T("Film de protection"), Mm(m.Film.Longueur) + " × " + Mm(m.Film.Largeur) + " × " + Mm(m.Film.Hauteur),
                            m.Film.CouchesCotes, m.Film.CouchesDessus, Math.Round(m.Film.Surface, 2), Kg(m.Film.Masse));
                    }
                    if (m.Cornieres.Count == 0 && m.Cerclages.Count == 0 && m.Film == null)
                        prot.Ligne(Langue.T("Ni cornières, ni cerclage, ni film."));
                    prot.Vide();
                }
            }

            if (s.Nomenclature && dossiers.Count > 0)
            {
                FeuilleClasseur nom = c.Feuille(Langue.T("Nomenclature"));
                nom.Entete(Langue.T("Modèle"), Langue.T("Repère"), Langue.T("Désignation"), Langue.T("Quantité"), Langue.T("Détail"), Langue.T("Dimensions (mm)"), Langue.T("Poids"), Langue.T("Pose"));
                foreach (KeyValuePair<ResultatModele, DossierPreparation> x in dossiers)
                    foreach (LigneNomenclature l in x.Value.Nomenclature)
                        nom.Ligne(x.Key.Modele.Nom, MiseEnPage.NomRepere(l), l.Designation, l.Quantite, l.Detail, l.Dimensions, l.Poids, l.Pose);
            }

            if (s.Etapes && dossiers.Count > 0)
            {
                FeuilleClasseur et = c.Feuille(Langue.T("Étapes"));
                et.Entete(Langue.T("Modèle"), Langue.T("Étape"), Langue.T("Titre"), Langue.T("Consigne"));
                foreach (KeyValuePair<ResultatModele, DossierPreparation> x in dossiers)
                    Etapes(et, x.Key.Modele.Nom, x.Value.Etapes);
            }
            return c;
        }

        private static void Etapes(FeuilleClasseur f, string modele, List<EtapePreparation> etapes)
        {
            foreach (EtapePreparation e in etapes)
            {
                if (e.Consignes.Count == 0)
                    f.Ligne(modele, e.Numero, e.Titre);
                for (int i = 0; i < e.Consignes.Count; i++)
                    f.Ligne(modele, i == 0 ? (object)e.Numero : null, i == 0 ? e.Titre : null, e.Consignes[i]);
            }
        }

        // ------------------------------------------------------------------ Colisage carton

        public static Classeur Kit(KitSpec k, ResultatKit r, ExportSpec s, DateTime date)
        {
            Classeur c = new Classeur();
            AjouterKit(c, k, r, s ?? new ExportSpec(), date, string.Format(Langue.T("Colis {0}"), 1));
            return c;
        }

        /// <summary>Kit partagé en plusieurs cartons : une feuille « Cartons » (vue d'ensemble), puis une feuille par colis (« Colis 1 »…).</summary>
        public static Classeur Kit(KitSpec k, ResultatPartage p, ExportSpec s, DateTime date)
        {
            if (p == null || !p.Partage)
                return Kit(k, p == null ? CalculKit.Calculer(k) : p.Premier, s, date);
            s = s ?? new ExportSpec();
            Classeur c = new Classeur();
            FeuilleClasseur f = c.Feuille(Langue.T("Cartons"));
            f.Titre(string.Format(Langue.T("Colisage en kit — {0}"), TransfertKit.NomModele(k)));
            f.Valeur(Langue.T("Exporté le"), date.ToString("g", Langue.Culture));
            f.Valeur(Langue.T("Poids max d'un carton (kg)"), Kg(k.PoidsMax));
            f.Vide().Entete(Langue.T("Carton"), Langue.T("Panneaux"), Langue.T("Contenu"), Langue.T("Longueur (mm)"), Langue.T("Largeur (mm)"), Langue.T("Hauteur (mm)"), Langue.T("Poids (kg)"));
            foreach (CartonDuKit cd in p.Cartons)
            {
                ResultatKit r = cd.Resultat;
                string contenu = string.Join(", ", cd.Spec.Panneaux.Select(x => x.Quantite + " × " + TexteKit.NomPanneau(x))) + (cd.Spec.Sachet ? ", " + Langue.T("sachet de quincaillerie") : "");
                if (r.Valide)
                    f.Ligne(cd.Numero, r.NombrePanneaux, contenu, Mm(r.Carton.ExterieurLongueur), Mm(r.Carton.ExterieurLargeur), Mm(r.Carton.ExterieurHauteur), Kg(r.PoidsTotal));
                else
                    f.Ligne(cd.Numero, null, contenu);
            }
            f.Ajouter(StyleLigne.Gras, Langue.T("Total"), p.Cartons.Sum(x => x.Resultat.NombrePanneaux), null, null, null, null, Kg(p.PoidsTotal));
            foreach (string r in p.Remarques)
                f.Ligne(r);
            foreach (CartonDuKit cd in p.Cartons)
                AjouterKit(c, cd.Spec, cd.Resultat, s, date, string.Format(Langue.T("Colis {0}"), cd.Numero));
            return c;
        }

        private static void AjouterKit(Classeur c, KitSpec k, ResultatKit r, ExportSpec s, DateTime date, string nomFeuille)
        {
            bool calcule = r != null && r.Valide;
            DossierKit d = calcule ? PreparationKit.Pour(k, r, null) : null;
            string nom = TransfertKit.NomModele(k);

            // Une seule feuille par colis : résumé en tête, puis une section par sujet (bandeau gris souligné de rouge).
            FeuilleClasseur resume = c.Feuille(nomFeuille);
            Func<string, FeuilleClasseur> section = titre => resume.Vide().Section(titre);
            resume.Titre(d != null ? d.Titre : string.Format(Langue.T("Colisage en kit — {0}"), nom));
            resume.Valeur(Langue.T("Exporté le"), date.ToString("g", Langue.Culture));
            resume.Valeur(Langue.T("Créé avec"), Auteur.Signature);
            if (d != null)
            {
                section(Langue.T("Résumé")).Entete(Langue.T("Caractéristique"), Langue.T("Valeur"));
                foreach (string[] l in d.Caracteristiques)
                    resume.Valeur(l[0], l.Length > 1 ? l[1] : null);
            }
            else
                resume.Valeur(Langue.T("Calcul"), r == null ? Langue.T("pas encore lancé") : string.Join(" ; ", r.Erreurs));

            if (s.Saisies)
            {
                FeuilleClasseur pan = section(Langue.T("Panneaux") + " — " + nom);
                pan.Entete(Langue.T("Panneau"), Langue.T("Quantité"), Langue.T("Longueur (mm)"), Langue.T("Largeur (mm)"), Langue.T("Épaisseur (mm)"), Langue.T("Poids (kg)"));
                foreach (PanneauKit p in k.Panneaux)
                    pan.Ligne(TexteKit.NomPanneau(p), p.Quantite, Mm(p.Longueur), Mm(p.Largeur), Mm(p.Epaisseur), Kg(p.Poids));
                pan.Vide().Entete(Langue.T("Réglage"), Langue.T("Valeur"));
                pan.Valeur(Langue.T("Intercalaires en carton"), k.Intercalaires);
                pan.Valeur(Langue.T("Épaisseur d'intercalaire (mm)"), Mm(k.EpaisseurIntercalaire));
                pan.Valeur(Langue.T("Intercalaires au fond et dessus"), k.IntercalairesDessusDessous);
                pan.Valeur(Langue.T("Mousse entre les couches"), k.Mousse);
                pan.Valeur(Langue.T("Épaisseur de mousse (mm)"), Mm(k.MousseEpaisseur));
                pan.Valeur(Langue.T("Mousse des chants (mm)"), Mm(k.MousseChants));
                pan.Valeur(Langue.T("Sachet de quincaillerie"), k.Sachet);
                pan.Valeur(Langue.T("Sachet (mm)"), Mm(k.SachetLongueur) + " × " + Mm(k.SachetLargeur) + " × " + Mm(k.SachetEpaisseur));
                pan.Valeur(Langue.T("Poids du sachet (kg)"), Kg(k.SachetPoids));
                pan.Valeur(Langue.T("Le sachet peut traverser plusieurs couches de panneaux"), k.SachetPlusieursCouches);
                pan.Valeur(Langue.T("Cales en polystyrène"), k.CalesSachet);
                pan.Valeur(Langue.T("Style d'emballage"), TexteKit.NomStyle(k.Style));
                pan.Valeur(Langue.T("Carton ondulé (mm)"), Mm(k.EpaisseurCarton));
                pan.Valeur(Langue.T("Jeu par côté (mm)"), Mm(k.JeuCarton));
                pan.Valeur(Langue.T("Poids max d'un carton (kg)"), Kg(k.PoidsMax));
            }
            if (d == null)
                return;

            if (s.Resultats)
            {
                FeuilleClasseur poids = section(Langue.T("Poids"));
                poids.Entete(Langue.T("Élément"), Langue.T("Poids (kg)"));
                poids.Valeur(Langue.T("Panneaux"), Kg(r.PoidsPanneaux));
                poids.Valeur(Langue.T("Intercalaires"), Kg(r.PoidsIntercalaires));
                poids.Valeur(Langue.T("Mousse"), Kg(r.PoidsMousse));
                poids.Valeur(Langue.T("Sachet"), Kg(r.PoidsSachet));
                poids.Valeur(Langue.T("Cales"), Kg(r.PoidsCales));
                poids.Valeur(Langue.T("Carton"), Kg(r.Carton.Poids));
                poids.Valeur(Langue.T("Cerclage"), Kg(r.PoidsCerclage));
                poids.Ajouter(StyleLigne.Gras, Langue.T("Total"), Kg(r.PoidsTotal));
            }

            if (s.Positions)
            {
                FeuilleClasseur emp = section(Langue.T("Empilage") + " — " + Langue.T("Pièces de chaque couche, coin avant gauche (X le long de la longueur, Y vers l'arrière)"));
                emp.Entete(Langue.T("Couche"), Langue.T("Z du dessous (mm)"), Langue.T("N°"), Langue.T("Pièce"), Langue.T("Longueur (mm)"), Langue.T("Largeur (mm)"),
                    Langue.T("Épaisseur (mm)"), Langue.T("X (mm)"), Langue.T("Y (mm)"), Langue.T("Tourné"));
                foreach (CoucheKit cc in r.Couches)
                {
                    foreach (PanneauPlace pp in cc.Panneaux)
                        emp.Ligne(cc.Numero, Mm(cc.Z), pp.Numero, TexteKit.NomPanneau(pp.Panneau), Mm(pp.Place.Longueur), Mm(pp.Place.Largeur),
                            Mm(pp.Panneau.Epaisseur), Mm(pp.Place.X), Mm(pp.Place.Y), pp.Tourne);
                    if (cc.Sachet != null)
                        emp.Ligne(cc.Numero, Mm(cc.Z), "Q", cc.SachetSuite ? Langue.T("Passage du sachet (laisser libre)") : Langue.T("Sachet de quincaillerie"),
                            Mm(cc.Sachet.Longueur), Mm(cc.Sachet.Largeur), Mm(k.SachetEpaisseur), Mm(cc.Sachet.X), Mm(cc.Sachet.Y), null);
                    foreach (CaleKit cale in r.Cales.Where(x => x.Couche == cc.Numero))
                        emp.Ligne(cc.Numero, Mm(cale.Z), "PS", Langue.T("Cale en polystyrène"), Mm(cale.Place.Longueur), Mm(cale.Place.Largeur),
                            Mm(cale.Hauteur), Mm(cale.Place.X), Mm(cale.Place.Y), null);
                    foreach (RectangleKit z in cc.Libres)
                        emp.Ligne(cc.Numero, Mm(cc.Z), null, Langue.T("Zone libre à caler"), Mm(z.Longueur), Mm(z.Largeur), Mm(cc.Epaisseur), Mm(z.X), Mm(z.Y), null);
                }
                if (r.SachetDessus)
                    emp.Ligne(Langue.T("dessus"), Mm(r.ZSachet), "Q", Langue.T("Sachet de quincaillerie"), Mm(Math.Max(k.SachetLongueur, k.SachetLargeur)),
                        Mm(Math.Min(k.SachetLongueur, k.SachetLargeur)), Mm(k.SachetEpaisseur), null, null, null);
            }

            if (s.Protections)
            {
                CartonKit ct = r.Carton;
                FeuilleClasseur car = section(Langue.T("Carton"));
                car.Entete(Langue.T("Carton"), Langue.T("Valeur"));
                car.Valeur(Langue.T("Style d'emballage"), TexteKit.NomStyle(k.Style));
                car.Valeur(Langue.T("Intérieur (mm)"), Mm(ct.InterieurLongueur) + " × " + Mm(ct.InterieurLargeur) + " × " + Mm(ct.InterieurHauteur));
                car.Valeur(Langue.T("Extérieur (mm)"), Mm(ct.ExterieurLongueur) + " × " + Mm(ct.ExterieurLargeur) + " × " + Mm(ct.ExterieurHauteur));
                car.Valeur(Langue.T("Surface de carton (m²)"), Math.Round(ct.Surface, 3));
                car.Valeur(Langue.T("Poids du carton (kg)"), Kg(ct.Poids));
                car.Vide().Entete(Langue.T("Feuille à plat"), Langue.T("Longueur (mm)"), Langue.T("Hauteur (mm)"), Langue.T("Surface (m²)"));
                foreach (PatronCarton pc in ct.Patrons)
                    car.Ligne(pc.Nom, Mm(pc.Longueur), Mm(pc.Hauteur), Math.Round(pc.Surface, 3));
                ResultatCerclageCarton rc = r.Cerclage;
                if (rc != null && rc.Cercles.Count > 0)
                {
                    car.Vide().Entete(Langue.T("Cercle de cerclage"), Langue.T("Position (mm)"), Langue.T("Développé (mm)"));
                    foreach (CercleCarton x in rc.Cercles)
                        car.Ligne(CalculCerclage.NomSens(x.Sens), Mm(x.Position), Mm(x.Developpe));
                    car.Valeur(Langue.T("Feuillard en tout (m)"), Math.Round(rc.LongueurTotale, 2));
                    car.Valeur(Langue.T("Protège-coins"), rc.ProtegeCoins);
                    car.Valeur(Langue.T("Colis cerclé (mm)"), Mm(rc.ColisLongueur) + " × " + Mm(rc.ColisLargeur) + " × " + Mm(rc.ColisHauteur));
                }
            }

            if (s.Nomenclature)
            {
                FeuilleClasseur n = section(Langue.T("Nomenclature"));
                n.Entete(Langue.T("Repère"), Langue.T("Désignation"), Langue.T("Quantité"), Langue.T("Dimensions (mm)"), Langue.T("Poids"), Langue.T("Pose"));
                foreach (LigneKit l in d.Nomenclature)
                    n.Ligne(MiseEnPage.NomRepereKit(l), l.Designation, l.Quantite, l.Dimensions, l.Poids, l.Pose);
            }

            if (s.Etapes)
            {
                FeuilleClasseur et = section(Langue.T("Étapes"));
                et.Entete(Langue.T("Colis"), Langue.T("Étape"), Langue.T("Titre"), Langue.T("Consigne"));
                Etapes(et, nom, d.Etapes);
            }
            return;
        }
    }
}
