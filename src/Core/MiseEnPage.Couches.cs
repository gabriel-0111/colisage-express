using System;
using System.Collections.Generic;
using System.Linq;

namespace CalageMeubles.Core
{
    /// <summary>
    /// Feuilles des couches : une par couche (ou groupe de couches identiques). En haut, la vue de dessus cotée de la couche
    /// et la vue 3D de la pile jusqu'à elle (la couche en traits épais) ; en dessous, à gauche du cartouche, le tableau
    /// des positions des meubles et la légende. Tout est dessiné sur la feuille (pas de vue SolidWorks).
    /// </summary>
    public static partial class MiseEnPage
    {
        /// <summary>Colonnes du tableau des positions des meubles d'une couche.</summary>
        public static string[] EnTetePositions { get { return new[] { Langue.T("N°"), Langue.T("Dimensions posées (mm)"), Langue.T("Depuis le bord gauche"), Langue.T("Depuis le bord avant"), Langue.T("Face avant") }; } }
        private static readonly double[] ColonnesPositions = { 7, 22, 12, 12, 15 };
        private const double EcartColonnes = 6;

        private static double LargeurPositions
        {
            get { return ColonnesPositions.Sum(); }
        }

        /// <summary>
        /// Une feuille par couche. Si le tableau des positions y laisse trop peu de place aux vues (beaucoup de meubles,
        /// petit format), il passe sur une feuille à lui, juste après.
        /// </summary>
        private static List<FeuillePlan> FeuillesCouches(DossierPreparation d, double W, double H)
        {
            List<FeuillePlan> feuilles = new List<FeuillePlan>();
            double zone = W - MargeGauche - MargeDroite;
            foreach (CouchePreparation c in d.Couches)
            {
                double largeurBande;
                FeuillePlan f = FeuilleCouche(d, c, W, H, true, out largeurBande);
                if (largeurBande >= 0.6 * zone)
                {
                    feuilles.Add(f);
                    continue;
                }
                feuilles.Add(FeuilleCouche(d, c, W, H, false, out largeurBande));
                feuilles.Add(FeuillePositions(d, c, W, H));
            }
            return feuilles;
        }

        /// <summary>Feuille du seul tableau des positions d'une couche, en colonnes sur toute la largeur (au-dessus du cartouche à droite).</summary>
        private static FeuillePlan FeuillePositions(DossierPreparation d, CouchePreparation c, double W, double H)
        {
            FeuillePlan f = new FeuillePlan(c.Nom + Langue.T(" (positions)"));
            double haut = TitreFeuille(f.Dessin, d.Titre, Langue.T("Position des meubles — ") + c.Nom, W, H);
            double xCartouche = W - CartoucheLargeur - 2, hautCartouche = MargeBas + CartoucheHauteur + 6;
            Flux flux = new Flux(W - MargeDroite, haut, hautCartouche);
            int n = (int)Math.Floor((W - MargeGauche - MargeDroite + EcartColonnes) / (LargeurPositions + EcartColonnes));
            for (int k = 0; k < n; k++)
            {
                double x = MargeGauche + k * (LargeurPositions + EcartColonnes);
                flux.Ajouter(x, LargeurPositions, haut, x + LargeurPositions > xCartouche ? hautCartouche : MargeBas + 2);
            }
            PlacerPositions(f, flux, d, c);
            return f;
        }

        /// <summary>Tableau des positions, coupé en morceaux (en-tête répété) s'il ne tient pas dans une colonne.</summary>
        private static void PlacerPositions(FeuillePlan f, Flux flux, DossierPreparation d, CouchePreparation c)
        {
            PaletteSpec p = d.Palette;
            List<string[]> lignes = c.Meubles.OrderBy(m => m.Ordre).Select(m => new[]
            {
                m.Ordre.ToString(Fr),
                string.Format("{0} × {1} × {2}", Cote(m.X1 - m.X0), Cote(m.Z1 - m.Z0), Cote(m.Hauteur)),
                Nb(Math.Round(m.X0 + p.Longueur / 2)),
                Nb(Math.Round(p.Largeur / 2 - m.Z1)),
                NomFace(m.Face)
            }).ToList();
            int i = 0, colonne = 0;
            bool titre = true;
            while (i < lignes.Count)
            {
                double titreH = titre ? 7 : 0;
                int debut = i;
                Func<int, int> combien = col =>
                {
                    int n = 0;
                    for (int k = 1; debut + k <= lignes.Count; k++)
                    {
                        double h;
                        Tableau(0, 0, ColonnesPositions, Morceau(lignes, debut, k), out h, new[] { 0 });
                        if (titreH + h > flux.Place(col) && !(k == 1 && flux.Neuve(col)))
                            break;
                        n = k;
                    }
                    return n;
                };
                colonne = flux.Trouver(colonne, LargeurPositions, col => combien(col) > 0);
                int nombre = Math.Max(1, combien(colonne));
                double[] col0 = flux.Colonnes[colonne];
                if (titre)
                {
                    f.Dessin.Texte(col0[0], col0[4] - 2.5, Langue.T("Position des meubles"), TexteSousTitre, Alignement.Gauche, true);
                    col0[4] -= 7;
                    titre = false;
                }
                double hauteur;
                f.Dessin.Ajouter(Tableau(col0[0], col0[4], ColonnesPositions, Morceau(lignes, i, nombre), out hauteur, new[] { 0 }));
                col0[4] -= hauteur + 6;
                i += nombre;
            }
        }

        /// <summary>
        /// Colonnes où les blocs de texte (titre, tableau, légende) se suivent de haut en bas. Un bloc va dans la première colonne,
        /// à partir de celle du bloc précédent du même genre, assez large et où il tient. Sinon, une nouvelle colonne s'ouvre
        /// à droite de la bande des vues, qui rétrécit d'autant.
        /// </summary>
        private class Flux
        {
            public Flux(double droiteBande, double hautBande, double basBande)
            {
                Colonnes = new List<double[]>();
                DroiteBande = droiteBande;
                HautBande = hautBande;
                BasBande = basBande;
            }

            /// <summary>{x, largeur, haut, bas, y courant}.</summary>
            public List<double[]> Colonnes { get; private set; }
            public double DroiteBande { get; private set; }
            public double HautBande { get; private set; }
            public double BasBande { get; private set; }

            public void Ajouter(double x, double largeur, double haut, double bas)
            {
                Colonnes.Add(new[] { x, largeur, haut, bas, haut });
            }

            public bool Neuve(int i)
            {
                return Colonnes[i][4] >= Colonnes[i][2] - 1e-9;
            }

            public double Place(int i)
            {
                return Colonnes[i][4] - Colonnes[i][3];
            }

            /// <summary>Première colonne à partir de « debut », large d'au moins « largeur », où « tient » est vrai ; sinon une nouvelle colonne.</summary>
            public int Trouver(int debut, double largeur, Func<int, bool> tient)
            {
                for (int i = debut; i < Colonnes.Count; i++)
                    if (Colonnes[i][1] >= largeur - 1e-9 && tient(i))
                        return i;
                double x = DroiteBande - LargeurPositions;
                Ajouter(x, LargeurPositions, HautBande, BasBande);
                DroiteBande = x - 8;
                return Colonnes.Count - 1;
            }
        }

        /// <param name="avecTableau">Tableau des positions sur la feuille (sinon il est sur une feuille à lui).</param>
        /// <param name="largeurBande">Largeur laissée aux vues (mm).</param>
        private static FeuillePlan FeuilleCouche(DossierPreparation d, CouchePreparation c, double W, double H, bool avecTableau, out double largeurBande)
        {
            FeuillePlan f = new FeuillePlan(c.Nom);
            PaletteSpec p = d.Palette;
            string sousTitre = string.Format(Fr, Langue.T("{0} : {1} meuble(s){2}, dessus à {3} mm du sol"), c.Nom, c.Meubles.Count,
                c.NombreCouches > 1 ? Langue.T(" par couche") : "", Nb(c.HauteurDessus));
            double haut = TitreFeuille(f.Dessin, d.Titre, sousTitre, W, H);
            double xCartouche = W - CartoucheLargeur - 2, hautCartouche = MargeBas + CartoucheHauteur + 6;

            // Sous les vues, à gauche du cartouche : colonnes de la largeur du tableau, ou une seule plus étroite (pour la légende).
            Flux flux = new Flux(W - MargeDroite, haut, hautCartouche);
            double largeurSous = xCartouche - 6 - MargeGauche;
            int nSous = largeurSous >= LargeurPositions ? (int)Math.Floor((largeurSous + EcartColonnes) / (LargeurPositions + EcartColonnes)) : largeurSous >= 45 ? 1 : 0;
            for (int k = 0; k < nSous; k++)
            {
                double l = (largeurSous - (nSous - 1) * EcartColonnes) / nSous;
                flux.Ajouter(MargeGauche + k * (l + EcartColonnes), l, hautCartouche - 4, MargeBas + 2);
            }

            if (avecTableau)
                PlacerPositions(f, flux, d, c);

            // Légende, paragraphe par paragraphe, dans l'ordre.
            bool titre = true;
            int colonne = 0;
            foreach (string paragraphe in LegendeCouche(d, c))
            {
                bool avecTitre = titre;
                Func<int, double> hauteurPour = col => (avecTitre ? 7 : 0) + Envelopper(paragraphe, flux.Colonnes[col][1], TexteCourant).Count * 4.4;
                colonne = flux.Trouver(colonne, 45, col => hauteurPour(col) <= flux.Place(col) || flux.Neuve(col));
                double[] col0 = flux.Colonnes[colonne];
                if (titre)
                {
                    f.Dessin.Texte(col0[0], col0[4] - 2.5, Langue.T("Légende"), TexteSousTitre, Alignement.Gauche, true);
                    col0[4] -= 7;
                    titre = false;
                }
                foreach (string ligne in Envelopper(paragraphe, col0[1], TexteCourant))
                {
                    f.Dessin.Texte(col0[0], col0[4] - 2, ligne, TexteCourant);
                    col0[4] -= 4.4;
                }
                col0[4] -= 1.2;
            }

            // Bande des vues, au-dessus du cartouche : vue de dessus à gauche, vue 3D à droite.
            largeurBande = flux.DroiteBande - MargeGauche;
            double xBande = MargeGauche, hauteurBande = haut - hautCartouche;
            double[] marges = MargesPlan(c, p);
            double ex0, ex1, ez0, ez1;
            EtenduePlan(c, p, out ex0, out ex1, out ez0, out ez1);
            List<double[]> boites;
            List<bool> epaisses;
            BoitesPile(d, c, out boites, out epaisses);
            double[] b = Englobante(boites);
            double wIso = (b[1] - b[0] + b[5] - b[4]) * 0.7071, hIso = (b[3] - b[2]) * 0.8165 + (b[1] - b[0] + b[5] - b[4]) * 0.4082;

            double meilleur = -1, part = 0.55;
            int ePlan = Echelles.Last(), eIso = Echelles.Last();
            for (double s = 0.35; s <= 0.701; s += 0.05)
            {
                double lp = largeurBande * s - 4, li = largeurBande * (1 - s) - 4;
                int ep = Echelle(ex1 - ex0, ez1 - ez0, lp - marges[0] - marges[1], hauteurBande - marges[2] - marges[3]);
                int ei = Echelle(wIso, hIso, li - 16, hauteurBande - 16);
                double surface = (ex1 - ex0) * (ez1 - ez0) / ((double)ep * ep) + wIso * hIso / ((double)ei * ei);
                if (surface > meilleur + 1e-6)
                {
                    meilleur = surface;
                    part = s;
                    ePlan = ep;
                    eIso = ei;
                }
            }
            double largeurPlan = largeurBande * part - 4;
            f.Dessin.Ajouter(VueDessusCouche(c, p, xBande, hautCartouche, largeurPlan, hauteurBande, ePlan));
            f.Dessin.Ajouter(Vue3DCouche(c, p, boites, epaisses, b, xBande + largeurPlan + 8, hautCartouche, largeurBande - largeurPlan - 8, hauteurBande, eIso,
                d.Contenu.Positions.Where(x => x.Couche == c.Derniere - 1).Select(x => CalculCornieres.BoiteMeuble(d.Modele, x)).ToList()));
            return f;
        }

        private static List<string[]> Morceau(List<string[]> lignes, int debut, int nombre)
        {
            List<string[]> l = new List<string[]> { EnTetePositions };
            l.AddRange(lignes.Skip(debut).Take(nombre));
            return l;
        }

        private static string NomFace(FaceAvant f)
        {
            switch (f)
            {
                case FaceAvant.Avant: return Langue.T("vers l'avant");
                case FaceAvant.Arriere: return Langue.T("vers l'arrière");
                case FaceAvant.Gauche: return Langue.T("vers la gauche");
                case FaceAvant.Droite: return Langue.T("vers la droite");
                case FaceAvant.Dessus: return Langue.T("vers le haut");
                default: return Langue.T("vers le bas");
            }
        }

        private static List<string> LegendeCouche(DossierPreparation d, CouchePreparation c)
        {
            PaletteSpec p = d.Palette;
            List<string> l = new List<string>
            {
                Langue.T("Vue de dessus : avant de la palette en bas. Les numéros donnent l'ordre de pose dans la couche."),
                p.Depart == DepartPose.Centre ? Langue.T("La charge est centrée sur la palette.")
                    : Langue.T("Commencer au ") + TexteResultats.NomDepart(p.Depart) + Langue.T(" (repère « départ »)."),
                Langue.T("Trait épais sur un meuble : sa face avant (vue de face dans SolidWorks). Cercle : face avant vers le haut ; croix : vers le bas."),
                Langue.T("Positions : coin avant gauche de chaque meuble, mesuré depuis les bords gauche et avant de la palette."),
                c.Premiere == 1
                    ? string.Format(Langue.T("Vue 3D : {0} en traits épais, {1} sur la palette."), c.NombreCouches > 1 ? Langue.T("les couches") : Langue.T("la couche"), c.NombreCouches > 1 ? Langue.T("posées") : Langue.T("posée"))
                    : string.Format(Langue.T("Vue 3D : {0} en traits épais, sur les couches déjà posées."), c.NombreCouches > 1 ? Langue.T("ces couches") : Langue.T("cette couche"))
            };
            if (c.NombreCouches > 1)
                l.Add(string.Format(Fr, Langue.T("Poser {0} couches identiques selon ce plan."), c.NombreCouches));
            return l;
        }

        /// <summary>Étendue de la vue de dessus {x0, x1, z0, z1} : palette et meubles (débord compris).</summary>
        private static void EtenduePlan(CouchePreparation c, PaletteSpec p, out double ex0, out double ex1, out double ez0, out double ez1)
        {
            ex0 = Math.Min(-p.Longueur / 2, c.Meubles.Min(m => m.X0));
            ex1 = Math.Max(p.Longueur / 2, c.Meubles.Max(m => m.X1));
            ez0 = Math.Min(-p.Largeur / 2, c.Meubles.Min(m => m.Z0));
            ez1 = Math.Max(p.Largeur / 2, c.Meubles.Max(m => m.Z1));
        }

        /// <summary>Cotes de la charge en plus de celles de la palette : quand elle n'en couvre pas exactement le plateau.</summary>
        private static void CotesCharge(CouchePreparation c, PaletteSpec p, out bool longueur, out bool largeur)
        {
            longueur = Math.Abs(c.Meubles.Min(m => m.X0) + p.Longueur / 2) > 0.5 || Math.Abs(c.Meubles.Max(m => m.X1) - p.Longueur / 2) > 0.5;
            largeur = Math.Abs(c.Meubles.Min(m => m.Z0) + p.Largeur / 2) > 0.5 || Math.Abs(c.Meubles.Max(m => m.Z1) - p.Largeur / 2) > 0.5;
        }

        /// <summary>Place autour du dessin de la vue de dessus {gauche, droite, haut, bas} (mm) : titre, cotes, « AVANT ».</summary>
        private static double[] MargesPlan(CouchePreparation c, PaletteSpec p)
        {
            bool cl, cz;
            CotesCharge(c, p, out cl, out cz);
            return new double[] { 14, cz ? 11 : 3, 21, cl ? 17 : 8 };
        }

        /// <summary>Vue de dessus de la couche dans le panneau, à l'échelle 1:e, avec les cotes de la palette et de la charge.</summary>
        private static DessinPlan VueDessusCouche(CouchePreparation c, PaletteSpec p, double x0, double y0, double largeur, double hauteur, int e)
        {
            DessinPlan dessin = new DessinPlan();
            double[] m = MargesPlan(c, p);
            double ex0, ex1, ez0, ez1;
            EtenduePlan(c, p, out ex0, out ex1, out ez0, out ez1);
            dessin.Texte(x0 + largeur / 2, y0 + hauteur - 2.5, Couper(string.Format(Langue.T("Vue de dessus 1:{0}"), e), largeur, TexteCourant),
                TexteCourant, Alignement.Centre, true);
            double cx = x0 + m[0] + (largeur - m[0] - m[1]) / 2, cy = y0 + m[3] + (hauteur - m[2] - m[3]) / 2;
            double mx = (ex0 + ex1) / 2, mz = (ez0 + ez1) / 2;
            Func<double, double> sx = X => cx + (X - mx) / e;
            Func<double, double> sy = Z => cy - (Z - mz) / e;
            DessinerPlanCouche(dessin, c, p, sx, sy, ez1);

            // Palette : longueur au-dessus, largeur à gauche. Charge, si elle ne couvre pas le plateau : en dessous et à droite.
            dessin.Ajouter(CoteHorizontale(sx(-p.Longueur / 2), sx(p.Longueur / 2), sy(-p.Largeur / 2), sy(ez0) + 7, Cote(p.Longueur)));
            dessin.Ajouter(CoteVerticale(sy(p.Largeur / 2), sy(-p.Largeur / 2), sx(-p.Longueur / 2), sx(ex0) - 7, Cote(p.Largeur)));
            bool cl, cz;
            CotesCharge(c, p, out cl, out cz);
            double cx0 = c.Meubles.Min(q => q.X0), cx1 = c.Meubles.Max(q => q.X1), cz0 = c.Meubles.Min(q => q.Z0), cz1 = c.Meubles.Max(q => q.Z1);
            // Lignes d'attache depuis le bord de la palette : elles ne traversent pas le plateau vide.
            if (cl)
            {
                dessin.Ajouter(CoteHorizontale(sx(cx0), sx(cx1), sy(ez1), sy(ez1) - 14, Cote(cx1 - cx0)));
                // « AVANT » glisse le long du bord avant pour ne pas être coupé par une ligne d'attache ni toucher « départ ».
                TextePlan avant = dessin.Textes.First(x => x.Texte == Langue.T("AVANT"));
                TextePlan depart = dessin.Textes.FirstOrDefault(x => x.Texte == Langue.T("départ"));
                double x0p = sx(ex0), x1p = sx(ex1), centre = avant.X, demi = avant.Largeur / 2 + 3;
                for (int k = 0; k <= 200; k++)
                {
                    double essai = centre + (k % 2 == 0 ? 1 : -1) * ((k + 1) / 2) * 1.0;
                    if (essai - demi < x0p || essai + demi > x1p)
                        continue;
                    avant.X = essai;
                    double[] a = avant.Emprise();
                    bool libre = Math.Abs(essai - sx(cx0)) > demi && Math.Abs(essai - sx(cx1)) > demi;
                    if (depart != null)
                    {
                        double[] b = depart.Emprise();
                        libre &= !(a[0] < b[2] + 1 && b[0] < a[2] + 1 && a[1] < b[3] && b[1] < a[3]);
                    }
                    if (libre)
                        break;
                    avant.X = centre;
                }
            }
            if (cz)
                dessin.Ajouter(CoteVerticale(sy(cz1), sy(cz0), sx(ex1), sx(ex1) + 8, Cote(cz1 - cz0)));
            return dessin;
        }

        /// <summary>Boîtes de la pile jusqu'à la dernière couche du groupe : la palette, puis les meubles ; ceux du groupe en traits épais.</summary>
        private static void BoitesPile(DossierPreparation d, CouchePreparation c, out List<double[]> boites, out List<bool> epaisses)
        {
            PaletteSpec p = d.Palette;
            boites = new List<double[]> { new[] { -p.Longueur / 2, p.Longueur / 2, 0, p.HauteurPalette, -p.Largeur / 2, p.Largeur / 2 } };
            epaisses = new List<bool> { false };
            foreach (PositionMeuble x in d.Contenu.Positions.Where(x => x.Couche <= c.Derniere - 1))
            {
                boites.Add(CalculCornieres.BoiteMeuble(d.Modele, x));
                epaisses.Add(x.Couche >= c.Premiere - 1);
            }
        }

        private static double[] Englobante(IList<double[]> boites)
        {
            double[] b = new double[6];
            for (int k = 0; k < 3; k++)
            {
                b[2 * k] = boites.Min(x => x[2 * k]);
                b[2 * k + 1] = boites.Max(x => x[2 * k + 1]);
            }
            return b;
        }

        /// <summary>Vue 3D (isométrique) de la pile, cotée en hauteur, avec les numéros de pose sur le dessus de la couche.</summary>
        private static DessinPlan Vue3DCouche(CouchePreparation c, PaletteSpec p, List<double[]> boites, List<bool> epaisses, double[] b,
            double x0, double y0, double largeur, double hauteur, int e, List<double[]> dessus)
        {
            DessinPlan dessin = new DessinPlan();
            dessin.Texte(x0 + largeur / 2, y0 + hauteur - 2.5, Couper(string.Format(Langue.T("Vue 3D 1:{0}"), e), largeur, TexteCourant), TexteCourant, Alignement.Centre, true);
            double u0 = double.MaxValue, u1 = double.MinValue, w0 = double.MaxValue, w1 = double.MinValue;
            for (int i = 0; i < 8; i++)
            {
                double[] q = Projeter(VueStandard.Isometrique, b[(i & 1) == 0 ? 0 : 1], b[(i & 2) == 0 ? 2 : 3], b[(i & 4) == 0 ? 4 : 5]);
                u0 = Math.Min(u0, q[0]); u1 = Math.Max(u1, q[0]);
                w0 = Math.Min(w0, q[1]); w1 = Math.Max(w1, q[1]);
            }
            // Zone du dessin : 14 mm à gauche pour la cote de hauteur, 7 en haut pour le titre, 9 en bas pour « AVANT ».
            double cx = x0 + 14 + (largeur - 16) / 2, cy = y0 + 9 + (hauteur - 16) / 2;
            Func<double, double, double, double[]> versFeuille = (x, y, z) =>
            {
                double[] q = Projeter(VueStandard.Isometrique, x, y, z);
                return new[] { cx + (q[0] - (u0 + u1) / 2) / e, cy + (q[1] - (w0 + w1) / 2) / e };
            };
            dessin.Ajouter(AretesVues(boites, epaisses, versFeuille));

            // Hauteur du dessus de la couche, depuis le sol, au coin avant gauche.
            double[] sol = versFeuille(b[0], 0, b[5]), sommet = versFeuille(b[0], c.HauteurDessus, b[5]);
            dessin.Ajouter(CoteVerticale(sol[1], sommet[1], sol[0], sol[0] - 7, Cote(c.HauteurDessus)));
            double[] avant = versFeuille(0, 0, p.Largeur / 2);
            dessin.Texte(avant[0], avant[1] - 5.5, Langue.T("AVANT"), TexteCourant, Alignement.Centre, true);

            // Numéros de pose au milieu du dessus des meubles de la couche (s'ils y tiennent).
            foreach (MeublePose m in c.Meubles)
            {
                double mx = (m.X0 + m.X1) / 2, mz = (m.Z0 + m.Z1) / 2;
                double[] boite = dessus.FirstOrDefault(x => Math.Abs((x[0] + x[1]) / 2 - mx) < 1 && Math.Abs((x[4] + x[5]) / 2 - mz) < 1);
                if (boite == null)
                    continue;
                double h = Math.Min(3.5, Math.Min(m.X1 - m.X0, m.Z1 - m.Z0) * 0.3 / e);
                if (h < 1.8)
                    continue;
                double[] q = versFeuille(mx, boite[3], mz);
                dessin.Texte(q[0], q[1], m.Ordre.ToString(Fr), h, Alignement.Centre, true);
            }
            return dessin;
        }

        /// <summary>
        /// Arêtes vues de boîtes en vue isométrique (regard depuis +X, +Y, +Z) : les parties cachées par une autre boîte sont ôtées.
        /// Chaque boîte montre son dessus, sa face avant (Z+) et sa face droite (X+), soit neuf arêtes.
        /// </summary>
        /// <param name="opaques">Boîtes qui cachent ce qui est derrière elles (toutes si null ; le film est transparent).</param>
        public static DessinPlan AretesVues(IList<double[]> boites, IList<bool> epaisses, Func<double, double, double, double[]> versFeuille, IList<bool> opaques = null)
        {
            DessinPlan d = new DessinPlan();
            double[] oeil = { 1, 1, 1 };
            // Encombrement de chaque boîte sur la feuille : seules celles qui couvrent le point peuvent le cacher.
            List<double[]> emprises = boites.Select(b =>
            {
                double[] r = { double.MaxValue, double.MaxValue, double.MinValue, double.MinValue };
                for (int k = 0; k < 8; k++)
                {
                    double[] s = versFeuille(b[(k & 1) == 0 ? 0 : 1], b[(k & 2) == 0 ? 2 : 3], b[(k & 4) == 0 ? 4 : 5]);
                    r[0] = Math.Min(r[0], s[0]); r[1] = Math.Min(r[1], s[1]);
                    r[2] = Math.Max(r[2], s[0]); r[3] = Math.Max(r[3], s[1]);
                }
                return r;
            }).ToList();
            for (int i = 0; i < boites.Count; i++)
            {
                double[] b = boites[i];
                double x0 = b[0], x1 = b[1], y0 = b[2], y1 = b[3], z0 = b[4], z1 = b[5];
                double[][] aretes =
                {
                    new[] { x0, y1, z0, x1, y1, z0 }, new[] { x1, y1, z0, x1, y1, z1 }, new[] { x1, y1, z1, x0, y1, z1 }, new[] { x0, y1, z1, x0, y1, z0 },
                    new[] { x0, y0, z1, x1, y0, z1 }, new[] { x0, y0, z1, x0, y1, z1 }, new[] { x1, y0, z1, x1, y1, z1 },
                    new[] { x1, y0, z1, x1, y0, z0 }, new[] { x1, y0, z0, x1, y1, z0 }
                };
                int moi = i;
                foreach (double[] a in aretes)
                {
                    Func<double, double[]> point = t => new[] { a[0] + (a[3] - a[0]) * t, a[1] + (a[4] - a[1]) * t, a[2] + (a[5] - a[2]) * t };
                    double[] p = versFeuille(a[0], a[1], a[2]), q = versFeuille(a[3], a[4], a[5]);
                    Func<double, bool> vu = t =>
                    {
                        double[] m = point(t);
                        double u = p[0] + (q[0] - p[0]) * t, w = p[1] + (q[1] - p[1]) * t;
                        for (int j = 0; j < boites.Count; j++)
                        {
                            double[] r = emprises[j];
                            if (j == moi || (opaques != null && !opaques[j]) || u < r[0] - 1e-6 || u > r[2] + 1e-6 || w < r[1] - 1e-6 || w > r[3] + 1e-6)
                                continue;
                            if (Traverse(m, oeil, boites[j]))
                                return false;
                        }
                        return true;
                    };
                    double longueur = Math.Sqrt((q[0] - p[0]) * (q[0] - p[0]) + (q[1] - p[1]) * (q[1] - p[1]));
                    if (longueur < 0.05)
                        continue;
                    int n = Math.Max(2, (int)Math.Ceiling(longueur / 0.5));
                    int debut = -1;
                    for (int k = 0; k <= n; k++)
                    {
                        bool v = k < n && vu((k + 0.5) / n);
                        if (v && debut < 0)
                            debut = k;
                        else if (!v && debut >= 0)
                        {
                            double ta = debut == 0 ? 0 : Limite(vu, (debut - 0.5) / n, (debut + 0.5) / n);
                            double tb = k == n ? 1 : Limite(vu, (k - 0.5) / n, (k + 0.5) / n);
                            d.Trait(p[0] + (q[0] - p[0]) * ta, p[1] + (q[1] - p[1]) * ta, p[0] + (q[0] - p[0]) * tb, p[1] + (q[1] - p[1]) * tb, epaisses[i]);
                            debut = -1;
                        }
                    }
                }
            }
            return d;
        }

        /// <summary>Limite entre a et b où « vu » change de valeur (vu(a) ≠ vu(b)).</summary>
        private static double Limite(Func<double, bool> vu, double a, double b)
        {
            bool va = vu(a);
            for (int k = 0; k < 14; k++)
            {
                double m = (a + b) / 2;
                if (vu(m) == va)
                    a = m;
                else
                    b = m;
            }
            return (a + b) / 2;
        }
    }
}
