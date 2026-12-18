using System;
using System.Reflection;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Runtime.Serialization;
using System.Text;

namespace CalageMeubles.Core
{
    /// <summary>Format des feuilles de la mise en plan.</summary>
    [Obfuscation(Exclude = true, ApplyToMembers = true)]
    public enum FormatFeuille
    {
        A3Paysage,
        A4Paysage,
        /// <summary>Format du modèle de mise en plan par défaut de SolidWorks, sans le changer.</summary>
        Modele
    }

    /// <summary>Réglages de l'onglet Mise en plan.</summary>
    // Noms enregistrés dans les profils et parametres.json : jamais obscurcis.
    [Obfuscation(Exclude = true, ApplyToMembers = true)]
    [DataContract(Name = "MiseEnPlan", Namespace = "")]
    public class MiseEnPlanSpec
    {
        public MiseEnPlanSpec()
        {
            AppliquerValeursParDefaut();
        }

        /// <summary>Vues de face, de dessus, de droite et en 3D, cotées.</summary>
        [DataMember(Order = 1)] public bool VuesEnsemble { get; set; }
        /// <summary>Plan de chaque couche, meubles numérotés dans l'ordre de pose.</summary>
        [DataMember(Order = 2)] public bool PlanCouches { get; set; }
        /// <summary>Étapes de préparation, dans l'ordre.</summary>
        [DataMember(Order = 3)] public bool Etapes { get; set; }
        /// <summary>Nomenclature : palette, meubles, cornières, film, cercles.</summary>
        [DataMember(Order = 4)] public bool Nomenclature { get; set; }
        [DataMember(Order = 5)] public FormatFeuille Format { get; set; }
        /// <summary>Titre de la mise en plan ; vide = « Préparation de palette — modèle ».</summary>
        [DataMember(Order = 6)] public string Titre { get; set; }
        /// <summary>Nom inscrit dans les propriétés du document (facultatif).</summary>
        [DataMember(Order = 7)] public string DessinePar { get; set; }
        /// <summary>Dossier où l'assemblage et la mise en plan sont enregistrés.</summary>
        [DataMember(Order = 8)] public string Dossier { get; set; }
        /// <summary>Vue éclatée de la palette pleine, avec repères et nomenclature.</summary>
        [DataMember(Order = 9)] public bool VueEclatee { get; set; }
        /// <summary>
        /// Fond de plan SolidWorks importé (.slddrt), au format A3 ou A4 choisi ; vide = cadre et cartouche de l'add-in.
        /// Sans effet avec le fond de plan par défaut (FormatFeuille.Modele).
        /// </summary>
        [DataMember(Order = 10)] public string FondDePlan { get; set; }
        /// <summary>Encombrement du cartouche du fond (importé ou par défaut), en mm, depuis le coin bas droit de la feuille : rien n'y est dessiné.</summary>
        [DataMember(Order = 11)] public double LargeurCartouche { get; set; }
        [DataMember(Order = 12)] public double HauteurCartouche { get; set; }

        public const double LargeurCartoucheAddIn = 195, HauteurCartoucheAddIn = 70;

        public bool Actif
        {
            get { return VuesEnsemble || VueEclatee || PlanCouches || Etapes || Nomenclature; }
        }

        /// <summary>Vrai si un fond de plan est importé (et utilisé : format A3 ou A4).</summary>
        public bool FondImporte
        {
            get { return Format != FormatFeuille.Modele && !string.IsNullOrWhiteSpace(FondDePlan); }
        }

        /// <summary>Vrai si le cadre et le cartouche sont ceux de l'add-in.</summary>
        public bool CadreAddIn
        {
            get { return Format != FormatFeuille.Modele && !FondImporte; }
        }

        /// <summary>Zone réservée au cartouche (mm, depuis le coin bas droit) : celle de l'add-in, ou celle saisie pour un autre fond.</summary>
        public double[] ZoneCartouche
        {
            get
            {
                return CadreAddIn || LargeurCartouche <= 0 || HauteurCartouche <= 0
                    ? new[] { LargeurCartoucheAddIn, HauteurCartoucheAddIn }
                    : new[] { LargeurCartouche, HauteurCartouche };
            }
        }

        [OnDeserializing]
        private void AvantLecture(StreamingContext contexte)
        {
            AppliquerValeursParDefaut();
        }

        private void AppliquerValeursParDefaut()
        {
            VuesEnsemble = true;
            VueEclatee = true;
            PlanCouches = true;
            Etapes = true;
            Nomenclature = true;
            Format = FormatFeuille.A3Paysage;
            Titre = null;
            DessinePar = null;
            Dossier = null;
            FondDePlan = null;
            LargeurCartouche = LargeurCartoucheAddIn;
            HauteurCartouche = HauteurCartoucheAddIn;
        }

        public MiseEnPlanSpec Copier()
        {
            return (MiseEnPlanSpec)MemberwiseClone();
        }
    }

    /// <summary>Tout ce que porte une palette pleine : meubles, cornières, film et cercles, dans le repère de la palette.</summary>
    public class PalettePleine
    {
        public List<PositionMeuble> Positions { get; set; }
        public List<CorniereCalculee> Cornieres { get; set; }
        public FilmCalcule Film { get; set; }
        public List<CerclageCalcule> Cercles { get; set; }
    }

    /// <summary>Côté vers lequel regarde la face avant d'un meuble posé (face vue de face dans SolidWorks, +Z du modèle).</summary>
    [Obfuscation(Exclude = true, ApplyToMembers = true)]
    public enum FaceAvant
    {
        Avant,
        Arriere,
        Gauche,
        Droite,
        Dessus,
        Dessous
    }

    /// <summary>Un meuble dans le plan d'une couche (mm, repère de la palette).</summary>
    public class MeublePose
    {
        /// <summary>Numéro dans l'ordre de pose de la couche, à partir de 1.</summary>
        public int Ordre { get; set; }
        public double X0 { get; set; }
        public double X1 { get; set; }
        public double Z0 { get; set; }
        public double Z1 { get; set; }
        /// <summary>Hauteur du meuble posé (mm).</summary>
        public double Hauteur { get; set; }
        public bool Pivote { get; set; }
        public FaceAvant Face { get; set; }
    }

    /// <summary>Une couche, ou plusieurs couches identiques qui se suivent.</summary>
    public class CouchePreparation
    {
        public CouchePreparation()
        {
            Meubles = new List<MeublePose>();
        }

        /// <summary>Numéro de la première couche (à partir de 1).</summary>
        public int Premiere { get; set; }
        public int Derniere { get; set; }
        public List<MeublePose> Meubles { get; private set; }
        /// <summary>Hauteur depuis le sol du dessus de la dernière de ces couches (mm).</summary>
        public double HauteurDessus { get; set; }

        public int NombreCouches
        {
            get { return Derniere - Premiere + 1; }
        }

        /// <summary>« Couche 3 » ou « Couches 1 à 2 ».</summary>
        public string Nom
        {
            get
            {
                if (Premiere == Derniere)
                    return Langue.T("Couche ") + Premiere;
                return string.Format(Derniere == Premiere + 1 ? Langue.T("Couches {0} et {1}") : Langue.T("Couches {0} à {1}"), Premiere, Derniere);
            }
        }
    }

    public class EtapePreparation
    {
        public EtapePreparation()
        {
            Consignes = new List<string>();
            Posees = new List<KeyValuePair<PieceNomenclature, int>>();
        }

        public int Numero { get; set; }
        public string Titre { get; set; }
        public List<string> Consignes { get; private set; }
        /// <summary>Pièces posées à cette étape (type, indice dans la palette pleine) : en traits épais sur la vignette de l'étape.</summary>
        public List<KeyValuePair<PieceNomenclature, int>> Posees { get; private set; }
        /// <summary>L'étape a une vignette 3D : la palette telle qu'elle est après l'étape.</summary>
        public bool Vignette { get; set; }
        /// <summary>La vignette ne montre que les pièces de l'étape (par exemple un meuble et ses cornières).</summary>
        public bool Seules { get; set; }

        public void Poser(PieceNomenclature type, IEnumerable<int> indices)
        {
            Vignette = true;
            Posees.AddRange(indices.Select(i => new KeyValuePair<PieceNomenclature, int>(type, i)));
        }
    }

    public class LigneNomenclature
    {
        public LigneNomenclature()
        {
            Indices = new List<int>();
        }

        public int Repere { get; set; }
        public string Designation { get; set; }
        public int Quantite { get; set; }
        /// <summary>Toutes les caractéristiques en une phrase (texte de la préparation).</summary>
        public string Detail { get; set; }
        /// <summary>Colonnes de la nomenclature : dimensions (mm), poids unitaire, pose ou emplacement.</summary>
        public string Dimensions { get; set; }
        public string Poids { get; set; }
        public string Pose { get; set; }
        /// <summary>Sorte de pièce, et rangs des pièces de la ligne dans leur liste (meubles, cornières, cercles) : pour les repères de l'éclaté.</summary>
        public PieceNomenclature Piece { get; set; }
        public List<int> Indices { get; private set; }
    }

    /// <summary>Dossier de préparation d'une palette pleine : de quoi dessiner sa mise en plan.</summary>
    public class DossierPreparation
    {
        public DossierPreparation()
        {
            Couches = new List<CouchePreparation>();
            Etapes = new List<EtapePreparation>();
            Nomenclature = new List<LigneNomenclature>();
            Caracteristiques = new List<string>();
        }

        public string Titre { get; set; }
        public ModeleMeuble Modele { get; set; }
        public PaletteSpec Palette { get; set; }
        /// <summary>Meubles, cornières, film et cercles de la palette pleine (ceux de l'assemblage SolidWorks).</summary>
        public PalettePleine Contenu { get; set; }
        public CornieresSpec ReglagesCornieres { get; set; }
        /// <summary>Les mêmes pièces, écartées pour la vue éclatée (assemblage éclaté).</summary>
        public PalettePleine Eclate { get; set; }
        /// <summary>Encombrement de la vue éclatée {minX, maxX, minY, maxY, minZ, maxZ} (mm).</summary>
        public double[] HorsToutEclate { get; set; }
        /// <summary>Écart entre deux couches dans la vue éclatée (mm).</summary>
        public double EcartEclate { get; set; }
        public OrientationMeuble Orientation { get; set; }
        public int NombreMeubles { get; set; }
        public int NombreCouches { get; set; }
        /// <summary>Encombrement hors tout {minX, maxX, minY, maxY, minZ, maxZ} (mm) : palette, meubles, cornières, film et cercles.</summary>
        public double[] HorsTout { get; set; }
        public double PoidsTotal { get; set; }
        public double HauteurCdg { get; set; }
        public double ExcentrationCdg { get; set; }
        public List<CouchePreparation> Couches { get; private set; }
        public List<EtapePreparation> Etapes { get; private set; }
        public List<LigneNomenclature> Nomenclature { get; private set; }
        public List<string> Caracteristiques { get; private set; }
        /// <summary>Étiquettes collées sur la charge (aucune tant que Etiqueter n'est pas appelé).</summary>
        public EtiquettesColis Etiquettes { get; set; }

        public double LongueurHorsTout
        {
            get { return HorsTout[1] - HorsTout[0]; }
        }

        public double LargeurHorsTout
        {
            get { return HorsTout[5] - HorsTout[4]; }
        }

        public double HauteurTotale
        {
            get { return HorsTout[3]; }
        }

        /// <summary>Texte lisible du dossier (aperçu de l'onglet Mise en plan).</summary>
        public string Texte()
        {
            StringBuilder sb = new StringBuilder();
            sb.AppendLine(Titre);
            sb.AppendLine();
            foreach (string c in Caracteristiques)
                sb.AppendLine(c);
            sb.AppendLine();
            sb.AppendLine("ÉTAPES DE PRÉPARATION");
            foreach (EtapePreparation e in Etapes)
            {
                sb.AppendLine(string.Format("{0}. {1}", e.Numero, e.Titre));
                foreach (string c in e.Consignes)
                    sb.AppendLine("   – " + c);
            }
            sb.AppendLine();
            sb.AppendLine("NOMENCLATURE");
            foreach (LigneNomenclature l in Nomenclature)
                sb.AppendLine(string.Format("{0}. {1} × {2} — {3}", l.Repere, l.Quantite, l.Designation, l.Detail));
            return sb.ToString();
        }
    }

    /// <summary>Calcul du dossier de préparation d'une palette pleine.</summary>
    public static class CalculPreparation
    {
        private static CultureInfo Fr { get { return Langue.Culture; } }

        /// <summary>Contenu d'une palette pleine (nombre retenu par palette), dans l'ordre de pose : cornières, film, cerclage.</summary>
        public static PalettePleine Contenu(ResultatModele r, DonneesColisage d)
        {
            CornieresSpec reglages = d.Cornieres ?? new CornieresSpec();
            PalettePleine p = new PalettePleine();
            p.Positions = MoteurColisage.CalculerPositions(r.Modele, d.Palette, r.RetenuParPalette, reglages, r.Orientation);
            p.Cornieres = CalculCornieres.PourPalette(r.Modele, p.Positions, reglages);
            p.Film = CalculFilmage.PourPalette(r.Modele, p.Positions, p.Cornieres, reglages, d.Filmage);
            p.Cercles = CalculCerclage.PourPalette(r.Modele, p.Positions, p.Cornieres, reglages, d.Palette, d.Cerclage ?? new CerclageSpec(), p.Film);
            return p;
        }

        /// <summary>Dossier de préparation d'une palette pleine du modèle, ou null si le modèle ne tient pas sur la palette.</summary>
        public static DossierPreparation Pour(ResultatModele r, DonneesColisage d, string titre = null)
        {
            if (r == null || r.RetenuParPalette <= 0 || r.Erreur != null)
                return null;
            ModeleMeuble m = r.Modele;
            PaletteSpec p = d.Palette;
            CornieresSpec cs = d.Cornieres ?? new CornieresSpec();
            PalettePleine contenu = Contenu(r, d);

            DossierPreparation dossier = new DossierPreparation();
            dossier.Modele = m;
            dossier.Palette = p;
            dossier.Contenu = contenu;
            dossier.Orientation = r.Orientation;
            dossier.NombreMeubles = contenu.Positions.Count;
            dossier.Titre = string.IsNullOrWhiteSpace(titre) ? string.Format(Langue.T("Préparation de palette — {0} ({1} meubles)"), m.Nom, dossier.NombreMeubles) : titre.Trim();
            dossier.ReglagesCornieres = cs;
            dossier.HorsTout = CalculEclate.HorsTout(CalculEclate.Pieces(contenu, m, p, cs));
            double ecart;
            dossier.Eclate = CalculEclate.Pour(contenu, m, cs, out ecart);
            dossier.EcartEclate = ecart;
            dossier.HorsToutEclate = CalculEclate.HorsTout(CalculEclate.Pieces(dossier.Eclate, m, p, cs));
            Equilibre(m, p, r.Orientation, contenu.Positions, dossier);
            dossier.PoidsTotal = p.PoidsPalette + dossier.NombreMeubles * m.Poids;
            Couches(m, p, contenu.Positions, dossier);
            dossier.NombreCouches = dossier.Couches.Count == 0 ? 0 : dossier.Couches.Max(c => c.Derniere);
            Caracteristiques(dossier);
            Etapes(d, cs, contenu, dossier);
            Nomenclature(d, cs, contenu, dossier);
            return dossier;
        }

        /// <summary>Étiquettes collées sur la charge de la palette pleine (colis n° 1 du modèle pour l'étiquette d'expédition).</summary>
        public static void Etiqueter(DossierPreparation d, EtiquettesSpec s, InfosColis colis)
        {
            if (d == null)
                return;
            d.Etiquettes = CalculEtiquettes.SurColis(s, colis, CalculEtiquettes.Charge(d.Contenu, d.Modele, d.Palette, d.ReglagesCornieres));
            d.Caracteristiques.RemoveAll(x => x.StartsWith(Langue.T("Étiquettes") + Langue.T(" : "), StringComparison.Ordinal));
            if (d.Etiquettes.Poses.Count > 0)
                d.Caracteristiques.Add(Langue.T("Étiquettes") + Langue.T(" : ") + d.Etiquettes.Resume());
        }

        private static void Equilibre(ModeleMeuble m, PaletteSpec p, OrientationMeuble o, List<PositionMeuble> positions, DossierPreparation dossier)
        {
            double hauteurCdg = Orientations.Orienter(m, o).HauteurCdgEffective;
            double masse = p.PoidsPalette, mx = 0, mz = 0, my = p.PoidsPalette * p.HauteurPalette / 2;
            foreach (PositionMeuble pos in positions)
            {
                masse += m.Poids;
                mx += m.Poids * pos.X;
                mz += m.Poids * pos.Z;
                my += m.Poids * (pos.Y + hauteurCdg);
            }
            if (masse <= 0)
                return;
            dossier.HauteurCdg = my / masse;
            dossier.ExcentrationCdg = Math.Sqrt(mx / masse * (mx / masse) + mz / masse * (mz / masse));
        }

        /// <summary>Couches de bas en haut ; les couches identiques qui se suivent sont regroupées.</summary>
        private static void Couches(ModeleMeuble m, PaletteSpec p, List<PositionMeuble> positions, DossierPreparation dossier)
        {
            string precedente = null;
            CouchePreparation groupe = null;
            foreach (IGrouping<int, PositionMeuble> couche in positions.GroupBy(x => x.Couche).OrderBy(g => g.Key))
            {
                string signature = string.Join(";", couche.OrderBy(x => Math.Round(x.X, 1)).ThenBy(x => Math.Round(x.Z, 1))
                    .Select(x => string.Format(CultureInfo.InvariantCulture, "{0:0.0},{1:0.0},{2}", x.X, x.Z, x.Pivote)));
                int numero = couche.Key + 1;
                if (groupe != null && signature == precedente)
                {
                    groupe.Derniere = numero;
                }
                else
                {
                    groupe = new CouchePreparation();
                    groupe.Premiere = numero;
                    groupe.Derniere = numero;
                    int ordre = 1;
                    foreach (PositionMeuble pos in OrdreDePose(couche, p.Depart))
                    {
                        double[] b = CalculCornieres.BoiteMeuble(m, pos);
                        MeublePose mp = new MeublePose();
                        mp.Ordre = ordre++;
                        mp.X0 = b[0];
                        mp.X1 = b[1];
                        mp.Z0 = b[4];
                        mp.Z1 = b[5];
                        mp.Hauteur = b[3] - b[2];
                        mp.Pivote = pos.Pivote;
                        mp.Face = Face(pos.Orientation, pos.Pivote);
                        groupe.Meubles.Add(mp);
                    }
                    dossier.Couches.Add(groupe);
                    precedente = signature;
                }
                groupe.HauteurDessus = positions.Where(x => x.Couche <= couche.Key).Max(x => CalculCornieres.BoiteMeuble(m, x)[3]);
            }
        }

        /// <summary>
        /// Ordre de pose d'une couche : en partant du coin de départ, rangée par rangée depuis le bord de départ
        /// (avant ou arrière), et dans chaque rangée depuis le côté de départ (gauche ou droit). Centrée : comme le coin avant gauche.
        /// </summary>
        internal static IEnumerable<PositionMeuble> OrdreDePose(IEnumerable<PositionMeuble> couche, DepartPose depart)
        {
            bool avant = depart != DepartPose.CoinArriereGauche && depart != DepartPose.CoinArriereDroit;
            bool gauche = depart != DepartPose.CoinAvantDroit && depart != DepartPose.CoinArriereDroit;
            return couche.OrderBy(x => Math.Round(avant ? -x.Z : x.Z)).ThenBy(x => gauche ? x.X : -x.X);
        }

        /// <summary>Côté où regarde la face avant du meuble (+Z du modèle) une fois posé.</summary>
        public static FaceAvant Face(OrientationMeuble o, bool pivote)
        {
            double[] r = Orientations.Rotation(o, pivote);
            double x = r[6], y = r[7], z = r[8];
            if (y > 0.5) return FaceAvant.Dessus;
            if (y < -0.5) return FaceAvant.Dessous;
            if (z > 0.5) return FaceAvant.Avant;
            if (z < -0.5) return FaceAvant.Arriere;
            return x > 0 ? FaceAvant.Droite : FaceAvant.Gauche;
        }

        private static void Caracteristiques(DossierPreparation d)
        {
            int parCouche = d.Couches.Count > 0 ? d.Couches[0].Meubles.Count : 0;
            // « Libellé : valeur », une information par ligne : la mise en plan en fait un tableau à deux colonnes.
            d.Caracteristiques.Add(string.Format(Fr, Langue.T("Meubles : {0} « {1} »"), d.NombreMeubles, d.Modele.Nom));
            d.Caracteristiques.Add(string.Format(Fr, Langue.T("Couches : {0}, {1} meubles par couche complète"), d.NombreCouches, parCouche));
            d.Caracteristiques.Add(string.Format(Fr, Langue.T("Hors tout (L × l × h) : {0} × {1} × {2} mm"),
                MiseEnPage.Cote(d.LongueurHorsTout), MiseEnPage.Cote(d.LargeurHorsTout), MiseEnPage.Cote(d.HauteurTotale)));
            d.Caracteristiques.Add(string.Format(Fr, Langue.T("Poids total : {0} kg (palette comprise, hors cornières, film et cerclage)"), Nb(d.PoidsTotal)));
            if (d.Modele.Poids > 0)
            {
                d.Caracteristiques.Add(string.Format(Fr, Langue.T("Centre de gravité : à {0} mm du sol"), Nb(d.HauteurCdg)));
                d.Caracteristiques.Add(string.Format(Fr, Langue.T("Décalage du centre : {0} mm"), Nb(d.ExcentrationCdg)));
            }
            d.Caracteristiques.Add(string.Format(Fr, Langue.T("Départ de la pose : {0}"), TexteResultats.NomDepart(d.Palette.Depart)));
            d.Caracteristiques.Add(string.Format(Fr, Langue.T("Meubles posés : {0}"), Orientations.Nom(d.Orientation)));
        }

        private static void Etapes(DonneesColisage donnees, CornieresSpec cs, PalettePleine c, DossierPreparation d)
        {
            PaletteSpec p = d.Palette;
            ModeleMeuble m = d.Modele;
            string coin = TexteResultats.NomDepart(p.Depart);
            string cornieresTexte = string.Format(Fr, "{0} × {0} × {1} mm", Nb(cs.Aile), Nb(cs.Epaisseur));

            List<double[]> boites = c.Positions.Select(x => CalculCornieres.BoiteMeuble(m, x)).ToList();
            List<int> protege = c.Cornieres.Select(k => CalculEclate.MeubleProtege(k, boites, cs.Epaisseur)).ToList();
            Func<EmplacementCorniere, IEnumerable<int>> cornieres = em => Enumerable.Range(0, c.Cornieres.Count).Where(i => c.Cornieres[i].Emplacement == em);

            EtapePreparation preparer = Etape(d, Langue.T("Préparer la palette"),
                string.Format(Fr, Langue.T("Palette {0} ({1} × {2} mm, plateau à {3} mm du sol), en bon état, posée à plat."), p.Nom, Nb(p.Longueur), Nb(p.Largeur), Nb(p.HauteurPalette)),
                p.Depart == DepartPose.Centre
                    ? Langue.T("Repérer l'avant de la palette (côté de la vue de face). La charge est centrée sur la palette.")
                    : string.Format(Langue.T("Repérer l'avant de la palette (côté de la vue de face) et le coin de départ de la pose : {0}."), coin));
            preparer.Poser(PieceNomenclature.Palette, new[] { 0 });

            bool avecCornieres = cs.Actives && c.Cornieres.Count > 0;
            if (avecCornieres && cs.ParMeuble)
            {
                EtapePreparation e = Etape(d, Langue.T("Équiper chaque meuble de ses cornières"),
                    string.Format(Fr, Langue.T("Avant de le poser, protéger chaque meuble avec ses cornières {0} : {1}."), cornieresTexte, Emplacements(cs)),
                    string.Format(Fr, Langue.T("{0} cornières par meuble ; longueurs dans la nomenclature."), c.Cornieres.Count / Math.Max(1, d.NombreMeubles)));
                // Vignette : le premier meuble seul, avec ses cornières.
                e.Poser(PieceNomenclature.Meuble, new[] { 0 });
                e.Poser(PieceNomenclature.Corniere, Enumerable.Range(0, c.Cornieres.Count).Where(i => protege[i] == 0));
                e.Seules = true;
            }
            else if (avecCornieres && cs.Cotes)
                Etape(d, Langue.T("Poser les cornières du bas"),
                    string.Format(Fr, Langue.T("{0} cornières {1} le long des arêtes du bas de la charge : {2}."), Compter(c.Cornieres, EmplacementCorniere.Cote), cornieresTexte,
                        Longueurs(c.Cornieres, EmplacementCorniere.Cote)),
                    string.Format(Fr, Langue.T("Une aile passe sous les meubles : la charge est rehaussée de {0} mm."), Nb(cs.Epaisseur)))
                    .Poser(PieceNomenclature.Corniere, cornieres(EmplacementCorniere.Cote));

            foreach (CouchePreparation couche in d.Couches)
            {
                // Sens de chaque meuble : où regarde sa face avant (trait épais du plan des couches).
                List<IGrouping<FaceAvant, MeublePose>> sens = couche.Meubles.GroupBy(x => x.Face).OrderBy(g => g.Key).ToList();
                string faces = sens.Count == 1
                    ? Langue.T("face avant ") + NomFace(sens[0].Key)
                    : Enumerer(sens.Select(g => string.Format(Fr, Langue.T("{0} face avant {1}"), g.Count(), NomFace(g.Key))).ToList());
                EtapePreparation e = Etape(d, string.Format(Langue.T("{0} : poser {1} meuble(s){2}"), couche.Nom, couche.Meubles.Count, couche.NombreCouches > 1 ? Langue.T(" par couche") : ""),
                    string.Format(Fr, Langue.T("{0} « {1} » {2}, {3}, dans l'ordre 1 à {0} de la feuille « {4} »."), couche.Meubles.Count, m.Nom, Orientations.Nom(d.Orientation), faces, couche.Nom));
                if (couche == d.Couches[0])
                    e.Consignes.Add(p.Depart == DepartPose.Centre ? Langue.T("Centrer la couche sur la palette, meubles serrés les uns contre les autres.")
                        : string.Format(Langue.T("Commencer au {0}, meubles serrés les uns contre les autres."), coin));
                if (couche.NombreCouches > 1)
                    e.Consignes.Add(string.Format(Fr, Langue.T("Répéter pour chaque couche : {0} couches identiques, posées bien d'aplomb."), couche.NombreCouches));
                e.Consignes.Add(string.Format(Fr, Langue.T("Hauteur après {0} : {1} mm depuis le sol."), couche.NombreCouches > 1 ? Langue.T("ces couches") : Langue.T("cette couche"), Nb(couche.HauteurDessus)));
                List<int> meubles = Enumerable.Range(0, c.Positions.Count)
                    .Where(i => c.Positions[i].Couche >= couche.Premiere - 1 && c.Positions[i].Couche <= couche.Derniere - 1).ToList();
                e.Poser(PieceNomenclature.Meuble, meubles);
                if (avecCornieres && cs.ParMeuble)
                    e.Poser(PieceNomenclature.Corniere, Enumerable.Range(0, c.Cornieres.Count).Where(i => meubles.Contains(protege[i])));
            }

            if (avecCornieres && !cs.ParMeuble && (cs.Angles || cs.Dessus))
            {
                EtapePreparation e = Etape(d, Langue.T("Poser les cornières"));
                if (cs.Angles)
                    e.Consignes.Add(string.Format(Fr, Langue.T("{0} cornières d'angle {1} sur les arêtes verticales : {2}."), Compter(c.Cornieres, EmplacementCorniere.Angle), cornieresTexte,
                        Longueurs(c.Cornieres, EmplacementCorniere.Angle)));
                if (cs.Dessus)
                    e.Consignes.Add(string.Format(Fr, Langue.T("{0} cornières du dessus {1} sur les arêtes du haut : {2}."), Compter(c.Cornieres, EmplacementCorniere.Dessus), cornieresTexte,
                        Longueurs(c.Cornieres, EmplacementCorniere.Dessus)));
                e.Poser(PieceNomenclature.Corniere, cornieres(EmplacementCorniere.Angle).Concat(cornieres(EmplacementCorniere.Dessus)));
            }

            FilmCalcule film = c.Film;
            if (film != null)
            {
                EtapePreparation e = Etape(d, Langue.T("Filmer la charge"));
                if (film.Dessus)
                    e.Consignes.Add(string.Format(Fr, Langue.T("Poser la coiffe : {0} feuille(s) de film {1} µm sur le dessus de la charge, rabattues sur les côtés."),
                        film.CouchesDessus, Nb(film.EpaisseurCouche)));
                if (film.Cotes)
                    e.Consignes.Add(string.Format(Fr, Langue.T("Enrouler {0} couche(s) de film {1} µm autour de la charge, du plateau de la palette jusqu'en haut{2}."),
                        film.CouchesCotes, Nb(film.EpaisseurCouche), film.Dessus ? Langue.T(", par-dessus la coiffe pour la maintenir") : ""));
                if (avecCornieres)
                    e.Consignes.Add(Langue.T("Le film passe par-dessus les cornières et les maintient."));
                e.Consignes.Add(string.Format(Fr, Langue.T("Film utilisé : {0:0.0} m² (environ {1:0.00} kg)."), film.Surface, film.Masse));
                e.Poser(PieceNomenclature.Film, new[] { 0 });
            }

            CerclageSpec cerclage = donnees.Cerclage;
            if (c.Cercles.Count > 0 && cerclage != null)
            {
                EtapePreparation e = Etape(d, Langue.T("Cercler la palette"));
                List<CerclageCalcule> longueur = c.Cercles.Where(x => x.Sens == SensCerclage.Longueur).ToList();
                List<CerclageCalcule> largeur = c.Cercles.Where(x => x.Sens == SensCerclage.Largeur).ToList();
                List<CerclageCalcule> ceintures = c.Cercles.Where(x => x.Sens == SensCerclage.Horizontal).ToList();
                if (longueur.Count > 0)
                    e.Consignes.Add(string.Format(Fr, Langue.T("{0} cercle(s) dans le sens de la longueur, à {1} mm du bord avant de la palette ; le feuillard passe {2}."),
                        longueur.Count, Liste(longueur.Select(x => p.Largeur / 2 - (x.Interieur[4] + x.Interieur[5]) / 2)),
                        cerclage.PassageSousPlateau ? string.Format(Fr, Langue.T("dans la palette, à {0} mm sous le dessus (par les ouvertures des fourches)"), Nb(cerclage.ProfondeurLongueur))
                            : Langue.T("sous la palette")));
                if (largeur.Count > 0)
                    e.Consignes.Add(string.Format(Fr, Langue.T("{0} cercle(s) dans le sens de la largeur, à {1} mm du bord gauche de la palette ; le feuillard passe {2}."),
                        largeur.Count, Liste(largeur.Select(x => (x.Interieur[0] + x.Interieur[1]) / 2 + p.Longueur / 2)),
                        cerclage.PassageSousPlateau ? string.Format(Fr, Langue.T("dans la palette, à {0} mm sous le dessus (entre les traverses)"), Nb(cerclage.ProfondeurLargeur))
                            : Langue.T("sous la palette")));
                if (longueur.Count > 0 && largeur.Count > 0)
                    e.Consignes.Add(Langue.T("Poser d'abord les cercles du sens de la longueur, puis ceux du sens de la largeur par-dessus."));
                if (ceintures.Count > 0)
                    e.Consignes.Add(string.Format(Fr, Langue.T("{0} ceinture(s) autour de la charge, à {1} mm au-dessus du plateau."),
                        ceintures.Count, Liste(ceintures.Select(x => (x.Interieur[2] + x.Interieur[3]) / 2 - p.HauteurPalette))));
                e.Consignes.Add(string.Format(Fr, Langue.T("Feuillard {0} × {1} mm, {2:0.0} m en tout. Tendre et sertir chaque cercle."),
                    Nb(cerclage.Largeur), Nb(cerclage.Epaisseur), c.Cercles.Sum(x => x.Developpe) / 1000));
                e.Poser(PieceNomenclature.Cercle, Enumerable.Range(0, c.Cercles.Count));
            }

            EtapePreparation fin = Etape(d, Langue.T("Contrôler et étiqueter"),
                string.Format(Fr, Langue.T("Hauteur totale : {0} mm (maximum {1} mm)."), Nb(d.HauteurTotale), Nb(p.HauteurMaxTotale)),
                string.Format(Fr, Langue.T("Poids : {0} kg palette comprise (au plus {1} kg)."), Nb(d.PoidsTotal), Nb(p.ChargeMax + p.PoidsPalette)));
            if (d.Modele.Poids > 0)
                fin.Consignes.Add(string.Format(Fr, Langue.T("Centre de gravité : à {0} mm du sol, décalé de {1} mm du centre."), Nb(d.HauteurCdg), Nb(d.ExcentrationCdg)));
            fin.Consignes.Add(string.Format(Fr, Langue.T("Étiqueter la palette : {0} « {1} »."), d.NombreMeubles, m.Nom));
            fin.Vignette = true;
        }

        private static void Nomenclature(DonneesColisage donnees, CornieresSpec cs, PalettePleine c, DossierPreparation d)
        {
            PaletteSpec p = d.Palette;
            ModeleMeuble m = d.Modele;
            Ligne(d, Langue.T("Palette ") + p.Nom, 1, string.Format(Fr, "{0} × {1} × {2}", Nb(p.Longueur), Nb(p.Largeur), Nb(p.HauteurPalette)),
                p.PoidsPalette > 0 ? Nb(p.PoidsPalette) + " kg" : "", Langue.T("sous la charge"), PieceNomenclature.Palette, new[] { 0 });
            Ligne(d, m.Nom, d.NombreMeubles, string.Format(Fr, "{0} × {1} × {2}", Nb(m.Longueur), Nb(m.Largeur), Nb(m.Hauteur)),
                m.Poids > 0 ? Nb(m.Poids) + " kg" : "", Langue.T("posé ") + Orientations.Nom(d.Orientation),
                PieceNomenclature.Meuble, Enumerable.Range(0, c.Positions.Count));
            foreach (var g in c.Cornieres.Select((x, i) => new { x, i }).GroupBy(t => new { t.x.Emplacement, L = Math.Round(t.x.Longueur) })
                    .OrderBy(g => g.Key.Emplacement).ThenByDescending(g => g.Key.L))
                Ligne(d, string.Format(Fr, Langue.T("Cornière {0} × {0} × {1}"), Nb(cs.Aile), Nb(cs.Epaisseur)), g.Count(),
                    string.Format(Fr, "L {0}", Nb(g.Key.L)), "", CalculCornieres.NomEmplacement(g.Key.Emplacement).ToLower(Fr),
                    PieceNomenclature.Corniere, g.Select(t => t.i));
            if (c.Film != null)
            {
                List<string> ou = new List<string>();
                if (c.Film.Cotes) ou.Add(string.Format(Fr, Langue.T("côtés {0} couche(s)"), c.Film.CouchesCotes));
                if (c.Film.Dessus) ou.Add(string.Format(Fr, Langue.T("coiffe {0} couche(s)"), c.Film.CouchesDessus));
                Ligne(d, string.Format(Fr, Langue.T("Film étirable {0} µm"), Nb(c.Film.EpaisseurCouche)), 1,
                    string.Format(Fr, "{0:0.0} m²", c.Film.Surface), string.Format(Fr, "{0:0.00} kg", c.Film.Masse), string.Join(", ", ou),
                    PieceNomenclature.Film, new[] { 0 });
            }
            CerclageSpec cerclage = donnees.Cerclage ?? new CerclageSpec();
            foreach (var g in c.Cercles.Select((x, i) => new { x, i }).GroupBy(t => new { t.x.Sens, D = Math.Round(t.x.Developpe) }).OrderBy(g => g.Key.Sens))
                Ligne(d, string.Format(Fr, Langue.T("Cercle feuillard {0} × {1}"), Nb(cerclage.Largeur), Nb(cerclage.Epaisseur)), g.Count(),
                    string.Format(Fr, "L {0}", Nb(g.Key.D)), "", CalculCerclage.NomSens(g.Key.Sens),
                    PieceNomenclature.Cercle, g.Select(t => t.i));
        }

        /// <summary>« vers l'avant de la palette », « vers le haut »…</summary>
        public static string NomFace(FaceAvant f)
        {
            switch (f)
            {
                case FaceAvant.Avant: return Langue.T("vers l'avant de la palette");
                case FaceAvant.Arriere: return Langue.T("vers l'arrière de la palette");
                case FaceAvant.Gauche: return Langue.T("vers la gauche de la palette");
                case FaceAvant.Droite: return Langue.T("vers la droite de la palette");
                case FaceAvant.Dessus: return Langue.T("vers le haut");
                default: return Langue.T("vers le bas");
            }
        }

        private static EtapePreparation Etape(DossierPreparation d, string titre, params string[] consignes)
        {
            EtapePreparation e = new EtapePreparation();
            e.Numero = d.Etapes.Count + 1;
            e.Titre = titre;
            e.Consignes.AddRange(consignes);
            d.Etapes.Add(e);
            return e;
        }

        private static void Ligne(DossierPreparation d, string designation, int quantite, string dimensions, string poids, string pose,
            PieceNomenclature piece, IEnumerable<int> indices)
        {
            LigneNomenclature l = new LigneNomenclature();
            l.Repere = d.Nomenclature.Count + 1;
            l.Designation = designation;
            l.Quantite = quantite;
            l.Dimensions = dimensions;
            l.Poids = poids;
            l.Pose = pose;
            string cotes = dimensions.Length == 0 || dimensions.EndsWith("m²") ? dimensions : dimensions + " mm";
            l.Detail = string.Join(", ", new[] { cotes, poids, pose }.Where(x => x.Length > 0));
            l.Piece = piece;
            l.Indices.AddRange(indices);
            d.Nomenclature.Add(l);
        }

        private static int Compter(IEnumerable<CorniereCalculee> cornieres, EmplacementCorniere e)
        {
            return cornieres.Count(x => x.Emplacement == e);
        }

        /// <summary>Exemple : « 2 × 1 210 mm et 2 × 800 mm ».</summary>
        private static string Longueurs(IEnumerable<CorniereCalculee> cornieres, EmplacementCorniere e)
        {
            List<string> parties = cornieres.Where(x => x.Emplacement == e).GroupBy(x => Math.Round(x.Longueur)).OrderByDescending(g => g.Key)
                .Select(g => string.Format(Fr, "{0} × {1} mm", g.Count(), Nb(g.Key))).ToList();
            return Enumerer(parties);
        }

        private static string Emplacements(CornieresSpec cs)
        {
            List<string> ou = new List<string>();
            if (cs.Angles) ou.Add(Langue.T("arêtes verticales"));
            if (cs.Cotes) ou.Add(Langue.T("arêtes du bas"));
            if (cs.Dessus) ou.Add(Langue.T("arêtes du haut"));
            return Enumerer(ou);
        }

        /// <summary>Exemple : « 200, 400 et 600 ».</summary>
        private static string Liste(IEnumerable<double> valeurs)
        {
            return Enumerer(valeurs.Select(v => Nb(Math.Round(v))).ToList());
        }

        private static string Enumerer(IList<string> elements)
        {
            if (elements.Count == 0)
                return "";
            if (elements.Count == 1)
                return elements[0];
            return string.Join(", ", elements.Take(elements.Count - 1)) + Langue.T(" et ") + elements[elements.Count - 1];
        }

        internal static string Nb(double v)
        {
            return v.ToString("#,##0.#", Fr);
        }
    }
}
