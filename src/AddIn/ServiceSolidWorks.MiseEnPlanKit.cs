using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using CalageMeubles.Core;
using SolidWorks.Interop.sldworks;
using SolidWorks.Interop.swconst;

namespace CalageMeubles.AddIn
{
    /// <summary>
    /// Mise en plan d'un colis en kit : les panneaux ne sont pas des pièces SolidWorks, la mise en plan est donc entièrement
    /// dessinée (esquisse de feuille et notes), sans assemblage ni vue de modèle. Même format, même fond de plan et même cartouche
    /// que la mise en plan de la palette.
    /// </summary>
    public partial class ServiceSolidWorks
    {
        public bool CreerMiseEnPlanKit(KitSpec kit, IList<CartonDuKit> cartons, MiseEnPlanSpec spec, out string message)
        {
            message = null;
            Stopwatch chrono = Stopwatch.StartNew();
            PlanColisKit plan = PlanColisKit.Pour(cartons, kit, spec.Titre);
            if (plan == null)
            {
                message = Langue.T("Le colis n'est pas calculé : corrigez les panneaux (fenêtre Panneaux).");
                return false;
            }
            int panneaux = plan.Colis.Sum(d => d.Resultat.NombrePanneaux);
            Journal.Ecrire(string.Format("Mise en plan kit : « {0} », {1} colis, {2} panneau(x), format {3}", plan.Titre, plan.Colis.Count, panneaux, spec.Format));

            string gabarit = _app.GetUserPreferenceStringValue((int)swUserPreferenceStringValue_e.swDefaultTemplateDrawing);
            if (string.IsNullOrEmpty(gabarit) || !File.Exists(gabarit))
            {
                message = Langue.T("Aucun modèle de mise en plan par défaut n'est défini (Outils > Options > Options du système > Modèles par défaut).");
                return false;
            }
            if (spec.FondImporte && !File.Exists(spec.FondDePlan.Trim()))
            {
                message = string.Format(Langue.T("Le fond de plan « {0} » est introuvable. Choisissez-le de nouveau dans l'onglet Mise en plan, ou videz le champ ")
                    + Langue.T("pour utiliser le cadre et le cartouche de l'add-in."), spec.FondDePlan.Trim());
                return false;
            }
            string dossierPlans = string.IsNullOrWhiteSpace(spec.Dossier) ? ColisagePanel.DossierMiseEnPlanParDefaut : spec.Dossier.Trim();
            try
            {
                Directory.CreateDirectory(dossierPlans);
            }
            catch (Exception ex)
            {
                if (!(ex is IOException || ex is UnauthorizedAccessException || ex is ArgumentException || ex is NotSupportedException))
                    throw;
                message = string.Format(Langue.T("Impossible d'utiliser le dossier « {0} » : {1}"), dossierPlans, ex.Message);
                return false;
            }
            string nomMeuble = string.IsNullOrWhiteSpace(kit.Nom) ? "meuble" : kit.Nom.Trim();
            string nom = NomLibre(dossierPlans, plan.Colis.Count > 1
                ? string.Format(CultureInfo.InvariantCulture, "Kit {0} {1} panneaux {2} colis", NomDeFichier(nomMeuble), panneaux, plan.Colis.Count)
                : string.Format(CultureInfo.InvariantCulture, "Kit {0} {1} panneaux", NomDeFichier(nomMeuble), panneaux));
            string cheminDessin = Path.Combine(dossierPlans, nom + ".SLDDRW");

            bool commandeSignalee = false;
            try
            {
                _app.CommandInProgress = true;
                commandeSignalee = true;
                List<string> remarques = new List<string>();
                List<FeuillePlan> feuilles;
                if (!Dessiner(gabarit, null, null, cheminDessin, spec, (w, h) => MiseEnPage.FeuillesColisKit(plan, spec, w, h),
                        doc => ProprietesKit(doc, plan, spec), chrono, remarques, out feuilles, out message))
                    return false;
                message = string.Format(Langue.T("Mise en plan du kit créée en {0:0.0} s : {1} feuille(s) ({2}).\n\nMise en plan : « {3} »{4}"),
                    chrono.Elapsed.TotalSeconds, feuilles.Count, string.Join(", ", feuilles.Select(f => f.Nom)), cheminDessin,
                    remarques.Count > 0 ? Langue.T("\n\nÀ vérifier :\n– ") + string.Join("\n– ", remarques) : "");
                return true;
            }
            catch (COMException ex)
            {
                Journal.Erreur("mise en plan du kit", ex);
                message = Langue.T("SolidWorks a refusé une opération pendant la création de la mise en plan : ") + ex.Message
                    + Langue.T("\nDétails : ") + Journal.Chemin;
                return false;
            }
            finally
            {
                if (commandeSignalee)
                    _app.CommandInProgress = false;
            }
        }

        private static void ProprietesKit(ModelDoc2 doc, PlanColisKit plan, MiseEnPlanSpec spec)
        {
            try
            {
                doc.set_SummaryInfo((int)swSummInfoField_e.swSumInfoTitle, plan.Titre);
                doc.set_SummaryInfo((int)swSummInfoField_e.swSumInfoSubject, "Colisage d'un meuble en kit");
                CustomPropertyManager proprietes = doc.Extension.CustomPropertyManager[""];
                DossierKit dossier = plan.Colis[0];
                ResultatKit r = dossier.Resultat;
                Dictionary<string, string> valeurs = new Dictionary<string, string>
                {
                    { "Titre", plan.Titre },
                    { "Description", plan.Titre },
                    { "Meuble", dossier.Kit.Nom ?? "" },
                    { "Nombre de colis", plan.Colis.Count.ToString(CultureInfo.InvariantCulture) },
                    { "Créé avec", Auteur.Signature },
                    { "Copyright", Auteur.DroitsReserves },
                    { "Nombre de panneaux", plan.Colis.Sum(d => d.Resultat.NombrePanneaux).ToString(CultureInfo.InvariantCulture) },
                    { "Carton", plan.Colis.Count > 1
                        ? string.Join(" ; ", plan.Colis.Select(d => string.Format(CultureInfo.InvariantCulture, "{0:0} x {1:0} x {2:0}",
                            d.Resultat.Carton.ExterieurLongueur, d.Resultat.Carton.ExterieurLargeur, d.Resultat.Carton.ExterieurHauteur)))
                        : string.Format(CultureInfo.InvariantCulture, "{0:0} x {1:0} x {2:0}", r.Carton.ExterieurLongueur, r.Carton.ExterieurLargeur, r.Carton.ExterieurHauteur) },
                    { "Poids", plan.Colis.Sum(d => d.Resultat.PoidsTotal).ToString("0.0", CultureInfo.InvariantCulture) }
                };
                if (!string.IsNullOrWhiteSpace(spec.DessinePar))
                {
                    valeurs["DessinePar"] = spec.DessinePar.Trim();
                    valeurs["DrawnBy"] = spec.DessinePar.Trim();
                    doc.set_SummaryInfo((int)swSummInfoField_e.swSumInfoAuthor, spec.DessinePar.Trim());
                }
                foreach (KeyValuePair<string, string> v in valeurs)
                    proprietes.Add3(v.Key, (int)swCustomInfoType_e.swCustomInfoText, v.Value, (int)swCustomPropertyAddOption_e.swCustomPropertyReplaceValue);
            }
            catch (COMException ex)
            {
                Journal.Erreur("propriétés de la mise en plan du kit", ex);
            }
        }
    }
}
