using System;
using System.Linq;
using CalageMeubles.Core;

namespace CalageMeubles.Tests
{
    /// <summary>Intercalaires en carton activés ou non.</summary>
    public static class TestsIntercalaires
    {
        [Test("Intercalaires désactivés : aucun entre les couches, pile moins haute, carton plus léger")]
        public static void Desactives()
        {
            KitSpec avec = TestsKit.Armoire();
            avec.IntercalairesDessusDessous = true;
            KitSpec sans = avec.Copier();
            sans.Intercalaires = false;
            ResultatKit ra = CalculKit.Calculer(avec), rs = CalculKit.Calculer(sans);
            Verif.Vrai(ra.Valide && rs.Valide, "kits valides");
            Verif.Vrai(ra.NombreIntercalaires > 0, "avec : des intercalaires");
            Verif.Egal(0, rs.NombreIntercalaires, "sans : aucun intercalaire");
            Verif.Egal(0.0, rs.PoidsIntercalaires, "sans : pas de poids d'intercalaire");
            Verif.Egal(ra.Couches.Count, rs.Couches.Count, "mêmes couches");
            double attendu = ra.Hauteur - ra.NombreIntercalaires * avec.EpaisseurIntercalaire;
            Verif.Vrai(Math.Abs(rs.Hauteur - attendu) < 1e-6, "pile moins haute de l'épaisseur des intercalaires");
            DossierKit d = PreparationKit.Pour(sans, rs, null);
            Verif.Egal(0, d.Elements.Count(e => e.Type == TypeElementKit.Intercalaire), "aucun intercalaire dessiné ni généré");
            Verif.Vrai(d.Nomenclature.All(l => l.Cle != "I"), "pas dans la nomenclature");
            Verif.Vrai(AssemblageKit.Pieces(d).All(p => p.Type != TypeElementKit.Intercalaire), "pas dans l'assemblage SolidWorks");
            Verif.Contient(TexteKit.Rapport(sans, rs), "Intercalaires : aucun", "le rapport le dit");
            Verif.Egal(3.0, sans.EpaisseurIntercalaire, "l'épaisseur saisie est gardée");
        }

        [Test("Intercalaires : activés par défaut, réglage gardé dans le profil")]
        public static void Profil()
        {
            Verif.Egal(true, new KitSpec().Intercalaires, "activés par défaut");
            ProfilColisage p = new ProfilColisage();
            p.Kit.Intercalaires = false;
            Verif.Egal(false, GestionnaireProfils.Deserialiser(GestionnaireProfils.Serialiser(p)).Kit.Intercalaires, "réglage relu");
        }
    }
}
