using System;
using System.Reflection;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Runtime.Serialization;
using System.Runtime.Serialization.Json;
using System.Text;

namespace CalageMeubles.Core
{
    /// <summary>
    /// Profil de colisage enregistré : palette, nombre maximum de meubles par palette,
    /// jeu d'emballage et tableau des meubles (avec leur « Maximum par palette »).
    /// </summary>
    // Noms enregistrés dans les profils et parametres.json : jamais obscurcis.
    [Obfuscation(Exclude = true, ApplyToMembers = true)]
    [DataContract(Name = "Profil", Namespace = "")]
    public class ProfilColisage
    {
        public const int VersionActuelle = 2;

        public ProfilColisage()
        {
            AppliquerValeursParDefaut();
        }

        [DataMember(Order = 1)] public string Nom { get; set; }
        /// <summary>1 = profils d'avant les maxima par palette, 2 = avec.</summary>
        [DataMember(Order = 2)] public int Version { get; set; }
        [DataMember(Order = 3)] public PaletteSpec Palette { get; set; }
        /// <summary>Nombre maximum de meubles par palette. null = pas de limite.</summary>
        [DataMember(Order = 4)] public int? MaximumGlobalParPalette { get; set; }
        /// <summary>Jeu d'emballage ajouté de chaque côté lors de l'import d'un modèle SolidWorks (mm).</summary>
        [DataMember(Order = 5)] public double JeuEmballage { get; set; }
        [DataMember(Order = 6)] public List<ModeleMeuble> Modeles { get; set; }
        /// <summary>Cornières de protection (onglet Cornière).</summary>
        [DataMember(Order = 7)] public CornieresSpec Cornieres { get; set; }
        /// <summary>Cerclage (onglet Cerclage).</summary>
        [DataMember(Order = 8)] public CerclageSpec Cerclage { get; set; }
        /// <summary>Filmage (onglet Filmage).</summary>
        [DataMember(Order = 9)] public FilmageSpec Filmage { get; set; }
        /// <summary>Mise en plan (onglet Mise en plan).</summary>
        [DataMember(Order = 10)] public MiseEnPlanSpec MiseEnPlan { get; set; }
        /// <summary>Meuble en kit : panneaux et carton (espace Colisage carton).</summary>
        [DataMember(Order = 11)] public KitSpec Kit { get; set; }
        /// <summary>Étiquettes des palettes (onglet Étiquettes).</summary>
        [DataMember(Order = 12)] public EtiquettesSpec Etiquettes { get; set; }

        [OnDeserializing]
        private void AvantLecture(StreamingContext contexte)
        {
            AppliquerValeursParDefaut();
            Version = 1;
        }

        private void AppliquerValeursParDefaut()
        {
            Nom = "";
            Version = VersionActuelle;
            Palette = new PaletteSpec();
            MaximumGlobalParPalette = null;
            JeuEmballage = 0;
            Modeles = new List<ModeleMeuble>();
            Cornieres = new CornieresSpec();
            Cerclage = new CerclageSpec();
            Filmage = new FilmageSpec();
            MiseEnPlan = new MiseEnPlanSpec();
            Kit = new KitSpec();
            Etiquettes = new EtiquettesSpec();
        }

        public DonneesColisage VersDonnees()
        {
            DonneesColisage d = new DonneesColisage();
            d.Palette = Palette != null ? Palette.Copier() : new PaletteSpec();
            d.MaximumGlobalParPalette = MaximumGlobalParPalette;
            d.Modeles = (Modeles ?? new List<ModeleMeuble>()).Select(m => m.Copier()).ToList();
            d.Cornieres = Cornieres != null ? Cornieres.Copier() : new CornieresSpec();
            d.Cerclage = Cerclage != null ? Cerclage.Copier() : new CerclageSpec();
            d.Filmage = Filmage != null ? Filmage.Copier() : new FilmageSpec();
            return d;
        }

        /// <summary>Vérifie les maxima du profil (0 et négatifs refusés). Retourne la liste des erreurs.</summary>
        public List<string> VerifierMaxima()
        {
            List<string> erreurs = new List<string>();
            string e = ValidationMaximum.Verifier(MaximumGlobalParPalette, ValidationMaximum.LibelleGlobal);
            if (e != null)
                erreurs.Add(e);
            if (Modeles != null)
            {
                foreach (ModeleMeuble m in Modeles)
                {
                    if (m == null)
                        continue;
                    e = ValidationMaximum.Verifier(m.MaximumParPalette, ValidationMaximum.LibelleModele(m.Nom));
                    if (e != null)
                        erreurs.Add(e);
                }
            }
            return erreurs;
        }
    }

    public class ProfilInvalideException : Exception
    {
        public ProfilInvalideException(string message) : base(message) { }
        public ProfilInvalideException(string message, Exception interne) : base(message, interne) { }
    }

    /// <summary>Lecture et écriture des profils (un fichier JSON par profil).</summary>
    public class GestionnaireProfils
    {
        private const string Extension = ".json";

        public GestionnaireProfils(string dossier)
        {
            Dossier = dossier;
        }

        public string Dossier { get; private set; }

        public static string DossierParDefaut
        {
            get
            {
                return Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "CalageMeubles", "Profils");
            }
        }

        public IList<string> Lister()
        {
            if (!Directory.Exists(Dossier))
                return new List<string>();
            return Directory.GetFiles(Dossier, "*" + Extension)
                .Select(Path.GetFileNameWithoutExtension)
                .OrderBy(n => n, StringComparer.CurrentCultureIgnoreCase)
                .ToList();
        }

        public bool Existe(string nom)
        {
            return File.Exists(Chemin(nom));
        }

        public void Enregistrer(ProfilColisage profil)
        {
            if (profil == null)
                throw new ArgumentNullException("profil");
            string chemin = Chemin(profil.Nom);

            List<string> erreurs = profil.VerifierMaxima();
            if (erreurs.Count > 0)
                throw new ProfilInvalideException(Langue.T("Le profil n'a pas été enregistré :") + Environment.NewLine + string.Join(Environment.NewLine, erreurs));

            profil.Version = ProfilColisage.VersionActuelle;
            Directory.CreateDirectory(Dossier);
            string temporaire = chemin + ".tmp";
            File.WriteAllText(temporaire, Serialiser(profil), new UTF8Encoding(false));
            if (File.Exists(chemin))
                File.Replace(temporaire, chemin, null);
            else
                File.Move(temporaire, chemin);
        }

        public ProfilColisage Charger(string nom)
        {
            string chemin = Chemin(nom);
            if (!File.Exists(chemin))
                throw new ProfilInvalideException(string.Format(Langue.T("Le profil « {0} » n'existe pas."), nom));

            ProfilColisage profil;
            try
            {
                profil = Deserialiser(File.ReadAllText(chemin, Encoding.UTF8));
            }
            catch (Exception ex)
            {
                if (ex is ProfilInvalideException)
                    throw;
                throw new ProfilInvalideException(string.Format(
                    Langue.T("Le profil « {0} » est illisible (fichier modifié à la main ?). Vérifiez notamment que les maxima par palette sont des nombres entiers, sans décimales. Détail : {1}"),
                    nom, ex.Message), ex);
            }

            List<string> erreurs = profil.VerifierMaxima();
            if (erreurs.Count > 0)
                throw new ProfilInvalideException(string.Format(Langue.T("Le profil « {0} » contient des valeurs refusées :"), nom)
                    + Environment.NewLine + string.Join(Environment.NewLine, erreurs));

            if (string.IsNullOrWhiteSpace(profil.Nom))
                profil.Nom = nom;
            return profil;
        }

        public void Supprimer(string nom)
        {
            string chemin = Chemin(nom);
            if (File.Exists(chemin))
                File.Delete(chemin);
        }

        public static string Serialiser(ProfilColisage profil)
        {
            DataContractJsonSerializer serialiseur = new DataContractJsonSerializer(typeof(ProfilColisage));
            using (MemoryStream flux = new MemoryStream())
            {
                using (XmlDictionaryWriterJson ecrivain = new XmlDictionaryWriterJson(flux))
                    serialiseur.WriteObject(ecrivain.Ecrivain, profil);
                return Encoding.UTF8.GetString(flux.ToArray());
            }
        }

        public static ProfilColisage Deserialiser(string json)
        {
            if (string.IsNullOrWhiteSpace(json))
                throw new ProfilInvalideException(Langue.T("Le fichier de profil est vide."));
            DataContractJsonSerializer serialiseur = new DataContractJsonSerializer(typeof(ProfilColisage));
            using (MemoryStream flux = new MemoryStream(Encoding.UTF8.GetBytes(json)))
            {
                ProfilColisage profil = (ProfilColisage)serialiseur.ReadObject(flux);
                if (profil.Palette == null)
                    profil.Palette = new PaletteSpec();
                if (profil.Modeles == null)
                    profil.Modeles = new List<ModeleMeuble>();
                if (profil.Cornieres == null)
                    profil.Cornieres = new CornieresSpec();
                if (profil.Cerclage == null)
                    profil.Cerclage = new CerclageSpec();
                if (profil.Filmage == null)
                    profil.Filmage = new FilmageSpec();
                if (profil.MiseEnPlan == null)
                    profil.MiseEnPlan = new MiseEnPlanSpec();
                if (profil.Etiquettes == null)
                    profil.Etiquettes = new EtiquettesSpec();
                return profil;
            }
        }

        private string Chemin(string nom)
        {
            VerifierNom(nom);
            return Path.Combine(Dossier, nom.Trim() + Extension);
        }

        public static void VerifierNom(string nom)
        {
            if (string.IsNullOrWhiteSpace(nom))
                throw new ProfilInvalideException(Langue.T("Donnez un nom au profil."));
            if (nom.Trim().IndexOfAny(Path.GetInvalidFileNameChars()) >= 0)
                throw new ProfilInvalideException(Langue.T("Le nom du profil ne doit pas contenir les caractères \\ / : * ? \" < > |"));
        }

        /// <summary>Écrivain JSON indenté (lisible si on ouvre le fichier).</summary>
        private sealed class XmlDictionaryWriterJson : IDisposable
        {
            public XmlDictionaryWriterJson(Stream flux)
            {
                Ecrivain = JsonReaderWriterFactory.CreateJsonWriter(flux, Encoding.UTF8, false, true, "  ");
            }

            public System.Xml.XmlDictionaryWriter Ecrivain { get; private set; }

            public void Dispose()
            {
                Ecrivain.Flush();
                Ecrivain.Close();
            }
        }
    }
}
