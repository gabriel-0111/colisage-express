using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;

namespace CalageMeubles.Core
{
    /// <summary>
    /// Passage du colis en kit (Colisage carton) au colisage sur palette : le carton calculé devient un modèle de colis
    /// du tableau de Colisage palette, à ses cotes extérieures (feuillard compris s'il est cerclé) et à son poids total.
    /// </summary>
    public static class TransfertKit
    {
        public static string NomModele(KitSpec k)
        {
            return string.IsNullOrWhiteSpace(k.Nom) ? Langue.T("Meuble en kit") : k.Nom.Trim();
        }

        /// <summary>Le carton en modèle de colis, ou null si le kit n'est pas calculé.</summary>
        public static ModeleMeuble EnModele(KitSpec k, ResultatKit r)
        {
            if (k == null || r == null || !r.Valide || r.Carton == null)
                return null;
            bool cercle = r.Cerclage != null && r.Cerclage.Cercles.Count > 0;
            ModeleMeuble m = new ModeleMeuble();
            m.Nom = NomModele(k);
            // Cotes arrondies au dixième de millimètre supérieur : le colis n'est jamais compté plus petit qu'il n'est.
            m.Longueur = Arrondir(cercle ? r.Cerclage.ColisLongueur : r.Carton.ExterieurLongueur);
            m.Largeur = Arrondir(cercle ? r.Cerclage.ColisLargeur : r.Carton.ExterieurLargeur);
            m.Hauteur = Arrondir(cercle ? r.Cerclage.ColisHauteur : r.Carton.ExterieurHauteur);
            m.Poids = Math.Round(r.PoidsTotal, 2);
            m.Quantite = 1;
            // Un carton de panneaux se pose à plat ; il peut tourner d'un quart de tour sur la palette.
            m.RotationAutorisee = true;
            m.CouchageAutorise = false;
            m.HauteurCdg = HauteurCdg(k, r);
            return m;
        }

        private static double Arrondir(double v)
        {
            return Math.Ceiling(v * 10 - 1e-6) / 10;
        }

        /// <summary>
        /// Hauteur du centre de gravité depuis le dessous du carton (mm) : moyenne des hauteurs des pièces pondérée par leur poids
        /// (panneaux, sachet ; le reste, léger, compte pour le carton au milieu). Null si les poids sont inconnus.
        /// </summary>
        public static double? HauteurCdg(KitSpec k, ResultatKit r)
        {
            if (r.PoidsPanneauxInconnu || r.PoidsTotal <= 0)
                return null;
            double fond = k.JeuCarton + k.EpaisseurCarton;
            double moment = 0, masse = 0;
            foreach (CoucheKit c in r.Couches)
                foreach (PanneauPlace p in c.Panneaux)
                {
                    moment += p.Panneau.Poids * (fond + c.Z + p.Panneau.Epaisseur / 2);
                    masse += p.Panneau.Poids;
                }
            if (k.Sachet && k.SachetPoids > 0)
            {
                double z = r.SachetDessus ? r.ZSachet : r.CoucheSachet >= 0 && r.CoucheSachet < r.Couches.Count ? r.Couches[r.CoucheSachet].Z : r.Hauteur / 2;
                moment += k.SachetPoids * (fond + z + k.SachetEpaisseur / 2);
                masse += k.SachetPoids;
            }
            double reste = Math.Max(0, r.PoidsTotal - masse);
            double h = r.Carton.ExterieurHauteur;
            moment += reste * h / 2;
            masse += reste;
            return masse > 0 ? (double?)Math.Round(Math.Max(0, Math.Min(h, moment / masse)), 1) : null;
        }

        /// <summary>
        /// Met le modèle dans la liste : remplace les cotes, le poids et le centre de gravité d'un modèle de même nom (sa quantité,
        /// son maximum par palette, son gerbage et ses options sont gardés), sinon l'ajoute. Rend l'indice du modèle et s'il existait.
        /// </summary>
        public static int Fusionner(List<ModeleMeuble> modeles, ModeleMeuble m, out bool remplace)
        {
            int i = modeles.FindIndex(x => string.Equals((x.Nom ?? "").Trim(), m.Nom, StringComparison.CurrentCultureIgnoreCase));
            remplace = i >= 0;
            if (!remplace)
            {
                modeles.Add(m);
                return modeles.Count - 1;
            }
            ModeleMeuble e = modeles[i];
            e.Longueur = m.Longueur;
            e.Largeur = m.Largeur;
            e.Hauteur = m.Hauteur;
            e.Poids = m.Poids;
            e.HauteurCdg = m.HauteurCdg;
            return i;
        }
    }
}
