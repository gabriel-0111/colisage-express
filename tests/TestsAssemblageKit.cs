using System;
using System.Collections.Generic;
using System.Linq;
using CalageMeubles.Core;

namespace CalageMeubles.Tests
{
    /// <summary>Assemblage SolidWorks du colis en kit : pièces à créer et places, calculées sans SolidWorks.</summary>
    public static class TestsAssemblageKit
    {
        private static DossierKit Dossier(StyleCarton style)
        {
            KitSpec k = TestsKit.Armoire();
            k.Style = style;
            k.HauteurCouvercle = 60;
            k.Cerclage = new CerclageCartonSpec { NombreLargeur = 2, NombreLongueur = 1, NombreHorizontal = 1 };
            ResultatKit r = CalculKit.Calculer(k);
            Verif.Vrai(r.Valide, "kit valide");
            return PreparationKit.Pour(k, r, null);
        }

        private static bool Egal(double a, double b)
        {
            return Math.Abs(a - b) < 1e-6;
        }

        [Test("Assemblage du kit : chaque panneau posé est un composant, à sa place et à ses dimensions")]
        public static void Panneaux()
        {
            DossierKit d = Dossier(StyleCarton.CaisseAmericaine);
            List<PieceKit> pieces = AssemblageKit.Pieces(d);
            List<PieceKit> panneaux = pieces.Where(p => p.Type == TypeElementKit.Panneau).ToList();
            Verif.Egal(d.Resultat.NombrePanneaux, panneaux.Sum(p => p.Poses.Count), "un composant par panneau");
            Verif.Egal(d.Elements.Count, pieces.Where(p => p.Type != TypeElementKit.Carton && p.Type != TypeElementKit.Feuillard && p.Type != TypeElementKit.Etiquette).Sum(p => p.Poses.Count),
                "toutes les pièces du colis");
            Verif.Vrai(panneaux.Count < d.Resultat.NombrePanneaux, "les panneaux identiques partagent une pièce");
            Verif.Vrai(panneaux.Any(p => p.Fichier.StartsWith("Panneau Côté 1800x500x18")), "nom de la pièce : nom et cotes du panneau");
            foreach (PieceKit p in pieces)
                foreach (PoseKit pose in p.Poses)
                {
                    double[] dim = AssemblageKit.DimensionsPosees(p, pose), b = pose.Boite;
                    Verif.Vrai(Egal(dim[0], b[1] - b[0]) && Egal(dim[1], b[3] - b[2]) && Egal(dim[2], b[5] - b[4]),
                        "la pièce " + p.Fichier + " tient exactement dans sa place");
                }
        }

        [Test("Assemblage du kit : panneau tourné d'un quart de tour, rotation autour de la verticale")]
        public static void Rotation()
        {
            DossierKit d = Dossier(StyleCarton.CaisseAmericaine);
            List<PieceKit> pieces = AssemblageKit.Pieces(d);
            Verif.Vrai(pieces.SelectMany(p => p.Poses).Any(x => x.Tourne), "l'armoire a des panneaux tournés");
            double[] r = AssemblageKit.Rotation(true);
            // p' = p·R : la longueur (X) part selon Z, la hauteur (Y) ne bouge pas.
            Verif.Egal(1.0, Math.Abs(r[2]), "X → Z");
            Verif.Egal(1.0, r[4], "Y inchangé");
            Verif.Egal(1.0, Math.Abs(r[6]), "Z → X");
            double det = r[0] * (r[4] * r[8] - r[5] * r[7]) - r[1] * (r[3] * r[8] - r[5] * r[6]) + r[2] * (r[3] * r[7] - r[4] * r[6]);
            Verif.Egal(1.0, det, "vraie rotation (pas de symétrie)");
        }

        [Test("Assemblage du kit : carton fermé à ses cotes extérieures, autour de la pile")]
        public static void Carton()
        {
            DossierKit d = Dossier(StyleCarton.CaisseAmericaine);
            PieceKit c = AssemblageKit.Pieces(d).Single(p => p.Type == TypeElementKit.Carton);
            CartonKit ct = d.Resultat.Carton;
            double[] dim = c.Dimensions;
            Verif.Vrai(Egal(dim[0], ct.ExterieurLongueur) && Egal(dim[1], ct.ExterieurHauteur) && Egal(dim[2], ct.ExterieurLargeur), "cotes extérieures");
            double[] b = c.Poses[0].Boite;
            foreach (ElementKit e in d.Elements)
            {
                double[] x = e.Boite(0);
                Verif.Vrai(x[0] >= b[0] + d.Kit.EpaisseurCarton - 1e-6 && x[1] <= b[1] - d.Kit.EpaisseurCarton + 1e-6
                    && x[2] >= b[2] + d.Kit.EpaisseurCarton - 1e-6 && x[3] <= b[3] - d.Kit.EpaisseurCarton + 1e-6, "chaque pièce est dans le carton");
            }
            Verif.Vrai(c.Couleur[7] > 0, "carton transparent pour voir les panneaux");
        }

        [Test("Assemblage du kit : boîte à couvercle en deux pièces emboîtées")]
        public static void Couvercle()
        {
            DossierKit d = Dossier(StyleCarton.Couvercle);
            List<PieceKit> cartons = AssemblageKit.Pieces(d).Where(p => p.Type == TypeElementKit.Carton).ToList();
            Verif.Egal(2, cartons.Count, "fond et couvercle");
            double[] fond = cartons[0].Poses[0].Boite, couvercle = cartons[1].Poses[0].Boite, ext = d.Carton.Boite(0);
            double ep = d.Kit.EpaisseurCarton;
            Verif.Vrai(Egal(couvercle[0], ext[0]) && Egal(couvercle[1], ext[1]) && Egal(couvercle[3], ext[3]), "le couvercle a les cotes extérieures");
            Verif.Vrai(Egal(couvercle[3] - couvercle[2], 60), "couvercle de 60 mm");
            Verif.Vrai(Egal(fond[0], ext[0] + ep) && Egal(fond[1], ext[1] - ep), "le fond entre juste dans le couvercle");
            Verif.Vrai(Egal(fond[3], ext[3] - ep), "le fond monte jusque sous le dessus du couvercle");
            foreach (PieceKit p in cartons)
            {
                double[] dim = p.Dimensions, b = p.Poses[0].Boite;
                Verif.Vrai(Egal(dim[0], b[1] - b[0]) && Egal(dim[1], b[3] - b[2]) && Egal(dim[2], b[5] - b[4]), p.Fichier + " à sa place");
            }
        }

        [Test("Assemblage du kit : un cercle de feuillard par pièce, autour du carton")]
        public static void Feuillards()
        {
            DossierKit d = Dossier(StyleCarton.Livre);
            List<PieceKit> pieces = AssemblageKit.Pieces(d);
            int cercles = d.Resultat.Cerclage == null ? 0 : d.Resultat.Cerclage.Cercles.Count;
            Verif.Vrai(cercles > 0, "le kit est cerclé");
            Verif.Egal(cercles, pieces.Where(p => p.Type == TypeElementKit.Feuillard).Sum(p => p.Poses.Count), "un composant par cercle");
            foreach (PieceKit p in pieces.Where(x => x.Type == TypeElementKit.Feuillard))
            {
                Verif.Egal(4, p.Plaques.Count, "quatre brins");
                double[] dim = p.Dimensions, b = p.Poses[0].Boite;
                Verif.Vrai(Egal(dim[0], b[1] - b[0]) && Egal(dim[1], b[3] - b[2]) && Egal(dim[2], b[5] - b[4]), "cercle à sa place");
            }
        }

        [Test("Assemblage du kit : noms de fichiers sûrs et dossier gardé dans le profil")]
        public static void Fichiers()
        {
            Verif.Egal("Panneau a-b-c- 10x5x2.SLDPRT", AssemblageKit.NomFichier("Panneau a/b:c? 10x5x2"), "caractères interdits remplacés");
            Verif.Egal("Piece.SLDPRT", AssemblageKit.NomFichier("  "), "nom vide");
            ProfilColisage p = new ProfilColisage();
            p.Kit.DossierPieces = @"C:\Temp\Kit";
            Verif.Egal(@"C:\Temp\Kit", GestionnaireProfils.Deserialiser(GestionnaireProfils.Serialiser(p)).Kit.DossierPieces, "dossier relu");
        }
    }
}
