using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Imaging;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using CalageMeubles.Core;
using SolidWorks.Interop.sldworks;
using SolidWorks.Interop.swconst;

namespace CalageMeubles.AddIn
{
    /// <summary>
    /// Pièces en volume de l'assemblage (kit et étiquettes) : créées dans le dossier si elles n'y sont pas, puis chargées.
    /// Une étiquette est une plaque de 0,5 mm qui porte l'image de l'étiquette en décalque (PNG enregistré à côté de la pièce).
    /// </summary>
    public partial class ServiceSolidWorks
    {
        /// <summary>Crée les pièces absentes du dossier, puis les charge pour lire leur boîte réelle (dans « boites »).</summary>
        private bool PreparerPieces(IList<PieceKit> pieces, string dossier, List<ModelDoc2> chargesParNous, Dictionary<PieceKit, double[]> boites,
            out int creees, out string message)
        {
            creees = 0;
            message = null;
            string gabaritPiece = _app.GetUserPreferenceStringValue((int)swUserPreferenceStringValue_e.swDefaultTemplatePart);
            foreach (PieceKit p in pieces)
            {
                string chemin = Path.Combine(dossier, p.Fichier);
                if (!File.Exists(chemin))
                {
                    if (string.IsNullOrEmpty(gabaritPiece) || !File.Exists(gabaritPiece))
                    {
                        message = Langue.T("Aucun gabarit de pièce par défaut n'est défini (Outils > Options > Options du système > Modèles par défaut).");
                        return false;
                    }
                    double[][] plaques = p.Plaques.Select(x => x.Select(v => v / 1000).ToArray()).ToArray();
                    double[] dimensions = p.Dimensions.Select(v => v / 1000).ToArray();
                    PieceKit piece = p;
                    Action<ModelDoc2> finition = p.Image != null && p.Etiquette != null ? (Action<ModelDoc2>)(doc => Decalquer(doc, piece, chemin)) : null;
                    string detail;
                    if (!CreerPiece(gabaritPiece, chemin, null, 0, plaques, dimensions, p.Couleur, p.Description, out detail, finition))
                    {
                        message = string.Format(Langue.T("Création de la pièce « {0} » impossible : "), p.Fichier) + detail + Langue.T("\nDétails : ") + Journal.Chemin;
                        return false;
                    }
                    creees++;
                }
                string erreur;
                ModelDoc2 charge = Charger(chemin, chargesParNous, out erreur);
                if (charge == null)
                {
                    message = erreur;
                    return false;
                }
                double[] boite = Boite(charge);
                if (boite == null)
                {
                    message = string.Format(Langue.T("Impossible de lire l'encombrement de la pièce « {0} »."), chemin);
                    return false;
                }
                boites[p] = boite;
            }
            return true;
        }

        /// <summary>Image de l'étiquette (PNG à côté de la pièce), appliquée en décalque sur la grande face extérieure de la plaque.</summary>
        private static void Decalquer(ModelDoc2 doc, PieceKit p, string cheminPiece)
        {
            string image = Path.ChangeExtension(cheminPiece, ".png");
            try
            {
                using (Bitmap bmp = ApercuEtiquettes.Image(p.Image, 200))
                {
                    if (p.Etiquette.Paysage)
                        bmp.RotateFlip(RotateFlipType.Rotate270FlipNone);
                    bmp.Save(image, ImageFormat.Png);
                }
            }
            catch (Exception ex)
            {
                if (!(ex is IOException) && !(ex is UnauthorizedAccessException) && !(ex is ExternalException) && !(ex is ArgumentException))
                    throw;
                Journal.Erreur("image de l'étiquette " + image, ex);
                return;
            }
            if (!AppliquerDecalque(doc, image, p.Etiquette.Normale, p.Etiquette.Largeur, p.Etiquette.Hauteur))
                Journal.Ecrire("Décalque non appliqué sur « " + cheminPiece + " » : la plaque reste de couleur unie (image : " + image + ").");
        }

        private static bool AppliquerDecalque(ModelDoc2 doc, string image, double[] normale, double largeur, double hauteur)
        {
            try
            {
                PartDoc piece = doc as PartDoc;
                if (piece == null)
                    return false;
                Face2 cible = null;
                double aire = 0;
                object[] corps = piece.GetBodies2((int)swBodyType_e.swSolidBody, true) as object[];
                if (corps != null)
                    foreach (object o in corps)
                    {
                        Body2 b = o as Body2;
                        object[] faces = b == null ? null : b.GetFaces() as object[];
                        if (faces == null)
                            continue;
                        foreach (object of in faces)
                        {
                            Face2 f = of as Face2;
                            double[] n = f == null ? null : f.Normal as double[];
                            if (n == null || n.Length < 3 || n[0] * normale[0] + n[1] * normale[1] + n[2] * normale[2] < 0.99)
                                continue;
                            double a = f.GetArea();
                            if (a > aire)
                            {
                                aire = a;
                                cible = f;
                            }
                        }
                    }
                if (cible == null)
                    return false;
                Decal decal = doc.Extension.CreateDecal();
                RenderMaterial rendu = decal as RenderMaterial;
                if (rendu == null)
                    return false;
                rendu.TextureFilename = image;
                rendu.FixedAspectRatio = false;
                rendu.Width = largeur / 1000;
                rendu.Height = hauteur / 1000;
                if (!rendu.AddEntity(cible))
                    return false;
                int id;
                return doc.Extension.AddDecal(decal, out id);
            }
            catch (COMException ex)
            {
                Journal.Erreur("décalque de l'étiquette", ex);
                return false;
            }
            catch (InvalidCastException ex)
            {
                Journal.Erreur("décalque de l'étiquette", ex);
                return false;
            }
        }

        /// <summary>Dossier des pièces d'étiquettes de la palette : celui des cornières, sous-dossier « Etiquettes ».</summary>
        private static string DossierEtiquettes(CornieresSpec reglages)
        {
            string racine = reglages != null && !string.IsNullOrWhiteSpace(reglages.Dossier) ? reglages.Dossier : ColisagePanel.DossierCornieresParDefaut;
            return Path.Combine(Path.GetDirectoryName(racine.TrimEnd('\\', '/')) ?? racine, "Etiquettes");
        }
    }
}
