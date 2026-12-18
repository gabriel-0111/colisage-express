using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;

namespace CalageMeubles.Core
{
    /// <summary>
    /// Calcul du colisage. Chaque palette reçoit un seul modèle de meuble.
    ///
    /// Pour chaque modèle :
    ///   1. maximum possible = plus grand nombre qui respecte la surface, la hauteur, le gerbage,
    ///      la charge et le centre de gravité ;
    ///   2. maximum demandé = plus petit des maxima saisis (champ global et colonne du modèle), ou aucun ;
    ///   3. nombre retenu = min(maximum demandé, maximum possible) : le maximum saisi est un plafond,
    ///      jamais un objectif, et ne permet jamais de dépasser une autre contrainte ;
    ///   4. la quantité est répartie en palettes de « nombre retenu », le reste sur une palette de plus.
    /// </summary>
    public static class MoteurColisage
    {
        private const double Eps = 1e-6;
        private const int LimiteEquilibrageFin = 200;

        public static ResultatColisage Calculer(DonneesColisage donnees)
        {
            ResultatColisage resultat = new ResultatColisage();
            resultat.Erreurs.AddRange(ValidationDonnees.Verifier(donnees));
            if (!resultat.Valide)
                return resultat;

            // Sur le dessus de la charge, la coiffe du film puis le feuillard des cercles verticaux prennent de la hauteur.
            CerclageSpec cerclage = donnees.Cerclage;
            FilmageSpec filmage = donnees.Filmage;
            bool avecCerclage = cerclage != null && cerclage.Actif, avecFilm = filmage != null && filmage.Actif;
            double epaisseurDessus = (avecCerclage ? cerclage.EpaisseurDessus : 0) + (avecFilm ? filmage.EpaisseurDessus : 0);
            PaletteSpec paletteCalcul = donnees.Palette;
            if (epaisseurDessus > 0)
            {
                paletteCalcul = donnees.Palette.Copier();
                paletteCalcul.HauteurMaxTotale -= epaisseurDessus;
            }

            int numero = 1;
            foreach (ModeleMeuble m in donnees.Modeles)
            {
                ResultatModele r = CalculerModele(m, paletteCalcul, donnees.MaximumGlobalParPalette, donnees.Cornieres);
                foreach (PaletteCalculee pal in r.Palettes)
                {
                    pal.Numero = numero++;
                    pal.HauteurTotale += epaisseurDessus;
                }
                if (r.RetenuParPalette > 0 && (avecCerclage || avecFilm))
                {
                    // Dans l'ordre de pose : cornières, film, puis cerclage par-dessus le film.
                    List<PositionMeuble> positions = CalculerPositions(m, donnees.Palette, r.RetenuParPalette, donnees.Cornieres, r.Orientation);
                    if (avecFilm)
                        r.Film = CalculFilmage.PourPalette(m, positions, r.Cornieres, donnees.Cornieres, filmage);
                    if (avecCerclage)
                        r.Cerclages.AddRange(CalculCerclage.PourPalette(m, positions, r.Cornieres, donnees.Cornieres, donnees.Palette, cerclage, r.Film));
                }
                resultat.Modeles.Add(r);
            }
            return resultat;
        }

        public static ResultatModele CalculerModele(ModeleMeuble m, PaletteSpec p, int? maximumGlobal)
        {
            return CalculerModele(m, p, maximumGlobal, null);
        }

        /// <summary>
        /// Calcul d'un modèle. Si le couchage est autorisé, les trois faces de pose sont essayées et la meilleure
        /// est gardée : le plus grand nombre retenu par palette ; à égalité, debout reste préféré.
        /// </summary>
        public static ResultatModele CalculerModele(ModeleMeuble modele, PaletteSpec palette, int? maximumGlobal, CornieresSpec cornieres)
        {
            if (!modele.CouchageAutorise)
                return CalculerModeleOriente(modele, OrientationMeuble.Debout, palette, maximumGlobal, cornieres);

            ResultatModele meilleur = null;
            List<KeyValuePair<OrientationMeuble, int>> essais = new List<KeyValuePair<OrientationMeuble, int>>();
            foreach (OrientationMeuble o in Orientations.Toutes)
            {
                ResultatModele r = CalculerModeleOriente(modele, o, palette, maximumGlobal, cornieres);
                essais.Add(new KeyValuePair<OrientationMeuble, int>(o, r.MaximumPossible));
                if (meilleur == null || r.RetenuParPalette > meilleur.RetenuParPalette)
                    meilleur = r;
            }
            meilleur.OrientationsEssayees.AddRange(essais);
            return meilleur;
        }

        private static ResultatModele CalculerModeleOriente(ModeleMeuble modele, OrientationMeuble orientation, PaletteSpec palette, int? maximumGlobal, CornieresSpec cornieres)
        {
            ResultatModele r = new ResultatModele(modele);
            r.Orientation = orientation;
            r.MaximumGlobal = maximumGlobal;
            r.MaximumModele = modele.MaximumParPalette;

            // Colis posé dans le sens choisi, puis cornières : elles agrandissent le colis (chaque meuble)
            // ou réduisent la place disponible (charge entière). Tout le calcul porte sur ces dimensions effectives.
            ModeleMeuble m;
            PaletteSpec p;
            double decalageMeuble, epaisseurDessus;
            Adapter(Orientations.Orienter(modele, orientation), palette, cornieres, out m, out p, out decalageMeuble, out epaisseurDessus);

            // Surface
            PlanCouche plan = CalculerPlan(m, p);
            r.Plan = plan;
            r.ParCouche = plan.Nombre;

            // Hauteur et gerbage
            r.NiveauxHauteur = PlanCouche.Combien(p.HauteurMaxTotale - p.HauteurPalette, m.Hauteur);
            r.NiveauxGerbage = m.NiveauxMax;
            r.Niveaux = r.NiveauxGerbage.HasValue ? Math.Min(r.NiveauxHauteur, r.NiveauxGerbage.Value) : r.NiveauxHauteur;
            r.CapaciteGeometrique = (int)Math.Min((long)r.ParCouche * r.Niveaux, int.MaxValue);

            // Charge
            int physique = r.CapaciteGeometrique;
            if (m.Poids > 0)
            {
                r.CapaciteCharge = PlanCouche.Combien(p.ChargeMax, m.Poids);
                physique = Math.Min(physique, r.CapaciteCharge.Value);
            }
            else
            {
                r.Avertissements.Add(Langue.T("poids inconnu (0 kg) : la charge de la palette et le centre de gravité ne sont pas vérifiés pour ce modèle."));
            }

            // Centre de gravité
            bool verifierCdg = VerifieCdg(p);
            int possible = verifierCdg ? PlusGrandNombreConforme(m, p, plan, physique) : physique;
            r.CdgLimitant = possible < physique;
            r.MaximumPossible = possible;

            // Maximum saisi : un plafond, jamais un objectif.
            int? demande = r.MaximumDemande;
            int cible = demande.HasValue ? Math.Min(demande.Value, possible) : possible;
            int retenu = verifierCdg ? PlusGrandNombreConforme(m, p, plan, cible) : cible;
            if (retenu < cible && retenu > 0)
            {
                PaletteCalculee refusee = Evaluer(m, p, plan, cible);
                r.Avertissements.Add(string.Format(CultureInfo.InvariantCulture,
                    Langue.T("{0} meubles donneraient une palette déséquilibrée (centre de gravité à {1:0} mm de haut, décalé de {2:0} mm) : {3} retenus par palette."),
                    cible, refusee.HauteurCdg, refusee.ExcentrationCdg, retenu));
            }
            r.RetenuParPalette = retenu;

            DeterminerContraintes(r, demande, cible, retenu);

            if (retenu == 0)
                r.Erreur = ExpliquerImpossible(r, m, p) + (cornieres != null && cornieres.Actives ? Langue.T(" (cornières comprises)") : "");
            else if (m.Quantite > 0)
                Repartir(r, m, p, plan, retenu);

            // Les cornières du dessus de la charge entière s'ajoutent à la hauteur totale.
            if (epaisseurDessus > 0)
                foreach (PaletteCalculee pal in r.Palettes)
                    pal.HauteurTotale += epaisseurDessus;

            if (retenu > 0 && cornieres != null && cornieres.Actives)
                r.Cornieres.AddRange(CalculCornieres.PourPalette(modele, CalculerPositions(modele, palette, retenu, cornieres, orientation), cornieres));

            return r;
        }

        /// <summary>Positions des meubles d'une palette, pour générer l'assemblage SolidWorks.</summary>
        public static List<PositionMeuble> CalculerPositions(ModeleMeuble m, PaletteSpec p, int nombre)
        {
            return CalculerPositions(m, p, nombre, null, OrientationMeuble.Debout);
        }

        public static List<PositionMeuble> CalculerPositions(ModeleMeuble m, PaletteSpec p, int nombre, CornieresSpec cornieres)
        {
            return CalculerPositions(m, p, nombre, cornieres, OrientationMeuble.Debout);
        }

        /// <summary>
        /// Positions des meubles posés dans le sens donné (Y = dessous du meuble lui-même), cornières comprises
        /// dans l'encombrement. Chaque position porte son sens de pose.
        /// </summary>
        public static List<PositionMeuble> CalculerPositions(ModeleMeuble modele, PaletteSpec palette, int nombre, CornieresSpec cornieres, OrientationMeuble orientation)
        {
            ModeleMeuble m;
            PaletteSpec p;
            double decalageMeuble, epaisseurDessus;
            Adapter(Orientations.Orienter(modele, orientation), palette, cornieres, out m, out p, out decalageMeuble, out epaisseurDessus);
            List<PositionMeuble> positions = Positions(m, p, CalculerPlan(m, p), nombre);
            foreach (PositionMeuble pos in positions)
            {
                pos.Y += decalageMeuble;
                pos.Orientation = orientation;
            }
            return positions;
        }

        /// <summary>
        /// Dimensions effectives avec cornières d'épaisseur t :
        ///  - chaque meuble : le colis grandit de 2t en longueur et en largeur, de t en dessous (Côté) et de t au-dessus (Dessus) ;
        ///    le meuble est rehaussé de t dans son enveloppe s'il y a des cornières du bas ;
        ///  - charge entière : la palette utile perd 2t en longueur et en largeur, la charge est rehaussée de t (Côté)
        ///    et la hauteur disponible perd t (Dessus).
        /// </summary>
        internal static void Adapter(ModeleMeuble modele, PaletteSpec palette, CornieresSpec c,
            out ModeleMeuble m, out PaletteSpec p, out double decalageMeuble, out double epaisseurDessus)
        {
            m = modele;
            p = palette;
            decalageMeuble = 0;
            epaisseurDessus = 0;
            if (c == null || !c.Actives)
                return;

            double t = c.Epaisseur, bas = c.Cotes ? t : 0, haut = c.Dessus ? t : 0;
            if (c.ParMeuble)
            {
                m = modele.Copier();
                m.Longueur += 2 * t;
                m.Largeur += 2 * t;
                m.Hauteur += bas + haut;
                m.HauteurCdg = modele.HauteurCdgEffective + bas;
                decalageMeuble = bas;
            }
            else
            {
                p = palette.Copier();
                p.Longueur -= 2 * t;
                p.Largeur -= 2 * t;
                p.HauteurPalette += bas;
                p.HauteurMaxTotale -= haut;
                epaisseurDessus = haut;
            }
        }

        public static PlanCouche CalculerPlan(ModeleMeuble m, PaletteSpec p)
        {
            return PlanCouche.Calculer(p.Longueur + 2 * p.DebordMax, p.Largeur + 2 * p.DebordMax,
                m.Longueur, m.Largeur, m.RotationAutorisee);
        }

        private static bool VerifieCdg(PaletteSpec p)
        {
            return p.HauteurMaxCdg > 0 || p.ExcentrationMaxCdg > 0;
        }

        /// <summary>Plus grand nombre de meubles, au plus « borne », dont la palette a un centre de gravité conforme.</summary>
        private static int PlusGrandNombreConforme(ModeleMeuble m, PaletteSpec p, PlanCouche plan, int borne)
        {
            int n = borne;
            if (n <= 0)
                return 0;

            // La hauteur du centre de gravité ne fait que monter quand on ajoute des meubles : recherche dichotomique.
            if (p.HauteurMaxCdg > 0 && Evaluer(m, p, plan, n).HauteurCdg > p.HauteurMaxCdg + Eps)
            {
                int bas = 0, haut = n;
                while (bas < haut)
                {
                    int milieu = bas + (haut - bas + 1) / 2;
                    if (Evaluer(m, p, plan, milieu).HauteurCdg <= p.HauteurMaxCdg + Eps)
                        bas = milieu;
                    else
                        haut = milieu - 1;
                }
                n = bas;
            }

            // Le décalage horizontal dépend de la couche incomplète : on descend jusqu'à une palette équilibrée.
            while (n > 0 && !Evaluer(m, p, plan, n).CdgConforme)
                n--;
            return n;
        }

        private static void DeterminerContraintes(ResultatModele r, int? demande, int cible, int retenu)
        {
            List<Contrainte> liste = new List<Contrainte>();

            if (demande.HasValue && retenu == demande.Value)
                liste.Add(Contrainte.MaximumSaisi);

            if (retenu == r.MaximumPossible)
            {
                if (r.CdgLimitant)
                {
                    liste.Add(Contrainte.CentreGravite);
                }
                else
                {
                    if (r.ParCouche == 0)
                        liste.Add(Contrainte.Surface);
                    if (r.NiveauxHauteur == 0)
                        liste.Add(Contrainte.Hauteur);
                    if (r.ParCouche > 0 && r.Niveaux > 0 && r.CapaciteGeometrique == r.MaximumPossible)
                    {
                        // Une seule couche possible : la surface limite aussi (on ne peut ni ajouter à côté, ni empiler).
                        if (r.Niveaux == 1)
                            liste.Add(Contrainte.Surface);
                        if (r.NiveauxHauteur == r.Niveaux)
                            liste.Add(Contrainte.Hauteur);
                        if (r.NiveauxGerbage.HasValue && r.NiveauxGerbage.Value == r.Niveaux)
                            liste.Add(Contrainte.Gerbage);
                    }
                    if (r.CapaciteCharge.HasValue && r.CapaciteCharge.Value == r.MaximumPossible)
                        liste.Add(Contrainte.Charge);
                }
            }

            if (retenu < cible)
                liste.Add(Contrainte.CentreGravite);

            r.ContraintesLimitantes.AddRange(liste.Distinct().OrderBy(c => (int)c));
        }

        private static string ExpliquerImpossible(ResultatModele r, ModeleMeuble m, PaletteSpec p)
        {
            CultureInfo ci = CultureInfo.InvariantCulture;
            List<string> raisons = new List<string>();
            if (r.ParCouche == 0)
                raisons.Add(string.Format(ci, Langue.T("le colis ({0:0.#} × {1:0.#} mm) ne tient pas sur la palette ({2:0.#} × {3:0.#} mm{4}){5}"),
                    m.Longueur, m.Largeur, p.Longueur + 2 * p.DebordMax, p.Largeur + 2 * p.DebordMax,
                    p.DebordMax > 0 ? Langue.T(", débords compris") : "",
                    m.RotationAutorisee ? Langue.T(", même tourné de 90°") : Langue.T(" (rotation non autorisée)")));
            if (r.NiveauxHauteur == 0)
                raisons.Add(string.Format(ci, Langue.T("le colis ({0:0.#} mm de haut) dépasse la hauteur disponible au-dessus du plateau ({1:0.#} mm)"),
                    m.Hauteur, p.HauteurMaxTotale - p.HauteurPalette));
            if (r.CapaciteCharge.HasValue && r.CapaciteCharge.Value == 0)
                raisons.Add(string.Format(ci, Langue.T("un seul meuble ({0:0.#} kg) dépasse la charge maximale de la palette ({1:0.#} kg)"),
                    m.Poids, p.ChargeMax));
            if (raisons.Count == 0)
                raisons.Add(Langue.T("même un seul meuble place le centre de gravité hors tolérance"));
            string texte = string.Join(" ; ", raisons);
            return Langue.T("Ce modèle ne peut pas être palettisé : ") + texte + ".";
        }

        private static void Repartir(ResultatModele r, ModeleMeuble m, PaletteSpec p, PlanCouche plan, int retenu)
        {
            int pleines = m.Quantite / retenu;
            int reste = m.Quantite % retenu;

            PaletteCalculee modele = Evaluer(m, p, plan, retenu);
            for (int i = 0; i < pleines; i++)
                r.Palettes.Add(modele.Copier());

            if (reste > 0)
            {
                PaletteCalculee derniere = Evaluer(m, p, plan, reste);
                r.Palettes.Add(derniere);
                if (!derniere.CdgConforme)
                    r.Avertissements.Add(string.Format(CultureInfo.InvariantCulture,
                        Langue.T("la dernière palette ({0} meuble(s)) a un centre de gravité hors tolérance (hauteur {1:0} mm, décalage {2:0} mm). Vérifiez son calage."),
                        reste, derniere.HauteurCdg, derniere.ExcentrationCdg));
            }
        }

        /// <summary>Hauteur, poids et centre de gravité d'une palette de « nombre » meubles.</summary>
        internal static PaletteCalculee Evaluer(ModeleMeuble m, PaletteSpec p, PlanCouche plan, int nombre)
        {
            PaletteCalculee e = new PaletteCalculee();
            e.NomModele = m.Nom;
            e.NombreMeubles = nombre;
            e.Couches = plan.Nombre > 0 ? (nombre + plan.Nombre - 1) / plan.Nombre : 0;
            e.HauteurTotale = p.HauteurPalette + e.Couches * m.Hauteur;
            e.PoidsTotal = p.PoidsPalette + nombre * m.Poids;

            double masse = p.PoidsPalette;
            double mx = 0, mz = 0, my = p.PoidsPalette * p.HauteurPalette / 2;
            if (m.Poids > 0)
            {
                foreach (PositionMeuble pos in Positions(m, p, plan, nombre))
                {
                    masse += m.Poids;
                    mx += m.Poids * pos.X;
                    mz += m.Poids * pos.Z;
                    my += m.Poids * (pos.Y + m.HauteurCdgEffective);
                }
            }

            if (masse > 0)
            {
                double cx = mx / masse, cz = mz / masse;
                e.HauteurCdg = my / masse;
                e.ExcentrationCdg = Math.Sqrt(cx * cx + cz * cz);
            }

            e.CdgConforme = (p.HauteurMaxCdg <= 0 || e.HauteurCdg <= p.HauteurMaxCdg + Eps)
                         && (p.ExcentrationMaxCdg <= 0 || e.ExcentrationCdg <= p.ExcentrationMaxCdg + Eps);
            return e;
        }

        internal static List<PositionMeuble> Positions(ModeleMeuble m, PaletteSpec p, PlanCouche plan, int nombre)
        {
            List<PositionMeuble> positions = new List<PositionMeuble>();
            int parCouche = plan.Nombre;
            if (parCouche == 0 || nombre <= 0)
                return positions;

            int pleines = nombre / parCouche;
            int reste = nombre % parCouche;

            for (int c = 0; c < pleines; c++)
                foreach (Emplacement e in plan.Emplacements)
                    positions.Add(Position(e, p.HauteurPalette + c * m.Hauteur, c));

            if (reste > 0)
                foreach (Emplacement e in CoucheIncomplete(plan, reste))
                    positions.Add(Position(e, p.HauteurPalette + pleines * m.Hauteur, pleines));

            double dx, dz;
            DecalageDepart(plan, p, out dx, out dz);
            if (dx != 0 || dz != 0)
            {
                foreach (PositionMeuble pos in positions)
                {
                    pos.X += dx;
                    pos.Z += dz;
                }
            }
            return positions;
        }

        /// <summary>
        /// Décalage qui pousse la charge (calculée centrée) contre le coin de départ choisi.
        /// Si la charge déborde de la palette, le débord est d'abord reporté du côté opposé au coin,
        /// sans jamais dépasser le débord autorisé de chaque côté.
        /// </summary>
        internal static void DecalageDepart(PlanCouche plan, PaletteSpec p, out double dx, out double dz)
        {
            dx = 0;
            dz = 0;
            if (p.Depart == DepartPose.Centre || plan.Nombre == 0)
                return;

            double minX, maxX, minZ, maxZ;
            Emprise(plan, plan.Emplacements, out minX, out maxX, out minZ, out maxZ);
            bool cote_XMoins = p.Depart == DepartPose.CoinAvantGauche || p.Depart == DepartPose.CoinArriereGauche;
            bool cote_ZPlus = p.Depart == DepartPose.CoinAvantGauche || p.Depart == DepartPose.CoinAvantDroit;
            dx = Aligner(minX, maxX, p.Longueur, p.DebordMax, cote_XMoins);
            dz = Aligner(minZ, maxZ, p.Largeur, p.DebordMax, !cote_ZPlus);
        }

        private static double Aligner(double min, double max, double cote, double debord, bool versLeMoins)
        {
            double debordCoteDepart = Math.Max(0, (max - min) - cote - debord);
            return versLeMoins ? (-cote / 2 - debordCoteDepart) - min : (cote / 2 + debordCoteDepart) - max;
        }

        private static PositionMeuble Position(Emplacement e, double y, int couche)
        {
            PositionMeuble pos = new PositionMeuble();
            pos.X = e.X;
            pos.Z = e.Z;
            pos.Y = y;
            pos.Couche = couche;
            pos.Pivote = e.Pivote;
            return pos;
        }

        /// <summary>
        /// Choisit les emplacements d'une couche incomplète pour garder la charge centrée,
        /// puis recentre le groupe sans sortir de l'emprise de la couche complète.
        /// </summary>
        internal static List<Emplacement> CoucheIncomplete(PlanCouche plan, int nombre)
        {
            List<Emplacement> tous = plan.Emplacements;
            List<Emplacement> choisis = new List<Emplacement>();

            if (tous.Count > LimiteEquilibrageFin)
            {
                choisis.AddRange(tous.OrderBy(e => e.X * e.X + e.Z * e.Z).Take(nombre));
            }
            else
            {
                bool[] pris = new bool[tous.Count];
                double sx = 0, sz = 0;
                for (int etape = 1; etape <= nombre; etape++)
                {
                    int meilleur = -1;
                    double meilleurScore = double.MaxValue, meilleureDistance = double.MaxValue;
                    for (int i = 0; i < tous.Count; i++)
                    {
                        if (pris[i])
                            continue;
                        double cx = (sx + tous[i].X) / etape, cz = (sz + tous[i].Z) / etape;
                        double score = cx * cx + cz * cz;
                        double distance = tous[i].X * tous[i].X + tous[i].Z * tous[i].Z;
                        if (score < meilleurScore - Eps || (Math.Abs(score - meilleurScore) <= Eps && distance < meilleureDistance - Eps))
                        {
                            meilleur = i;
                            meilleurScore = score;
                            meilleureDistance = distance;
                        }
                    }
                    pris[meilleur] = true;
                    sx += tous[meilleur].X;
                    sz += tous[meilleur].Z;
                    choisis.Add(tous[meilleur]);
                }
            }

            // Recentrage du groupe, borné à l'emprise de la couche complète (le groupe reste porté).
            double gx = choisis.Average(e => e.X), gz = choisis.Average(e => e.Z);
            double minCoucheX, maxCoucheX, minCoucheZ, maxCoucheZ, minGroupeX, maxGroupeX, minGroupeZ, maxGroupeZ;
            Emprise(plan, tous, out minCoucheX, out maxCoucheX, out minCoucheZ, out maxCoucheZ);
            Emprise(plan, choisis, out minGroupeX, out maxGroupeX, out minGroupeZ, out maxGroupeZ);
            double decalageX = Borner(-gx, minCoucheX - minGroupeX, maxCoucheX - maxGroupeX);
            double decalageZ = Borner(-gz, minCoucheZ - minGroupeZ, maxCoucheZ - maxGroupeZ);

            List<Emplacement> resultat = new List<Emplacement>();
            foreach (Emplacement e in choisis)
            {
                Emplacement d = new Emplacement();
                d.X = e.X + decalageX;
                d.Z = e.Z + decalageZ;
                d.Pivote = e.Pivote;
                resultat.Add(d);
            }
            return resultat;
        }

        private static void Emprise(PlanCouche plan, IEnumerable<Emplacement> emplacements,
            out double minX, out double maxX, out double minZ, out double maxZ)
        {
            minX = double.MaxValue; maxX = double.MinValue; minZ = double.MaxValue; maxZ = double.MinValue;
            foreach (Emplacement e in emplacements)
            {
                double dx, dz;
                plan.Encombrement(e, out dx, out dz);
                minX = Math.Min(minX, e.X - dx / 2); maxX = Math.Max(maxX, e.X + dx / 2);
                minZ = Math.Min(minZ, e.Z - dz / 2); maxZ = Math.Max(maxZ, e.Z + dz / 2);
            }
        }

        private static double Borner(double valeur, double min, double max)
        {
            if (min > max)
                return 0;
            return Math.Max(min, Math.Min(max, valeur));
        }
    }
}
