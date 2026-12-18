using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text;

namespace CalageMeubles.Core
{
    /// <summary>Position d'un meuble sur la palette (mm). X, Z = centre du colis par rapport au centre de la palette ; Y = dessous du colis depuis le sol.</summary>
    public class PositionMeuble
    {
        public double X { get; set; }
        public double Y { get; set; }
        public double Z { get; set; }
        public int Couche { get; set; }
        public bool Pivote { get; set; }
        /// <summary>Face de pose du meuble (debout par défaut).</summary>
        public OrientationMeuble Orientation { get; set; }
    }

    /// <summary>Une palette calculée.</summary>
    public class PaletteCalculee
    {
        public int Numero { get; set; }
        public string NomModele { get; set; }
        public int NombreMeubles { get; set; }
        public int Couches { get; set; }
        /// <summary>Hauteur totale, palette comprise (mm).</summary>
        public double HauteurTotale { get; set; }
        /// <summary>Poids total, palette comprise (kg).</summary>
        public double PoidsTotal { get; set; }
        /// <summary>Hauteur du centre de gravité depuis le sol (mm).</summary>
        public double HauteurCdg { get; set; }
        /// <summary>Décalage horizontal du centre de gravité par rapport au centre de la palette (mm).</summary>
        public double ExcentrationCdg { get; set; }
        public bool CdgConforme { get; set; }

        internal PaletteCalculee Copier()
        {
            return (PaletteCalculee)MemberwiseClone();
        }
    }

    /// <summary>Résultat du calcul pour un modèle de meuble.</summary>
    public class ResultatModele
    {
        public ResultatModele(ModeleMeuble modele)
        {
            Modele = modele;
            ContraintesLimitantes = new List<Contrainte>();
            Palettes = new List<PaletteCalculee>();
            Avertissements = new List<string>();
            Cornieres = new List<CorniereCalculee>();
            OrientationsEssayees = new List<KeyValuePair<OrientationMeuble, int>>();
            Cerclages = new List<CerclageCalcule>();
        }

        /// <summary>Cercles d'une palette pleine, vide si aucun cerclage n'est demandé.</summary>
        public List<CerclageCalcule> Cerclages { get; private set; }

        /// <summary>Film d'une palette pleine, null si aucun filmage n'est demandé.</summary>
        public FilmCalcule Film { get; set; }

        /// <summary>Face de pose retenue.</summary>
        public OrientationMeuble Orientation { get; set; }

        /// <summary>Si le couchage est autorisé : maximum possible pour chaque face de pose essayée.</summary>
        public List<KeyValuePair<OrientationMeuble, int>> OrientationsEssayees { get; private set; }

        /// <summary>Cornières d'une palette pleine (nombre retenu par palette), vide si aucune n'est demandée.</summary>
        public List<CorniereCalculee> Cornieres { get; private set; }

        public ModeleMeuble Modele { get; private set; }

        /// <summary>Valeur du champ « Nombre maximum de meubles par palette » (null = vide).</summary>
        public int? MaximumGlobal { get; set; }

        /// <summary>Valeur de la colonne « Maximum par palette » du modèle (null = vide).</summary>
        public int? MaximumModele { get; set; }

        /// <summary>Maximum demandé : le plus petit des deux maxima saisis, null si aucun.</summary>
        public int? MaximumDemande
        {
            get
            {
                if (MaximumGlobal.HasValue && MaximumModele.HasValue)
                    return Math.Min(MaximumGlobal.Value, MaximumModele.Value);
                return MaximumGlobal.HasValue ? MaximumGlobal : MaximumModele;
            }
        }

        public SourceMaximum SourceMaximum
        {
            get
            {
                if (!MaximumGlobal.HasValue && !MaximumModele.HasValue) return SourceMaximum.Aucun;
                if (!MaximumModele.HasValue) return SourceMaximum.Global;
                if (!MaximumGlobal.HasValue) return SourceMaximum.Modele;
                if (MaximumGlobal.Value == MaximumModele.Value) return SourceMaximum.GlobalEtModele;
                return MaximumGlobal.Value < MaximumModele.Value ? SourceMaximum.Global : SourceMaximum.Modele;
            }
        }

        public PlanCouche Plan { get; set; }

        /// <summary>Surface : nombre de meubles par couche.</summary>
        public int ParCouche { get; set; }

        /// <summary>Hauteur : nombre de couches que permet la hauteur maximale.</summary>
        public int NiveauxHauteur { get; set; }

        /// <summary>Gerbage : nombre de niveaux maximal du modèle (null = illimité).</summary>
        public int? NiveauxGerbage { get; set; }

        /// <summary>Nombre de couches retenu (minimum de la hauteur et du gerbage).</summary>
        public int Niveaux { get; set; }

        /// <summary>Capacité géométrique : par couche × couches.</summary>
        public int CapaciteGeometrique { get; set; }

        /// <summary>Capacité permise par la charge de la palette (null = poids inconnu).</summary>
        public int? CapaciteCharge { get; set; }

        /// <summary>Le centre de gravité a réduit le maximum possible.</summary>
        public bool CdgLimitant { get; set; }

        /// <summary>Maximum réellement possible par palette, toutes contraintes physiques respectées.</summary>
        public int MaximumPossible { get; set; }

        /// <summary>Nombre retenu par palette (jamais au-dessus du maximum demandé ni du maximum possible).</summary>
        public int RetenuParPalette { get; set; }

        public List<Contrainte> ContraintesLimitantes { get; private set; }

        public List<PaletteCalculee> Palettes { get; private set; }

        public List<string> Avertissements { get; private set; }

        /// <summary>Renseigné si le modèle ne peut pas être palettisé.</summary>
        public string Erreur { get; set; }

        public int NombrePalettes
        {
            get { return Palettes.Count; }
        }

        /// <summary>Exemple : « Maximum demandé : 8. Possible : 6. Limité par la charge de la palette. »</summary>
        public string Synthese
        {
            get { return TexteResultats.Synthese(this); }
        }
    }

    /// <summary>Résultat d'un calcul complet.</summary>
    public class ResultatColisage
    {
        public ResultatColisage()
        {
            Modeles = new List<ResultatModele>();
            Erreurs = new List<string>();
        }

        public List<ResultatModele> Modeles { get; private set; }

        /// <summary>Erreurs de saisie : si la liste n'est pas vide, aucun calcul n'a été fait.</summary>
        public List<string> Erreurs { get; private set; }

        public bool Valide
        {
            get { return Erreurs.Count == 0; }
        }

        public int NombreTotalPalettes
        {
            get { return Modeles.Sum(m => m.NombrePalettes); }
        }
    }

    /// <summary>Mise en forme des résultats pour l'affichage.</summary>
    public static class TexteResultats
    {
        private static CultureInfo Fr { get { return Langue.Culture; } }

        /// <summary>Nom court de la contrainte (colonne « Contrainte limitante »).</summary>
        public static string NomContrainte(Contrainte c)
        {
            switch (c)
            {
                case Contrainte.MaximumSaisi: return Langue.T("Maximum saisi");
                case Contrainte.Surface: return Langue.T("Surface");
                case Contrainte.Hauteur: return Langue.T("Hauteur");
                case Contrainte.Gerbage: return Langue.T("Gerbage");
                case Contrainte.Charge: return Langue.T("Charge");
                default: return Langue.T("Centre de gravité");
            }
        }

        /// <summary>Exemple : « angle, dessus — autour de la charge entière — aile 50 mm, épaisseur 5 mm ».</summary>
        public static string TexteCornieres(CornieresSpec c)
        {
            if (c == null || !c.Actives)
                return Langue.T("aucune");
            List<string> ou = new List<string>();
            if (c.Angles) ou.Add(Langue.T("angle"));
            if (c.Cotes) ou.Add(Langue.T("côté"));
            if (c.Dessus) ou.Add(Langue.T("dessus"));
            return string.Format(Fr, Langue.T("{0} — autour {1} — aile {2} mm, épaisseur {3} mm (comprises dans le calcul)"),
                string.Join(", ", ou), c.ParMeuble ? Langue.T("de chaque meuble") : Langue.T("de la charge entière"), Nb(c.Aile), Nb(c.Epaisseur));
        }

        public static string NomDepart(DepartPose depart)
        {
            switch (depart)
            {
                case DepartPose.Centre: return Langue.T("centrée sur la palette");
                case DepartPose.CoinAvantGauche: return Langue.T("coin avant gauche");
                case DepartPose.CoinAvantDroit: return Langue.T("coin avant droit");
                case DepartPose.CoinArriereGauche: return Langue.T("coin arrière gauche");
                default: return Langue.T("coin arrière droit");
            }
        }

        /// <summary>Formulation de la contrainte dans la phrase « Limité par … ».</summary>
        public static string LibelleContrainte(Contrainte c, SourceMaximum source)
        {
            switch (c)
            {
                case Contrainte.MaximumSaisi:
                    return source == SourceMaximum.Modele ? Langue.T("le maximum saisi pour ce modèle") : Langue.T("le maximum saisi");
                case Contrainte.Surface: return Langue.T("la surface de la palette");
                case Contrainte.Hauteur: return Langue.T("la hauteur maximale");
                case Contrainte.Gerbage: return Langue.T("le gerbage");
                case Contrainte.Charge: return Langue.T("la charge de la palette");
                default: return Langue.T("le centre de gravité");
            }
        }

        public static string Synthese(ResultatModele r)
        {
            string demande = r.MaximumDemande.HasValue ? r.MaximumDemande.Value.ToString(CultureInfo.InvariantCulture) : Langue.T("aucun");
            StringBuilder sb = new StringBuilder();
            sb.AppendFormat(Langue.T("Maximum demandé : {0}. Possible : {1}."), demande, r.MaximumPossible);
            if (r.ContraintesLimitantes.Count > 0)
            {
                List<string> libelles = r.ContraintesLimitantes.Select(c => LibelleContrainte(c, r.SourceMaximum)).ToList();
                sb.AppendFormat(Langue.T(" Limité par {0}."), Enumerer(libelles));
            }
            return sb.ToString();
        }

        public static string ListeContraintes(ResultatModele r)
        {
            return string.Join(", ", r.ContraintesLimitantes.Select(NomContrainte));
        }

        /// <summary>Rapport complet, prêt à afficher dans l'onglet Résultats.</summary>
        public static string Rapport(ResultatColisage resultat, DonneesColisage donnees)
        {
            StringBuilder sb = new StringBuilder();
            if (!resultat.Valide)
            {
                sb.AppendLine(Langue.T("Calcul impossible, corrigez les points suivants :"));
                foreach (string e in resultat.Erreurs)
                    sb.AppendLine("  - " + e);
                return sb.ToString();
            }

            PaletteSpec p = donnees.Palette;
            sb.AppendFormat(Fr, Langue.T("Palette : {0} ({1} × {2} mm, hauteur max {3} mm, charge max {4} kg)"),
                p.Nom, Nb(p.Longueur), Nb(p.Largeur), Nb(p.HauteurMaxTotale), Nb(p.ChargeMax));
            sb.AppendLine();
            sb.AppendLine(Langue.T("Départ de la pose : ") + NomDepart(p.Depart));
            sb.AppendLine(Langue.T("Cornières : ") + TexteCornieres(donnees.Cornieres));
            sb.AppendLine(Langue.T("Filmage : ") + CalculFilmage.Texte(donnees.Filmage));
            sb.AppendLine(Langue.T("Cerclage : ") + CalculCerclage.Texte(donnees.Cerclage));
            sb.AppendLine(Langue.T("Nombre maximum de meubles par palette : ") +
                (donnees.MaximumGlobalParPalette.HasValue ? donnees.MaximumGlobalParPalette.Value.ToString(CultureInfo.InvariantCulture) : Langue.T("vide (pas de limite)")));
            sb.AppendLine(string.Format(Langue.T("Total : {0} palette(s)"), resultat.NombreTotalPalettes));
            sb.AppendLine();

            foreach (ResultatModele r in resultat.Modeles)
            {
                ModeleMeuble m = r.Modele;
                sb.AppendLine(string.Format(Langue.T("■ {0} — {1} à coliser"), m.Nom, m.Quantite));
                sb.AppendLine("  " + r.Synthese);
                sb.AppendLine(string.Format(Langue.T("  Maximum demandé : {0}"), TexteMaximum(r)));
                sb.AppendLine(string.Format(Langue.T("  Maximum réellement possible : {0}"), r.MaximumPossible));
                sb.AppendLine(string.Format(Langue.T("  Nombre retenu par palette : {0}"), r.RetenuParPalette));
                sb.AppendLine(Langue.T("  Sens de pose : ") + TexteOrientation(r));
                sb.AppendLine(string.Format(Langue.T("  Contrainte limitante : {0}"), r.ContraintesLimitantes.Count > 0 ? ListeContraintes(r) : "—"));
                sb.AppendLine(string.Format(Langue.T("  Détail : surface {0} par couche ({1}) · hauteur {2} couche(s) · gerbage {3} · charge {4}{5}"),
                    r.ParCouche,
                    r.Plan != null ? r.Plan.Description : "—",
                    r.NiveauxHauteur,
                    r.NiveauxGerbage.HasValue ? r.NiveauxGerbage.Value + Langue.T(" niveau(x)") : Langue.T("illimité"),
                    r.CapaciteCharge.HasValue ? r.CapaciteCharge.Value + Langue.T(" meuble(s)") : Langue.T("non vérifiée (poids inconnu)"),
                    r.CdgLimitant ? Langue.T(" · centre de gravité limitant") : ""));

                if (r.Erreur != null)
                    sb.AppendLine(Langue.T("  IMPOSSIBLE : ") + r.Erreur);
                else if (m.Quantite == 0)
                    sb.AppendLine(Langue.T("  Aucune quantité à coliser."));
                else
                {
                    sb.AppendLine(string.Format(Langue.T("  Palettes : {0} ({1})"), r.NombrePalettes, Repartition(r)));
                    foreach (PaletteCalculee pal in Distinctes(r))
                    {
                        sb.AppendFormat(Fr, Langue.T("    {0} meuble(s) : {1} couche(s), hauteur {2} mm, poids {3} kg, CdG à {4} mm (décalage {5} mm)"),
                            pal.NombreMeubles, pal.Couches, Nb(pal.HauteurTotale), Nb(pal.PoidsTotal), Nb(pal.HauteurCdg), Nb(pal.ExcentrationCdg));
                        sb.AppendLine();
                    }
                }
                if (r.Cornieres.Count > 0)
                    sb.AppendLine(string.Format(Langue.T("  Cornières d'une palette pleine ({0} meubles) : {1}"), r.RetenuParPalette, CalculCornieres.Resume(r.Cornieres)));
                if (r.Film != null)
                    sb.AppendLine(string.Format(Langue.T("  Filmage d'une palette pleine : {0}"), CalculFilmage.Resume(r.Film)));
                if (r.Cerclages.Count > 0)
                    sb.AppendLine(string.Format(Langue.T("  Cerclage d'une palette pleine : {0}"), CalculCerclage.Resume(r.Cerclages)));
                foreach (string a in r.Avertissements)
                    sb.AppendLine(Langue.T("  Attention : ") + a);
                sb.AppendLine();
            }
            return sb.ToString();
        }

        /// <summary>Exemple : « sur le côté (essayés : debout 10 · couché sur le dos 12 · sur le côté 16) ».</summary>
        public static string TexteOrientation(ResultatModele r)
        {
            string texte = Orientations.Nom(r.Orientation);
            double[] d = Orientations.Dimensions(r.Modele, r.Orientation);
            texte += string.Format(Fr, Langue.T(", {0} mm de haut"), Nb(d[2]));
            if (r.OrientationsEssayees.Count > 0)
                texte += Langue.T(" (essayés : ") + string.Join(" · ", r.OrientationsEssayees.Select(e => Orientations.Nom(e.Key) + " " + e.Value)) + ")";
            else
                texte += Langue.T(" (couchage non autorisé)");
            return texte;
        }

        public static string TexteMaximum(ResultatModele r)
        {
            if (!r.MaximumDemande.HasValue)
                return Langue.T("aucun (pas de limite)");
            string global = r.MaximumGlobal.HasValue ? r.MaximumGlobal.Value.ToString(CultureInfo.InvariantCulture) : Langue.T("vide");
            string modele = r.MaximumModele.HasValue ? r.MaximumModele.Value.ToString(CultureInfo.InvariantCulture) : Langue.T("vide");
            return string.Format(Langue.T("{0} (global : {1}, modèle : {2})"), r.MaximumDemande.Value, global, modele);
        }

        /// <summary>Exemple : « 6 + 6 + 2 » ou « 10 × 6 + 1 × 2 ».</summary>
        public static string Repartition(ResultatModele r)
        {
            if (r.Palettes.Count <= 4)
                return string.Join(" + ", r.Palettes.Select(p => p.NombreMeubles.ToString(CultureInfo.InvariantCulture)));
            return string.Join(" + ", r.Palettes.GroupBy(p => p.NombreMeubles)
                .Select(g => string.Format("{0} × {1}", g.Count(), g.Key)));
        }

        private static IEnumerable<PaletteCalculee> Distinctes(ResultatModele r)
        {
            return r.Palettes.GroupBy(p => p.NombreMeubles).Select(g => g.First());
        }

        private static string Enumerer(IList<string> elements)
        {
            if (elements.Count == 1)
                return elements[0];
            return string.Join(", ", elements.Take(elements.Count - 1)) + Langue.T(" et ") + elements[elements.Count - 1];
        }

        private static string Nb(double valeur)
        {
            return valeur.ToString("#,##0.#", Fr);
        }
    }
}
