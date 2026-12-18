using System;
using System.Collections.Generic;
using System.Linq;
using CalageMeubles.Core;

namespace CalageMeubles.Tests
{
    public static class TestsMiseEnPlan
    {
        /// <summary>20 commodes 600 × 400 × 500 avec cornières (angle, dessus), film et cerclage.</summary>
        private static DonneesColisage Donnees(DepartPose depart = DepartPose.CoinAvantGauche, bool protections = true)
        {
            DonneesColisage d = new DonneesColisage();
            d.Palette.Depart = depart;
            d.Palette.DebordMax = 10;
            d.Modeles.Add(Jeu.Meuble("Commode", 600, 400, 500, 30, 20));
            if (protections)
            {
                d.Cornieres.Angles = true;
                d.Cornieres.Dessus = true;
                d.Filmage.Cotes = true;
                d.Filmage.Dessus = true;
                d.Cerclage.NombreLongueur = 2;
                d.Cerclage.NombreLargeur = 2;
                d.Cerclage.NombreHorizontal = 1;
            }
            return d;
        }

        private static DossierPreparation Dossier(DonneesColisage d, out ResultatModele r)
        {
            r = MoteurColisage.Calculer(d).Modeles[0];
            return CalculPreparation.Pour(r, d);
        }

        [Test("Mise en plan : couches, ordre de pose, hauteur et poids de la palette pleine")]
        public static void Dossier()
        {
            ResultatModele r;
            DossierPreparation dossier = Dossier(Donnees(), out r);
            Verif.Egal(r.RetenuParPalette, dossier.NombreMeubles, "meubles d'une palette pleine");
            Verif.Egal(dossier.NombreMeubles, dossier.Couches.Sum(c => c.NombreCouches * c.Meubles.Count), "toutes les couches sont décrites");
            foreach (CouchePreparation c in dossier.Couches)
                Verif.Liste(Enumerable.Range(1, c.Meubles.Count), c.Meubles.Select(m => m.Ordre).OrderBy(o => o), c.Nom + " : numéros 1 à n");
            PaletteCalculee pleine = r.Palettes.First(p => p.NombreMeubles == r.RetenuParPalette);
            Verif.Vrai(Math.Abs(dossier.HauteurTotale - pleine.HauteurTotale) < 1e-6,
                string.Format("hauteur hors tout {0} = hauteur calculée {1} (cornières, film et feuillard compris)", dossier.HauteurTotale, pleine.HauteurTotale));
            Verif.Vrai(Math.Abs(dossier.PoidsTotal - pleine.PoidsTotal) < 1e-9, "poids de la palette pleine");
            Verif.Vrai(Math.Abs(dossier.HauteurCdg - pleine.HauteurCdg) < 1, "centre de gravité : " + dossier.HauteurCdg + " / " + pleine.HauteurCdg);
            Verif.Vrai(dossier.Couches.Last().HauteurDessus < dossier.HauteurTotale, "le dessus des meubles est sous les protections");
        }

        [Test("Mise en plan : la pose commence au coin de départ, rangée par rangée")]
        public static void OrdreDePose()
        {
            foreach (DepartPose depart in new[] { DepartPose.CoinAvantGauche, DepartPose.CoinArriereDroit })
            {
                ResultatModele r;
                CouchePreparation c = Dossier(Donnees(depart, false), out r).Couches[0];
                MeublePose premier = c.Meubles.First(m => m.Ordre == 1);
                bool avant = depart == DepartPose.CoinAvantGauche;
                double rangee = avant ? c.Meubles.Max(m => m.Z1) : c.Meubles.Min(m => m.Z0);
                Verif.Vrai(Math.Abs((avant ? premier.Z1 : premier.Z0) - rangee) < 1, depart + " : le premier meuble est dans la rangée de départ");
                List<MeublePose> rangeeDepart = c.Meubles.Where(m => Math.Abs((avant ? m.Z1 : m.Z0) - rangee) < 1).ToList();
                Verif.Vrai(avant ? premier.X0 <= rangeeDepart.Min(m => m.X0) + 1e-6 : premier.X1 >= rangeeDepart.Max(m => m.X1) - 1e-6,
                    depart + " : le premier meuble est au coin de départ");
            }
        }

        [Test("Mise en plan : face avant du meuble selon le sens de pose")]
        public static void FaceAvantDuMeuble()
        {
            Verif.Egal(FaceAvant.Avant, CalculPreparation.Face(OrientationMeuble.Debout, false), "debout");
            Verif.Egal(FaceAvant.Droite, CalculPreparation.Face(OrientationMeuble.Debout, true), "debout, tourné");
            Verif.Egal(FaceAvant.Dessus, CalculPreparation.Face(OrientationMeuble.SurLeDos, false), "couché sur le dos");
            Verif.Egal(FaceAvant.Avant, CalculPreparation.Face(OrientationMeuble.SurLeCote, false), "sur le côté");
        }

        [Test("Mise en plan : étapes dans l'ordre de pose, et seulement celles qui servent")]
        public static void Etapes()
        {
            ResultatModele r;
            List<string> titres = Dossier(Donnees(), out r).Etapes.Select(e => e.Titre).ToList();
            string[] attendus = { "Préparer la palette", "Couche", "Poser les cornières", "Filmer la charge", "Cercler la palette", "Contrôler et étiqueter" };
            int precedent = -1;
            foreach (string a in attendus)
            {
                int i = titres.FindIndex(t => t.StartsWith(a, StringComparison.Ordinal));
                Verif.Vrai(i > precedent, "étape « " + a + " » à sa place dans : " + string.Join(" / ", titres));
                precedent = i;
            }

            List<string> sansProtection = Dossier(Donnees(DepartPose.Centre, false), out r).Etapes.Select(e => e.Titre).ToList();
            Verif.Vrai(!sansProtection.Any(t => t.Contains("cornières") || t.Contains("Filmer") || t.Contains("Cercler")), "sans protections : " + string.Join(" / ", sansProtection));

            DonneesColisage bas = Donnees(DepartPose.CoinAvantGauche, false);
            bas.Cornieres.Cotes = true;
            List<string> avecBas = Dossier(bas, out r).Etapes.Select(e => e.Titre).ToList();
            Verif.Vrai(avecBas.IndexOf("Poser les cornières du bas") == 1, "les cornières du bas se posent avant les meubles");

            DonneesColisage parMeuble = Donnees(DepartPose.CoinAvantGauche, false);
            parMeuble.Cornieres.Angles = true;
            parMeuble.Cornieres.ParMeuble = true;
            Verif.Vrai(Dossier(parMeuble, out r).Etapes[1].Titre == "Équiper chaque meuble de ses cornières", "cornières de chaque meuble");

            string texte = Dossier(Donnees(), out r).Texte();
            Verif.Contient(texte, "du bord avant de la palette ; le feuillard passe dans la palette, à 44 mm sous le dessus", "position et passage des cercles");
            Verif.Contient(texte, "Enrouler 3 couche(s) de film 23 µm", "consigne de filmage");
            Verif.Vrai(texte.Contains("debout, face avant vers"), "sens des meubles dans la consigne de pose");

            CouchePreparation deux = new CouchePreparation { Premiere = 1, Derniere = 2 };
            CouchePreparation trois = new CouchePreparation { Premiere = 1, Derniere = 3 };
            Verif.Egal("Couches 1 et 2", deux.Nom, "deux couches");
            Verif.Egal("Couches 1 à 3", trois.Nom, "trois couches");
            // Séparateur des milliers français : espace insécable.
            Func<string, string> espaces = s => s.Replace(' ', ' ').Replace(' ', ' ');
            Verif.Egal("1 204", espaces(MiseEnPage.Cote(1203.1)), "cote arrondie au millimètre supérieur");
            Verif.Egal("1 651", espaces(MiseEnPage.Cote(1651.00000001)), "cote déjà ronde");
        }

        [Test("Mise en plan : nomenclature complète")]
        public static void Nomenclature()
        {
            DonneesColisage d = Donnees();
            ResultatModele r;
            DossierPreparation dossier = Dossier(d, out r);
            PalettePleine contenu = CalculPreparation.Contenu(r, d);
            List<LigneNomenclature> n = dossier.Nomenclature;
            Verif.Egal("Palette " + dossier.Palette.Nom, n[0].Designation, "palette en premier");
            Verif.Egal(dossier.NombreMeubles, n[1].Quantite, "meubles");

            // Une colonne par information : dimensions, poids, pose.
            Verif.Egal("600 × 400 × 500", n[1].Dimensions, "dimensions du meuble");
            Verif.Egal("30 kg", n[1].Poids, "poids du meuble");
            Verif.Egal("posé debout", n[1].Pose, "pose du meuble");
            LigneNomenclature corniere = n.First(l => l.Designation.StartsWith("Cornière"));
            Verif.Vrai(corniere.Dimensions.StartsWith("L ") && corniere.Poids == "" && corniere.Pose.Length > 0, "cornière : longueur et emplacement");
            LigneNomenclature film = n.First(l => l.Designation.StartsWith("Film"));
            Verif.Vrai(film.Dimensions.EndsWith("m²") && film.Poids.EndsWith("kg") && film.Pose.Contains("côtés"), "film : surface, poids, couches");
            Verif.Contient(n[1].Detail, "600 × 400 × 500 mm, 30 kg, posé debout", "détail en une phrase");
            FeuillePlan eclate = MiseEnPage.Feuilles(dossier, new MiseEnPlanSpec(), 420, 297).Single(f => f.Nom == "Éclaté");
            foreach (string entete in MiseEnPage.EnTeteNomenclature)
                Verif.Vrai(eclate.Dessin.Textes.Any(t => t.Texte == entete), "colonne « " + entete + " »");
            FeuillePlan ensemble = MiseEnPage.Feuilles(dossier, new MiseEnPlanSpec(), 420, 297).Single(f => f.Nom == "Ensemble");
            Verif.Vrai(ensemble.Dessin.Textes.Any(t => t.Texte == "Hors tout (L × l × h)") && ensemble.Dessin.Textes.Any(t => t.Texte == "Valeur"),
                "caractéristiques en tableau : libellé et valeur");
            Verif.Egal(contenu.Cornieres.Count, n.Where(l => l.Designation.StartsWith("Cornière")).Sum(l => l.Quantite), "cornières");
            Verif.Egal(1, n.Count(l => l.Designation.StartsWith("Film")), "film");
            Verif.Egal(contenu.Cercles.Count, n.Where(l => l.Designation.StartsWith("Cercle")).Sum(l => l.Quantite), "cercles");
            Verif.Liste(Enumerable.Range(1, n.Count), n.Select(l => l.Repere), "repères");
        }

        private static bool Chevauche(double[] a, double[] b)
        {
            return a[0] < b[2] - 1e-6 && b[0] < a[2] - 1e-6 && a[1] < b[3] - 1e-6 && b[1] < a[3] - 1e-6;
        }

        private static IEnumerable<double[]> Traits(FeuillePlan f)
        {
            return f.Dessin.Traits.Concat(f.Dessin.TraitsEpais).Concat(f.Vues.SelectMany(v => v.Habillage.Traits.Concat(v.Habillage.TraitsEpais)));
        }

        [Test("Mise en page : tout tient dans le cadre, rien sur le cartouche, ni vue ni texte ne se chevauchent (A3 et A4)")]
        public static void MiseEnPageSansChevauchement()
        {
            DonneesColisage couche = Donnees(DepartPose.CoinArriereDroit);
            couche.Modeles[0].CouchageAutorise = true;
            DonneesColisage grande = Donnees(DepartPose.Centre);
            grande.Modeles[0] = Jeu.Meuble("Chevet", 300, 250, 350, 8, 200);
            foreach (DonneesColisage d in new[] { Donnees(), couche, grande, Donnees(DepartPose.CoinAvantDroit, false) })
                foreach (double[] format in new[] { new double[] { 420, 297 }, new double[] { 297, 210 } })
                foreach (bool fondImporte in new[] { false, true })
                {
                    ResultatModele r;
                    DossierPreparation dossier = Dossier(d, out r);
                    double W = format[0], H = format[1];
                    // Fond importé : le plus grand cartouche admis, que rien ne doit toucher.
                    MiseEnPlanSpec spec = new MiseEnPlanSpec();
                    if (fondImporte)
                    {
                        spec.FondDePlan = @"C:\Fonds\Société A3.slddrt";
                        spec.LargeurCartouche = ValidationDonnees.MaxLargeurCartouche;
                        spec.HauteurCartouche = ValidationDonnees.MaxHauteurCartouche;
                    }
                    List<FeuillePlan> feuilles = MiseEnPage.Feuilles(dossier, spec, W, H);
                    Verif.Vrai(feuilles.Count >= 3, "trois feuilles au moins");
                    double[] cadre = { 20, 10, W - 10, H - 10 };
                    double[] cartouche = fondImporte ? new[] { W - spec.LargeurCartouche, 0, W, spec.HauteurCartouche } : new[] { W - 10 - 185, 10, W - 10, 10 + 60 };
                    foreach (FeuillePlan f in feuilles)
                    {
                        string quoi = string.Format("{0} ({1}×{2}, {3}{4}) : ", f.Nom, W, H, d.Modeles[0].Nom, fondImporte ? ", fond importé" : "");
                        Verif.Vrai(fondImporte == (f.Cadre.Traits.Count + f.Cadre.TraitsEpais.Count + f.Cadre.Textes.Count == 0), quoi + "cadre de l'add-in");
                        foreach (double[] t in Traits(f))
                            Verif.Vrai(!Chevauche(new[] { Math.Min(t[0], t[2]), Math.Min(t[1], t[3]), Math.Max(t[0], t[2]) + 1e-3, Math.Max(t[1], t[3]) + 1e-3 }, cartouche),
                                quoi + "un trait passe sur le cartouche");
                        List<double[]> textes = f.TousLesTextes.Select(t => t.Emprise()).ToList();
                        List<double[]> vues = f.Vues.Select(v => v.Emprise()).ToList();
                        foreach (double[] t in Traits(f))
                            Verif.Vrai(Math.Min(t[0], t[2]) >= cadre[0] && Math.Max(t[0], t[2]) <= cadre[2] && Math.Min(t[1], t[3]) >= cadre[1] && Math.Max(t[1], t[3]) <= cadre[3],
                                quoi + string.Format("un trait sort du cadre : {0:0.0} {1:0.0} {2:0.0} {3:0.0}", t[0], t[1], t[2], t[3]));
                        foreach (double[] b in textes.Concat(vues))
                        {
                            Verif.Vrai(b[0] >= cadre[0] && b[2] <= cadre[2] && b[1] >= cadre[1] && b[3] <= cadre[3],
                                quoi + string.Format("sort du cadre : {0:0.#} {1:0.#} {2:0.#} {3:0.#}", b[0], b[1], b[2], b[3]));
                            Verif.Vrai(!Chevauche(b, cartouche), quoi + "empiète sur le cartouche");
                        }
                        for (int i = 0; i < vues.Count; i++)
                        {
                            for (int j = i + 1; j < vues.Count; j++)
                                Verif.Vrai(!Chevauche(vues[i], vues[j]), quoi + "deux vues se chevauchent");
                            foreach (double[] t in textes)
                                Verif.Vrai(!Chevauche(vues[i], t), quoi + "un texte est sur une vue");
                        }
                        List<TextePlan> tous = f.TousLesTextes.ToList();
                        for (int i = 0; i < tous.Count; i++)
                            for (int j = i + 1; j < tous.Count; j++)
                                Verif.Vrai(!Chevauche(tous[i].Emprise(), tous[j].Emprise()),
                                    quoi + "deux textes se chevauchent : « " + tous[i].Texte + " » et « " + tous[j].Texte + " »");
                    }

                    // Une feuille par couche : numéros de pose, tableau des positions, vue 3D (traits épais pour la couche).
                    foreach (CouchePreparation c in dossier.Couches)
                    {
                        FeuillePlan fc = feuilles.Single(f => f.Nom == c.Nom);
                        // Le tableau peut être sur une feuille à lui, juste après.
                        List<TextePlan> textesCouche = feuilles.Where(f => f.Nom == c.Nom || f.Nom == c.Nom + " (positions)").SelectMany(f => f.Dessin.Textes).ToList();
                        foreach (MeublePose m in c.Meubles)
                            Verif.Vrai(textesCouche.Count(t => t.Texte == m.Ordre.ToString()) >= 2, "numéro " + m.Ordre + " sur le plan et dans le tableau de " + c.Nom);
                        foreach (string entete in MiseEnPage.EnTetePositions)
                            Verif.Vrai(textesCouche.Any(t => t.Texte.StartsWith(entete.Split(' ')[0])), c.Nom + " : colonne « " + entete + " »");
                        Verif.Vrai(fc.Dessin.Textes.Any(t => t.Texte.StartsWith("Vue 3D 1:")) && fc.Dessin.Textes.Any(t => t.Texte.StartsWith("Vue de dessus 1:")),
                            c.Nom + " : vue de dessus et vue 3D");
                        Verif.Vrai(fc.Dessin.Textes.Any(t => t.Texte == MiseEnPage.Cote(c.HauteurDessus)), c.Nom + " : hauteur du dessus cotée");
                        Verif.Vrai(fc.Dessin.TraitsEpais.Count > 4 * c.Meubles.Count, c.Nom + " : couche en traits épais sur la vue 3D");
                    }
                    List<string> textesEtapes = feuilles.Where(f => f.Nom.StartsWith("Étapes")).SelectMany(f => f.Dessin.Textes).Select(t => t.Texte).ToList();
                    foreach (EtapePreparation e in dossier.Etapes)
                        Verif.Vrai(textesEtapes.Contains(e.Numero.ToString()) && textesEtapes.Any(t => t.Length > 0 && e.Titre.StartsWith(t)), "étape " + e.Numero + " sur la feuille des étapes");
                }
        }

        [Test("Mise en page : contenu au choix, échelles normalisées, texte coupé à la largeur")]
        public static void ContenuEtEchelles()
        {
            ResultatModele r;
            DossierPreparation dossier = Dossier(Donnees(), out r);
            MiseEnPlanSpec s = new MiseEnPlanSpec();
            Verif.Liste(new[] { "Ensemble", "Éclaté" }.Concat(dossier.Couches.Select(c => c.Nom)).Concat(new[] { "Étapes" }), MiseEnPage.Feuilles(dossier, s, 420, 297).Select(f => f.Nom), "tout le contenu");
            s.VuesEnsemble = false;
            s.Nomenclature = false;
            s.VueEclatee = false;
            Verif.Liste(dossier.Couches.Select(c => c.Nom).Concat(new[] { "Étapes" }), MiseEnPage.Feuilles(dossier, s, 420, 297).Select(f => f.Nom), "sans vue d'ensemble, éclaté ni nomenclature");
            s.Nomenclature = true;
            FeuillePlan ensemble = MiseEnPage.Feuilles(dossier, s, 420, 297)[0];
            Verif.Egal(0, ensemble.Vues.Count, "nomenclature seule : aucune vue");

            List<VuePlan> vues = MiseEnPage.Feuilles(dossier, new MiseEnPlanSpec(), 420, 297)[0].Vues;
            Verif.Liste(new[] { VueStandard.Face, VueStandard.Gauche, VueStandard.Dessus, VueStandard.Isometrique }, vues.Select(v => v.Vue), "vues");
            Verif.Vrai(vues[1].X > vues[0].X && vues[2].Y < vues[0].Y, "projection européenne : vue de gauche à droite, vue de dessus en dessous");
            foreach (VuePlan v in vues)
                Verif.Vrai(MiseEnPage.Echelles.Contains(v.Echelle), "échelle normalisée : 1:" + v.Echelle);
            Verif.Vrai(Math.Abs(vues[0].Largeur - dossier.LongueurHorsTout / vues[0].Echelle) < 1e-9, "vue de face à l'échelle");

            Verif.Egal(20, MiseEnPage.Echelle(1200, 1800, 100, 100), "échelle 1:20 pour 1 200 × 1 800 dans 100 × 100");
            List<string> lignes = MiseEnPage.Envelopper("Enrouler trois couches de film autour de la charge, du plateau jusqu'en haut", 40, 2.8);
            int max = (int)Math.Floor(40 / (2.8 * MiseEnPage.LargeurCaractere));
            Verif.Vrai(lignes.All(l => l.Length <= max) && lignes.Count > 1, "lignes coupées à " + max + " caractères");
            Verif.Egal("Enrouler trois couches de film autour de la charge, du plateau jusqu'en haut", string.Join(" ", lignes), "aucun mot perdu");
        }

        private static void VerifierEclate(DonneesColisage d, string cas)
        {
            ResultatModele r;
            DossierPreparation dossier = Dossier(d, out r);
            PalettePleine normal = dossier.Contenu, eclate = dossier.Eclate;
            ModeleMeuble m = dossier.Modele;
            CornieresSpec cs = dossier.ReglagesCornieres;
            double g = dossier.EcartEclate;
            Verif.Vrai(g >= 150 && g <= 400, cas + " : écart entre couches " + g);

            // Mêmes pièces, de mêmes dimensions : l'assemblage éclaté réutilise les pièces de l'assemblage normal.
            List<PiecePlan> avant = CalculEclate.Pieces(normal, m, dossier.Palette, cs), apres = CalculEclate.Pieces(eclate, m, dossier.Palette, cs);
            Verif.Egal(avant.Count, apres.Count, cas + " : nombre de pièces");
            for (int i = 0; i < avant.Count; i++)
                for (int k = 0; k < 3; k++)
                    Verif.Vrai(Math.Abs((avant[i].Boite[2 * k + 1] - avant[i].Boite[2 * k]) - (apres[i].Boite[2 * k + 1] - apres[i].Boite[2 * k])) < 1e-6,
                        cas + " : une pièce a changé de dimensions");

            // Couches dans l'ordre, séparées de l'écart.
            int couches = eclate.Positions.Max(x => x.Couche) + 1;
            for (int k = 1; k < couches; k++)
            {
                double dessous = eclate.Positions.Where(x => x.Couche == k - 1).Max(x => CalculCornieres.BoiteMeuble(m, x)[3]);
                double dessus = eclate.Positions.Where(x => x.Couche == k).Min(x => CalculCornieres.BoiteMeuble(m, x)[2]);
                Verif.Vrai(dessus - dessous >= g - 1e-6, cas + string.Format(" : couches {0} et {1} écartées de {2:0}", k, k + 1, dessus - dessous));
            }

            // Aucune pièce n'en traverse une autre (les ailes d'une cornière et les brins d'un cercle se touchent seulement).
            for (int a = 0; a < apres.Count; a++)
                for (int b = a + 1; b < apres.Count; b++)
                {
                    if (apres[a].Type == apres[b].Type && apres[a].Indice == apres[b].Indice && apres[a].Type != PieceNomenclature.Meuble)
                        continue;
                    double[] p = apres[a].Boite, q = apres[b].Boite;
                    bool chevauche = true;
                    for (int k = 0; k < 3; k++)
                        chevauche &= p[2 * k] < q[2 * k + 1] - 1e-6 && q[2 * k] < p[2 * k + 1] - 1e-6;
                    Verif.Vrai(!chevauche, cas + string.Format(" : {0} {1} traverse {2} {3}", apres[a].Type, apres[a].Indice, apres[b].Type, apres[b].Indice));
                }

            // Film au-dessus des meubles et des cornières, cercles au-dessus du film.
            double pile = apres.Where(x => x.Type == PieceNomenclature.Meuble || x.Type == PieceNomenclature.Corniere).Max(x => x.Boite[3]);
            if (eclate.Film != null)
                Verif.Vrai(eclate.Film.Exterieur()[2] >= pile + g - 1e-6, cas + " : film au-dessus de la pile");
            if (eclate.Cercles.Count > 0)
                Verif.Vrai(apres.Where(x => x.Type == PieceNomenclature.Cercle).Min(x => x.Boite[2]) >= apres.Where(x => x.Type != PieceNomenclature.Cercle).Max(x => x.Boite[3]) + g - 1e-6,
                    cas + " : cercles au-dessus du reste");

            // Chaque pièce est dans une seule ligne de nomenclature.
            foreach (PieceNomenclature type in new[] { PieceNomenclature.Meuble, PieceNomenclature.Corniere, PieceNomenclature.Cercle })
            {
                int nombre = type == PieceNomenclature.Meuble ? normal.Positions.Count : type == PieceNomenclature.Corniere ? normal.Cornieres.Count : normal.Cercles.Count;
                List<int> indices = dossier.Nomenclature.Where(l => l.Piece == type).SelectMany(l => l.Indices).OrderBy(i => i).ToList();
                Verif.Liste(Enumerable.Range(0, nombre), indices, cas + " : pièces de la nomenclature (" + type + ")");
            }

            // Feuille « Éclaté » : une bulle par ligne, numérotée, son trait finit sur la vue.
            foreach (double[] format in new[] { new double[] { 420, 297 }, new double[] { 297, 210 } })
            {
                FeuillePlan f = MiseEnPage.Feuilles(dossier, new MiseEnPlanSpec(), format[0], format[1]).Single(x => x.Nom == "Éclaté");
                VuePlan v = f.Vues.Single();
                Verif.Vrai(v.Eclatee && v.Vue == VueStandard.Isometrique, cas + " : vue isométrique de l'assemblage éclaté");
                List<double[]> bulles = v.Habillage.Cercles.Where(c => c[2] >= MiseEnPage.RayonRepereMin - 1e-9 && c[2] <= MiseEnPage.RayonRepere + 1e-9).ToList();
                Verif.Egal(dossier.Nomenclature.Count, bulles.Count, cas + " : une bulle par ligne de nomenclature");
                foreach (LigneNomenclature l in dossier.Nomenclature)
                    Verif.Vrai(v.Habillage.Textes.Any(t => t.Texte == l.Repere.ToString()), cas + " : repère " + l.Repere);
                foreach (LigneNomenclature l in dossier.Nomenclature)
                    Verif.Vrai(f.TousLesTextes.Any(t => t.Texte.StartsWith(l.Designation.Substring(0, Math.Min(8, l.Designation.Length)))),
                        cas + " : nom de l'élément " + l.Repere + " sur la feuille (nomenclature ou liste des éléments)");
                double[] boite = v.Emprise();
                // Lignes de repère (les traits courts sont ceux des flèches) : elles finissent sur la vue, chacune sur son élément.
                List<double[]> traits = v.Habillage.Traits.Where(t => Math.Sqrt(Math.Pow(t[2] - t[0], 2) + Math.Pow(t[3] - t[1], 2)) > 3.5).ToList();
                Verif.Egal(dossier.Nomenclature.Count, traits.Count, cas + " : une ligne de repère par élément");
                foreach (double[] t in traits)
                    Verif.Vrai(t[2] >= boite[0] - 1e-6 && t[2] <= boite[2] + 1e-6 && t[3] >= boite[1] - 1e-6 && t[3] <= boite[3] + 1e-6,
                        cas + " : un trait de repère ne finit pas sur la vue");
                Verif.Vrai(v.Habillage.Traits.Count >= traits.Count * 9, cas + " : une flèche pleine au bout de chaque ligne de repère");
                for (int a = 0; a < traits.Count; a++)
                    for (int b = a + 1; b < traits.Count; b++)
                        Verif.Vrai(Math.Sqrt(Math.Pow(traits[a][2] - traits[b][2], 2) + Math.Pow(traits[a][3] - traits[b][3], 2)) >= 2,
                            cas + string.Format(" ({0}) : deux repères visent le même point ({1:0.0} ; {2:0.0}), vue 1:{3}", format[0], traits[a][2], traits[a][3], v.Echelle));
                for (int a = 0; a < bulles.Count; a++)
                    for (int b = a + 1; b < bulles.Count; b++)
                        Verif.Vrai(Math.Abs(bulles[a][1] - bulles[b][1]) >= bulles[a][2] + bulles[b][2] - 1e-9, cas + " : deux bulles se touchent");
                Verif.Vrai(f.Dessin.Textes.Any(t => t.Texte == "Nomenclature") || MiseEnPage.Feuilles(dossier, new MiseEnPlanSpec(), format[0], format[1]).Any(x => x.Nom == "Nomenclature"),
                    cas + " : nomenclature à côté des repères");
            }
        }

        [Test("Éclaté : couches écartées dans l'ordre, cornières tirées vers l'extérieur, film puis cercles au-dessus, sans rien traverser")]
        public static void Eclate()
        {
            VerifierEclate(Donnees(), "cornières de la charge");
            DonneesColisage parMeuble = Donnees();
            parMeuble.Cornieres.ParMeuble = true;
            parMeuble.Cornieres.Cotes = true;
            parMeuble.Palette.DebordMax = 60;
            VerifierEclate(parMeuble, "cornières de chaque meuble");
            DonneesColisage bas = Donnees(DepartPose.Centre);
            bas.Cornieres.Cotes = true;
            bas.Cerclage.PassageSousPlateau = false;
            VerifierEclate(bas, "cornières du bas, cerclage sous la palette");
            VerifierEclate(Donnees(DepartPose.CoinArriereDroit, false), "sans protections");

            // Avec l'éclaté, la nomenclature passe de la feuille d'ensemble à celle de l'éclaté.
            ResultatModele r;
            DossierPreparation dossier = Dossier(Donnees(), out r);
            Func<FeuillePlan, bool> aTable = f => f.Dessin.Textes.Any(t => t.Texte == "Nomenclature");
            List<FeuillePlan> avec = MiseEnPage.Feuilles(dossier, new MiseEnPlanSpec(), 420, 297);
            Verif.Vrai(!aTable(avec.Single(f => f.Nom == "Ensemble")) && aTable(avec.Single(f => f.Nom == "Éclaté")), "nomenclature sur la feuille de l'éclaté");
            MiseEnPlanSpec sans = new MiseEnPlanSpec();
            sans.VueEclatee = false;
            Verif.Vrai(aTable(MiseEnPage.Feuilles(dossier, sans, 420, 297).Single(f => f.Nom == "Ensemble")), "sans éclaté : nomenclature sur la feuille d'ensemble");
        }

        [Test("Mise en page : cadre et cartouche en A3 et A4, aucun avec le format du modèle ; noms de feuilles uniques")]
        public static void CadreEtCartouche()
        {
            DonneesColisage d = Donnees();
            d.Modeles[0].Nom = "Commode trois tiroirs, laque blanche, poignées chromées, modèle d'exposition";
            ResultatModele r;
            DossierPreparation dossier = Dossier(d, out r);
            MiseEnPlanSpec s = new MiseEnPlanSpec();
            s.DessinePar = "Atelier";
            foreach (double[] format in new[] { new double[] { 420, 297 }, new double[] { 297, 210 } })
            {
                double W = format[0], H = format[1];
                s.Format = W > 400 ? FormatFeuille.A3Paysage : FormatFeuille.A4Paysage;
                List<FeuillePlan> feuilles = MiseEnPage.Feuilles(dossier, s, W, H, new DateTime(2026, 12, 16));
                double[] cartouche = { W - 10 - 185 - 1e-6, 10 - 1e-6, W - 10 + 1e-6, 70 + 1e-6 };
                for (int i = 0; i < feuilles.Count; i++)
                {
                    DessinPlan c = feuilles[i].Cadre;
                    List<string> textes = c.Textes.Select(t => t.Texte).ToList();
                    Verif.Vrai(textes.Contains(string.Format("{0} / {1}", i + 1, feuilles.Count)), "numéro de feuille " + (i + 1));
                    Verif.Vrai(textes.Contains("16/12/2026") && textes.Contains("Atelier"), "date et dessinateur");
                    Verif.Vrai(textes.Any(t => t.StartsWith("Commode trois tiroirs") && t.EndsWith("…")), "nom trop long coupé");
                    foreach (TextePlan t in c.Textes)
                    {
                        double[] b = t.Emprise();
                        Verif.Vrai(b[0] >= cartouche[0] && b[2] <= cartouche[2] && b[1] >= cartouche[1] && b[3] <= cartouche[3],
                            "texte du cartouche hors du cartouche : « " + t.Texte + " »");
                    }
                    for (int a = 0; a < c.Textes.Count; a++)
                        for (int b = a + 1; b < c.Textes.Count; b++)
                            Verif.Vrai(!Chevauche(c.Textes[a].Emprise(), c.Textes[b].Emprise()), "cartouche : « " + c.Textes[a].Texte + " » sur « " + c.Textes[b].Texte + " »");
                }
            }
            s.Format = FormatFeuille.Modele;
            Verif.Vrai(MiseEnPage.Feuilles(dossier, s, 420, 297).All(f => f.Cadre.Traits.Count == 0 && f.Cadre.TraitsEpais.Count == 0 && f.Cadre.Textes.Count == 0),
                "format du modèle : ni cadre ni cartouche");

            // Beaucoup d'étapes : plusieurs feuilles « Étapes (suite) », chacune avec son nom.
            dossier.Etapes.AddRange(Enumerable.Range(0, 40).Select(i =>
            {
                EtapePreparation e = new EtapePreparation { Numero = 100 + i, Titre = "Étape supplémentaire" };
                e.Consignes.Add("Consigne assez longue pour occuper une ligne entière de la colonne, et même un peu plus que cela.");
                return e;
            }));
            List<string> noms = MiseEnPage.Feuilles(dossier, new MiseEnPlanSpec(), 297, 210).Select(f => f.Nom).ToList();
            Verif.Vrai(noms.Count(n => n.StartsWith("Étapes")) >= 3, "plusieurs feuilles d'étapes : " + string.Join(", ", noms));
            Verif.Egal(noms.Count, noms.Distinct().Count(), "noms uniques : " + string.Join(", ", noms));
        }

        [Test("Mise en plan : réglages enregistrés dans les profils")]
        public static void Profils()
        {
            ProfilColisage p = new ProfilColisage();
            p.Nom = "Plan";
            p.MiseEnPlan.Etapes = false;
            p.MiseEnPlan.Format = FormatFeuille.A4Paysage;
            p.MiseEnPlan.DessinePar = "Atelier";
            p.MiseEnPlan.Dossier = @"C:\Plans";
            MiseEnPlanSpec relu = GestionnaireProfils.Deserialiser(GestionnaireProfils.Serialiser(p)).MiseEnPlan;
            Verif.Egal(false, relu.Etapes, "étapes");
            Verif.Egal(true, relu.PlanCouches, "plan des couches");
            Verif.Egal(FormatFeuille.A4Paysage, relu.Format, "format");
            Verif.Egal("Atelier", relu.DessinePar, "dessiné par");
            Verif.Egal(@"C:\Plans", relu.Dossier, "dossier");
            MiseEnPlanSpec ancien = GestionnaireProfils.Deserialiser("{\"Nom\":\"Ancien\"}").MiseEnPlan;
            Verif.Vrai(ancien.VuesEnsemble && ancien.VueEclatee && ancien.PlanCouches && ancien.Etapes && ancien.Nomenclature && ancien.Format == FormatFeuille.A3Paysage,
                "ancien profil : tout le contenu, en A3");
            p.MiseEnPlan.VueEclatee = false;
            Verif.Egal(false, GestionnaireProfils.Deserialiser(GestionnaireProfils.Serialiser(p)).MiseEnPlan.VueEclatee, "vue éclatée décochée");

            Verif.Egal(0, ValidationDonnees.VerifierMiseEnPlan(relu).Count, "réglages valides");
            relu.Titre = new string('T', ValidationDonnees.MaxTitreMiseEnPlan + 1);
            relu.Dossier = "C:\\Plans|";
            List<string> erreurs = ValidationDonnees.VerifierMiseEnPlan(relu);
            Verif.Egal(2, erreurs.Count, "titre trop long et dossier invalide");
            Verif.Contient(erreurs[0], "le titre ne doit pas dépasser 150 caractères", "message du titre");

            // Fond de plan importé.
            Verif.Vrai(ancien.FondDePlan == null && ancien.CadreAddIn && ancien.LargeurCartouche == 195 && ancien.HauteurCartouche == 70,
                "ancien profil : cadre de l'add-in, zone du cartouche par défaut");
            p.MiseEnPlan.FondDePlan = @"C:\Fonds\Société A4.slddrt";
            p.MiseEnPlan.LargeurCartouche = 180;
            p.MiseEnPlan.HauteurCartouche = 55;
            MiseEnPlanSpec fond = GestionnaireProfils.Deserialiser(GestionnaireProfils.Serialiser(p)).MiseEnPlan;
            Verif.Egal(@"C:\Fonds\Société A4.slddrt", fond.FondDePlan, "fond de plan");
            Verif.Vrai(fond.FondImporte && !fond.CadreAddIn, "fond importé : pas de cadre de l'add-in");
            Verif.Liste(new[] { 180.0, 55.0 }, fond.ZoneCartouche, "zone du cartouche du fond");
            Verif.Egal(0, ValidationDonnees.VerifierMiseEnPlan(fond).Count, "fond valide");
            fond.Format = FormatFeuille.Modele;
            Verif.Vrai(!fond.FondImporte && !fond.CadreAddIn, "fond de plan par défaut : le fichier importé est ignoré");
            fond.Format = FormatFeuille.A3Paysage;
            fond.FondDePlan = @"C:\Fonds\Cartouche.dwg";
            fond.LargeurCartouche = 10;
            fond.HauteurCartouche = 500;
            erreurs = ValidationDonnees.VerifierMiseEnPlan(fond);
            Verif.Egal(3, erreurs.Count, "extension, largeur et hauteur refusées");
            Verif.Contient(erreurs[0], "(.slddrt)", "message de l'extension");
            Verif.Contient(erreurs[1], "entre 40 et 200 mm", "message de la largeur");
            fond.FondDePlan = null;
            Verif.Egal(0, ValidationDonnees.VerifierMiseEnPlan(fond).Count, "sans fond, la zone saisie n'est pas utilisée");
        }
    }
}
