using System;
using System.Collections.Generic;
using System.Linq;

namespace CalageMeubles.Core
{
    /// <summary>
    /// Mise en plan d'un colis en kit. Tout est dessiné (traits, cercles, textes) : pas de vue de modèle, les panneaux du kit
    /// n'étant pas des pièces SolidWorks. Vues en projection européenne et vues 3D isométriques aux arêtes cachées ôtées.
    /// </summary>
    public static partial class MiseEnPage
    {
        /// <summary>Feuilles de la mise en plan d'un kit : ensemble, éclaté, nomenclature, couches, étapes, selon le contenu coché.</summary>
        public static List<FeuillePlan> FeuillesKit(DossierKit d, MiseEnPlanSpec s, double largeur, double hauteur, DateTime? date = null)
        {
            double[] zone = s.ZoneCartouche;
            _cartoucheLargeur = zone[0];
            _cartoucheHauteur = zone[1];
            List<FeuillePlan> feuilles = new List<FeuillePlan>();
            HashSet<FeuillePlan> aEchelle = new HashSet<FeuillePlan>();
            if (d != null)
            {
                bool tableSurEnsemble = s.Nomenclature && !s.VueEclatee;
                bool aPart = false;
                if (s.VuesEnsemble || tableSurEnsemble)
                {
                    bool p;
                    FeuillePlan f = EnsembleKit(d, s.VuesEnsemble, tableSurEnsemble, largeur, hauteur, out p);
                    aPart |= p;
                    feuilles.Add(f);
                    if (s.VuesEnsemble)
                        aEchelle.Add(f);
                }
                if (s.VueEclatee)
                {
                    bool p;
                    FeuillePlan f = EclateKit(d, s.Nomenclature, largeur, hauteur, out p);
                    aPart |= p;
                    feuilles.Add(f);
                    aEchelle.Add(f);
                }
                if (aPart)
                    feuilles.Add(NomenclatureKitAPart(d, largeur, hauteur));
                if (s.PlanCouches)
                    foreach (CoucheKit c in d.Resultat.Couches)
                    {
                        List<FeuillePlan> fc = FeuillesCoucheKit(d, c, largeur, hauteur);
                        aEchelle.Add(fc[0]);
                        feuilles.AddRange(fc);
                    }
                if (s.Etapes)
                    feuilles.AddRange(EtapesKit(d, largeur, hauteur));
                if (s.VuesEnsemble && d.Etiquettes != null && d.Etiquettes.Poses.Count > 0)
                    feuilles.Add(FeuilleEtiquettes(d.Etiquettes, d.Titre, largeur, hauteur));
            }
            HashSet<string> pris = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            foreach (FeuillePlan f in feuilles)
            {
                string nom = f.Nom;
                for (int k = 2; pris.Contains(nom); k++)
                    nom = f.Nom.EndsWith(")") ? f.Nom.Substring(0, f.Nom.Length - 1) + " " + k + ")" : f.Nom + " " + k;
                f.Nom = nom;
                pris.Add(nom);
            }
            if (s.CadreAddIn)
                for (int i = 0; i < feuilles.Count; i++)
                    feuilles[i].Cadre.Ajouter(CadreEtCartoucheKit(d, s, feuilles[i], aEchelle.Contains(feuilles[i]), i + 1, feuilles.Count, largeur, hauteur, date ?? DateTime.Today));
            return feuilles;
        }

        /// <summary>Cadre et cartouche de l'add-in, avec les informations du colis en kit.</summary>
        /// <param name="titre">Titre, carton et panneaux à inscrire à la place de ceux du colis (feuilles communes à plusieurs colis), ou null.</param>
        public static DessinPlan CadreEtCartoucheKit(DossierKit d, MiseEnPlanSpec s, FeuillePlan f, bool aEchelle, int numero, int total, double W, double H, DateTime date,
            string titre = null, string carton = null, string panneaux = null, string meuble = null)
        {
            DessinPlan c = new DessinPlan();
            c.Rectangle(20, 10, W - 10, H - 10, true);
            double x0 = W - 10 - (CartoucheLargeur - 10), x1 = W - 10, y0 = 10, y1 = 10 + CartoucheHauteur - 10;
            c.Rectangle(x0, y0, x1, y1, true);
            double[] colonnes = { 75, 60, 50 };
            double[] lignes = { y1 - 14, y1 - 25, y1 - 36 };
            foreach (double y in lignes)
                c.Trait(x0, y, x1, y);
            double xa = x0 + colonnes[0], xb = xa + colonnes[1];
            c.Trait(xa, y0, xa, lignes[0]);
            c.Trait(xb, y0, xb, lignes[0]);
            KitSpec k = d.Kit;
            ResultatKit r = d.Resultat;
            Case(c, x0, y1, x1 - x0, Langue.T("Titre"), titre ?? d.Titre, 3.5, true);
            Case(c, x0, lignes[0], colonnes[0], Langue.T("Meuble"), meuble ?? (string.IsNullOrWhiteSpace(k.Nom) ? "—" : k.Nom.Trim()), 2.8, true);
            Case(c, xa, lignes[0], colonnes[1], Langue.T("Carton"), carton ?? string.Format(Fr, "{0} × {1} × {2}", Nb(r.Carton.ExterieurLongueur), Nb(r.Carton.ExterieurLargeur), Nb(r.Carton.ExterieurHauteur)), 2.8, false);
            Case(c, xb, lignes[0], colonnes[2], Langue.T("Panneaux"), panneaux ?? string.Format(Fr, Langue.T("{0} en {1} couche(s)"), r.NombrePanneaux, r.Couches.Count), 2.8, false);
            Case(c, x0, lignes[1], colonnes[0], Langue.T("Dessiné par"), string.IsNullOrWhiteSpace(s.DessinePar) ? "—" : s.DessinePar.Trim(), 2.8, false);
            Case(c, xa, lignes[1], colonnes[1], Langue.T("Date"), date.ToString("dd/MM/yyyy", Fr), 2.8, false);
            Case(c, xb, lignes[1], colonnes[2], Langue.T("Format"), (s.Format == FormatFeuille.A4Paysage ? "A4" : "A3") + Langue.T(" paysage"), 2.8, false);
            Case(c, x0, lignes[2], colonnes[0], Langue.T("Document"), Langue.T("Colisage d'un meuble en kit"), 2.8, true);
            c.Texte(x0 + 1.5, lignes[2] - 12.5, Auteur.Signature, 2.5);
            c.Texte(x0 + 1.5, lignes[2] - 17, Langue.T("Projection européenne"), 2.5);
            Case(c, xa, lignes[2], colonnes[1], Langue.T("Feuille"), string.Format(Fr, "{0} / {1}", numero, total), 3.5, true);
            c.Texte(xa + 1.5, lignes[2] - 13, Couper(f.Nom, colonnes[1] - 3, 2.5), 2.5);
            Case(c, xb, lignes[2], colonnes[2], Langue.T("Échelle"), aEchelle ? Langue.T("voir sous les vues") : "—", 2.8, false);
            return c;
        }

        // ------------------------------------------------------------------ Outils de dessin

        /// <summary>Encombrement d'une projection isométrique de la boîte b (repère des vues) : {u0, u1, w0, w1}.</summary>
        private static double[] EmpriseIso(double[] b)
        {
            double u0 = double.MaxValue, u1 = double.MinValue, w0 = double.MaxValue, w1 = double.MinValue;
            for (int i = 0; i < 8; i++)
            {
                double[] q = Projeter(VueStandard.Isometrique, b[(i & 1) == 0 ? 0 : 1], b[(i & 2) == 0 ? 2 : 3], b[(i & 4) == 0 ? 4 : 5]);
                u0 = Math.Min(u0, q[0]); u1 = Math.Max(u1, q[0]);
                w0 = Math.Min(w0, q[1]); w1 = Math.Max(w1, q[1]);
            }
            return new[] { u0, u1, w0, w1 };
        }

        /// <summary>Point du modèle → feuille, pour une vue isométrique de la boîte b centrée en (cx, cy) à l'échelle 1:e.</summary>
        private static Func<double, double, double, double[]> CadrerIso(double[] b, double cx, double cy, double e)
        {
            double[] p = EmpriseIso(b);
            return (x, y, z) =>
            {
                double[] q = Projeter(VueStandard.Isometrique, x, y, z);
                return new[] { cx + (q[0] - (p[0] + p[1]) / 2) / e, cy + (q[1] - (p[2] + p[3]) / 2) / e };
            };
        }

        /// <summary>Vue 3D d'éléments du kit : arêtes vues seulement, en traits épais pour ceux de « epais ».</summary>
        private static DessinPlan Vue3DKit(IList<ElementKit> fins, IList<ElementKit> epais, Func<ElementKit, double> dz, Func<double, double, double, double[]> versFeuille)
        {
            List<double[]> boites = fins.Concat(epais).Select(e => e.Boite(dz(e))).ToList();
            List<bool> epaisses = fins.Select(e => false).Concat(epais.Select(e => true)).ToList();
            return AretesVues(boites, epaisses, versFeuille);
        }

        /// <summary>Hachures à 45° dans le rectangle (x0, y0)-(x1, y1), tous les « pas » mm.</summary>
        private static void Hachurer(DessinPlan d, double x0, double y0, double x1, double y1, double pas)
        {
            double l = x1 - x0, h = y1 - y0;
            if (l < 0.5 || h < 0.5)
                return;
            for (double c = pas / 2; c < l + h; c += pas)
            {
                // Droite x - x0 + (y - y0) = c, coupée au rectangle.
                double xa = x0 + Math.Max(0, c - h), ya = y0 + Math.Min(h, c);
                double xb = x0 + Math.Min(l, c), yb = y0 + Math.Max(0, c - l);
                d.Trait(xa, ya, xb, yb);
            }
        }

        private static DessinPlan TableauNomenclatureKit(DossierKit d, double x0, double largeur, out double hauteur)
        {
            List<string[]> lignes = new List<string[]> { EnTeteNomenclature };
            lignes.AddRange(d.Nomenclature.Select(l => new[] { l.Repere.ToString(Fr), l.Designation, l.Quantite.ToString(Fr), Tiret(l.Dimensions), Tiret(l.Poids), Tiret(l.Pose) }));
            return Tableau(x0, 0, ColonnesNomenclature(largeur), lignes, out hauteur);
        }

        private static DessinPlan TableauCaracteristiquesKit(DossierKit d, double x0, double largeur, out double hauteur)
        {
            List<string[]> lignes = new List<string[]> { new[] { Langue.T("Caractéristique"), Langue.T("Valeur") } };
            lignes.AddRange(d.Caracteristiques);
            double libelle = Math.Min(36, Math.Round(largeur * 0.34, 1));
            return Tableau(x0, 0, new[] { libelle, largeur - libelle }, lignes, out hauteur, new int[0]);
        }

        // ------------------------------------------------------------------ Feuille « Ensemble »

        private static FeuillePlan EnsembleKit(DossierKit d, bool vues, bool avecTable, double W, double H, out bool nomenclatureAPart)
        {
            nomenclatureAPart = false;
            FeuillePlan f = new FeuillePlan(Langue.T("Ensemble"));
            double haut = TitreFeuille(f.Dessin, d.Titre, Langue.T("Vue d'ensemble du colis : carton cerclé et pile de panneaux"), W, H);
            double largeurZone = W - MargeGauche - MargeDroite;
            double[] b = d.HorsTout;
            double lx = b[1] - b[0], lz = b[5] - b[4], ht = b[3] - b[2];
            double xDroite = MargeGauche, largeurDroite = largeurZone;
            if (vues)
            {
                double largeurVues = avecTable ? largeurZone * 0.58 : largeurZone - 100;
                double xCartouche = W - CartoucheLargeur - 2, hautCartouche = MargeBas + CartoucheHauteur + 6;
                int e = Echelles[Echelles.Length - 1];
                foreach (int essai in Echelles)
                {
                    double ex = lx / essai, ez = lz / essai, eh = ht / essai;
                    double droiteFace = MargeGauche + 18 + ex, droiteGauche = droiteFace + 25 + ez;
                    double basGauche = haut - eh - 15, basDessus = haut - eh - 26 - ez - 15;
                    if (droiteGauche <= MargeGauche + largeurVues && basDessus >= (droiteFace > xCartouche ? hautCartouche : MargeBas)
                        && (droiteGauche <= xCartouche || basGauche >= hautCartouche))
                    {
                        e = essai;
                        break;
                    }
                }
                double fx = lx / e, fz = lz / e, fh = ht / e;
                string echelle = string.Format("1:{0}", e);
                // Face : X horizontal, hauteur verticale ; gauche (à droite de la face) : profondeur, avant à droite ; dessus : avant en bas.
                double faceX0 = MargeGauche + 18, faceY0 = haut - fh;
                double gaucheX0 = faceX0 + fx + 25, dessusY0 = faceY0 - 26 - fz;
                Func<double, double> fxs = x => faceX0 + (x - b[0]) / e, fys = y => faceY0 + (y - b[2]) / e;
                Func<double, double> gxs = z => gaucheX0 + (z - b[4]) / e, dys = z => dessusY0 + (b[5] - z) / e;
                DessinerVueFace(f.Dessin, d, fxs, fys);
                DessinerVueGauche(f.Dessin, d, gxs, fys);
                DessinerVueDessus(f.Dessin, d, fxs, dys);
                if (d.Etiquettes != null)
                {
                    f.Dessin.Ajouter(CalculEtiquettes.DessinerSurVue(d.Etiquettes, VueStandard.Face, (x, y, z) => new[] { fxs(x), fys(y) }));
                    f.Dessin.Ajouter(CalculEtiquettes.DessinerSurVue(d.Etiquettes, VueStandard.Gauche, (x, y, z) => new[] { gxs(z), fys(y) }));
                    f.Dessin.Ajouter(CalculEtiquettes.DessinerSurVue(d.Etiquettes, VueStandard.Dessus, (x, y, z) => new[] { fxs(x), dys(z) }));
                }
                f.Dessin.Ajouter(CoteHorizontale(faceX0, faceX0 + fx, faceY0, faceY0 - 7, Cote(lx)));
                f.Dessin.Ajouter(CoteVerticale(faceY0, faceY0 + fh, faceX0, faceX0 - 7, Cote(ht)));
                f.Dessin.Texte(faceX0 + fx / 2, faceY0 - 13, Langue.T("Vue de face ") + echelle, TexteCourant, Alignement.Centre, true);
                f.Dessin.Ajouter(CoteHorizontale(gaucheX0, gaucheX0 + fz, faceY0, faceY0 - 7, Cote(lz)));
                f.Dessin.Texte(gaucheX0 + fz / 2, faceY0 - 13, Langue.T("Vue de gauche ") + echelle, TexteCourant, Alignement.Centre, true);
                f.Dessin.Ajouter(CoteVerticale(dessusY0, dessusY0 + fz, faceX0, faceX0 - 7, Cote(lz)));
                f.Dessin.Texte(faceX0 + fx / 2, dessusY0 - 11, Langue.T("Vue de dessus ") + echelle + Langue.T(", avant en bas"), TexteCourant, Alignement.Centre, true);
                xDroite = Math.Min(MargeGauche + largeurVues, gaucheX0 + fz + 4) + 12;
                largeurDroite = W - MargeDroite - xDroite;
            }

            double yBas = MargeBas + CartoucheHauteur + 6;
            double hauteurTableauCaracs;
            DessinPlan tableauCaracs = TableauCaracteristiquesKit(d, xDroite, largeurDroite, out hauteurTableauCaracs);
            double hauteurCaracs = 7 + hauteurTableauCaracs;
            if (avecTable)
            {
                double hauteurTableau;
                DessinPlan tableau = TableauNomenclatureKit(d, xDroite, largeurDroite, out hauteurTableau);
                if (yBas + hauteurTableau + 10 + hauteurCaracs <= haut)
                {
                    f.Dessin.Ajouter(tableau.Decaler(0, yBas + hauteurTableau));
                    f.Dessin.Texte(xDroite, yBas + hauteurTableau + 4, Langue.T("Nomenclature"), TexteSousTitre, Alignement.Gauche, true);
                    yBas += hauteurTableau + 10;
                }
                else
                    nomenclatureAPart = true;
            }
            f.Dessin.Texte(xDroite, yBas + hauteurCaracs - 2, Langue.T("Caractéristiques"), TexteSousTitre, Alignement.Gauche, true);
            f.Dessin.Ajouter(tableauCaracs.Decaler(0, yBas + hauteurTableauCaracs));
            yBas += hauteurCaracs + 6;

            if (vues && haut - yBas > 40)
            {
                double[] p = EmpriseIso(b);
                int e = Echelle(p[1] - p[0], p[3] - p[2], largeurDroite, haut - yBas - 8);
                double cx = xDroite + largeurDroite / 2, cy = yBas + 8 + (haut - yBas - 8) / 2;
                f.Dessin.Ajouter(Vue3DKit(d.Feuillards, new[] { d.Carton }, x => 0, CadrerIso(b, cx, cy, e)));
                if (d.Etiquettes != null)
                    f.Dessin.Ajouter(CalculEtiquettes.DessinerSurVue(d.Etiquettes, VueStandard.Isometrique, CadrerIso(b, cx, cy, e)));
                f.Dessin.Texte(cx, cy - (p[3] - p[2]) / e / 2 - 4, string.Format(Langue.T("Vue 3D 1:{0}"), e), TexteCourant, Alignement.Centre, true);
            }
            return f;
        }

        /// <summary>Vue de face : carton, pile (une ligne par niveau) en traits fins, cercles en largeur et ceintures.</summary>
        private static void DessinerVueFace(DessinPlan dessin, DossierKit d, Func<double, double> sx, Func<double, double> sy)
        {
            ElementKit c = d.Carton;
            dessin.Rectangle(sx(c.X), sy(c.Z), sx(c.X + c.L), sy(c.Z + c.H), true);
            BordCouvercle(dessin, d, sx(c.X), sx(c.X + c.L), sy);
            foreach (ElementKit e in Niveaux(d))
                dessin.Rectangle(sx(e.X), sy(e.Z), sx(e.X + e.L), sy(e.Z + e.H));
            foreach (ElementKit f in d.Feuillards.Where(f => f.Cle == "F" + (int)SensCerclage.Largeur && f.H > f.L))
                dessin.Rectangle(sx(f.X), sy(f.Z), sx(f.X + f.L), sy(f.Z + f.H));
            foreach (ElementKit f in d.Feuillards.Where(f => f.Cle == "F" + (int)SensCerclage.Horizontal && f.L > f.W && f.Y < c.Y))
                dessin.Rectangle(sx(f.X), sy(f.Z), sx(f.X + f.L), sy(f.Z + f.H));
        }

        /// <summary>Vue de gauche : profondeur horizontale (avant à droite), cercles en longueur et ceintures.</summary>
        private static void DessinerVueGauche(DessinPlan dessin, DossierKit d, Func<double, double> sz, Func<double, double> sy)
        {
            ElementKit c = d.Carton;
            // z du repère des vues = -Y du kit.
            Func<double, double> h = y => sz(-y);
            dessin.Rectangle(h(c.Y + c.W), sy(c.Z), h(c.Y), sy(c.Z + c.H), true);
            BordCouvercle(dessin, d, h(c.Y + c.W), h(c.Y), sy);
            foreach (ElementKit e in Niveaux(d))
                dessin.Rectangle(h(e.Y + e.W), sy(e.Z), h(e.Y), sy(e.Z + e.H));
            foreach (ElementKit f in d.Feuillards.Where(f => f.Cle == "F" + (int)SensCerclage.Longueur && f.H > f.W && f.X < c.X))
                dessin.Rectangle(h(f.Y + f.W), sy(f.Z), h(f.Y), sy(f.Z + f.H));
            foreach (ElementKit f in d.Feuillards.Where(f => f.Cle == "F" + (int)SensCerclage.Horizontal && f.W > f.L && f.X < c.X))
                dessin.Rectangle(h(f.Y + f.W), sy(f.Z), h(f.Y), sy(f.Z + f.H));
            dessin.Texte(h(c.Y), sy(c.Z + c.H) + 3.5, Langue.T("AVANT"), TexteCourant, Alignement.Centre, true);
        }

        /// <summary>Boîte à couvercle : bord du couvercle, en trait épais, sur une vue de face ou de côté.</summary>
        private static void BordCouvercle(DessinPlan dessin, DossierKit d, double x0, double x1, Func<double, double> sy)
        {
            CartonKit ct = d.Resultat.Carton;
            if (ct.Style != StyleCarton.Couvercle || ct.HauteurCouvercle >= ct.ExterieurHauteur - 1e-6)
                return;
            ElementKit c = d.Carton;
            dessin.Trait(x0, sy(c.Z + c.H - ct.HauteurCouvercle), x1, sy(c.Z + c.H - ct.HauteurCouvercle), true);
        }

        /// <summary>Vue de dessus : carton et feuillards du dessus, avant en bas.</summary>
        private static void DessinerVueDessus(DessinPlan dessin, DossierKit d, Func<double, double> sx, Func<double, double> sv)
        {
            ElementKit c = d.Carton;
            Func<double, double> v = y => sv(-y);
            dessin.Rectangle(sx(c.X), v(c.Y), sx(c.X + c.L), v(c.Y + c.W), true);
            // Rabats du dessus qui se rejoignent au milieu (caisse américaine).
            if (d.Kit.Style == StyleCarton.CaisseAmericaine)
                dessin.Trait(sx(c.X), v(c.Y + c.W / 2), sx(c.X + c.L), v(c.Y + c.W / 2));
            double haut = c.Z + c.H;
            foreach (ElementKit f in d.Feuillards.Where(f => f.Z >= haut - 1e-6))
                dessin.Rectangle(sx(f.X), v(f.Y), sx(f.X + f.L), v(f.Y + f.W));
            dessin.Texte(sx(c.X + c.L / 2), v(c.Y) - 4.5, Langue.T("AVANT"), TexteCourant, Alignement.Centre, true);
        }

        /// <summary>Encombrement de chaque niveau de la pile en place (et la mousse des chants).</summary>
        private static IEnumerable<ElementKit> Niveaux(DossierKit d)
        {
            foreach (IGrouping<int, ElementKit> g in d.Elements.GroupBy(e => e.Niveau))
            {
                if (g.Key < 0)
                {
                    foreach (ElementKit e in g)
                        yield return e;
                    continue;
                }
                double x0 = g.Min(e => e.X), x1 = g.Max(e => e.X + e.L), y0 = g.Min(e => e.Y), y1 = g.Max(e => e.Y + e.W);
                double z0 = g.Min(e => e.Z), z1 = g.Max(e => e.Z + e.H);
                yield return new ElementKit { X = x0, Y = y0, Z = z0, L = x1 - x0, W = y1 - y0, H = z1 - z0, Niveau = g.Key };
            }
        }

        // ------------------------------------------------------------------ Feuille « Éclaté »

        private static FeuillePlan EclateKit(DossierKit d, bool nomenclature, double W, double H, out bool nomenclatureAPart)
        {
            nomenclatureAPart = false;
            FeuillePlan f = new FeuillePlan(Langue.T("Éclaté"));
            double haut = TitreFeuille(f.Dessin, d.Titre, string.Format(Fr, Langue.T("Vue éclatée : de bas en haut dans l'ordre de pose, niveaux écartés de {0} mm"), Nb(d.EcartEclate)), W, H);
            double xCartouche = W - CartoucheLargeur - 2, hautCartouche = MargeBas + CartoucheHauteur + 6;
            double xCol = W - CartoucheLargeur, largeurCol = W - MargeDroite - xCol;
            double hauteurTableau;
            DessinPlan tableau = TableauNomenclatureKit(d, xCol, largeurCol, out hauteurTableau);
            List<ElementKit> vus = d.Elements.Where(e => e.Niveau >= 0).ToList();
            double[] b = d.HorsToutEclate;
            double[] p = EmpriseIso(b);
            double wIso = p[1] - p[0], hIso = p[3] - p[2];
            List<string> noms = d.Nomenclature.Select(NomRepereKit).ToList();
            double largeurNoms = noms.Count == 0 ? 0 : noms.Max(n => n.Length * TexteCourant * LargeurCaractere) + 1;
            double colonneBulles = 2 * RayonRepere + 2, pasListe = 6.5, hauteurListe = 8 + d.Nomenclature.Count * pasListe;
            int nBulles = d.Nomenclature.Count(l => vus.Any(e => e.Cle == l.Cle));
            double hauteurBulles = nBulles * (2 * RayonRepereMin + 0.5);

            int echelle = 0;
            double basVue = MargeBas + 9, basBulles = MargeBas + 2;
            bool avecTable = false;
            foreach (bool table in nomenclature ? new[] { true, false } : new[] { false })
            {
                if (table && hautCartouche + hauteurTableau + 8 > haut)
                    continue;
                foreach (int essai in Echelles)
                {
                    double w = wIso / essai, hv = hIso / essai, xBulles = MargeGauche + 8 + w + 6;
                    double bv = MargeGauche + 8 + w > xCartouche ? hautCartouche : MargeBas + 9;
                    double bb = xBulles + colonneBulles > xCartouche ? hautCartouche : MargeBas + 2;
                    bool tient = hv <= haut - bv - 6 && hauteurBulles <= haut - bb && (table
                        ? xBulles + colonneBulles <= xCol - 6
                        : xBulles + colonneBulles + 12 + 9 + Math.Min(largeurNoms, 60) <= W - MargeDroite && hauteurListe <= haut - hautCartouche);
                    if (tient)
                    {
                        echelle = essai;
                        basVue = bv;
                        basBulles = bb;
                        break;
                    }
                }
                if (echelle > 0)
                {
                    avecTable = table;
                    break;
                }
            }
            if (echelle == 0)
                echelle = Echelles[Echelles.Length - 1];
            double lv = wIso / echelle, hvue = hIso / echelle;
            double cx = MargeGauche + 8 + lv / 2, cy = basVue + 6 + (haut - basVue - 6) / 2;
            Func<double, double, double, double[]> versFeuille = CadrerIso(b, cx, cy, echelle);
            Func<ElementKit, double> dz = e => e.Niveau * d.EcartEclate;
            f.Dessin.Ajouter(Vue3DKit(vus, new ElementKit[0], dz, versFeuille));
            f.Dessin.Texte(cx, cy - hvue / 2 - 4, string.Format(Langue.T("Vue éclatée 1:{0}"), echelle), TexteCourant, Alignement.Centre, true);
            double xBullesVue = cx + lv / 2 + 6;
            f.Dessin.Ajouter(ReperesKit(d, vus, dz, versFeuille, xBullesVue, basBulles, haut));

            if (avecTable)
            {
                f.Dessin.Ajouter(tableau.Decaler(0, hautCartouche + hauteurTableau));
                f.Dessin.Texte(xCol, hautCartouche + hauteurTableau + 4, Langue.T("Nomenclature"), TexteSousTitre, Alignement.Gauche, true);
            }
            else
            {
                nomenclatureAPart = nomenclature;
                double xListe = xBullesVue + colonneBulles + 12, largeurListe = W - MargeDroite - xListe - 9;
                f.Dessin.Texte(xListe, haut - 2, Langue.T("Éléments"), TexteSousTitre, Alignement.Gauche, true);
                for (int i = 0; i < d.Nomenclature.Count; i++)
                {
                    double y = haut - 10 - i * pasListe;
                    f.Dessin.Cercle(xListe + 2.8, y, 2.8);
                    f.Dessin.Texte(xListe + 2.8, y, d.Nomenclature[i].Repere.ToString(Fr), 2.8, Alignement.Centre, true);
                    f.Dessin.Texte(xListe + 9, y, Couper(noms[i], largeurListe, TexteCourant), TexteCourant);
                }
            }
            return f;
        }

        public static string NomRepereKit(LigneKit l)
        {
            return l.Quantite > 1 ? l.Designation + string.Format(Fr, " (×{0})", l.Quantite) : l.Designation;
        }

        /// <summary>
        /// Bulles numérotées en colonne (x = xBulles), reliées par une flèche à une pièce visible de leur ligne de nomenclature :
        /// parmi plusieurs points de ses faces vues, un point qu'aucune autre pièce ne cache, loin des cibles déjà prises.
        /// </summary>
        private static DessinPlan ReperesKit(DossierKit d, List<ElementKit> vus, Func<ElementKit, double> dz, Func<double, double, double, double[]> versFeuille,
            double xBulles, double yMin, double yMax)
        {
            DessinPlan dessin = new DessinPlan();
            double[] oeil = { 1, 1, 1 };
            List<double[]> boites = vus.Select(e => e.Boite(dz(e))).ToList();
            List<KeyValuePair<int, double[]>> cibles = new List<KeyValuePair<int, double[]>>();
            foreach (LigneKit l in d.Nomenclature.OrderBy(x => vus.Count(e => e.Cle == x.Cle)))
            {
                double meilleur = double.MinValue;
                double[] cible = null;
                for (int i = 0; i < vus.Count; i++)
                {
                    if (vus[i].Cle != l.Cle)
                        continue;
                    double[] bt = boites[i];
                    double xm = (bt[0] + bt[1]) / 2, ym = (bt[2] + bt[3]) / 2, zm = (bt[4] + bt[5]) / 2;
                    double[][] points =
                    {
                        new[] { xm, bt[3], bt[5] - (bt[5] - bt[4]) * 0.15 }, new[] { bt[1] - (bt[1] - bt[0]) * 0.15, bt[3], bt[5] - (bt[5] - bt[4]) * 0.15 },
                        new[] { xm, ym, bt[5] }, new[] { bt[1], ym, zm }, new[] { xm, bt[3], zm }
                    };
                    foreach (double[] m in points)
                    {
                        bool visible = true;
                        for (int j = 0; j < boites.Count && visible; j++)
                            if (j != i && Traverse(m, oeil, boites[j]))
                                visible = false;
                        double[] s = versFeuille(m[0], m[1], m[2]);
                        double ecart = cibles.Count == 0 ? 15 : Math.Min(15, cibles.Min(c => Math.Sqrt(Math.Pow(c.Value[0] - s[0], 2) + Math.Pow(c.Value[1] - s[1], 2))));
                        double score = (visible ? 10000 : 0) + 20 * ecart + s[0];
                        if (score > meilleur)
                        {
                            meilleur = score;
                            cible = s;
                        }
                    }
                }
                if (cible != null)
                    cibles.Add(new KeyValuePair<int, double[]>(l.Repere, cible));
            }
            cibles = cibles.OrderByDescending(c => c.Value[1]).ThenByDescending(c => c.Value[0]).ToList();
            double parBulle = cibles.Count > 0 ? (yMax - yMin) / cibles.Count : 2 * RayonRepere + 1.5;
            double r = Math.Max(RayonRepereMin, Math.Min(RayonRepere, (parBulle - 0.8) / 2));
            double pas = Math.Max(2 * r + 0.5, Math.Min(2 * r + 1.5, parBulle));
            double[] y = new double[cibles.Count];
            for (int i = 0; i < cibles.Count; i++)
                y[i] = Math.Min(cibles[i].Value[1], i == 0 ? yMax - r : y[i - 1] - pas);
            for (int i = cibles.Count - 1; i >= 0; i--)
                y[i] = Math.Max(y[i], i == cibles.Count - 1 ? yMin + r : y[i + 1] + pas);
            double bx = xBulles + r;
            for (int i = 0; i < cibles.Count; i++)
            {
                double[] t = cibles[i].Value;
                dessin.Cercle(bx, y[i], r);
                dessin.Texte(bx, y[i], cibles[i].Key.ToString(Fr), Math.Min(3.5, r), Alignement.Centre, true);
                double dx = t[0] - bx, dy = t[1] - y[i], l = Math.Sqrt(dx * dx + dy * dy);
                if (l > r + 4)
                {
                    dessin.Trait(bx + dx / l * r, y[i] + dy / l * r, t[0], t[1]);
                    Fleche(dessin, t[0], t[1], -dx / l, -dy / l);
                }
            }
            return dessin;
        }

        private static FeuillePlan NomenclatureKitAPart(DossierKit d, double W, double H)
        {
            FeuillePlan f = new FeuillePlan(Langue.T("Nomenclature"));
            double haut = TitreFeuille(f.Dessin, d.Titre, Langue.T("Nomenclature du colis en kit"), W, H);
            double largeur = W - MargeGauche - MargeDroite - CartoucheLargeur - 8;
            if (largeur < 160)
                largeur = W - MargeGauche - MargeDroite;
            double hauteurTableau;
            f.Dessin.Ajouter(TableauNomenclatureKit(d, MargeGauche, largeur, out hauteurTableau).Decaler(0, haut));
            return f;
        }

        // ------------------------------------------------------------------ Feuilles des couches

        /// <summary>
        /// Une feuille par couche : vue de dessus cotée (panneaux numérotés, sachet, cales, zones à caler hachurées), vue 3D de la pile
        /// jusqu'à cette couche (la couche en traits épais) et tableau des positions ; le tableau passe sur une feuille à part s'il ne tient pas.
        /// </summary>
        private static List<FeuillePlan> FeuillesCoucheKit(DossierKit d, CoucheKit c, double W, double H)
        {
            List<FeuillePlan> feuilles = new List<FeuillePlan>();
            ResultatKit r = d.Resultat;
            FeuillePlan f = new FeuillePlan(string.Format(Fr, Langue.T("Couche {0}"), c.Numero));
            feuilles.Add(f);
            double haut = TitreFeuille(f.Dessin, d.Titre, Couper(string.Format(Fr, Langue.T("Couche {0} ({1} mm) : {2}"), c.Numero, Nb(c.Epaisseur), TexteKit.ContenuCouche(c)),
                W - MargeGauche - MargeDroite, TexteSousTitre), W, H);
            double zone = W - MargeGauche - MargeDroite, hautCartouche = MargeBas + CartoucheHauteur + 6;
            double xMilieu = MargeGauche + zone * 0.56;

            // Vue de dessus, à gauche.
            double gx0 = MargeGauche + 14, gx1 = xMilieu - 4, gy0 = MargeBas + 16, gy1 = haut - 8;
            int e = Echelle(r.Longueur, r.Largeur, gx1 - gx0, gy1 - gy0);
            double lv = r.Longueur / e, wv = r.Largeur / e;
            double ox = gx0 + (gx1 - gx0 - lv) / 2, oy = gy0 + (gy1 - gy0 - wv) / 2;
            Func<double, double> sx = x => ox + x / e, sy = y => oy + y / e;
            DessinerCoucheKit(f.Dessin, d, c, sx, sy, e);
            f.Dessin.Ajouter(CoteHorizontale(sx(0), sx(r.Longueur), sy(0), sy(0) - 7, Cote(r.Longueur)));
            f.Dessin.Ajouter(CoteVerticale(sy(0), sy(r.Largeur), sx(0), sx(0) - 7, Cote(r.Largeur)));
            f.Dessin.Texte(sx(r.Longueur / 2), sy(0) - 13, Langue.T("AVANT"), TexteCourant, Alignement.Centre, true);
            f.Dessin.Texte(sx(r.Longueur / 2), sy(r.Largeur) + 4, string.Format(Langue.T("Vue de dessus 1:{0}"), e), TexteCourant, Alignement.Centre, true);
            f.Dessin.Texte(MargeGauche, MargeBas + 2, Langue.T("Q = sachet, PS = cale en polystyrène, hachures = zones à caler avec des chutes de carton."), 2.5);

            // Vue 3D de la pile jusqu'à la couche, à droite en haut.
            double xr = xMilieu + 8, lr = W - MargeDroite - xr;
            int niveau = d.Elements.Where(x => x.Couche == c.Numero && x.Type == TypeElementKit.Panneau).Select(x => x.Niveau).DefaultIfEmpty(0).Max();
            List<ElementKit> dessous = d.Elements.Where(x => x.Niveau >= 0 && x.Niveau < niveau).ToList(), couche = d.Elements.Where(x => x.Niveau == niveau).ToList();
            double hIso = Math.Min(95, (haut - hautCartouche) * 0.45);
            double[] b = DossierKit.Englober(d.Elements.Where(x => x.Niveau >= 0).Select(x => x.Boite(0)));
            double[] p = EmpriseIso(b);
            int e3 = Echelle(p[1] - p[0], p[3] - p[2], lr, hIso - 10);
            double cx = xr + lr / 2, cy = haut - 2 - hIso / 2;
            f.Dessin.Ajouter(Vue3DKit(dessous, couche, x => 0, CadrerIso(b, cx, cy, e3)));
            double dessus = couche.Count > 0 ? couche.Max(x => x.Z + x.H) : 0;
            f.Dessin.Texte(cx, haut - 2 - hIso + 3, string.Format(Fr, Langue.T("Vue 3D 1:{0} — hauteur atteinte : {1} mm"), e3, Cote(dessus)), TexteCourant, Alignement.Centre, true);

            // Tableau des positions, sous la vue 3D.
            List<string[]> lignes = new List<string[]>
            {
                new[] { Langue.T("N°"), Langue.T("Pièce"), Langue.T("Dimensions posées (mm)"), Langue.T("Depuis la gauche"), Langue.T("Depuis l'avant"), Langue.T("Sens") }
            };
            foreach (PanneauPlace pp in c.Panneaux)
                lignes.Add(new[] { pp.Numero.ToString(Fr), TexteKit.NomPanneau(pp.Panneau), string.Format(Fr, "{0} × {1} × {2}", Nb(pp.Place.Longueur), Nb(pp.Place.Largeur), Nb(pp.Panneau.Epaisseur)),
                    Nb(pp.Place.X), Nb(pp.Place.Y), pp.Tourne ? Langue.T("tourné ¼") : "—" });
            if (c.Sachet != null)
                lignes.Add(new[] { "Q", c.SachetSuite ? Langue.T("Passage du sachet (laisser libre)") : Langue.T("Sachet de quincaillerie"), string.Format(Fr, "{0} × {1} × {2}", Nb(c.Sachet.Longueur), Nb(c.Sachet.Largeur), Nb(d.Kit.SachetEpaisseur)),
                    Nb(c.Sachet.X), Nb(c.Sachet.Y), "—" });
            foreach (CaleKit cale in r.Cales.Where(x => x.Couche == c.Numero))
                lignes.Add(new[] { "PS", cale.SurSachet ? Langue.T("Cale sur le sachet") : Langue.T("Cale en polystyrène"),
                    string.Format(Fr, "{0} × {1} × {2}", Nb(cale.Place.Longueur), Nb(cale.Place.Largeur), Nb(cale.Hauteur)), Nb(cale.Place.X), Nb(cale.Place.Y), "—" });
            double[] colonnes = ColonnesPositionsKit(lr);
            double hauteurTableau;
            DessinPlan tableau = Tableau(xr, 0, colonnes, lignes, out hauteurTableau, new[] { 0, 3, 4, 5 });
            double yTable = haut - hIso - 8;
            double basTable = xr + colonnes.Sum() > W - CartoucheLargeur - 2 ? hautCartouche : MargeBas + 2;
            if (yTable - hauteurTableau - 6 >= basTable)
            {
                f.Dessin.Texte(xr, yTable, Langue.T("Position des pièces (coin avant gauche)"), TexteSousTitre, Alignement.Gauche, true);
                f.Dessin.Ajouter(tableau.Decaler(0, yTable - 4));
            }
            else
            {
                FeuillePlan fp = new FeuillePlan(string.Format(Fr, Langue.T("Couche {0} (positions)"), c.Numero));
                double h2 = TitreFeuille(fp.Dessin, d.Titre, string.Format(Fr, Langue.T("Couche {0} : position des pièces (coin avant gauche)"), c.Numero), W, H);
                double largeur = W - MargeGauche - MargeDroite - CartoucheLargeur - 8;
                if (largeur < 160)
                    largeur = W - MargeGauche - MargeDroite;
                fp.Dessin.Ajouter(Tableau(MargeGauche, h2, ColonnesPositionsKit(largeur), lignes, out hauteurTableau, new[] { 0, 3, 4, 5 }));
                feuilles.Add(fp);
            }
            return feuilles;
        }

        private static double[] ColonnesPositionsKit(double largeur)
        {
            double n = 9, x = 17, y = 17, sens = 15;
            double reste = largeur - n - x - y - sens, piece = Math.Round(reste * 0.5, 1);
            return new[] { n, piece, reste - piece, x, y, sens };
        }

        /// <summary>Vue de dessus d'une couche, avant (Y = 0) en bas.</summary>
        private static void DessinerCoucheKit(DessinPlan dessin, DossierKit d, CoucheKit c, Func<double, double> sx, Func<double, double> sy, int e)
        {
            ResultatKit r = d.Resultat;
            dessin.Rectangle(sx(0), sy(0), sx(r.Longueur), sy(r.Largeur), true);
            foreach (RectangleKit l in c.Libres)
                Hachurer(dessin, sx(l.X), sy(l.Y), sx(l.X + l.Longueur), sy(l.Y + l.Largeur), 2.5);
            foreach (PanneauPlace p in c.Panneaux)
            {
                double x0 = sx(p.Place.X), y0 = sy(p.Place.Y), x1 = sx(p.Place.X + p.Place.Longueur), y1 = sy(p.Place.Y + p.Place.Largeur);
                dessin.Rectangle(x0, y0, x1, y1);
                double rw = x1 - x0, rh = y1 - y0;
                double th = Math.Max(1.8, Math.Min(5, Math.Min(rw, rh) * 0.35));
                string numero = p.Numero.ToString(Fr), nom = TexteKit.NomPanneau(p.Panneau);
                double tn = Math.Min(3, th * 0.75);
                bool avecNom = rh > th + tn + 2 && nom.Length * tn * LargeurCaractere < rw - 2;
                dessin.Texte((x0 + x1) / 2, (y0 + y1) / 2 + (avecNom ? tn * 0.7 : 0), numero, th, Alignement.Centre, true);
                if (avecNom)
                    dessin.Texte((x0 + x1) / 2, (y0 + y1) / 2 - th * 0.8, nom, tn, Alignement.Centre);
            }
            if (c.Sachet != null)
            {
                double x0 = sx(c.Sachet.X), y0 = sy(c.Sachet.Y), x1 = sx(c.Sachet.X + c.Sachet.Longueur), y1 = sy(c.Sachet.Y + c.Sachet.Largeur);
                dessin.Rectangle(x0, y0, x1, y1, true);
                dessin.Texte((x0 + x1) / 2, (y0 + y1) / 2, Langue.T("Q"), Math.Max(1.8, Math.Min(4, Math.Min(x1 - x0, y1 - y0) * 0.4)), Alignement.Centre, true);
            }
            foreach (CaleKit cale in d.Resultat.Cales.Where(x => x.Couche == c.Numero && !x.SurSachet))
            {
                double x0 = sx(cale.Place.X), y0 = sy(cale.Place.Y), x1 = sx(cale.Place.X + cale.Place.Longueur), y1 = sy(cale.Place.Y + cale.Place.Largeur);
                dessin.Rectangle(x0, y0, x1, y1);
                double i = Math.Min(0.8, Math.Min(x1 - x0, y1 - y0) / 4);
                dessin.Rectangle(x0 + i, y0 + i, x1 - i, y1 - i);
                double th = Math.Max(1.8, Math.Min(3.5, Math.Min(x1 - x0, y1 - y0) * 0.35));
                if (th * 2 * LargeurCaractere < x1 - x0)
                    dessin.Texte((x0 + x1) / 2, (y0 + y1) / 2, Langue.T("PS"), th, Alignement.Centre, true);
            }
        }

        // ------------------------------------------------------------------ Étapes

        private static List<FeuillePlan> EtapesKit(DossierKit d, double W, double H)
        {
            List<double[]> tout = d.Elements.Where(x => x.Niveau >= 0 || x.Type == TypeElementKit.MousseChant).Select(x => x.Boite(0)).ToList();
            double[] cadrePile = tout.Count > 0 ? DossierKit.Englober(tout) : d.Carton.Boite(0);
            return DisposerCartes(d.Titre, d.Etapes, W, H, () => new VignettesEtapes
            {
                Dessiner = (e, x0, yHaut, taille) =>
                {
                    VignetteKit v;
                    if (!d.Vignettes.TryGetValue(e, out v) || v.Epais.Count == 0)
                        return new DessinPlan();
                    // Les étapes de la pile gardent le cadrage de la pile entière ; celles du carton, celui du carton.
                    bool carton = v.Epais.Concat(v.Fins).Any(x => x.Type == TypeElementKit.Carton);
                    double[] b = carton ? DossierKit.Englober(v.Epais.Concat(v.Fins).Select(x => x.Boite(0))) : cadrePile;
                    double[] p = EmpriseIso(b);
                    double k = Math.Max((p[1] - p[0]) / (taille - 2), (p[3] - p[2]) / (taille - 2));
                    return Vue3DKit(v.Fins, v.Epais, x => 0, CadrerIso(b, x0 + taille / 2, yHaut - taille / 2, k));
                },
                Apres = e => { }
            });
        }
    }
}
