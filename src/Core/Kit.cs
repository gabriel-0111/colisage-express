using System;
using System.Reflection;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.Serialization;

namespace CalageMeubles.Core
{
    /// <summary>Un panneau d'un meuble en kit (démonté). Dimensions en mm, poids d'un panneau en kg (0 = inconnu).</summary>
    // Noms enregistrés dans les profils et parametres.json : jamais obscurcis.
    [Obfuscation(Exclude = true, ApplyToMembers = true)]
    [DataContract(Name = "PanneauKit", Namespace = "")]
    public class PanneauKit
    {
        public PanneauKit()
        {
            AppliquerValeursParDefaut();
        }

        [DataMember(Order = 1)] public string Nom { get; set; }
        [DataMember(Order = 2)] public double Longueur { get; set; }
        [DataMember(Order = 3)] public double Largeur { get; set; }
        [DataMember(Order = 4)] public double Epaisseur { get; set; }
        [DataMember(Order = 5)] public int Quantite { get; set; }
        [DataMember(Order = 6)] public double Poids { get; set; }

        [OnDeserializing]
        private void AvantLecture(StreamingContext contexte)
        {
            AppliquerValeursParDefaut();
        }

        private void AppliquerValeursParDefaut()
        {
            Nom = "";
            Quantite = 1;
        }

        public PanneauKit Copier()
        {
            return (PanneauKit)MemberwiseClone();
        }
    }

    /// <summary>Kit en plusieurs cartons : comment ils sont rangés dans l'assemblage SolidWorks.</summary>
    [Obfuscation(Exclude = true, ApplyToMembers = true)]
    public enum DispositionCartons
    {
        /// <summary>Côte à côte, l'un derrière l'autre (selon la largeur).</summary>
        CoteACote,
        /// <summary>Bout à bout (selon la longueur).</summary>
        BoutABout,
        /// <summary>Empilés les uns sur les autres.</summary>
        Empiles
    }

    /// <summary>Forme du carton, selon le code FEFCO.</summary>
    [Obfuscation(Exclude = true, ApplyToMembers = true)]
    public enum StyleCarton
    {
        /// <summary>FEFCO 0201, caisse américaine : les rabats se rejoignent au milieu.</summary>
        CaisseAmericaine,
        /// <summary>FEFCO 0203 : les rabats se recouvrent sur toute la largeur (plus solide, plus de carton).</summary>
        RabatsRecouvrants,
        /// <summary>Série FEFCO 03 : un fond et un couvercle qui s'emboîte par-dessus ; s'ouvre comme une boîte.</summary>
        Couvercle,
        /// <summary>Série FEFCO 04, portefeuille : une seule feuille pliée autour de la pile ; le dessus s'ouvre comme la couverture d'un livre.</summary>
        Livre
    }

    /// <summary>
    /// Colisage d'un meuble en kit : les panneaux empilés à plat, un intercalaire en carton entre deux couches,
    /// le sachet de quincaillerie, puis le carton autour.
    /// </summary>
    // Noms enregistrés dans les profils et parametres.json : jamais obscurcis.
    [Obfuscation(Exclude = true, ApplyToMembers = true)]
    [DataContract(Name = "KitSpec", Namespace = "")]
    public class KitSpec
    {
        public KitSpec()
        {
            AppliquerValeursParDefaut();
        }

        [DataMember(Order = 1)] public string Nom { get; set; }
        [DataMember(Order = 2)] public List<PanneauKit> Panneaux { get; set; }

        /// <summary>Épaisseur d'un intercalaire en carton posé entre deux couches de panneaux (mm).</summary>
        [DataMember(Order = 3)] public double EpaisseurIntercalaire { get; set; }
        /// <summary>Grammage de l'intercalaire (kg/m²).</summary>
        [DataMember(Order = 4)] public double GrammageIntercalaire { get; set; }
        /// <summary>Intercalaires aussi sous la première couche et sur la dernière.</summary>
        [DataMember(Order = 5)] public bool IntercalairesDessusDessous { get; set; }

        [DataMember(Order = 6)] public bool Sachet { get; set; }
        [DataMember(Order = 7)] public double SachetLongueur { get; set; }
        [DataMember(Order = 8)] public double SachetLargeur { get; set; }
        [DataMember(Order = 9)] public double SachetEpaisseur { get; set; }
        [DataMember(Order = 10)] public double SachetPoids { get; set; }

        /// <summary>Jeu entre les panneaux et l'intérieur du carton, de chaque côté (mm).</summary>
        [DataMember(Order = 11)] public double JeuCarton { get; set; }
        /// <summary>Épaisseur du carton ondulé (mm).</summary>
        [DataMember(Order = 12)] public double EpaisseurCarton { get; set; }
        /// <summary>Grammage du carton ondulé (kg/m²).</summary>
        [DataMember(Order = 13)] public double GrammageCarton { get; set; }
        [DataMember(Order = 14)] public StyleCarton Style { get; set; }
        /// <summary>Largeur de la patte de collage du patron (mm).</summary>
        [DataMember(Order = 15)] public double PatteCollage { get; set; }
        /// <summary>Poids maximal d'un carton (kg). 0 = non vérifié.</summary>
        [DataMember(Order = 16)] public double PoidsMax { get; set; }
        /// <summary>Extraction depuis SolidWorks : épaisseur maximale d'un panneau (mm) ; plus épais = autre pièce.</summary>
        [DataMember(Order = 17)] public double ExtractionEpaisseurMax { get; set; }
        /// <summary>Extraction : une pièce dont la plus grande cote ne dépasse pas cette valeur (mm) va dans le sachet. 0 = seulement la Toolbox.</summary>
        [DataMember(Order = 18)] public double ExtractionQuincaillerieMax { get; set; }
        /// <summary>Extraction : le poids de la quincaillerie trouvée remplace celui du sachet.</summary>
        [DataMember(Order = 19)] public bool ExtractionSachet { get; set; }

        /// <summary>Feuille de mousse de protection entre deux couches de panneaux (en plus de l'intercalaire en carton).</summary>
        [DataMember(Order = 20)] public bool Mousse { get; set; }
        /// <summary>Épaisseur d'une feuille de mousse (mm).</summary>
        [DataMember(Order = 21)] public double MousseEpaisseur { get; set; }
        /// <summary>Masse volumique de la mousse (kg/m³).</summary>
        [DataMember(Order = 22)] public double MousseDensite { get; set; }
        /// <summary>Mousse aussi sous la première couche et sur la dernière.</summary>
        [DataMember(Order = 23)] public bool MousseDessusDessous { get; set; }
        /// <summary>Bande de mousse autour de la pile, contre les chants des panneaux (mm). 0 = sans.</summary>
        [DataMember(Order = 24)] public double MousseChants { get; set; }
        /// <summary>Cerclage du carton.</summary>
        [DataMember(Order = 25)] public CerclageCartonSpec Cerclage { get; set; }
        /// <summary>Cales en polystyrène autour du sachet de quincaillerie (et dessus s'il est moins épais que sa couche).</summary>
        [DataMember(Order = 26)] public bool CalesSachet { get; set; }
        /// <summary>Masse volumique du polystyrène (kg/m³).</summary>
        [DataMember(Order = 27)] public double CalesDensite { get; set; }
        /// <summary>Vide le plus étroit à caler (mm) : en dessous, pas de cale.</summary>
        [DataMember(Order = 28)] public double CaleMin { get; set; }
        /// <summary>Réglages de la mise en plan du colis (fenêtre Mise en plan de l'espace Colisage carton).</summary>
        [DataMember(Order = 29)] public MiseEnPlanSpec MiseEnPlan { get; set; }
        /// <summary>Étiquettes du carton (fenêtre Étiquettes de l'espace Colisage carton).</summary>
        [DataMember(Order = 30)] public EtiquettesSpec Etiquettes { get; set; }
        /// <summary>Boîte à couvercle : hauteur des côtés du couvercle (mm) ; 0 = couvercle intégral, sur toute la hauteur du fond.</summary>
        [DataMember(Order = 31)] public double HauteurCouvercle { get; set; }
        /// <summary>Dossier des pièces SolidWorks générées pour l'assemblage du colis (null = dossier par défaut).</summary>
        [DataMember(Order = 32)] public string DossierPieces { get; set; }
        /// <summary>
        /// Sachet plus épais qu'une couche : il peut traverser plusieurs couches superposées, dans un vide libre dans chacune
        /// (intercalaires et mousse découpés à sa place), plutôt que d'être posé sur la pile.
        /// </summary>
        [DataMember(Order = 33)] public bool SachetPlusieursCouches { get; set; }
        /// <summary>Intercalaires en carton entre les couches (et dessus/dessous si demandé) ; faux = aucun, l'épaisseur saisie est gardée.</summary>
        [DataMember(Order = 34)] public bool Intercalaires { get; set; }
        /// <summary>Kit plus lourd que le poids maximal : les panneaux sont répartis dans un deuxième carton (ou plus).</summary>
        [DataMember(Order = 35)] public bool PartagerCartons { get; set; }
        /// <summary>Kit en plusieurs cartons : tous dans le même assemblage SolidWorks (faux = seulement le carton affiché).</summary>
        [DataMember(Order = 36)] public bool AssemblerTousLesCartons { get; set; }
        /// <summary>Espace entre deux cartons dans l'assemblage (mm).</summary>
        [DataMember(Order = 37)] public double EspacementCartons { get; set; }
        [DataMember(Order = 38)] public DispositionCartons Disposition { get; set; }

        [OnDeserializing]
        private void AvantLecture(StreamingContext contexte)
        {
            AppliquerValeursParDefaut();
        }

        private void AppliquerValeursParDefaut()
        {
            Nom = "";
            Panneaux = new List<PanneauKit>();
            EpaisseurIntercalaire = 3;
            GrammageIntercalaire = 0.45;
            IntercalairesDessusDessous = false;
            Sachet = true;
            SachetLongueur = 200;
            SachetLargeur = 150;
            SachetEpaisseur = 30;
            SachetPoids = 0.5;
            JeuCarton = 5;
            EpaisseurCarton = 4;
            GrammageCarton = 0.55;
            Style = StyleCarton.CaisseAmericaine;
            PatteCollage = 35;
            HauteurCouvercle = 0;
            SachetPlusieursCouches = true;
            Intercalaires = true;
            PartagerCartons = true;
            AssemblerTousLesCartons = true;
            EspacementCartons = 200;
            Disposition = DispositionCartons.CoteACote;
            PoidsMax = 30;
            ExtractionEpaisseurMax = 50;
            ExtractionQuincaillerieMax = 250;
            ExtractionSachet = true;
            Mousse = false;
            MousseEpaisseur = 5;
            MousseDensite = 25;
            MousseDessusDessous = false;
            MousseChants = 0;
            Cerclage = new CerclageCartonSpec();
            CalesSachet = false;
            CalesDensite = 20;
            CaleMin = 10;
            MiseEnPlan = new MiseEnPlanSpec();
            Etiquettes = new EtiquettesSpec();
        }

        /// <summary>Épaisseur d'intercalaire effectivement posé entre deux couches (0 si les intercalaires sont désactivés).</summary>
        public double EpaisseurIntercalaireCouches
        {
            get { return Intercalaires && EpaisseurIntercalaire > 0 ? EpaisseurIntercalaire : 0; }
        }

        /// <summary>Épaisseur de mousse effectivement posée entre deux couches (0 si la mousse est désactivée).</summary>
        public double EpaisseurMousseCouches
        {
            get { return Mousse && MousseEpaisseur > 0 ? MousseEpaisseur : 0; }
        }

        /// <summary>Carton n° NumeroCarton sur NombreCartons d'un kit partagé (0 = carton unique) : pour l'étiquette d'expédition. Non enregistré.</summary>
        public int NumeroCarton { get; set; }
        public int NombreCartons { get; set; }

        public KitSpec Copier()
        {
            KitSpec k = (KitSpec)MemberwiseClone();
            k.Panneaux = Panneaux == null ? new List<PanneauKit>() : Panneaux.Select(p => p.Copier()).ToList();
            k.Cerclage = Cerclage == null ? new CerclageCartonSpec() : Cerclage.Copier();
            k.MiseEnPlan = MiseEnPlan == null ? new MiseEnPlanSpec() : MiseEnPlan.Copier();
            k.Etiquettes = Etiquettes == null ? new EtiquettesSpec() : Etiquettes.Copier();
            return k;
        }
    }

    /// <summary>Rectangle posé dans une couche : origine au coin avant gauche, X le long de la longueur, Y vers l'arrière.</summary>
    public class RectangleKit
    {
        public RectangleKit(double x, double y, double longueur, double largeur)
        {
            X = x;
            Y = y;
            Longueur = longueur;
            Largeur = largeur;
        }

        public double X { get; private set; }
        public double Y { get; private set; }
        public double Longueur { get; private set; }
        public double Largeur { get; private set; }
        public double Surface { get { return Longueur * Largeur; } }

        public bool Contient(double l, double w)
        {
            return l <= Longueur + 1e-6 && w <= Largeur + 1e-6;
        }
    }

    public class PanneauPlace
    {
        /// <summary>Numéro du panneau dans la pile (1 = le premier posé).</summary>
        public int Numero { get; set; }
        public PanneauKit Panneau { get; set; }
        public RectangleKit Place { get; set; }
        /// <summary>Le panneau est tourné d'un quart de tour par rapport à sa saisie.</summary>
        public bool Tourne { get; set; }
    }

    public class CoucheKit
    {
        public CoucheKit()
        {
            Panneaux = new List<PanneauPlace>();
            Libres = new List<RectangleKit>();
        }

        public int Numero { get; set; }
        public List<PanneauPlace> Panneaux { get; private set; }
        /// <summary>Zones libres de la couche (à caler, ou où loger le sachet).</summary>
        public List<RectangleKit> Libres { get; private set; }
        /// <summary>Épaisseur de la couche : celle de son panneau le plus épais (mm).</summary>
        public double Epaisseur { get; set; }
        /// <summary>Hauteur du dessous de la couche dans le carton, intercalaires compris (mm).</summary>
        public double Z { get; set; }
        /// <summary>Sachet de quincaillerie logé dans une zone libre de cette couche, ou null.</summary>
        public RectangleKit Sachet { get; set; }
        /// <summary>Le sachet vient de la couche du dessous et traverse aussi celle-ci (il n'est posé qu'une fois, dans la première).</summary>
        public bool SachetSuite { get; set; }
        public double SurfaceOccupee { get { return Panneaux.Sum(p => p.Place.Surface) + (Sachet != null ? Sachet.Surface : 0); } }
    }

    /// <summary>Cale en polystyrène qui bloque le sachet : sa place vue de dessus, la hauteur de son dessous et son épaisseur (mm).</summary>
    public class CaleKit
    {
        public RectangleKit Place { get; set; }
        public double Z { get; set; }
        public double Hauteur { get; set; }
        /// <summary>Numéro de la couche où elle est posée, 0 = sur la pile avec le sachet.</summary>
        public int Couche { get; set; }
        /// <summary>Posée sur le sachet (et non à côté de lui).</summary>
        public bool SurSachet { get; set; }
        public double Volume { get { return Place.Surface * Hauteur / 1e9; } }
    }

    public class CartonKit
    {
        public double InterieurLongueur { get; set; }
        public double InterieurLargeur { get; set; }
        public double InterieurHauteur { get; set; }
        public double ExterieurLongueur { get; set; }
        public double ExterieurLargeur { get; set; }
        public double ExterieurHauteur { get; set; }
        /// <summary>Patron à plat : longueur (les 4 faces et la patte de collage) et hauteur (la face et ses rabats), en mm.</summary>
        public double PatronLongueur { get; set; }
        public double PatronHauteur { get; set; }
        /// <summary>Hauteur d'un rabat du haut ou du bas (mm) ; boîte à couvercle et portefeuille : hauteur des côtés relevés.</summary>
        public double Rabat { get; set; }
        /// <summary>Surface de toutes les feuilles de carton (m²).</summary>
        public double Surface { get; set; }
        public double Poids { get; set; }
        public StyleCarton Style { get; set; }
        /// <summary>Épaisseur de carton de chaque paroi (mm) : aux deux bouts (longueur) et à l'avant comme à l'arrière (largeur).</summary>
        public double ParoiLongueur { get; set; }
        public double ParoiLargeur { get; set; }
        /// <summary>Boîte à couvercle : hauteur extérieure des côtés du couvercle (mm).</summary>
        public double HauteurCouvercle { get; set; }
        /// <summary>Feuilles de carton à découper : une seule, sauf la boîte à couvercle (fond et couvercle).</summary>
        public List<PatronCarton> Patrons { get; set; }
    }

    /// <summary>Une feuille de carton à plat (rectangle de découpe), en mm.</summary>
    public class PatronCarton
    {
        public string Nom { get; set; }
        public double Longueur { get; set; }
        public double Hauteur { get; set; }
        /// <summary>Pour les fonds et couvercles : la partie centrale (longueur × largeur) et la hauteur des côtés relevés.</summary>
        public double CentreLongueur { get; set; }
        public double CentreLargeur { get; set; }
        public double Cotes { get; set; }
        public double Surface { get { return Longueur * Hauteur / 1e6; } }
    }


    public class ResultatKit
    {
        public ResultatKit()
        {
            Couches = new List<CoucheKit>();
            Cales = new List<CaleKit>();
            Erreurs = new List<string>();
            Remarques = new List<string>();
        }

        public List<string> Erreurs { get; private set; }
        public List<string> Remarques { get; private set; }
        public bool Valide { get { return Erreurs.Count == 0; } }

        /// <summary>Encombrement de la pile : longueur et largeur de la plus grande couche, hauteur intercalaires et sachet compris.</summary>
        public double Longueur { get; set; }
        public double Largeur { get; set; }
        public double Hauteur { get; set; }
        public List<CoucheKit> Couches { get; private set; }
        public int NombrePanneaux { get; set; }

        public int NombreIntercalaires { get; set; }
        public double SurfaceIntercalaires { get; set; }

        /// <summary>Feuilles de mousse entre les couches (et dessus/dessous), de la taille de la pile.</summary>
        public int NombreMousses { get; set; }
        public double SurfaceMousses { get; set; }
        /// <summary>Bande de mousse autour de la pile (mm), 0 = sans.</summary>
        public double MousseChants { get; set; }
        /// <summary>Volume de mousse, feuilles et chants (m³).</summary>
        public double VolumeMousse { get; set; }
        public double PoidsMousse { get; set; }
        /// <summary>Pile et mousse des chants : ce que le carton entoure (mm).</summary>
        public double EncombrementLongueur { get { return Longueur + 2 * MousseChants; } }
        public double EncombrementLargeur { get { return Largeur + 2 * MousseChants; } }

        public ResultatCerclageCarton Cerclage { get; set; }
        public double PoidsCerclage { get; set; }

        /// <summary>Cales en polystyrène autour du sachet.</summary>
        public List<CaleKit> Cales { get; private set; }
        public double VolumeCales { get; set; }
        public double PoidsCales { get; set; }

        /// <summary>Sachet logé dans une couche (CoucheSachet ≥ 0) ou posé sur la pile (SachetDessus).</summary>
        public int CoucheSachet { get; set; }
        /// <summary>Nombre de couches que le sachet traverse, à partir de CoucheSachet (1 = une seule ; 0 = pas dans les couches).</summary>
        public int CouchesSachet { get; set; }
        public bool SachetDessus { get; set; }

        /// <summary>
        /// Découpe à faire dans l'intercalaire et la mousse posés sur la couche d'indice « dessous » (0 = la première),
        /// quand le sachet passe d'une couche à l'autre ; null sinon.
        /// </summary>
        public RectangleKit TrouSeparation(int dessous)
        {
            if (CouchesSachet < 2 || dessous < CoucheSachet || dessous > CoucheSachet + CouchesSachet - 2 || dessous + 1 >= Couches.Count)
                return null;
            return Couches[CoucheSachet].Sachet;
        }

        /// <summary>Un rectangle l × w (mm, coin avant gauche en 0 ; 0) moins un trou : jusqu'à quatre morceaux autour du trou.</summary>
        public static List<RectangleKit> AutourDuTrou(double l, double w, RectangleKit trou)
        {
            List<RectangleKit> l2 = new List<RectangleKit>();
            if (trou == null)
            {
                l2.Add(new RectangleKit(0, 0, l, w));
                return l2;
            }
            double x0 = Math.Max(0, trou.X), x1 = Math.Min(l, trou.X + trou.Longueur), y0 = Math.Max(0, trou.Y), y1 = Math.Min(w, trou.Y + trou.Largeur);
            foreach (RectangleKit r in new[]
            {
                new RectangleKit(0, 0, l, y0), new RectangleKit(0, y1, l, w - y1),
                new RectangleKit(0, y0, x0, y1 - y0), new RectangleKit(x1, y0, l - x1, y1 - y0)
            })
                if (r.Longueur > 1e-6 && r.Largeur > 1e-6)
                    l2.Add(r);
            return l2;
        }
        /// <summary>Hauteur du dessous du sachet quand il est posé sur la pile (mm).</summary>
        public double ZSachet { get; set; }

        public double PoidsPanneaux { get; set; }
        public double PoidsIntercalaires { get; set; }
        public double PoidsSachet { get; set; }
        public double PoidsTotal { get; set; }
        public bool PoidsPanneauxInconnu { get; set; }
        public bool TropLourd { get; set; }
        public CartonKit Carton { get; set; }
    }

    /// <summary>
    /// Empilage optimisé des panneaux d'un kit. Les panneaux sont posés à plat, les plus grands en bas.
    /// Le fond de la pile a la taille du plus grand panneau ; les petits panneaux se rangent côte à côte dans une même couche
    /// (découpe en rectangles libres) quand c'est possible, de préférence avec des panneaux de même épaisseur.
    /// Un intercalaire en carton sépare deux couches. Le sachet de quincaillerie va dans une zone libre assez grande et
    /// assez épaisse ; sinon il est posé sur la pile.
    /// </summary>
    public static class CalculKit
    {
        public const double MaxDimension = 10000;
        /// <summary>Épaisseur minimale d'une cale posée sur le sachet (mm) : plus fin, le vide n'est pas calé.</summary>
        public const double EpaisseurCaleDessusMin = 5;
        public const int MaxPanneaux = 500;

        public static List<string> Verifier(KitSpec k)
        {
            List<string> e = new List<string>();
            if (k == null || k.Panneaux == null || k.Panneaux.Count == 0)
            {
                e.Add(Langue.T("Ajoutez au moins un panneau dans le tableau de l'onglet Panneaux."));
                return e;
            }
            for (int i = 0; i < k.Panneaux.Count; i++)
            {
                PanneauKit p = k.Panneaux[i];
                string nom = string.IsNullOrWhiteSpace(p.Nom) ? string.Format(Langue.T("ligne {0}"), i + 1) : string.Format(Langue.T("« {0} »"), p.Nom.Trim());
                if (!(p.Longueur > 0) || !(p.Largeur > 0) || !(p.Epaisseur > 0))
                    e.Add(string.Format(Langue.T("Panneau {0} : la longueur, la largeur et l'épaisseur doivent être supérieures à 0."), nom));
                else if (p.Longueur > MaxDimension || p.Largeur > MaxDimension || p.Epaisseur > 1000)
                    e.Add(string.Format(Langue.T("Panneau {0} : dimensions trop grandes (vérifiez les unités)."), nom));
                if (p.Quantite < 0)
                    e.Add(string.Format(Langue.T("Panneau {0} : la quantité ne peut pas être négative."), nom));
                if (p.Poids < 0)
                    e.Add(string.Format(Langue.T("Panneau {0} : le poids ne peut pas être négatif."), nom));
            }
            int total = k.Panneaux.Where(p => p.Quantite > 0).Sum(p => p.Quantite);
            if (total == 0 && e.Count == 0)
                e.Add(Langue.T("Aucun panneau à emballer : toutes les quantités sont à 0."));
            if (total > MaxPanneaux)
                e.Add(string.Format(Langue.T("Trop de panneaux pour un seul carton ({0}, au plus {1})."), total, MaxPanneaux));
            if (k.EpaisseurIntercalaire < 0 || k.EpaisseurIntercalaire > 50)
                e.Add(Langue.T("Intercalaires : l'épaisseur doit être comprise entre 0 et 50 mm."));
            if (k.GrammageIntercalaire < 0 || k.GrammageCarton < 0)
                e.Add(Langue.T("Le grammage du carton ne peut pas être négatif."));
            if (k.Sachet && (!(k.SachetLongueur > 0) || !(k.SachetLargeur > 0) || !(k.SachetEpaisseur > 0)))
                e.Add(Langue.T("Sachet de quincaillerie : la longueur, la largeur et l'épaisseur doivent être supérieures à 0."));
            if (k.Sachet && k.SachetPoids < 0)
                e.Add(Langue.T("Sachet de quincaillerie : le poids ne peut pas être négatif."));
            if (k.JeuCarton < 0 || k.EpaisseurCarton < 0 || k.PatteCollage < 0 || k.PoidsMax < 0)
                e.Add(Langue.T("Carton : le jeu, l'épaisseur, la patte de collage et le poids maximal doivent être positifs ou nuls."));
            if (k.EspacementCartons < 0 || k.EspacementCartons > 10000 || double.IsNaN(k.EspacementCartons))
                e.Add(Langue.T("Assemblage : l'espacement entre les cartons doit être compris entre 0 et 10 000 mm."));
            if (k.HauteurCouvercle < 0 || k.HauteurCouvercle > 5000 || double.IsNaN(k.HauteurCouvercle))
                e.Add(Langue.T("Carton : la hauteur du couvercle doit être comprise entre 0 (couvercle intégral) et 5 000 mm."));
            if (k.EpaisseurCarton > 30)
                e.Add(Langue.T("Carton : l'épaisseur ne peut pas dépasser 30 mm."));
            if (k.Mousse && (!(k.MousseEpaisseur > 0) || k.MousseEpaisseur > 100))
                e.Add(Langue.T("Mousse : l'épaisseur doit être comprise entre 0 et 100 mm (0 exclu)."));
            if (k.MousseDensite < 0 || k.MousseDensite > 500)
                e.Add(Langue.T("Mousse : la masse volumique doit être comprise entre 0 et 500 kg/m³."));
            if (k.MousseChants < 0 || k.MousseChants > 200)
                e.Add(Langue.T("Mousse des chants : l'épaisseur doit être comprise entre 0 et 200 mm."));
            if (k.CalesDensite < 0 || k.CalesDensite > 200)
                e.Add(Langue.T("Cales en polystyrène : la masse volumique doit être comprise entre 0 et 200 kg/m³."));
            if (k.CaleMin < 0 || k.CaleMin > 500)
                e.Add(Langue.T("Cales en polystyrène : le vide minimal à caler doit être compris entre 0 et 500 mm."));
            e.AddRange(CalculCerclageCarton.Verifier(k.Cerclage));
            return e;
        }

        private class Piece
        {
            public int Ordre;
            public PanneauKit Panneau;
            public double L, W, T;
            public bool Tourne;
        }

        private class Couche
        {
            public CoucheKit Sortie = new CoucheKit();
            public List<RectangleKit> Libres = new List<RectangleKit>();
        }

        public static ResultatKit Calculer(KitSpec k)
        {
            ResultatKit r = new ResultatKit();
            r.Erreurs.AddRange(Verifier(k));
            if (!r.Valide)
                return r;

            // Panneaux à plat, côté le plus long en longueur.
            List<Piece> pieces = new List<Piece>();
            int ordre = 0;
            foreach (PanneauKit p in k.Panneaux.Where(p => p.Quantite > 0))
                for (int i = 0; i < p.Quantite; i++)
                {
                    bool tourne = p.Largeur > p.Longueur;
                    pieces.Add(new Piece
                    {
                        Ordre = ordre++, Panneau = p, T = p.Epaisseur, Tourne = tourne,
                        L = Math.Max(p.Longueur, p.Largeur), W = Math.Min(p.Longueur, p.Largeur)
                    });
                }
            double fondL = pieces.Max(x => x.L), fondW = pieces.Max(x => x.W);
            // Entre deux couches : la feuille de mousse (contre les panneaux du dessous) puis l'intercalaire en carton.
            double ei = k.EpaisseurIntercalaireCouches, em = k.EpaisseurMousseCouches;
            double e = ei + em;
            // Au fond et sur le dessus : intercalaire et mousse seulement si demandés (la mousse toujours contre les panneaux).
            double extremite = (k.IntercalairesDessusDessous ? ei : 0) + (k.MousseDessusDessous ? em : 0);

            // Plusieurs ordres de pose sont essayés ; on garde la pile la moins haute, puis celle qui a le moins de couches.
            List<Couche> couches = null;
            double meilleureHauteur = double.MaxValue;
            foreach (List<Piece> ordrePose in new[]
            {
                pieces.OrderByDescending(x => Math.Round(x.L * x.W)).ThenByDescending(x => x.T).ThenBy(x => x.Ordre).ToList(),
                pieces.OrderByDescending(x => x.L).ThenByDescending(x => x.W).ThenByDescending(x => x.T).ThenBy(x => x.Ordre).ToList(),
                pieces.OrderByDescending(x => x.W).ThenByDescending(x => x.L).ThenByDescending(x => x.T).ThenBy(x => x.Ordre).ToList(),
                pieces.OrderByDescending(x => x.T).ThenByDescending(x => Math.Round(x.L * x.W)).ThenBy(x => x.Ordre).ToList()
            })
            {
                List<Couche> essai = Empiler(ordrePose, fondL, fondW, e);
                double h = essai.Sum(c => c.Sortie.Epaisseur) + (essai.Count - 1) * e;
                if (couches == null || h < meilleureHauteur - 1e-6)
                {
                    couches = essai;
                    meilleureHauteur = h;
                }
            }
            // Les plus grands panneaux en bas, puis les couches les plus pleines : la pile est plus stable.
            couches = couches.OrderByDescending(c => Math.Round(c.Sortie.Panneaux.Max(p => p.Place.Surface)))
                .ThenByDescending(c => c.Sortie.Panneaux.Sum(p => p.Place.Surface)).ToList();
            // Sachet : dans la zone libre la plus juste d'une couche assez épaisse, sinon sur la pile.
            r.CoucheSachet = -1;
            if (k.Sachet)
            {
                double sl = Math.Max(k.SachetLongueur, k.SachetLargeur), sw = Math.Min(k.SachetLongueur, k.SachetLargeur);
                Couche choisie = null;
                RectangleKit zone = null;
                bool zoneTournee = false;
                double plusPetitReste = double.MaxValue;
                foreach (Couche c in couches.Where(c => c.Sortie.Epaisseur >= k.SachetEpaisseur - 1e-9))
                {
                    bool tourne;
                    double reste;
                    RectangleKit rect = MeilleurRectangle(c.Libres, sl, sw, out tourne, out reste);
                    if (rect != null && reste < plusPetitReste)
                    {
                        choisie = c;
                        zone = rect;
                        zoneTournee = tourne;
                        plusPetitReste = reste;
                    }
                }
                if (choisie != null)
                {
                    double l = zoneTournee ? sw : sl, w = zoneTournee ? sl : sw;
                    choisie.Sortie.Sachet = new RectangleKit(zone.X, zone.Y, l, w);
                    List<RectangleKit> avant = new List<RectangleKit>(choisie.Libres);
                    Decouper(choisie.Libres, zone, l, w);
                    r.CoucheSachet = couches.IndexOf(choisie);
                    r.CouchesSachet = 1;
                    if (k.CalesSachet)
                    {
                        // Le reste de la zone du sachet est rempli de polystyrène, de l'épaisseur de la couche.
                        foreach (RectangleKit reste in choisie.Libres.Where(x => !avant.Contains(x)).ToList())
                            if (Math.Min(reste.Longueur, reste.Largeur) >= k.CaleMin - 1e-9)
                            {
                                r.Cales.Add(new CaleKit { Place = reste, Hauteur = choisie.Sortie.Epaisseur, Couche = r.CoucheSachet + 1 });
                                choisie.Libres.Remove(reste);
                            }
                        // Sachet moins épais que la couche : une cale par-dessus.
                        double dessus = choisie.Sortie.Epaisseur - k.SachetEpaisseur;
                        if (dessus >= EpaisseurCaleDessusMin - 1e-9)
                            r.Cales.Add(new CaleKit { Place = choisie.Sortie.Sachet, Hauteur = dessus, SurSachet = true, Couche = r.CoucheSachet + 1 });
                    }
                }
                else if (!(k.SachetPlusieursCouches && SachetTraversant(k, couches, e, r, sl, sw)))
                {
                    r.SachetDessus = true;
                    if (sl > fondL + 1e-6 || sw > fondW + 1e-6)
                        r.Remarques.Add(Langue.T("Le sachet de quincaillerie est plus grand que le plus grand panneau : le carton est agrandi pour lui."));
                }
            }

            // Hauteurs et numéros, de bas en haut.
            double z = extremite, zSachetBas = 0;
            int numero = 1;
            for (int i = 0; i < couches.Count; i++)
            {
                CoucheKit c = couches[i].Sortie;
                c.Numero = i + 1;
                c.Z = z;
                // Dans la couche : de l'avant vers l'arrière, puis de gauche à droite.
                foreach (PanneauPlace p in c.Panneaux.OrderBy(p => Math.Round(p.Place.Y, 3)).ThenBy(p => p.Place.X).ToList())
                    p.Numero = numero++;
                c.Panneaux.Sort((a, b) => a.Numero.CompareTo(b.Numero));
                c.Libres.AddRange(couches[i].Libres.Where(lb => lb.Longueur >= 1 && lb.Largeur >= 1));
                if (i == r.CoucheSachet)
                    zSachetBas = z;
                foreach (CaleKit cale in r.Cales.Where(x => x.Couche == c.Numero))
                    cale.Z = cale.SurSachet ? zSachetBas + k.SachetEpaisseur : z;
                z += c.Epaisseur;
                if (i < couches.Count - 1)
                    z += e;
                r.Couches.Add(c);
            }
            int intercalaires = Math.Max(0, couches.Count - 1), mousses = intercalaires;
            if (r.SachetDessus)
            {
                z += e;
                intercalaires++;
                mousses++;
                r.ZSachet = z;
                z += k.SachetEpaisseur;
            }
            z += extremite;
            if (k.IntercalairesDessusDessous)
                intercalaires += 2;
            if (k.MousseDessusDessous)
                mousses += 2;
            if (ei <= 0)
                intercalaires = 0;
            if (em <= 0)
                mousses = 0;

            r.NombrePanneaux = pieces.Count;
            r.Longueur = fondL;
            r.Largeur = fondW;
            if (r.SachetDessus)
            {
                r.Longueur = Math.Max(r.Longueur, Math.Max(k.SachetLongueur, k.SachetLargeur));
                r.Largeur = Math.Max(r.Largeur, Math.Min(k.SachetLongueur, k.SachetLargeur));
            }
            r.Hauteur = z;
            if (r.SachetDessus && k.CalesSachet)
            {
                // Sachet au milieu du dessus de la pile : un cadre de polystyrène de son épaisseur le bloque jusqu'aux bords.
                double sl = Math.Max(k.SachetLongueur, k.SachetLargeur), sw = Math.Min(k.SachetLongueur, k.SachetLargeur);
                double x0 = (r.Longueur - sl) / 2, y0 = (r.Largeur - sw) / 2;
                foreach (RectangleKit rect in new[]
                {
                    new RectangleKit(0, 0, r.Longueur, y0), new RectangleKit(0, y0 + sw, r.Longueur, r.Largeur - y0 - sw),
                    new RectangleKit(0, y0, x0, sw), new RectangleKit(x0 + sl, y0, r.Longueur - x0 - sl, sw)
                })
                    if (Math.Min(rect.Longueur, rect.Largeur) >= Math.Max(1, k.CaleMin) - 1e-9)
                        r.Cales.Add(new CaleKit { Place = rect, Z = r.ZSachet, Hauteur = k.SachetEpaisseur, Couche = 0 });
            }
            r.VolumeCales = r.Cales.Sum(c => c.Volume);
            r.PoidsCales = r.VolumeCales * k.CalesDensite;
            r.NombreIntercalaires = intercalaires;
            // Sachet traversant : intercalaire et mousse découpés à sa place entre les couches qu'il traverse.
            double trous = r.CouchesSachet > 1 ? (r.CouchesSachet - 1) * r.Couches[r.CoucheSachet].Sachet.Surface : 0;
            r.SurfaceIntercalaires = intercalaires > 0 ? (intercalaires * r.Longueur * r.Largeur - trous) / 1e6 : 0;
            r.NombreMousses = mousses;
            r.SurfaceMousses = mousses > 0 ? (mousses * r.Longueur * r.Largeur - trous) / 1e6 : 0;
            r.MousseChants = Math.Max(0, k.MousseChants);
            double volumeChants = r.Hauteur * (r.EncombrementLongueur * r.EncombrementLargeur - r.Longueur * r.Largeur) / 1e9;
            r.VolumeMousse = r.SurfaceMousses * em / 1000 + volumeChants;
            r.PoidsMousse = r.VolumeMousse * k.MousseDensite;

            r.PoidsPanneaux = pieces.Sum(x => x.Panneau.Poids);
            r.PoidsPanneauxInconnu = pieces.Any(x => x.Panneau.Poids <= 0);
            r.PoidsIntercalaires = r.SurfaceIntercalaires * k.GrammageIntercalaire;
            r.PoidsSachet = k.Sachet ? k.SachetPoids : 0;
            r.Carton = Carton(k, r.EncombrementLongueur, r.EncombrementLargeur, r.Hauteur);
            double avantCerclage = r.PoidsPanneaux + r.PoidsIntercalaires + r.PoidsMousse + r.PoidsSachet + r.PoidsCales + r.Carton.Poids;
            r.Cerclage = CalculCerclageCarton.Calculer(k.Cerclage, r.Carton, avantCerclage);
            r.PoidsCerclage = r.Cerclage.Poids;
            r.PoidsTotal = avantCerclage + r.PoidsCerclage;
            r.TropLourd = k.PoidsMax > 0 && r.PoidsTotal > k.PoidsMax + 1e-9;

            if (r.PoidsPanneauxInconnu)
                r.Remarques.Add(Langue.T("Poids inconnu (0 kg) pour au moins un panneau : le poids total est sous-estimé."));
            if (r.TropLourd)
                r.Remarques.Add(string.Format(Langue.Culture, Langue.T("Le carton pèse {0:0.0} kg, plus que le maximum de {1:0.0} kg : partagez le kit en plusieurs cartons."),
                    r.PoidsTotal, k.PoidsMax));
            double vides = r.Couches.Sum(c => c.Libres.Sum(lb => lb.Surface)) / 1e6;
            if (vides > 0.0005)
                r.Remarques.Add(string.Format(Langue.Culture, Langue.T("{0:0.00} m² de zones libres dans les couches : calez-les avec des chutes de carton de la même épaisseur."), vides));
            return r;
        }

        /// <summary>Carton autour de la pile : dimensions intérieures et extérieures, patron à plat, surface et poids.</summary>
        public static CartonKit Carton(KitSpec k, double longueur, double largeur, double hauteur)
        {
            CartonKit c = new CartonKit();
            double j = k.JeuCarton, ep = k.EpaisseurCarton;
            c.InterieurLongueur = longueur + 2 * j;
            c.InterieurLargeur = largeur + 2 * j;
            c.InterieurHauteur = hauteur + 2 * j;
            double li = c.InterieurLongueur, wi = c.InterieurLargeur, hi = c.InterieurHauteur;
            c.Style = k.Style;
            c.Patrons = new List<PatronCarton>();
            switch (k.Style)
            {
                case StyleCarton.Couvercle:
                {
                    // Fond : plateau aux côtés relevés sur toute la hauteur. Couvercle : même forme, un peu plus grand, emboîté par-dessus.
                    // Sur les côtés, le carton est donc double (fond + couvercle) là où le couvercle descend.
                    c.ParoiLongueur = c.ParoiLargeur = 2 * ep;
                    double cotesFond = hi + ep;
                    c.HauteurCouvercle = k.HauteurCouvercle > 0 && k.HauteurCouvercle < hi + 2 * ep ? k.HauteurCouvercle : hi + 2 * ep;
                    double cotesCouvercle = c.HauteurCouvercle;
                    c.Patrons.Add(Plateau(Langue.T("Fond"), li, wi, cotesFond));
                    c.Patrons.Add(Plateau(Langue.T("Couvercle"), li + 2 * ep, wi + 2 * ep, cotesCouvercle));
                    c.Rabat = cotesFond;
                    break;
                }
                case StyleCarton.Livre:
                {
                    // Portefeuille : en travers, le fond, le dos (charnière), le dessus et le rabat avant ;
                    // en long, les rabats d'extrémité du fond et du dessus se replient l'un sur l'autre aux deux bouts.
                    c.ParoiLongueur = 2 * ep;
                    c.ParoiLargeur = ep;
                    c.Rabat = hi + ep;
                    c.Patrons.Add(new PatronCarton
                    {
                        Nom = Langue.T("Portefeuille"),
                        Longueur = li + 2 * ep + 2 * c.Rabat,
                        Hauteur = 2 * (wi + ep) + 2 * c.Rabat,
                        CentreLongueur = li + 2 * ep,
                        CentreLargeur = wi + ep,
                        Cotes = c.Rabat
                    });
                    break;
                }
                default:
                {
                    // Patron FEFCO : 4 faces côte à côte (un pli par épaisseur de carton) et la patte de collage ;
                    // en hauteur, la face et un rabat en haut et en bas.
                    c.ParoiLongueur = c.ParoiLargeur = ep;
                    c.Rabat = (k.Style == StyleCarton.RabatsRecouvrants ? wi : wi / 2) + ep;
                    c.Patrons.Add(new PatronCarton
                    {
                        Nom = Langue.T("Caisse"),
                        Longueur = 2 * (li + wi) + 4 * ep + k.PatteCollage,
                        Hauteur = hi + 2 * ep + 2 * c.Rabat
                    });
                    break;
                }
            }
            c.ExterieurLongueur = li + 2 * c.ParoiLongueur;
            c.ExterieurLargeur = wi + 2 * c.ParoiLargeur;
            c.ExterieurHauteur = hi + 2 * ep;
            c.PatronLongueur = c.Patrons[0].Longueur;
            c.PatronHauteur = c.Patrons[0].Hauteur;
            c.Surface = c.Patrons.Sum(p => p.Surface);
            c.Poids = c.Surface * k.GrammageCarton;
            return c;
        }

        /// <summary>Plateau à plat : un rectangle central et quatre côtés relevés (coins rabattus à l'intérieur).</summary>
        private static PatronCarton Plateau(string nom, double l, double w, double cotes)
        {
            return new PatronCarton { Nom = nom, Longueur = l + 2 * cotes, Hauteur = w + 2 * cotes, CentreLongueur = l, CentreLargeur = w, Cotes = cotes };
        }

        /// <summary>Pose les panneaux dans l'ordre donné : chacun va dans la couche où il fait le moins monter la pile, sinon dans une nouvelle couche.</summary>
        private static List<Couche> Empiler(List<Piece> ordre, double fondL, double fondW, double e)
        {
            List<Couche> couches = new List<Couche>();
            foreach (Piece x in ordre)
            {
                Couche meilleure = null;
                RectangleKit meilleurRect = null;
                bool meilleurTourne = false;
                double meilleurCout = double.MaxValue, meilleurEcart = double.MaxValue, meilleurReste = double.MaxValue;
                foreach (Couche c in couches)
                {
                    bool tourne;
                    double reste;
                    RectangleKit rect = MeilleurRectangle(c.Libres, x.L, x.W, out tourne, out reste);
                    if (rect == null)
                        continue;
                    double cout = Math.Max(0, x.T - c.Sortie.Epaisseur);
                    double ecart = Math.Abs(x.T - c.Sortie.Epaisseur);
                    if (cout < meilleurCout - 1e-9 || (Math.Abs(cout - meilleurCout) < 1e-9 && (ecart < meilleurEcart - 1e-9
                        || (Math.Abs(ecart - meilleurEcart) < 1e-9 && reste < meilleurReste))))
                    {
                        meilleure = c;
                        meilleurRect = rect;
                        meilleurTourne = tourne;
                        meilleurCout = cout;
                        meilleurEcart = ecart;
                        meilleurReste = reste;
                    }
                }
                // Une nouvelle couche coûte l'épaisseur du panneau et un intercalaire.
                if (meilleure == null || meilleurCout >= x.T + e - 1e-9)
                {
                    meilleure = new Couche();
                    meilleure.Libres.Add(new RectangleKit(0, 0, fondL, fondW));
                    couches.Add(meilleure);
                    meilleurRect = meilleure.Libres[0];
                    meilleurTourne = false;
                }
                double l = meilleurTourne ? x.W : x.L, w = meilleurTourne ? x.L : x.W;
                RectangleKit place = new RectangleKit(meilleurRect.X, meilleurRect.Y, l, w);
                Decouper(meilleure.Libres, meilleurRect, l, w);
                meilleure.Sortie.Panneaux.Add(new PanneauPlace { Panneau = x.Panneau, Place = place, Tourne = x.Tourne ^ meilleurTourne });
                meilleure.Sortie.Epaisseur = Math.Max(meilleure.Sortie.Epaisseur, x.T);
            }
            return couches;
        }

        /// <summary>
        /// Sachet plus épais qu'une couche : cherche une place l × w libre dans plusieurs couches superposées dont l'épaisseur
        /// (séparations comprises) suffit. Préfère le moins de couches, puis le moins de vide au-dessus du sachet, puis le moins
        /// de surface perdue. La place est retirée des zones libres de chaque couche ; cales autour et dessus si demandées.
        /// </summary>
        private static bool SachetTraversant(KitSpec k, List<Couche> couches, double e, ResultatKit r, double sl, double sw)
        {
            int debut = -1, nombre = 0;
            RectangleKit place = null;
            double meilleurExces = double.MaxValue, meilleurePerte = double.MaxValue, hauteur = 0;
            for (int i = 0; i < couches.Count; i++)
            {
                double h = 0;
                for (int j = i; j < couches.Count; j++)
                {
                    h += couches[j].Sortie.Epaisseur + (j > i ? e : 0);
                    if (h < k.SachetEpaisseur - 1e-9)
                        continue;
                    int n = j - i + 1;
                    if (n < 2 || (place != null && n > nombre))
                        break;
                    List<Couche> tranche = couches.GetRange(i, n);
                    double exces = h - k.SachetEpaisseur;
                    foreach (Couche c in tranche)
                        foreach (RectangleKit zone in c.Libres)
                            for (int s = 0; s < 2; s++)
                            {
                                double l = s == 0 ? sl : sw, w = s == 0 ? sw : sl;
                                foreach (double x in new[] { zone.X, zone.X + zone.Longueur - l })
                                    foreach (double y in new[] { zone.Y, zone.Y + zone.Largeur - w })
                                    {
                                        RectangleKit p = new RectangleKit(x, y, l, w);
                                        double perte = 0;
                                        bool libre = true;
                                        foreach (Couche t in tranche)
                                        {
                                            RectangleKit q = t.Libres.FirstOrDefault(z => Dedans(p, z));
                                            if (q == null)
                                            {
                                                libre = false;
                                                break;
                                            }
                                            perte += q.Surface - p.Surface;
                                        }
                                        if (!libre)
                                            continue;
                                        if (place == null || n < nombre || (n == nombre && (exces < meilleurExces - 1e-6
                                            || (Math.Abs(exces - meilleurExces) < 1e-6 && perte < meilleurePerte - 1e-6))))
                                        {
                                            place = p;
                                            debut = i;
                                            nombre = n;
                                            meilleurExces = exces;
                                            meilleurePerte = perte;
                                            hauteur = h;
                                        }
                                    }
                            }
                    break;
                }
            }
            if (place == null)
                return false;

            r.CoucheSachet = debut;
            r.CouchesSachet = nombre;
            for (int i = debut; i < debut + nombre; i++)
            {
                Couche t = couches[i];
                RectangleKit q = t.Libres.First(z => Dedans(place, z));
                List<RectangleKit> morceaux = Retirer(t.Libres, q, place);
                t.Sortie.Sachet = new RectangleKit(place.X, place.Y, place.Longueur, place.Largeur);
                t.Sortie.SachetSuite = i > debut;
                if (k.CalesSachet)
                    foreach (RectangleKit m in morceaux)
                        if (Math.Min(m.Longueur, m.Largeur) >= k.CaleMin - 1e-9)
                        {
                            r.Cales.Add(new CaleKit { Place = m, Hauteur = t.Sortie.Epaisseur, Couche = i + 1 });
                            t.Libres.Remove(m);
                        }
            }
            double dessus = hauteur - k.SachetEpaisseur;
            if (k.CalesSachet && dessus >= EpaisseurCaleDessusMin - 1e-9)
                r.Cales.Add(new CaleKit { Place = couches[debut].Sortie.Sachet, Hauteur = dessus, SurSachet = true, Couche = debut + nombre });
            return true;
        }

        private static bool Dedans(RectangleKit p, RectangleKit q)
        {
            return p.X >= q.X - 1e-6 && p.Y >= q.Y - 1e-6 && p.X + p.Longueur <= q.X + q.Longueur + 1e-6 && p.Y + p.Largeur <= q.Y + q.Largeur + 1e-6;
        }

        /// <summary>Retire la place p de la zone libre q : les bandes à gauche et à droite (toute la profondeur), devant et derrière. Rend les nouveaux morceaux.</summary>
        private static List<RectangleKit> Retirer(List<RectangleKit> libres, RectangleKit q, RectangleKit p)
        {
            libres.Remove(q);
            List<RectangleKit> morceaux = new List<RectangleKit>();
            foreach (RectangleKit n in new[]
            {
                new RectangleKit(q.X, q.Y, p.X - q.X, q.Largeur),
                new RectangleKit(p.X + p.Longueur, q.Y, q.X + q.Longueur - p.X - p.Longueur, q.Largeur),
                new RectangleKit(p.X, q.Y, p.Longueur, p.Y - q.Y),
                new RectangleKit(p.X, p.Y + p.Largeur, p.Longueur, q.Y + q.Largeur - p.Y - p.Largeur)
            })
                if (n.Longueur > 1e-6 && n.Largeur > 1e-6)
                {
                    libres.Add(n);
                    morceaux.Add(n);
                }
            return morceaux;
        }

        /// <summary>Zone libre la plus juste (moins de surface perdue) pour un rectangle l × w, tourné ou non.</summary>
        private static RectangleKit MeilleurRectangle(List<RectangleKit> libres, double l, double w, out bool tourne, out double reste)
        {
            RectangleKit meilleur = null;
            tourne = false;
            reste = double.MaxValue;
            double meilleurCote = double.MaxValue;
            foreach (RectangleKit r in libres)
                for (int s = 0; s < 2; s++)
                {
                    double a = s == 0 ? l : w, b = s == 0 ? w : l;
                    if (!r.Contient(a, b))
                        continue;
                    double perte = r.Surface - a * b;
                    double cote = Math.Min(r.Longueur - a, r.Largeur - b);
                    if (perte < reste - 1e-6 || (Math.Abs(perte - reste) < 1e-6 && cote < meilleurCote))
                    {
                        meilleur = r;
                        tourne = s == 1;
                        reste = perte;
                        meilleurCote = cote;
                    }
                }
            return meilleur;
        }

        /// <summary>Découpe guillotine : le reste du rectangle devient deux zones libres, la plus grande possible d'un seul tenant.</summary>
        private static void Decouper(List<RectangleKit> libres, RectangleKit r, double l, double w)
        {
            libres.Remove(r);
            double resteL = r.Longueur - l, resteW = r.Largeur - w;
            // Coupe le long de la longueur (bande à droite sur toute la largeur) ou de la largeur (bande à l'arrière sur toute la longueur).
            RectangleKit a1 = new RectangleKit(r.X + l, r.Y, resteL, r.Largeur), b1 = new RectangleKit(r.X, r.Y + w, l, resteW);
            RectangleKit a2 = new RectangleKit(r.X + l, r.Y, resteL, w), b2 = new RectangleKit(r.X, r.Y + w, r.Longueur, resteW);
            bool premiere = Math.Max(a1.Surface, b1.Surface) >= Math.Max(a2.Surface, b2.Surface);
            foreach (RectangleKit n in premiere ? new[] { a1, b1 } : new[] { a2, b2 })
                if (n.Longueur > 1e-6 && n.Largeur > 1e-6)
                    libres.Add(n);
        }
    }
}
