using System;
using System.Collections.Generic;

namespace CalageMeubles.Core
{
    /// <summary>Contrôle des données d'entrée avant calcul. Chaque erreur est une phrase prête à afficher.</summary>
    public static class ValidationDonnees
    {
        /// <summary>Garde-fou contre les erreurs d'unités (mètres saisis au lieu de mm).</summary>
        public const int MaxColisParCouche = 2000;

        public static List<string> Verifier(DonneesColisage d)
        {
            List<string> erreurs = new List<string>();
            if (d == null)
            {
                erreurs.Add(Langue.T("Aucune donnée à calculer."));
                return erreurs;
            }

            PaletteSpec p = d.Palette;
            if (p == null)
            {
                erreurs.Add(Langue.T("Les caractéristiques de la palette sont manquantes."));
            }
            else
            {
                Positif(erreurs, p.Longueur, Langue.T("Palette : la longueur"));
                Positif(erreurs, p.Largeur, Langue.T("Palette : la largeur"));
                PositifOuNul(erreurs, p.HauteurPalette, Langue.T("Palette : la hauteur du plateau"));
                PositifOuNul(erreurs, p.PoidsPalette, Langue.T("Palette : le poids à vide"));
                Positif(erreurs, p.ChargeMax, Langue.T("Palette : la charge maximale"));
                PositifOuNul(erreurs, p.DebordMax, Langue.T("Palette : le débord autorisé"));
                PositifOuNul(erreurs, p.HauteurMaxCdg, Langue.T("Palette : la hauteur maximale du centre de gravité"));
                PositifOuNul(erreurs, p.ExcentrationMaxCdg, Langue.T("Palette : le décalage maximal du centre de gravité"));
                if (EstNombre(p.HauteurMaxTotale) && EstNombre(p.HauteurPalette) && p.HauteurMaxTotale <= p.HauteurPalette)
                    erreurs.Add(Langue.T("Palette : la hauteur maximale totale doit être supérieure à la hauteur du plateau."));
            }

            string erreurMax = ValidationMaximum.Verifier(d.MaximumGlobalParPalette, ValidationMaximum.LibelleGlobal);
            if (erreurMax != null)
                erreurs.Add(erreurMax);

            erreurs.AddRange(VerifierCornieres(d.Cornieres));
            erreurs.AddRange(VerifierCerclage(d.Cerclage));
            erreurs.AddRange(VerifierFilmage(d.Filmage));
            if (p != null && d.Cerclage != null && d.Cerclage.Actif && d.Cerclage.PassageSousPlateau && EstNombre(p.HauteurPalette))
            {
                double plusProfond = Math.Max(d.Cerclage.NombreLongueur > 0 ? d.Cerclage.ProfondeurLongueur : 0,
                    d.Cerclage.NombreLargeur > 0 ? d.Cerclage.ProfondeurLargeur : 0);
                if (plusProfond + d.Cerclage.Epaisseur > p.HauteurPalette)
                    erreurs.Add(string.Format(Langue.Culture,
                        Langue.T("Cerclage : une profondeur de passage de {0:0.#} mm ne tient pas dans la palette ({1:0.#} mm de haut). ")
                        + Langue.T("Réduisez-la, ou choisissez le passage sous la palette."), plusProfond, p.HauteurPalette));
            }

            if (d.Modeles == null || d.Modeles.Count == 0)
            {
                erreurs.Add(Langue.T("Ajoutez au moins un meuble dans le tableau de l'onglet Colisage."));
                return erreurs;
            }

            for (int i = 0; i < d.Modeles.Count; i++)
            {
                ModeleMeuble m = d.Modeles[i];
                string nom = m == null || string.IsNullOrWhiteSpace(m.Nom) ? string.Format(Langue.T("ligne {0}"), i + 1) : string.Format(Langue.T("« {0} »"), m.Nom.Trim());
                if (m == null)
                {
                    erreurs.Add(string.Format(Langue.T("Meuble {0} : ligne vide."), nom));
                    continue;
                }
                if (string.IsNullOrWhiteSpace(m.Nom))
                    erreurs.Add(string.Format(Langue.T("Meuble {0} : le nom du modèle est obligatoire."), nom));
                Positif(erreurs, m.Longueur, string.Format(Langue.T("Meuble {0} : la longueur"), nom));
                Positif(erreurs, m.Largeur, string.Format(Langue.T("Meuble {0} : la largeur"), nom));
                Positif(erreurs, m.Hauteur, string.Format(Langue.T("Meuble {0} : la hauteur"), nom));
                PositifOuNul(erreurs, m.Poids, string.Format(Langue.T("Meuble {0} : le poids"), nom));
                if (m.Quantite < 0)
                    erreurs.Add(string.Format(Langue.T("Meuble {0} : la quantité ne peut pas être négative."), nom));
                if (m.NiveauxMax.HasValue && m.NiveauxMax.Value < 1)
                    erreurs.Add(string.Format(Langue.T("Meuble {0} : le gerbage (niveaux max) doit être au moins 1, ou vide pour illimité."), nom));
                if (m.HauteurCdg.HasValue && (!EstNombre(m.HauteurCdg.Value) || m.HauteurCdg.Value < 0 || (EstNombre(m.Hauteur) && m.HauteurCdg.Value > m.Hauteur)))
                    erreurs.Add(string.Format(Langue.T("Meuble {0} : la hauteur du centre de gravité doit être comprise entre 0 et la hauteur du colis."), nom));

                if (p != null && m.Longueur > 0 && m.Largeur > 0 && EstNombre(p.Longueur) && EstNombre(p.Largeur) && EstNombre(p.DebordMax)
                    && (p.Longueur + 2 * p.DebordMax) * (p.Largeur + 2 * p.DebordMax) / (m.Longueur * m.Largeur) > MaxColisParCouche)
                    erreurs.Add(string.Format(Langue.T("Meuble {0} : le colis est minuscule par rapport à la palette (plus de {1} par couche). Vérifiez les unités : les dimensions sont en mm."), nom, MaxColisParCouche));

                string erreurModele = ValidationMaximum.Verifier(m.MaximumParPalette, ValidationMaximum.LibelleModele(m.Nom));
                if (erreurModele != null)
                    erreurs.Add(erreurModele);
            }
            return erreurs;
        }

        public static List<string> VerifierCornieres(CornieresSpec c)
        {
            List<string> erreurs = new List<string>();
            if (c == null || !c.Actives)
                return erreurs;
            Positif(erreurs, c.Aile, Langue.T("Cornières : la largeur d'aile"));
            Positif(erreurs, c.Epaisseur, Langue.T("Cornières : l'épaisseur"));
            if (EstNombre(c.Aile) && EstNombre(c.Epaisseur) && c.Epaisseur > 0 && c.Epaisseur >= c.Aile)
                erreurs.Add(Langue.T("Cornières : l'épaisseur doit être plus petite que la largeur d'aile."));
            return erreurs;
        }

        public const int MaxCercles = 20;

        public static List<string> VerifierCerclage(CerclageSpec c)
        {
            List<string> erreurs = new List<string>();
            if (c == null)
                return erreurs;
            foreach (int n in new[] { c.NombreLongueur, c.NombreLargeur, c.NombreHorizontal })
                if (n < 0 || n > MaxCercles)
                {
                    erreurs.Add(string.Format(Langue.T("Cerclage : le nombre de cercles de chaque sens doit être compris entre 0 et {0}."), MaxCercles));
                    break;
                }
            if (!c.Actif)
                return erreurs;
            Positif(erreurs, c.Largeur, Langue.T("Cerclage : la largeur du feuillard"));
            Positif(erreurs, c.Epaisseur, Langue.T("Cerclage : l'épaisseur du feuillard"));
            if (EstNombre(c.Epaisseur) && c.Epaisseur > 10)
                erreurs.Add(Langue.T("Cerclage : l'épaisseur du feuillard ne peut pas dépasser 10 mm."));
            if (c.PassageSousPlateau)
            {
                if (c.NombreLongueur > 0)
                    Positif(erreurs, c.ProfondeurLongueur, Langue.T("Cerclage : la profondeur de passage des cercles du sens de la longueur"));
                if (c.NombreLargeur > 0)
                    Positif(erreurs, c.ProfondeurLargeur, Langue.T("Cerclage : la profondeur de passage des cercles du sens de la largeur"));
            }
            return erreurs;
        }

        public const int MaxCouchesFilm = 20;
        public const double MaxEpaisseurFilm = 1000;

        public static List<string> VerifierFilmage(FilmageSpec f)
        {
            List<string> erreurs = new List<string>();
            if (f == null || !f.Actif)
                return erreurs;
            Positif(erreurs, f.Epaisseur, Langue.T("Filmage : l'épaisseur du film"));
            if (EstNombre(f.Epaisseur) && f.Epaisseur > MaxEpaisseurFilm)
                erreurs.Add(string.Format(Langue.T("Filmage : l'épaisseur du film ne peut pas dépasser {0} µm (1 mm). Elle se saisit en µm : 23 pour un film de 23 µm."), MaxEpaisseurFilm));
            if (f.Cotes && (f.CouchesCotes < 1 || f.CouchesCotes > MaxCouchesFilm))
                erreurs.Add(string.Format(Langue.T("Filmage : le nombre de couches sur les côtés doit être compris entre 1 et {0}."), MaxCouchesFilm));
            if (f.Dessus && (f.CouchesDessus < 1 || f.CouchesDessus > MaxCouchesFilm))
                erreurs.Add(string.Format(Langue.T("Filmage : le nombre de couches sur le dessus doit être compris entre 1 et {0}."), MaxCouchesFilm));
            return erreurs;
        }

        public const int MaxTitreMiseEnPlan = 150, MaxDessinePar = 60;
        /// <summary>Zone du cartouche d'un autre fond (mm) : au-delà, il ne reste plus assez de place sur une feuille A4.</summary>
        public const double MinLargeurCartouche = 40, MaxLargeurCartouche = 200, MinHauteurCartouche = 20, MaxHauteurCartouche = 80;

        /// <summary>Réglages de l'onglet Mise en plan (le contenu coché est vérifié au moment de la créer).</summary>
        public static List<string> VerifierMiseEnPlan(MiseEnPlanSpec s)
        {
            List<string> erreurs = new List<string>();
            if (s == null)
                return erreurs;
            if (s.Titre != null && s.Titre.Trim().Length > MaxTitreMiseEnPlan)
                erreurs.Add(string.Format(Langue.T("Mise en plan : le titre ne doit pas dépasser {0} caractères."), MaxTitreMiseEnPlan));
            if (s.DessinePar != null && s.DessinePar.Trim().Length > MaxDessinePar)
                erreurs.Add(string.Format(Langue.T("Mise en plan : « Dessiné par » ne doit pas dépasser {0} caractères."), MaxDessinePar));
            if (!string.IsNullOrWhiteSpace(s.Dossier) && s.Dossier.IndexOfAny(System.IO.Path.GetInvalidPathChars()) >= 0)
                erreurs.Add(Langue.T("Mise en plan : le dossier contient des caractères interdits."));
            if (!string.IsNullOrWhiteSpace(s.FondDePlan))
            {
                string fond = s.FondDePlan.Trim();
                if (fond.IndexOfAny(System.IO.Path.GetInvalidPathChars()) >= 0)
                    erreurs.Add(Langue.T("Mise en plan : le chemin du fond de plan contient des caractères interdits."));
                else if (!string.Equals(System.IO.Path.GetExtension(fond), ".slddrt", StringComparison.OrdinalIgnoreCase))
                    erreurs.Add(Langue.T("Mise en plan : le fond de plan doit être un fichier de fond de plan SolidWorks (.slddrt)."));
            }
            if (!s.CadreAddIn)
            {
                if (!EstNombre(s.LargeurCartouche) || s.LargeurCartouche < MinLargeurCartouche || s.LargeurCartouche > MaxLargeurCartouche)
                    erreurs.Add(string.Format(Langue.T("Mise en plan : la largeur du cartouche doit être comprise entre {0} et {1} mm."), MinLargeurCartouche, MaxLargeurCartouche));
                if (!EstNombre(s.HauteurCartouche) || s.HauteurCartouche < MinHauteurCartouche || s.HauteurCartouche > MaxHauteurCartouche)
                    erreurs.Add(string.Format(Langue.T("Mise en plan : la hauteur du cartouche doit être comprise entre {0} et {1} mm."), MinHauteurCartouche, MaxHauteurCartouche));
            }
            return erreurs;
        }

        private static bool EstNombre(double v)
        {
            return !double.IsNaN(v) && !double.IsInfinity(v);
        }

        private static void Positif(List<string> erreurs, double v, string libelle)
        {
            if (!EstNombre(v) || v <= 0)
                erreurs.Add(libelle + Langue.T(" doit être un nombre supérieur à 0."));
        }

        private static void PositifOuNul(List<string> erreurs, double v, string libelle)
        {
            if (!EstNombre(v) || v < 0)
                erreurs.Add(libelle + Langue.T(" doit être un nombre positif ou nul."));
        }
    }
}
