using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Reflection;
using CalageMeubles.Core;

namespace CalageMeubles.Tests
{
    public static class TestsAuteur
    {
        [Test("Auteur : © LENDOMER Gabriel dans les propriétés du fichier, le cartouche et le classeur Excel")]
        public static void Signature()
        {
            Verif.Egal("© 2026 LENDOMER Gabriel", Auteur.Copyright, "copyright");
            Verif.Contient(Auteur.Signature, "LENDOMER Gabriel", "signature");

            Assembly core = typeof(Auteur).Assembly;
            AssemblyCopyrightAttribute c = (AssemblyCopyrightAttribute)Attribute.GetCustomAttribute(core, typeof(AssemblyCopyrightAttribute));
            AssemblyCompanyAttribute s = (AssemblyCompanyAttribute)Attribute.GetCustomAttribute(core, typeof(AssemblyCompanyAttribute));
            Verif.Vrai(c != null && c.Copyright.Contains("LENDOMER Gabriel"), "copyright de CalageMeubles.Core.dll");
            Verif.Vrai(s != null && s.Company == "LENDOMER Gabriel", "société de CalageMeubles.Core.dll");

            KitSpec k = TestsKit.Armoire();
            k.PoidsMax = 30;
            ResultatPartage p = PartageKit.Calculer(k);
            PlanColisKit plan = PlanColisKit.Pour(p.Cartons, k, null);
            MiseEnPlanSpec spec = new MiseEnPlanSpec { VuesEnsemble = true, Nomenclature = true, VueEclatee = true };
            List<FeuillePlan> feuilles = MiseEnPage.FeuillesColisKit(plan, spec, 420, 297);
            Verif.Vrai(feuilles.Count > 0, "des feuilles");
            foreach (FeuillePlan f in feuilles)
                Verif.Vrai(f.Cadre.Textes.Any(t => t.Texte.Contains(Auteur.Copyright)), f.Nom + " : signature dans le cartouche");

            using (MemoryStream flux = new MemoryStream())
            {
                ExportExcel.Kit(k, p, new ExportSpec(), DateTime.Now).Ecrire(flux);
                flux.Position = 0;
                using (ZipArchive zip = new ZipArchive(flux, ZipArchiveMode.Read))
                {
                    ZipArchiveEntry e = zip.GetEntry("docProps/core.xml");
                    Verif.Vrai(e != null, "propriétés du classeur");
                    string xml;
                    using (StreamReader r = new StreamReader(e.Open()))
                        xml = r.ReadToEnd();
                    Verif.Contient(xml, "<dc:creator>LENDOMER Gabriel</dc:creator>", "auteur du classeur");
                    string types;
                    using (StreamReader r = new StreamReader(zip.GetEntry("[Content_Types].xml").Open()))
                        types = r.ReadToEnd();
                    Verif.Contient(types, "/docProps/core.xml", "type déclaré");
                }
            }
        }
    }
}
