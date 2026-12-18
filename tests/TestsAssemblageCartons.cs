using System;
using System.Collections.Generic;
using System.Linq;
using CalageMeubles.Core;

namespace CalageMeubles.Tests
{
    /// <summary>Kit en plusieurs cartons : tous dans le même assemblage SolidWorks, espacés.</summary>
    public static class TestsAssemblageCartons
    {
        private static List<DossierKit> Dossiers(out ResultatPartage p)
        {
            KitSpec k = TestsKit.Armoire();
            k.PoidsMax = 30;
            k.Etiquettes.SurColis = false; // espacements mesurés entre cartons nus
            p = PartageKit.Calculer(k);
            return p.Cartons.Select(c => PreparationKit.Pour(c.Spec, c.Resultat, null)).ToList();
        }

        /// <summary>Boîte englobante de chaque carton posé (la pièce carton, ou fond + couvercle), dans l'ordre des cartons.</summary>
        private static List<double[]> BoitesCartons(List<PieceKit> pieces, int nombre)
        {
            List<double[]> boites = pieces.Where(x => x.Type == TypeElementKit.Carton).SelectMany(x => x.Poses.Select(po => po.Boite)).ToList();
            Verif.Egal(nombre, boites.Count, "une pièce carton par colis (caisse)");
            return boites;
        }

        [Test("Assemblage de plusieurs cartons : toutes les pièces, cartons séparés de l'espacement voulu, côte à côte")]
        public static void CoteACote()
        {
            ResultatPartage p;
            List<DossierKit> d = Dossiers(out p);
            Verif.Vrai(p.Nombre >= 2, "kit partagé");
            List<PieceKit> seuls = d.SelectMany(AssemblageKit.Pieces).ToList();
            List<PieceKit> pieces = AssemblageKit.Pieces(d, 200, DispositionCartons.CoteACote);
            Verif.Egal(AssemblageKit.NombreComposants(seuls), AssemblageKit.NombreComposants(pieces), "tous les composants de tous les cartons");
            Verif.Vrai(pieces.Count < seuls.Count, "pièces identiques réunies en un seul fichier");
            Verif.Egal(pieces.Count, pieces.Select(x => x.Fichier.ToLowerInvariant()).Distinct().Count(), "un fichier par pièce");
            List<double[]> b = BoitesCartons(pieces, p.Nombre);
            for (int i = 1; i < b.Count; i++)
            {
                Verif.Egal(200.0, Math.Round(b[i - 1][4] - b[i][5], 6), "200 mm entre le carton " + i + " et le suivant (vers l'arrière)");
                Verif.Egal(b[0][0], b[i][0], "alignés à gauche");
                Verif.Egal(b[0][2], b[i][2], "posés au même niveau");
            }
            // Le premier carton reste à sa place d'origine.
            List<PieceKit> premier = AssemblageKit.Pieces(d[0]);
            double[] origine = premier.Single(x => x.Type == TypeElementKit.Carton).Poses[0].Boite;
            Verif.Liste(origine, b[0], "carton 1 non déplacé");
        }

        [Test("Assemblage de plusieurs cartons : bout à bout, empilés, collés (espacement 0)")]
        public static void Dispositions()
        {
            ResultatPartage p;
            List<DossierKit> d = Dossiers(out p);
            List<double[]> b = BoitesCartons(AssemblageKit.Pieces(d, 150, DispositionCartons.BoutABout), p.Nombre);
            for (int i = 1; i < b.Count; i++)
                Verif.Egal(150.0, Math.Round(b[i][0] - b[i - 1][1], 6), "bout à bout : 150 mm selon X");
            b = BoitesCartons(AssemblageKit.Pieces(d, 50, DispositionCartons.Empiles), p.Nombre);
            for (int i = 1; i < b.Count; i++)
                Verif.Egal(50.0, Math.Round(b[i][2] - b[i - 1][3], 6), "empilés : 50 mm selon la verticale");
            b = BoitesCartons(AssemblageKit.Pieces(d, 0, DispositionCartons.CoteACote), p.Nombre);
            for (int i = 1; i < b.Count; i++)
                Verif.Egal(0.0, Math.Round(b[i - 1][4] - b[i][5], 6), "espacement 0 : cartons collés");
        }

        [Test("Assemblage de plusieurs cartons : feuillards déplacés avec leur carton, réglages dans le profil, espacement vérifié")]
        public static void FeuillardsEtReglages()
        {
            KitSpec k = TestsKit.Armoire();
            k.PoidsMax = 30;
            k.Etiquettes.SurColis = false; // espacements mesurés entre cartons nus
            k.Cerclage = new CerclageCartonSpec { NombreLargeur = 2 };
            ResultatPartage p = PartageKit.Calculer(k);
            List<DossierKit> d = p.Cartons.Select(c => PreparationKit.Pour(c.Spec, c.Resultat, null)).ToList();
            List<PieceKit> pieces = AssemblageKit.Pieces(d, 300, DispositionCartons.CoteACote);
            List<double[]> cartons = pieces.Where(x => x.Type == TypeElementKit.Carton).SelectMany(x => x.Poses.Select(po => po.Boite)).ToList();
            List<double[]> feuillards = pieces.Where(x => x.Type == TypeElementKit.Feuillard).SelectMany(x => x.Poses.Select(po => po.Boite)).ToList();
            Verif.Egal(2 * p.Nombre, feuillards.Count, "deux cercles par carton");
            foreach (double[] f in feuillards)
                Verif.Vrai(cartons.Any(c => f[4] <= c[4] + 1e-6 && f[5] >= c[5] - 1e-6 && f[4] > c[4] - 50 && f[5] < c[5] + 50), "chaque cercle entoure un carton");

            ProfilColisage profil = new ProfilColisage();
            profil.Kit = new KitSpec { AssemblerTousLesCartons = false, EspacementCartons = 350, Disposition = DispositionCartons.Empiles };
            KitSpec relu = GestionnaireProfils.Deserialiser(GestionnaireProfils.Serialiser(profil)).Kit;
            Verif.Egal(false, relu.AssemblerTousLesCartons, "case relue");
            Verif.Egal(350.0, relu.EspacementCartons, "espacement relu");
            Verif.Egal(DispositionCartons.Empiles, relu.Disposition, "disposition relue");
            KitSpec defaut = new KitSpec();
            Verif.Vrai(defaut.AssemblerTousLesCartons && defaut.EspacementCartons == 200 && defaut.Disposition == DispositionCartons.CoteACote, "valeurs par défaut");

            k.EspacementCartons = -5;
            Verif.Vrai(CalculKit.Verifier(k).Any(e => e.Contains("espacement")), "espacement négatif refusé");
        }
    }
}
