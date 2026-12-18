using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;
using CalageMeubles.Core;

namespace CalageMeubles.Tests
{
    public static class TestsLangue
    {
        private static readonly Regex Marque = new Regex(@"\{\d+(:[^}]*)?\}");

        /// <summary>Mots qui trahissent un texte resté en français dans une sortie anglaise.</summary>
        private static readonly Regex Francais = new Regex(
            @"[éèêàçùœ«»]|\b(les|des|du|une?|et|sur|sous|avec|dans|pour|meubles?|couches?|cornières?|palettes?|cercles?|feuillard|poids|hauteur|largeur|longueur|vue|étapes?|départ|avant|arrière|gauche|droite?)\b",
            RegexOptions.IgnoreCase);

        [Test("Langue : la table de traduction n'a ni doublon ni marque {0} perdue")]
        public static void Table()
        {
            Verif.Egal(Langue.NombrePaires, Langue.Anglais.Count, "aucune clé en double");
            foreach (KeyValuePair<string, string> p in Langue.Anglais)
            {
                string fr = string.Join(",", Marque.Matches(p.Key).Cast<Match>().Select(m => m.Value).OrderBy(m => m));
                string en = string.Join(",", Marque.Matches(p.Value).Cast<Match>().Select(m => m.Value).OrderBy(m => m));
                Verif.Egal(fr, en, "marques de « " + p.Key + " »");
            }
        }

        [Test("Langue : en anglais, le rapport, les messages et toutes les feuilles sont traduits")]
        public static void ToutEnAnglais()
        {
            LangueAffichage avant = Langue.Courante;
            List<string> restes = new List<string>();
            try
            {
                Langue.Courante = LangueAffichage.Anglais;
                foreach (bool parMeuble in new[] { false, true })
                    foreach (DepartPose depart in new[] { DepartPose.CoinAvantGauche, DepartPose.Centre })
                    {
                        DonneesColisage d = new DonneesColisage();
                        d.Palette.Depart = depart;
                        d.Palette.DebordMax = 10;
                        d.Palette.HauteurMaxCdg = 1200;
                        d.Modeles.Add(Jeu.Meuble("Commode", 600, 400, 500, 30, 23));
                        d.Modeles.Add(Jeu.Meuble("Armoire", 1100, 600, 1900, 80, 2));
                        d.Modeles.Add(Jeu.Meuble("Chevet", 450, 400, 450, 0, 12));
                        d.Modeles[2].CouchageAutorise = true;
                        d.Cornieres.Angles = true;
                        d.Cornieres.Cotes = true;
                        d.Cornieres.Dessus = true;
                        d.Cornieres.ParMeuble = parMeuble;
                        d.Filmage.Cotes = true;
                        d.Filmage.Dessus = true;
                        d.Cerclage.NombreLongueur = 2;
                        d.Cerclage.NombreLargeur = 2;
                        d.Cerclage.NombreHorizontal = 1;
                        ResultatColisage r = MoteurColisage.Calculer(d);
                        foreach (string l in TexteResultats.Rapport(r, d).Split('\n'))
                            Controler(l, restes, "rapport");
                        foreach (ResultatModele m in r.Modeles.Where(m => m.RetenuParPalette > 0))
                        {
                            DossierPreparation dossier = CalculPreparation.Pour(m, d);
                            CalculPreparation.Etiqueter(dossier, new EtiquettesSpec(), CalculEtiquettes.Palettes(m, d.Palette)[0]);
                            foreach (double[] taille in new[] { new[] { 420.0, 297 }, new[] { 297.0, 210 } })
                                foreach (FeuillePlan f in MiseEnPage.Feuilles(dossier, new MiseEnPlanSpec(), taille[0], taille[1], new DateTime(2026, 1, 1)))
                                {
                                    Controler(f.Nom, restes, "nom de feuille");
                                    foreach (TextePlan t in f.Dessin.Textes.Concat(f.Cadre.Textes))
                                        Controler(t.Texte, restes, "feuille « " + f.Nom + " »");
                                }
                        }
                    }

                // Messages de validation.
                DonneesColisage faux = new DonneesColisage();
                faux.Palette.Longueur = 0;
                faux.Palette.HauteurMaxTotale = 50;
                faux.Modeles.Add(Jeu.Meuble("", -1, 0, 0, -2, -3));
                foreach (string e in ValidationDonnees.Verifier(faux))
                    Controler(e, restes, "validation");
                int? v;
                string message;
                foreach (string saisie in new[] { "0", "-2", "2,5", "abc" })
                {
                    ValidationMaximum.Analyser(saisie, ValidationMaximum.LibelleGlobal, out v, out message);
                    Controler(message, restes, "maximum");
                }

                // Colisage en kit : rapport (sachet dans une couche ou sur la pile, deux styles de carton) et refus.
                foreach (bool dessus in new[] { false, true })
                {
                    KitSpec kit = new KitSpec();
                    kit.Nom = "K1";
                    kit.Panneaux.Add(TestsKit.Panneau("P1", 1800, 500, 18, 2, 12));
                    kit.Panneaux.Add(TestsKit.Panneau("P2", 400, 400, 36, 1, 3));
                    kit.Panneaux.Add(TestsKit.Panneau("P3", 700, 300, 8, 3, 0));
                    kit.IntercalairesDessusDessous = dessus;
                    kit.SachetEpaisseur = dessus ? 50 : 20;
                    kit.Style = dessus ? StyleCarton.RabatsRecouvrants : StyleCarton.CaisseAmericaine;
                    kit.PoidsMax = 10;
                    // Mousse entre les couches, dessus/dessous et chants ; cerclage dans les trois sens.
                    kit.Mousse = true;
                    kit.MousseDessusDessous = dessus;
                    kit.MousseChants = dessus ? 15 : 0;
                    kit.Cerclage.NombreLargeur = dessus ? 1 : 3;
                    kit.Cerclage.NombreLongueur = 1;
                    kit.Cerclage.NombreHorizontal = dessus ? 1 : 0;
                    kit.Cerclage.ProtegeCoins = dessus;
                    kit.Cerclage.Matiere = dessus ? MatiereFeuillard.Polyester : MatiereFeuillard.Polypropylene;
                    kit.CalesSachet = true;
                    ResultatKit rk = CalculKit.Calculer(kit);
                    Controler(TexteKit.ResumeCales(kit, rk), restes, "cales");
                    foreach (string l in TexteKit.Rapport(kit, rk).Split('\n').Concat(new[] { TexteKit.Resume(rk), TexteKit.ResumeMousse(kit, rk), CalculCerclageCarton.Resume(rk.Cerclage) })
                        .Concat(rk.Cerclage.Conseils))
                        Controler(l, restes, "kit");
                    // Mise en plan du kit : toutes les feuilles, cartouche compris.
                    MiseEnPlanSpec planKit = new MiseEnPlanSpec();
                    planKit.VueEclatee = !dessus;
                    foreach (FeuillePlan f in MiseEnPage.FeuillesKit(PreparationKit.Pour(kit, rk, null), planKit, dessus ? 297 : 420, dessus ? 210 : 297))
                        foreach (TextePlan t in f.TousLesTextes.Concat(f.Cadre.Textes))
                            Controler(t.Texte.Replace("P1", "").Replace("P2", "").Replace("P3", ""), restes, "mise en plan du kit, " + f.Nom);
                    // Mise en plan des colis (kit partagé) : ensemble des colis, nomenclature de toutes les pièces, une feuille par colis.
                    ResultatPartage partage = PartageKit.Calculer(kit);
                    PlanColisKit planColis = PlanColisKit.Pour(partage.Cartons, kit, null);
                    Verif.Vrai(planColis != null, "plan des colis");
                    foreach (FeuillePlan f in MiseEnPage.FeuillesColisKit(planColis, planKit, dessus ? 297 : 420, dessus ? 210 : 297))
                        foreach (TextePlan t in f.TousLesTextes.Concat(f.Cadre.Textes))
                            Controler(t.Texte.Replace("P1", "").Replace("P2", "").Replace("P3", ""), restes, "mise en plan des colis, " + f.Nom);
                    // Étiquettes du kit, en anglais (les adresses saisies ne se traduisent pas).
                    EtiquettesSpec etiq = new EtiquettesSpec();
                    etiq.GerbageMax = dessus ? 0 : 50;
                    etiq.NePasGerber = dessus;
                    etiq.Nimp15 = true;
                    etiq.PaysDestination = "Germany";
                    foreach (EtiquettePlan e in CalculEtiquettes.Dessiner(etiq, CalculEtiquettes.Kit(kit, rk)))
                        foreach (TextePlan t in e.Dessin.Textes)
                            Controler(t.Texte.Replace("P1", "").Replace("P2", "").Replace("P3", ""), restes, "étiquette " + e.Nom);
                    foreach (string l in CalculEtiquettes.Remarques(etiq).Concat(CalculEtiquettes.Verifier(new EtiquettesSpec { Exemplaires = 9, GerbageMax = -1 }))
                        .Concat(new[] { CalculEtiquettes.Resume(etiq, 2), CalculEtiquettes.Resume(etiq, 0) }))
                        Controler(l, restes, "étiquettes");
                    kit.Mousse = false;
                    kit.MousseChants = 0;
                    kit.Cerclage = new CerclageCartonSpec();
                    rk = CalculKit.Calculer(kit);
                    foreach (string l in new[] { TexteKit.ResumeMousse(kit, rk), CalculCerclageCarton.Resume(rk.Cerclage) }.Concat(rk.Cerclage.Conseils))
                        Controler(l, restes, "kit sans protection");
                }
                KitSpec fauxKit = new KitSpec();
                fauxKit.Panneaux.Add(TestsKit.Panneau("P1", 0, 500, 18, -1, -2));
                fauxKit.SachetLongueur = 0;
                fauxKit.JeuCarton = -1;
                fauxKit.EpaisseurIntercalaire = 60;
                fauxKit.Mousse = true;
                fauxKit.MousseEpaisseur = 0;
                fauxKit.MousseDensite = -1;
                fauxKit.MousseChants = -1;
                fauxKit.Cerclage.NombreLargeur = 20;
                fauxKit.Cerclage.Epaisseur = 0;
                fauxKit.Cerclage.Largeur = 60;
                fauxKit.Cerclage.Recouvrement = -1;
                fauxKit.CalesDensite = -1;
                fauxKit.CaleMin = -1;
                foreach (string l in TexteKit.Rapport(fauxKit, CalculKit.Calculer(fauxKit)).Split('\n'))
                    Controler(l, restes, "kit refusé");
                foreach (string l in CalculKit.Verifier(new KitSpec()))
                    Controler(l, restes, "kit vide");
                Controler(ExtractionKit.Resume("A1", ExtractionKit.Classer(TestsExtractionKit.Assemblage(), 50, 150)), restes, "extraction");
            }
            finally
            {
                Langue.Courante = avant;
            }
            Verif.Vrai(restes.Count == 0, "textes restés en français :\n  " + string.Join("\n  ", restes.Distinct().Take(60)));
        }

        private static void Controler(string texte, List<string> restes, string ou)
        {
            if (string.IsNullOrWhiteSpace(texte))
                return;
            // Noms des modèles et de la palette (saisis par l'utilisateur) : ils ne se traduisent pas.
            string sans = texte.Replace("Commode", "").Replace("Armoire", "").Replace("Chevet", "").Replace("Europe 1200 x 800", "");
            if (Francais.IsMatch(sans))
                restes.Add(ou + " : " + texte.Trim());
        }
    }
}
