using System.Reflection;
using System.Collections.Generic;
using System.Runtime.Serialization;

namespace CalageMeubles.Core
{
    /// <summary>
    /// Caractéristiques de la palette. Toutes les longueurs sont en mm, les masses en kg.
    /// Repère : X = longueur de la palette, Z = largeur, Y = vertical (comme SolidWorks).
    /// </summary>
    // Noms enregistrés dans les profils et parametres.json : jamais obscurcis.
    [Obfuscation(Exclude = true, ApplyToMembers = true)]
    [DataContract(Name = "Palette", Namespace = "")]
    public class PaletteSpec
    {
        public PaletteSpec()
        {
            AppliquerValeursParDefaut();
        }

        [DataMember(Order = 1)] public string Nom { get; set; }
        [DataMember(Order = 2)] public double Longueur { get; set; }
        [DataMember(Order = 3)] public double Largeur { get; set; }
        /// <summary>Hauteur du plateau de la palette (mm).</summary>
        [DataMember(Order = 4)] public double HauteurPalette { get; set; }
        /// <summary>Poids de la palette vide (kg).</summary>
        [DataMember(Order = 5)] public double PoidsPalette { get; set; }
        /// <summary>Hauteur maximale de la palette chargée, palette comprise (mm).</summary>
        [DataMember(Order = 6)] public double HauteurMaxTotale { get; set; }
        /// <summary>Charge maximale admissible, hors poids de la palette (kg).</summary>
        [DataMember(Order = 7)] public double ChargeMax { get; set; }
        /// <summary>Débord autorisé de chaque côté de la palette (mm).</summary>
        [DataMember(Order = 8)] public double DebordMax { get; set; }
        /// <summary>Hauteur maximale du centre de gravité depuis le sol (mm). 0 = non vérifiée.</summary>
        [DataMember(Order = 9)] public double HauteurMaxCdg { get; set; }
        /// <summary>Décalage horizontal maximal du centre de gravité par rapport au centre de la palette (mm). 0 = non vérifié.</summary>
        [DataMember(Order = 10)] public double ExcentrationMaxCdg { get; set; }
        /// <summary>Fichier SolidWorks de la palette (facultatif), utilisé pour générer l'assemblage.</summary>
        [DataMember(Order = 11)] public string FichierSolidWorks { get; set; }
        /// <summary>Point de départ de la pose : les meubles sont poussés contre ce coin de la palette, ou centrés.</summary>
        [DataMember(Order = 12)] public DepartPose Depart { get; set; }

        [OnDeserializing]
        private void AvantLecture(StreamingContext contexte)
        {
            AppliquerValeursParDefaut();
        }

        private void AppliquerValeursParDefaut()
        {
            Depart = DepartPose.CoinAvantGauche;
            Nom = "Europe 1200 x 800";
            Longueur = 1200;
            Largeur = 800;
            HauteurPalette = 144;
            PoidsPalette = 25;
            HauteurMaxTotale = 1800;
            ChargeMax = 1000;
            DebordMax = 0;
            HauteurMaxCdg = 0;
            ExcentrationMaxCdg = 0;
            FichierSolidWorks = null;
        }

        public PaletteSpec Copier()
        {
            return (PaletteSpec)MemberwiseClone();
        }
    }

    /// <summary>
    /// Un modèle de meuble à coliser (dimensions du colis, emballage compris).
    /// </summary>
    // Noms enregistrés dans les profils et parametres.json : jamais obscurcis.
    [Obfuscation(Exclude = true, ApplyToMembers = true)]
    [DataContract(Name = "Meuble", Namespace = "")]
    public class ModeleMeuble
    {
        public ModeleMeuble()
        {
            AppliquerValeursParDefaut();
        }

        [DataMember(Order = 1)] public string Nom { get; set; }
        /// <summary>Longueur du colis (mm), selon l'axe X du modèle.</summary>
        [DataMember(Order = 2)] public double Longueur { get; set; }
        /// <summary>Largeur du colis (mm), selon l'axe Z du modèle.</summary>
        [DataMember(Order = 3)] public double Largeur { get; set; }
        /// <summary>Hauteur du colis (mm), selon l'axe Y du modèle.</summary>
        [DataMember(Order = 4)] public double Hauteur { get; set; }
        /// <summary>Poids d'un colis (kg). 0 = inconnu : la charge et le centre de gravité ne le prennent pas en compte.</summary>
        [DataMember(Order = 5)] public double Poids { get; set; }
        /// <summary>Quantité à coliser.</summary>
        [DataMember(Order = 6)] public int Quantite { get; set; }
        /// <summary>Le colis peut être tourné de 90° autour de la verticale.</summary>
        [DataMember(Order = 7)] public bool RotationAutorisee { get; set; }
        /// <summary>Gerbage : nombre maximal de niveaux empilés. Vide = illimité, 1 = non gerbable.</summary>
        [DataMember(Order = 8)] public int? NiveauxMax { get; set; }
        /// <summary>Maximum de meubles de ce modèle par palette. Vide = pas de limite propre au modèle.</summary>
        [DataMember(Order = 9)] public int? MaximumParPalette { get; set; }
        /// <summary>Hauteur du centre de gravité depuis le dessous du colis (mm). Vide = mi-hauteur.</summary>
        [DataMember(Order = 10)] public double? HauteurCdg { get; set; }
        /// <summary>Fichier SolidWorks du meuble (facultatif), utilisé pour générer l'assemblage.</summary>
        [DataMember(Order = 11)] public string FichierSolidWorks { get; set; }
        /// <summary>
        /// Le colis peut être posé sur une autre face (couché sur le dos ou sur le côté) :
        /// le calcul essaie alors les trois sens et garde celui qui en met le plus.
        /// </summary>
        [DataMember(Order = 12)] public bool CouchageAutorise { get; set; }

        [OnDeserializing]
        private void AvantLecture(StreamingContext contexte)
        {
            AppliquerValeursParDefaut();
        }

        private void AppliquerValeursParDefaut()
        {
            CouchageAutorise = false;
            Nom = "";
            Quantite = 1;
            RotationAutorisee = true;
            NiveauxMax = null;
            MaximumParPalette = null;
            HauteurCdg = null;
        }

        public double HauteurCdgEffective
        {
            get { return HauteurCdg.HasValue ? HauteurCdg.Value : Hauteur / 2.0; }
        }

        public ModeleMeuble Copier()
        {
            return (ModeleMeuble)MemberwiseClone();
        }
    }

    /// <summary>
    /// Cornières de protection (onglet Cornière). Ce sont des cornières en L posées à l'extérieur des arêtes
    /// de la charge entière ou de chaque meuble :
    ///   Angle  = les 4 arêtes verticales,
    ///   Côté   = les 4 arêtes du bas (une aile passe sous la charge, qui est donc rehaussée de l'épaisseur),
    ///   Dessus = les 4 arêtes du haut.
    /// Leur épaisseur est prise en compte dans le calcul : encombrement au sol et hauteur.
    /// </summary>
    // Noms enregistrés dans les profils et parametres.json : jamais obscurcis.
    [Obfuscation(Exclude = true, ApplyToMembers = true)]
    [DataContract(Name = "Cornieres", Namespace = "")]
    public class CornieresSpec
    {
        public CornieresSpec()
        {
            AppliquerValeursParDefaut();
        }

        /// <summary>Angle : cornières sur les 4 arêtes verticales.</summary>
        [DataMember(Order = 1)] public bool Angles { get; set; }
        /// <summary>Côté : cornières sur les 4 arêtes du bas.</summary>
        [DataMember(Order = 2)] public bool Cotes { get; set; }
        /// <summary>Dessus : cornières sur les 4 arêtes du haut.</summary>
        [DataMember(Order = 3)] public bool Dessus { get; set; }
        /// <summary>true = autour de chaque meuble ; false = autour de la charge entière.</summary>
        [DataMember(Order = 4)] public bool ParMeuble { get; set; }
        /// <summary>Largeur de chaque aile (mm).</summary>
        [DataMember(Order = 5)] public double Aile { get; set; }
        /// <summary>Épaisseur (mm).</summary>
        [DataMember(Order = 6)] public double Epaisseur { get; set; }
        /// <summary>Dossier où les pièces de cornières générées sont enregistrées.</summary>
        [DataMember(Order = 7)] public string Dossier { get; set; }

        public bool Actives
        {
            get { return Angles || Cotes || Dessus; }
        }

        [OnDeserializing]
        private void AvantLecture(StreamingContext contexte)
        {
            AppliquerValeursParDefaut();
        }

        private void AppliquerValeursParDefaut()
        {
            Angles = false;
            Cotes = false;
            Dessus = false;
            ParMeuble = false;
            Aile = 50;
            Epaisseur = 5;
            Dossier = null;
        }

        public CornieresSpec Copier()
        {
            return (CornieresSpec)MemberwiseClone();
        }
    }

    /// <summary>
    /// Ensemble des données d'entrée d'un calcul de colisage.
    /// </summary>
    public class DonneesColisage
    {
        public DonneesColisage()
        {
            Palette = new PaletteSpec();
            Modeles = new List<ModeleMeuble>();
            Cornieres = new CornieresSpec();
            Cerclage = new CerclageSpec();
            Filmage = new FilmageSpec();
        }

        public PaletteSpec Palette { get; set; }

        /// <summary>Filmage (aucun par défaut).</summary>
        public FilmageSpec Filmage { get; set; }

        /// <summary>Cerclage (aucun par défaut).</summary>
        public CerclageSpec Cerclage { get; set; }

        /// <summary>Cornières de protection (aucune par défaut).</summary>
        public CornieresSpec Cornieres { get; set; }

        /// <summary>Nombre maximum de meubles par palette (champ de l'onglet Colisage). null = pas de limite.</summary>
        public int? MaximumGlobalParPalette { get; set; }

        public List<ModeleMeuble> Modeles { get; set; }
    }

    /// <summary>
    /// Contraintes susceptibles de limiter le nombre de meubles sur une palette.
    /// L'ordre sert d'ordre d'affichage.
    /// </summary>
    [Obfuscation(Exclude = true, ApplyToMembers = true)]
    public enum Contrainte
    {
        MaximumSaisi,
        Surface,
        Hauteur,
        Gerbage,
        Charge,
        CentreGravite
    }

    /// <summary>
    /// Point de départ de la pose sur la palette. Repère SolidWorks, vue de face : X vers la droite, Z vers l'observateur.
    /// Avant = côté Z+, arrière = côté Z−, gauche = côté X−, droit = côté X+.
    /// L'ordre sert d'ordre d'affichage.
    /// </summary>
    [Obfuscation(Exclude = true, ApplyToMembers = true)]
    public enum DepartPose
    {
        Centre,
        CoinAvantGauche,
        CoinAvantDroit,
        CoinArriereGauche,
        CoinArriereDroit
    }

    /// <summary>
    /// Face sur laquelle le colis est posé. Repère du modèle : X = longueur, Y = hauteur, Z = largeur.
    /// Debout = hauteur verticale ; SurLeDos = largeur verticale ; SurLeCote = longueur verticale.
    /// </summary>
    [Obfuscation(Exclude = true, ApplyToMembers = true)]
    public enum OrientationMeuble
    {
        Debout,
        SurLeDos,
        SurLeCote
    }

    /// <summary>D'où vient le maximum demandé pour un modèle.</summary>
    [Obfuscation(Exclude = true, ApplyToMembers = true)]
    public enum SourceMaximum
    {
        Aucun,
        Global,
        Modele,
        GlobalEtModele
    }
}
