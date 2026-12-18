using System.Collections.Generic;
using CalageMeubles.Core;

namespace CalageMeubles.AddIn
{
    /// <summary>Encombrement et masse d'un modèle SolidWorks (mm, kg).</summary>
    public class InfosModeleSolidWorks
    {
        public string Nom { get; set; }
        public string Fichier { get; set; }
        /// <summary>Étendue selon X.</summary>
        public double LongueurX { get; set; }
        /// <summary>Étendue selon Y (vertical).</summary>
        public double HauteurY { get; set; }
        /// <summary>Étendue selon Z.</summary>
        public double LargeurZ { get; set; }
        /// <summary>0 si aucun matériau n'est défini.</summary>
        public double MasseKg { get; set; }
        /// <summary>Hauteur du centre de gravité au-dessus du point le plus bas du modèle.</summary>
        public double? CdgDepuisBas { get; set; }
    }

    /// <summary>
    /// Ce dont le panneau a besoin de SolidWorks. Le panneau ne dépend que de cette interface,
    /// ce qui permet de l'ouvrir sans SolidWorks (CalageMeubles.Apercu.exe).
    /// </summary>
    public interface IServiceSolidWorks
    {
        bool LireModeleActif(out InfosModeleSolidWorks infos, out string erreur);

        /// <summary>
        /// Lit les corps solides du document actif, pour le colisage en kit : toutes les pièces d'un assemblage
        /// (sous-assemblages compris), ou les corps d'une pièce multicorps. Cotes en mm, masses en kg (0 = sans matériau).
        /// </summary>
        bool LirePiecesKit(out string document, out List<PieceExtraite> pieces, out string remarque, out string erreur);

        /// <param name="positions">Meubles à placer (Y = dessous du meuble).</param>
        /// <param name="cornieres">Cornières à générer et placer (liste vide = aucune).</param>
        /// <param name="reglages">Aile, épaisseur et dossier des pièces de cornières.</param>
        /// <param name="film">Film à générer et placer (null = aucun).</param>
        /// <param name="filmage">Réglages et dossier des pièces de film.</param>
        /// <param name="cercles">Cercles de cerclage à générer et placer (liste vide = aucun).</param>
        /// <param name="cerclage">Feuillard et dossier des pièces de cerclage.</param>
        bool GenererAssemblage(ModeleMeuble modele, PaletteSpec palette, IList<PositionMeuble> positions,
            IList<CorniereCalculee> cornieres, CornieresSpec reglages,
            FilmCalcule film, FilmageSpec filmage,
            IList<CerclageCalcule> cercles, CerclageSpec cerclage, EtiquettesColis etiquettes, out string message);

        /// <summary>
        /// Crée et enregistre l'assemblage de la palette pleine (dossier.Contenu), puis sa mise en plan (.SLDDRW) dans spec.Dossier :
        /// vues cotées, plan des couches, étapes de préparation et nomenclature, selon spec.
        /// </summary>
        bool CreerMiseEnPlan(ModeleMeuble modele, PaletteSpec palette, DossierPreparation dossier,
            CornieresSpec reglages, FilmageSpec filmage, CerclageSpec cerclage, MiseEnPlanSpec spec, out string message);

        /// <summary>
        /// Crée et enregistre la mise en plan (.SLDDRW) des colis d'un kit dans spec.Dossier : vue d'ensemble des colis, nomenclature
        /// de toutes les pièces, puis pour chaque colis son éclaté et sa nomenclature (et ses couches, étapes, étiquettes si cochées),
        /// entièrement dessinés (les panneaux ne sont pas des pièces SolidWorks).
        /// </summary>
        bool CreerMiseEnPlanKit(KitSpec kit, IList<CartonDuKit> cartons, MiseEnPlanSpec spec, out string message);

        /// <summary>
        /// Crée l'assemblage SolidWorks du colis en kit, comme celui de la palette : panneaux, intercalaires, mousse, sachet, cales,
        /// carton (selon son style) et feuillards, en pièces créées dans « dossier » (ou réutilisées), placées comme le calcul les a posées.
        /// </summary>
        bool GenererAssemblageKit(KitSpec kit, IList<CartonDuKit> cartons, string dossier, out string message);
    }
}
