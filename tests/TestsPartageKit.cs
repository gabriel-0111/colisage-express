using System;
using System.Collections.Generic;
using System.Linq;
using CalageMeubles.Core;

namespace CalageMeubles.Tests
{
    /// <summary>Kit plus lourd que le poids maximal : réparti en plusieurs cartons.</summary>
    public static class TestsPartageKit
    {
        [Test("Partage : un kit sous le poids maximal reste dans un seul carton")]
        public static void UnSeulCarton()
        {
            KitSpec k = TestsKit.Armoire();
            k.PoidsMax = 0;
            ResultatPartage p = PartageKit.Calculer(k);
            Verif.Egal(1, p.Nombre, "pas de limite : un carton");
            Verif.Vrai(ReferenceEquals(k, p.Cartons[0].Spec), "le kit lui-même");
            k.PoidsMax = 500;
            p = PartageKit.Calculer(k);
            Verif.Egal(1, p.Nombre, "assez léger : un carton");
            Verif.Egal(CalculKit.Calculer(k).PoidsTotal, p.PoidsTotal, "même calcul");
            Verif.Egal("", PartageKit.Resume(p), "pas de résumé de partage");
        }

        [Test("Partage : kit trop lourd réparti en cartons sous le maximum, tous les panneaux emballés, sachet dans le carton 1")]
        public static void Reparti()
        {
            KitSpec k = TestsKit.Armoire();
            k.PoidsMax = 30;
            ResultatKit seul = CalculKit.Calculer(k);
            Verif.Vrai(seul.TropLourd, "un seul carton serait trop lourd");
            ResultatPartage p = PartageKit.Calculer(k);
            Verif.Vrai(p.Valide, "calcul valide");
            Verif.Vrai(p.Nombre >= (int)Math.Ceiling(seul.PoidsTotal / 30), "au moins le nombre de cartons qu'impose le poids");
            foreach (CartonDuKit c in p.Cartons)
            {
                Verif.Vrai(c.Resultat.PoidsTotal <= 30 + 1e-9, "carton " + c.Numero + " sous le maximum");
                Verif.Vrai(!c.Resultat.TropLourd, "carton " + c.Numero + " pas trop lourd");
                Verif.Contient(c.Spec.Nom, "carton " + c.Numero + "/" + p.Nombre, "nom du carton");
                Verif.Egal(c.Numero == 1 && k.Sachet, c.Spec.Sachet, "sachet seulement dans le carton 1");
            }
            int attendu = k.Panneaux.Sum(x => x.Quantite);
            Verif.Egal(attendu, p.Cartons.Sum(c => c.Resultat.NombrePanneaux), "tous les panneaux emballés");
            foreach (PanneauKit pk in k.Panneaux)
                Verif.Egal(pk.Quantite, p.Cartons.Sum(c => c.Spec.Panneaux.Where(x => x.Nom == pk.Nom).Sum(x => x.Quantite)), "quantité de " + pk.Nom);
            Verif.Egal(1, p.Remarques.Count, "une remarque de partage");
            Verif.Contient(PartageKit.Rapport(p), "Kit réparti en " + p.Nombre + " cartons", "rapport");
            Verif.Egal(30.0, k.PoidsMax, "le kit saisi n'est pas modifié");
            Verif.Egal(2, k.Panneaux[0].Quantite, "quantités du kit saisi intactes");
        }

        [Test("Partage : désactivé, ou panneau seul plus lourd que le maximum")]
        public static void Limites()
        {
            KitSpec k = TestsKit.Armoire();
            k.PoidsMax = 30;
            k.PartagerCartons = false;
            ResultatPartage p = PartageKit.Calculer(k);
            Verif.Egal(1, p.Nombre, "case décochée : un seul carton");
            Verif.Vrai(p.TropLourd, "signalé trop lourd");

            KitSpec lourd = new KitSpec { PoidsMax = 20, Sachet = false };
            lourd.Panneaux.Add(TestsKit.Panneau("Plateau", 2000, 900, 40, 1, 35));
            lourd.Panneaux.Add(TestsKit.Panneau("Pied", 700, 80, 40, 4, 2));
            p = PartageKit.Calculer(lourd);
            Verif.Egal(2, p.Nombre, "plateau seul + pieds");
            CartonDuKit plateau = p.Cartons.Single(c => c.Spec.Panneaux.Any(x => x.Nom == "Plateau"));
            Verif.Egal(1, plateau.Resultat.NombrePanneaux, "le plateau est seul");
            Verif.Vrai(plateau.Resultat.TropLourd, "toujours trop lourd");
            Verif.Vrai(p.Remarques.Any(r => r.Contains("ne peut pas être partagé")), "remarque");

            KitSpec un = new KitSpec { PoidsMax = 5, Sachet = false };
            un.Panneaux.Add(TestsKit.Panneau("Plateau", 2000, 900, 40, 1, 35));
            Verif.Egal(1, PartageKit.Calculer(un).Nombre, "un seul panneau : rien à partager");
        }

        [Test("Partage : réglage enregistré dans le profil, étiquettes numérotées, export Excel par carton")]
        public static void ProfilEtiquettesExport()
        {
            ProfilColisage profil = new ProfilColisage();
            profil.Kit = TestsKit.Armoire();
            profil.Kit.PartagerCartons = false;
            Verif.Egal(false, GestionnaireProfils.Deserialiser(GestionnaireProfils.Serialiser(profil)).Kit.PartagerCartons, "relu décoché");
            Verif.Egal(true, new KitSpec().PartagerCartons, "coché par défaut");

            KitSpec k = TestsKit.Armoire();
            k.PoidsMax = 30;
            ResultatPartage p = PartageKit.Calculer(k);
            List<InfosColis> etiquettes = CalculEtiquettes.Kit(p);
            Verif.Egal(p.Nombre, etiquettes.Count, "une étiquette par carton");
            Verif.Liste(Enumerable.Range(1, p.Nombre), etiquettes.Select(e => e.Numero), "numéros");
            Verif.Vrai(etiquettes.All(e => e.Total == p.Nombre), "total");

            Classeur c = ExportExcel.Kit(k, p, new ExportSpec(), DateTime.Now);
            Verif.Egal("Cartons", c.Feuilles[0].Nom, "feuille des cartons");
            Verif.Liste(new[] { "Cartons" }.Concat(Enumerable.Range(1, p.Nombre).Select(i => "Colis " + i)), c.Feuilles.Select(f => f.Nom), "une feuille par colis");
            for (int i = 0; i < p.Nombre; i++)
            {
                FeuilleClasseur f = c.Feuilles[i + 1];
                Verif.Egal(7, TestsExportExcel.Sections(f).Count, f.Nom + " : toutes les sections");
                Verif.Egal(p.Cartons[i].Resultat.NombrePanneaux, TestsExportExcel.Bloc(f, "Empilage").Count(l => l.Length > 2 && l[2] is int), f.Nom + " : ses panneaux");
            }
        }
    }
}
