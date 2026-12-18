using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text;

namespace CalageMeubles.Core
{
    /// <summary>Un des cartons d'un kit partagé : ses panneaux (copie des réglages du kit) et son calcul.</summary>
    public class CartonDuKit
    {
        public int Numero { get; set; }
        public KitSpec Spec { get; set; }
        public ResultatKit Resultat { get; set; }
    }

    /// <summary>Kit réparti en un ou plusieurs cartons, chacun sous le poids maximal.</summary>
    public class ResultatPartage
    {
        public ResultatPartage()
        {
            Cartons = new List<CartonDuKit>();
            Remarques = new List<string>();
        }

        public List<CartonDuKit> Cartons { get; private set; }
        /// <summary>Remarques sur le partage (en plus de celles de chaque carton).</summary>
        public List<string> Remarques { get; private set; }
        /// <summary>Poids du kit s'il tenait dans un seul carton (kg), 0 si non partagé.</summary>
        public double PoidsUnSeulCarton { get; set; }

        public int Nombre
        {
            get { return Cartons.Count; }
        }

        public bool Partage
        {
            get { return Cartons.Count > 1; }
        }

        /// <summary>Le calcul du premier carton (ou du seul) : ses erreurs sont celles de la saisie.</summary>
        public ResultatKit Premier
        {
            get { return Cartons.Count > 0 ? Cartons[0].Resultat : null; }
        }

        public bool Valide
        {
            get { return Cartons.Count > 0 && Cartons.All(c => c.Resultat.Valide); }
        }

        public double PoidsTotal
        {
            get { return Cartons.Where(c => c.Resultat.Valide).Sum(c => c.Resultat.PoidsTotal); }
        }

        /// <summary>Au moins un carton reste au-dessus du poids maximal (un panneau seul trop lourd).</summary>
        public bool TropLourd
        {
            get { return Cartons.Any(c => c.Resultat.Valide && c.Resultat.TropLourd); }
        }
    }

    /// <summary>
    /// Partage d'un kit trop lourd : les panneaux sont répartis en plusieurs cartons, chacun sous le poids maximal
    /// (poids total calculé : panneaux, intercalaires, mousse, sachet, cales, carton et cerclage).
    /// Le sachet de quincaillerie va dans le carton 1. Les plus lourds d'abord, chacun dans le premier carton où il tient.
    /// </summary>
    public static class PartageKit
    {
        private class Unite
        {
            public int Source;
            public PanneauKit Panneau;
        }

        /// <summary>Nom d'un carton du kit partagé : « Armoire — carton 1/2 ».</summary>
        public static string NomCarton(KitSpec k, int numero, int total)
        {
            return TransfertKit.NomModele(k) + " — " + string.Format(Langue.Culture, Langue.T("carton {0}/{1}"), numero, total);
        }

        public static ResultatPartage Calculer(KitSpec k)
        {
            ResultatPartage p = new ResultatPartage();
            ResultatKit seul = CalculKit.Calculer(k);
            if (!seul.Valide || !seul.TropLourd || !k.PartagerCartons || !(k.PoidsMax > 0)
                || k.Panneaux.Where(x => x.Quantite > 0).Sum(x => x.Quantite) < 2)
            {
                p.Cartons.Add(new CartonDuKit { Numero = 1, Spec = k, Resultat = seul });
                return p;
            }

            // Une unité par panneau à emballer : les plus lourds d'abord, puis les plus grands.
            List<Unite> unites = new List<Unite>();
            for (int i = 0; i < k.Panneaux.Count; i++)
                for (int q = 0; q < k.Panneaux[i].Quantite; q++)
                    unites.Add(new Unite { Source = i, Panneau = k.Panneaux[i] });
            unites = unites.OrderByDescending(u => u.Panneau.Poids)
                .ThenByDescending(u => Math.Round(u.Panneau.Longueur * u.Panneau.Largeur))
                .ThenByDescending(u => u.Panneau.Epaisseur).ThenBy(u => u.Source).ToList();

            List<List<Unite>> cartons = new List<List<Unite>>();
            foreach (Unite u in unites)
            {
                bool place = false;
                for (int c = 0; c < cartons.Count && !place; c++)
                {
                    // Tri rapide : les panneaux seuls dépassent déjà le maximum.
                    if (cartons[c].Sum(x => x.Panneau.Poids) + u.Panneau.Poids > k.PoidsMax + 1e-9)
                        continue;
                    List<Unite> essai = new List<Unite>(cartons[c]) { u };
                    ResultatKit r = CalculKit.Calculer(Sous(k, essai, c == 0, 1, 1));
                    if (r.Valide && !r.TropLourd)
                    {
                        cartons[c].Add(u);
                        place = true;
                    }
                }
                if (!place)
                    cartons.Add(new List<Unite> { u });
            }

            if (cartons.Count < 2)
            {
                p.Cartons.Add(new CartonDuKit { Numero = 1, Spec = k, Resultat = seul });
                return p;
            }
            p.PoidsUnSeulCarton = seul.PoidsTotal;
            for (int c = 0; c < cartons.Count; c++)
            {
                KitSpec s = Sous(k, cartons[c], c == 0, c + 1, cartons.Count);
                p.Cartons.Add(new CartonDuKit { Numero = c + 1, Spec = s, Resultat = CalculKit.Calculer(s) });
            }
            p.Remarques.Add(string.Format(Langue.Culture,
                Langue.T("En un seul carton, le kit pèserait {0:0.0} kg, plus que le maximum de {1:0.0} kg : il est réparti en {2} cartons."),
                seul.PoidsTotal, k.PoidsMax, cartons.Count));
            foreach (CartonDuKit c in p.Cartons.Where(c => c.Resultat.Valide && c.Resultat.TropLourd && c.Resultat.NombrePanneaux == 1))
                p.Remarques.Add(string.Format(Langue.Culture,
                    Langue.T("Carton {0} : le panneau seul dépasse déjà le maximum de {1:0.0} kg ; il ne peut pas être partagé."), c.Numero, k.PoidsMax));
            return p;
        }

        /// <summary>Copie du kit avec seulement ces panneaux (dans l'ordre du tableau, quantités regroupées).</summary>
        private static KitSpec Sous(KitSpec k, List<Unite> unites, bool avecSachet, int numero, int total)
        {
            KitSpec s = k.Copier();
            s.Panneaux = unites.GroupBy(u => u.Source).OrderBy(g => g.Key).Select(g =>
            {
                PanneauKit pk = k.Panneaux[g.Key].Copier();
                pk.Quantite = g.Count();
                return pk;
            }).ToList();
            s.Sachet = k.Sachet && avecSachet;
            s.NumeroCarton = numero;
            s.NombreCartons = total;
            if (total > 1)
                s.Nom = NomCarton(k, numero, total);
            return s;
        }

        /// <summary>Exemple : « 2 cartons : carton 1 — 6 panneaux, 28,4 kg ; carton 2 — 4 panneaux, 17,0 kg ».</summary>
        public static string Resume(ResultatPartage p)
        {
            if (p == null || !p.Partage)
                return "";
            return string.Format(Langue.Culture, Langue.T("{0} cartons : "), p.Nombre) + string.Join(" ; ", p.Cartons.Select(c => Ligne(c)));
        }

        /// <summary>« carton 1 — 6 panneaux, 1 820 × 520 × 96 mm, 28,4 kg ».</summary>
        public static string Ligne(CartonDuKit c)
        {
            ResultatKit r = c.Resultat;
            if (!r.Valide)
                return string.Format(Langue.Culture, Langue.T("carton {0} — calcul impossible"), c.Numero);
            return string.Format(Langue.Culture, Langue.T("carton {0} — {1} panneau(x), {2} × {3} × {4} mm, {5:0.0} kg"), c.Numero, r.NombrePanneaux,
                Nb(r.Carton.ExterieurLongueur), Nb(r.Carton.ExterieurLargeur), Nb(r.Carton.ExterieurHauteur), r.PoidsTotal);
        }

        private static string Nb(double v)
        {
            return Math.Round(v, 1).ToString("#,##0.#", Langue.Culture);
        }

        /// <summary>En-tête du rapport détaillé quand le kit est partagé : la liste des cartons et le contenu de chacun.</summary>
        public static string Rapport(ResultatPartage p)
        {
            if (p == null || !p.Partage)
                return "";
            StringBuilder sb = new StringBuilder();
            sb.AppendLine(string.Format(Langue.Culture, Langue.T("Kit réparti en {0} cartons ({1:0.0} kg en tout) :"), p.Nombre, p.PoidsTotal));
            foreach (CartonDuKit c in p.Cartons)
            {
                sb.AppendLine("  – " + Ligne(c));
                sb.AppendLine("      " + string.Join(", ", c.Spec.Panneaux.Select(x => x.Quantite + " × " + TexteKit.NomPanneau(x)))
                    + (c.Spec.Sachet ? ", " + Langue.T("sachet de quincaillerie") : ""));
            }
            foreach (string r in p.Remarques)
                sb.AppendLine(r);
            sb.AppendLine();
            return sb.ToString();
        }
    }
}
