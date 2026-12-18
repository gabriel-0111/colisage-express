using System;
using System.Collections.Generic;
using System.Linq;
using CalageMeubles.Core;

namespace CalageMeubles.Tests
{
    public static class TestsEtiquettes
    {
        private static InfosColis Colis(int n, int total)
        {
            return new InfosColis { Contenu = "6 × Commode", PoidsBrut = 182.5, PoidsNet = 150, Longueur = 1200, Largeur = 800, Hauteur = 1650, Numero = n, Total = total, Palette = true };
        }

        private static List<string> Textes(EtiquettePlan e)
        {
            return e.Dessin.Textes.Select(t => t.Texte).ToList();
        }

        [Test("Étiquettes : une de manutention, puis une d'expédition par colis, numérotées")]
        public static void Nombre()
        {
            EtiquettesSpec s = new EtiquettesSpec();
            s.Destinataire = "Client\nGenève";
            List<EtiquettePlan> l = CalculEtiquettes.Dessiner(s, new[] { Colis(1, 3), Colis(2, 3), Colis(3, 3) });
            Verif.Egal(4, l.Count, "manutention + 3 expéditions");
            Verif.Egal("Manutention", l[0].Nom, "première étiquette");
            Verif.Egal("Expédition 2 / 3", l[2].Nom, "numéro de colis");
            Verif.Vrai(l[0].Pleins.Count > 0, "pictogrammes dessinés en plein");
            Verif.Vrai(Textes(l[0]).Any(t => t.StartsWith("FRAGILE")) && Textes(l[0]).Any(t => t.StartsWith("HAUT")), "fragile et haut");
            Verif.Vrai(Textes(l[2]).Contains("2 / 3"), "2 / 3 sur l'étiquette");

            s.Fragile = s.Haut = s.Humidite = false;
            l = CalculEtiquettes.Dessiner(s, new[] { Colis(1, 1) });
            Verif.Egal(1, l.Count, "aucun pictogramme : pas d'étiquette de manutention");
            s.Expedition = false;
            Verif.Egal(0, CalculEtiquettes.Dessiner(s, new[] { Colis(1, 1) }).Count, "rien de coché : aucune étiquette");
            Verif.Vrai(!s.Actif, "inactif");
        }

        [Test("Étiquette d'expédition : adresses, poids, dimensions et informations d'exportation")]
        public static void Expedition()
        {
            EtiquettesSpec s = new EtiquettesSpec();
            s.Bilingue = false;
            s.Expediteur = "Atelier\nLyon";
            s.Destinataire = "Client SA\n1201 Genève";
            s.PaysDestination = "Suisse";
            s.Commande = "CMD-42";
            s.CodeSH = "9403 60";
            s.Incoterm = "DAP";
            s.Nimp15 = true;
            EtiquettePlan e = CalculEtiquettes.Dessiner(s, new[] { Colis(1, 1) }).Last();
            List<string> t = Textes(e);
            foreach (string attendu in new[] { "Atelier", "Client SA", "SUISSE", "CMD-42", "6 × Commode", "182,5 kg", "150,0 kg", string.Format(Langue.Culture, "{0:#,##0} × 800 × {1:#,##0} mm", 1200, 1650), "France", "9403 60", "DAP", "Palette traitée NIMP 15" })
                Verif.Vrai(t.Contains(attendu), "texte : " + attendu);
            // Tout tient dans l'étiquette.
            foreach (TextePlan x in e.Dessin.Textes)
                Verif.Vrai(x.X >= 0 && x.Y > 0 && x.Y < e.Hauteur && (x.Alignement == Alignement.Centre ? x.X + x.Largeur / 2 : x.X + x.Largeur) <= e.Largeur + 0.5,
                    "dans l'étiquette : " + x.Texte);
            // Sans NIMP 15 (carton), ni poids net inconnu.
            InfosColis carton = Colis(1, 1);
            carton.Palette = false;
            carton.PoidsNet = 0;
            t = Textes(CalculEtiquettes.Dessiner(s, new[] { carton }).Last());
            Verif.Vrai(!t.Contains("Palette traitée NIMP 15"), "pas de NIMP 15 sur un carton");
            Verif.Vrai(!t.Contains("Poids net"), "poids net inconnu : pas de ligne");
            Verif.Vrai(t.Contains("Colis"), "« Colis » pour un carton");

            Verif.Egal(0, CalculEtiquettes.Remarques(s).Count, "export complet : aucune remarque");
            s.CodeSH = null;
            Verif.Vrai(CalculEtiquettes.Remarques(s).Any(r => r.Contains("code SH")), "export : code SH manquant signalé");
            s.PaysDestination = "France";
            Verif.Egal(0, CalculEtiquettes.Remarques(s).Count, "envoi national : code SH non exigé");
        }

        [Test("Étiquettes : libellés bilingues, formats, vérification des saisies")]
        public static void Reglages()
        {
            EtiquettesSpec s = new EtiquettesSpec();
            Verif.Egal("HAUT / THIS WAY UP", CalculEtiquettes.Libelle(s, "HAUT"), "bilingue");
            Verif.Egal("FRAGILE", CalculEtiquettes.Libelle(s, "FRAGILE"), "même mot : pas répété");
            s.Bilingue = false;
            Verif.Egal("HAUT", CalculEtiquettes.Libelle(s, "HAUT"), "français seul");
            s.Format = FormatEtiquette.A5;
            Verif.Liste(new[] { 148.0, 210.0 }, s.Taille, "A5");
            Verif.Egal(0, CalculEtiquettes.Verifier(s).Count, "valide");
            s.Exemplaires = 0;
            s.GerbageMax = -5;
            Verif.Egal(2, CalculEtiquettes.Verifier(s).Count, "exemplaires et gerbage refusés");

            s = new EtiquettesSpec();
            s.GerbageMax = 250;
            Verif.Vrai(Textes(CalculEtiquettes.Dessiner(s, null)[0]).Any(t => t.Contains("250 kg max")), "limite de gerbage");
            s.NePasGerber = true;
            Verif.Vrai(!Textes(CalculEtiquettes.Dessiner(s, null)[0]).Any(t => t.Contains("250 kg max")), "« ne pas gerber » remplace la limite");
        }

        [Test("Étiquettes : colis remplis par le calcul de la palette et du kit")]
        public static void ColisCalcules()
        {
            KitSpec k = new KitSpec();
            k.Nom = "Armoire";
            k.Panneaux.Add(TestsKit.Panneau("Côté", 1800, 500, 18, 2, 6));
            ResultatKit r = CalculKit.Calculer(k);
            InfosColis c = CalculEtiquettes.Kit(k, r).Single();
            Verif.Egal(r.PoidsTotal, c.PoidsBrut, "poids brut du colis");
            Verif.Vrai(Math.Abs(c.PoidsNet - (12 + k.SachetPoids)) < 1e-9, "poids net : panneaux et quincaillerie");
            Verif.Egal(r.Carton.ExterieurLongueur, c.Longueur, "carton extérieur (sans cerclage)");
            Verif.Vrai(!c.Palette, "carton");

            k.Cerclage.NombreLargeur = 2;
            r = CalculKit.Calculer(k);
            Verif.Egal(r.Cerclage.ColisHauteur, CalculEtiquettes.Kit(k, r).Single().Hauteur, "colis cerclé");

            ModeleMeuble m = new ModeleMeuble { Nom = "Commode", Longueur = 800, Largeur = 500, Hauteur = 900, Poids = 30, Quantite = 10 };
            DonneesColisage d = new DonneesColisage();
            d.Palette = new PaletteSpec();
            d.Modeles.Add(m);
            ResultatColisage res = MoteurColisage.Calculer(d);
            ResultatModele rm = res.Modeles[0];
            List<InfosColis> palettes = CalculEtiquettes.Palettes(rm, d.Palette);
            Verif.Egal(rm.NombrePalettes, palettes.Count, "une étiquette par palette");
            Verif.Egal(rm.Palettes[0].PoidsTotal, palettes[0].PoidsBrut, "poids de la palette");
            Verif.Egal(rm.Palettes[0].NombreMeubles * 30.0, palettes[0].PoidsNet, "poids net des meubles");
            Verif.Egal(palettes.Count, palettes.Last().Total, "total");
        }

        [Test("Étiquettes : réglages enregistrés dans le profil (palette et kit)")]
        public static void Profil()
        {
            ProfilColisage p = new ProfilColisage();
            p.Etiquettes.Destinataire = "Client\nGenève";
            p.Etiquettes.Nimp15 = true;
            p.Etiquettes.Format = FormatEtiquette.A6;
            p.Kit.Etiquettes.Exemplaires = 3;
            p.Kit.Etiquettes.Fragile = false;
            ProfilColisage relu = GestionnaireProfils.Deserialiser(GestionnaireProfils.Serialiser(p));
            Verif.Egal("Client\nGenève", relu.Etiquettes.Destinataire, "destinataire");
            Verif.Vrai(relu.Etiquettes.Nimp15, "NIMP 15");
            Verif.Egal(FormatEtiquette.A6, relu.Etiquettes.Format, "format");
            Verif.Egal(3, relu.Kit.Etiquettes.Exemplaires, "exemplaires du kit");
            Verif.Vrai(!relu.Kit.Etiquettes.Fragile, "fragile décoché");
            Verif.Egal("France", relu.Kit.Etiquettes.PaysOrigine, "valeur par défaut gardée");
            // Ancien profil, sans étiquettes : valeurs par défaut.
            ProfilColisage ancien = GestionnaireProfils.Deserialiser("{\"Nom\":\"Ancien\",\"Version\":2}");
            Verif.Vrai(ancien.Etiquettes != null && ancien.Etiquettes.Fragile && ancien.Etiquettes.Exemplaires == 2, "profil sans étiquettes");
        }
    }
}
