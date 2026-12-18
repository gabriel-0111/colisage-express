using System;
using System.Collections.Generic;
using System.Linq;
using CalageMeubles.Core;

namespace CalageMeubles.Tests
{
    /// <summary>Étiquettes posées sur le colis : face choisie, assemblage 3D (palette et kit) et mise en plan.</summary>
    public static class TestsEtiquettesColis
    {
        private static readonly double[] Charge = { -600, 600, 145, 1145, -400, 400 };

        private static InfosColis Colis(int numero, int total)
        {
            return new InfosColis { Contenu = "4 × Buffet", PoidsBrut = 180, Longueur = 1200, Largeur = 800, Hauteur = 1145, Numero = numero, Total = total, Palette = true };
        }

        [Test("Étiquettes sur le colis : faces dans l'ordre (choisie, opposée, autres côtés), une par exemplaire")]
        public static void OrdreDesFaces()
        {
            EtiquettesSpec s = new EtiquettesSpec();
            Verif.Egal(FaceEtiquette.Avant, s.Face, "face avant par défaut");
            Verif.Vrai(s.SurColis, "posées sur le colis par défaut");
            Verif.Liste(new[] { FaceEtiquette.Avant, FaceEtiquette.Arriere }, CalculEtiquettes.Faces(s), "2 exemplaires : avant et arrière");
            s.Face = FaceEtiquette.Gauche;
            s.Exemplaires = 4;
            Verif.Liste(new[] { FaceEtiquette.Gauche, FaceEtiquette.Droite, FaceEtiquette.Avant, FaceEtiquette.Arriere }, CalculEtiquettes.Faces(s), "4 exemplaires depuis la gauche");
            s.Face = FaceEtiquette.Dessus;
            s.Exemplaires = 1;
            Verif.Liste(new[] { FaceEtiquette.Dessus }, CalculEtiquettes.Faces(s), "dessus seul");
        }

        [Test("Étiquettes sur le colis : plaques collées contre la face choisie et l'opposée, dans la face, sans se chevaucher")]
        public static void PlaquesSurLesFaces()
        {
            EtiquettesSpec s = new EtiquettesSpec();
            EtiquettesColis e = CalculEtiquettes.SurColis(s, Colis(1, 3), Charge);
            Verif.Egal(4, e.Poses.Count, "manutention et expédition sur 2 faces");
            Verif.Egal(0, e.Remarques.Count, "aucune remarque");
            foreach (PoseEtiquette p in e.Poses)
            {
                double[] b = p.Boite;
                Verif.Vrai(!p.Paysage, "debout : la face est assez haute");
                Verif.Egal(100.0, Math.Round(b[1] - b[0], 6), "largeur 100 mm");
                Verif.Egal(150.0, Math.Round(b[3] - b[2], 6), "hauteur 150 mm");
                Verif.Egal(CalculEtiquettes.EpaisseurPlaque, Math.Round(b[5] - b[4], 6), "plaque de 0,5 mm");
                Verif.Vrai(b[0] >= Charge[0] && b[1] <= Charge[1] && b[2] >= Charge[2] && b[3] <= Charge[3], "dans la face");
                if (p.Face == FaceEtiquette.Avant)
                    Verif.Egal(Charge[5], b[4], "collée contre l'avant, à l'extérieur");
                else
                    Verif.Egal(Charge[4], b[5], "collée contre l'arrière, à l'extérieur");
            }
            foreach (FaceEtiquette f in new[] { FaceEtiquette.Avant, FaceEtiquette.Arriere })
            {
                List<PoseEtiquette> l = e.Poses.Where(p => p.Face == f).ToList();
                Verif.Egal(2, l.Count, "deux étiquettes par face");
                Verif.Vrai(l[0].Boite[1] <= l[1].Boite[0] || l[1].Boite[1] <= l[0].Boite[0], "côte à côte, sans chevauchement");
                Verif.Egal(l[0].Boite[2], l[1].Boite[2], "à la même hauteur");
            }
            Verif.Contient(e.Resume(), "faces avant et arrière", "résumé");
        }

        [Test("Étiquettes sur le colis : face gauche, droite et dessus dans le bon sens ; aller-retour par la face")]
        public static void AutresFaces()
        {
            EtiquettesSpec s = new EtiquettesSpec();
            s.Exemplaires = 1;
            s.Face = FaceEtiquette.Gauche;
            PoseEtiquette g = CalculEtiquettes.SurColis(s, Colis(1, 1), Charge).Poses[0];
            Verif.Egal(Charge[0], g.Boite[1], "gauche : contre X−");
            Verif.Egal(100.0, Math.Round(g.Boite[5] - g.Boite[4], 6), "largeur selon Z");
            s.Face = FaceEtiquette.Droite;
            PoseEtiquette d = CalculEtiquettes.SurColis(s, Colis(1, 1), Charge).Poses[0];
            Verif.Egal(Charge[1], d.Boite[0], "droite : contre X+");
            s.Face = FaceEtiquette.Dessus;
            PoseEtiquette h = CalculEtiquettes.SurColis(s, Colis(1, 1), Charge).Poses[0];
            Verif.Egal(Charge[3], h.Boite[2], "dessus : posée sur le dessus");
            Verif.Egal(150.0, Math.Round(h.Boite[5] - h.Boite[4], 6), "hauteur de l'étiquette selon la profondeur");
            foreach (PoseEtiquette p in new[] { g, d, h })
            {
                double[] r = MiseEnPage.SurFace(p, Charge);
                double[] b = CalculEtiquettes.PlaqueSurFace(p.Face, Charge, r[0], r[1], r[2], r[3]);
                for (int i = 0; i < 6; i++)
                    Verif.Egal(Math.Round(p.Boite[i], 6), Math.Round(b[i], 6), "aller-retour face " + p.Face + ", coordonnée " + i);
            }
        }

        [Test("Étiquettes sur le colis : face trop basse renvoyée sur le dessus, avec une remarque ; rien si non coché")]
        public static void FaceTropPetite()
        {
            double[] plat = { 0, 800, 0, 60, -400, 0 };
            EtiquettesSpec s = new EtiquettesSpec();
            EtiquettesColis e = CalculEtiquettes.SurColis(s, Colis(1, 1), plat);
            Verif.Vrai(e.Poses.Count > 0, "des étiquettes posées");
            Verif.Vrai(e.Poses.All(p => p.Face == FaceEtiquette.Dessus), "toutes sur le dessus");
            Verif.Egal(2, e.Remarques.Count, "avant renvoyée sur le dessus, arrière sans place");
            Verif.Contient(e.Remarques[0], "dessus", "remarque de repli");

            // Face basse mais assez large : étiquettes couchées.
            double[] bas = { 0, 1200, 0, 130, -400, 0 };
            s.Exemplaires = 1;
            EtiquettesColis c = CalculEtiquettes.SurColis(s, Colis(1, 1), bas);
            Verif.Vrai(c.Poses.Count == 2 && c.Poses.All(p => p.Paysage && p.Face == FaceEtiquette.Avant), "couchées sur l'avant");
            Verif.Egal(150.0, Math.Round(c.Poses[0].Boite[1] - c.Poses[0].Boite[0], 6), "150 mm en largeur");

            s.SurColis = false;
            Verif.Egal(0, CalculEtiquettes.SurColis(s, Colis(1, 1), Charge).Poses.Count, "case décochée : aucune");
            Verif.Egal(0, CalculEtiquettes.Pieces(CalculEtiquettes.SurColis(s, Colis(1, 1), Charge)).Count, "ni pièce");
        }

        [Test("Étiquettes du kit : plaques dans l'assemblage, une étiquette d'expédition par carton, même manutention partagée")]
        public static void Kit()
        {
            KitSpec k = TestsKit.Armoire();
            DossierKit seul = PreparationKit.Pour(k, CalculKit.Calculer(k), null);
            List<PieceKit> etiquettes = AssemblageKit.Pieces(seul).Where(p => p.Type == TypeElementKit.Etiquette).ToList();
            Verif.Vrai(etiquettes.Count > 0, "des pièces d'étiquette");
            Verif.Vrai(etiquettes.All(p => p.Image != null && p.Etiquette != null), "image et pose pour le décalque");
            double[] carton = seul.Carton.Boite(0);
            foreach (PoseKit pose in etiquettes.SelectMany(p => p.Poses))
                Verif.Vrai(Math.Abs(pose.Boite[4] - carton[5]) < 1e-6 || Math.Abs(pose.Boite[5] - carton[4]) < 1e-6
                    || Math.Abs(pose.Boite[2] - carton[3]) < 1e-6 || Math.Abs(pose.Boite[1] - carton[0]) < 1e-6 || Math.Abs(pose.Boite[0] - carton[1]) < 1e-6,
                    "contre une face du carton");
            Verif.Vrai(seul.Caracteristiques.Any(c => c[0] == "Étiquettes"), "caractéristique « Étiquettes »");

            k.PoidsMax = 30;
            ResultatPartage partage = PartageKit.Calculer(k);
            Verif.Vrai(partage.Nombre >= 2, "kit partagé");
            List<DossierKit> dossiers = partage.Cartons.Select(c => PreparationKit.Pour(c.Spec, c.Resultat, null)).ToList();
            List<PieceKit> pieces = AssemblageKit.Pieces(dossiers, 200, DispositionCartons.CoteACote).Where(p => p.Type == TypeElementKit.Etiquette).ToList();
            for (int i = 1; i <= partage.Nombre; i++)
                Verif.Vrai(pieces.Any(p => p.Fichier.Contains("expedition " + i + "-" + partage.Nombre)), "étiquette d'expédition du carton " + i + "/" + partage.Nombre);
            List<PieceKit> manutention = pieces.Where(p => p.Etiquette.Nature == NatureEtiquette.Manutention).ToList();
            Verif.Vrai(manutention.Count > 0 && manutention.All(p => p.Poses.Count == partage.Nombre), "manutention : un seul fichier par face, posé sur chaque carton");
            Verif.Egal(dossiers[0].Etiquettes.Colis.Total, partage.Nombre, "numérotée sur le nombre de cartons");
        }

        [Test("Étiquettes sur la mise en plan : contour et repère sur les vues, feuille « Étiquettes » (palette et kit)")]
        public static void MiseEnPlan()
        {
            DonneesColisage d = new DonneesColisage();
            d.Modeles.Add(Jeu.Meuble("Buffet", 600, 400, 500, 30, 8));
            ResultatColisage r = MoteurColisage.Calculer(d);
            ResultatModele m = r.Modeles[0];
            DossierPreparation dossier = CalculPreparation.Pour(m, d);
            List<FeuillePlan> sans = MiseEnPage.Feuilles(dossier, new MiseEnPlanSpec(), 420, 297, new DateTime(2026, 1, 1));
            Verif.Vrai(sans.All(f => f.Nom != "Étiquettes"), "pas de feuille tant que rien n'est posé");
            CalculPreparation.Etiqueter(dossier, new EtiquettesSpec(), CalculEtiquettes.Palettes(m, d.Palette)[0]);
            CalculPreparation.Etiqueter(dossier, new EtiquettesSpec(), CalculEtiquettes.Palettes(m, d.Palette)[0]);
            Verif.Egal(4, dossier.Etiquettes.Poses.Count, "4 étiquettes sur la charge");
            Verif.Egal(1, dossier.Caracteristiques.Count(c => c.StartsWith("Étiquettes : ", StringComparison.Ordinal)), "une seule ligne de caractéristique, même appelée deux fois");
            Verif.Vrai(dossier.Etiquettes.Poses.All(p => p.Boite[2] >= d.Palette.HauteurPalette), "au-dessus du plateau");
            foreach (double[] taille in new[] { new[] { 420.0, 297 }, new[] { 297.0, 210 } })
            {
                List<FeuillePlan> feuilles = MiseEnPage.Feuilles(dossier, new MiseEnPlanSpec(), taille[0], taille[1], new DateTime(2026, 1, 1));
                FeuillePlan ensemble = feuilles[0];
                VuePlan face = ensemble.Vues.First(v => v.Vue == VueStandard.Face);
                Verif.Vrai(face.Habillage.Textes.Any(t => t.Texte == "M") && face.Habillage.Textes.Any(t => t.Texte == "E"), "repères M et E sur la vue de face");
                Verif.Vrai(ensemble.Vues.First(v => v.Vue == VueStandard.Gauche).Habillage.Textes.All(t => t.Texte != "M"), "rien sur la vue de gauche (faces avant et arrière)");
                FeuillePlan f = feuilles.Last();
                Verif.Egal("Étiquettes", f.Nom, "feuille des étiquettes en dernier");
                Verif.Vrai(f.Dessin.Textes.Any(t => t.Texte.Contains("EXPÉDITION")), "étiquette d'expédition dessinée");
                foreach (TextePlan t in f.Dessin.Textes)
                {
                    double[] e = t.Emprise();
                    Verif.Vrai(e[0] >= MiseEnPage.MargeGauche - 1 && e[2] <= taille[0] - MiseEnPage.MargeDroite + 1 && e[1] >= MiseEnPage.MargeBas - 1, "texte dans les marges : " + t.Texte);
                }
            }

            KitSpec k = TestsKit.Armoire();
            DossierKit dk = PreparationKit.Pour(k, CalculKit.Calculer(k), null);
            List<FeuillePlan> fk = MiseEnPage.FeuillesKit(dk, new MiseEnPlanSpec(), 420, 297, new DateTime(2026, 1, 1));
            Verif.Egal("Étiquettes", fk.Last().Nom, "feuille des étiquettes du kit");
            Verif.Vrai(fk[0].Dessin.Textes.Any(t => t.Texte == "E"), "repère sur les vues du kit");
        }

        [Test("Étiquettes sur le colis : face et case relues du profil ; empreinte du fichier change avec le contenu")]
        public static void ProfilEtEmpreinte()
        {
            ProfilColisage p = new ProfilColisage();
            p.Etiquettes.Face = FaceEtiquette.Droite;
            p.Etiquettes.SurColis = false;
            p.Kit.Etiquettes.Face = FaceEtiquette.Dessus;
            ProfilColisage relu = GestionnaireProfils.Deserialiser(GestionnaireProfils.Serialiser(p));
            Verif.Egal(FaceEtiquette.Droite, relu.Etiquettes.Face, "face de la palette relue");
            Verif.Egal(false, relu.Etiquettes.SurColis, "case relue");
            Verif.Egal(FaceEtiquette.Dessus, relu.Kit.Etiquettes.Face, "face du kit relue");

            EtiquettesSpec s = new EtiquettesSpec();
            s.Destinataire = "Atelier Exemple\n1 rue Imaginaire\n00000 Nulle-Part";
            string a = CalculEtiquettes.Empreinte(CalculEtiquettes.Plan(s, NatureEtiquette.Expedition, Colis(1, 2)));
            Verif.Egal(a, CalculEtiquettes.Empreinte(CalculEtiquettes.Plan(s, NatureEtiquette.Expedition, Colis(1, 2))), "même contenu, même empreinte");
            Verif.Vrai(a != CalculEtiquettes.Empreinte(CalculEtiquettes.Plan(s, NatureEtiquette.Expedition, Colis(2, 2))), "autre numéro, autre empreinte");
            s.Destinataire = "Autre client";
            Verif.Vrai(a != CalculEtiquettes.Empreinte(CalculEtiquettes.Plan(s, NatureEtiquette.Expedition, Colis(1, 2))), "autre destinataire, autre empreinte");
        }
    }
}
