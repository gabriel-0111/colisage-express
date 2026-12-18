using System;
using CalageMeubles.Commun;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Imaging;
using System.IO;

namespace CalageMeubles.Installateur
{
    /// <summary>
    /// Outil de compilation : écrit le fichier .ico de l'installateur à partir du même dessin que son bandeau.
    /// Tailles 16, 24, 32 et 48 au format bitmap 32 bits, 256 au format PNG.
    /// Utilisation : GenererIcone.exe chemin.ico
    /// </summary>
    internal static class GenererIcone
    {
        private static int Main(string[] args)
        {
            if (args.Length < 1)
            {
                Console.Error.WriteLine("Utilisation : GenererIcone.exe chemin.ico");
                return 2;
            }

            int[] tailles = { 16, 24, 32, 48, 256 };
            List<byte[]> images = new List<byte[]>();
            foreach (int taille in tailles)
                using (Bitmap bmp = Dessin.Image(taille, Dessin.IconeAddIn))
                    images.Add(taille >= 256 ? Png(bmp) : Dib(bmp));

            using (FileStream f = File.Create(args[0]))
            using (BinaryWriter w = new BinaryWriter(f))
            {
                w.Write((short)0);
                w.Write((short)1);
                w.Write((short)tailles.Length);
                int position = 6 + 16 * tailles.Length;
                for (int i = 0; i < tailles.Length; i++)
                {
                    w.Write((byte)(tailles[i] >= 256 ? 0 : tailles[i]));
                    w.Write((byte)(tailles[i] >= 256 ? 0 : tailles[i]));
                    w.Write((byte)0);
                    w.Write((byte)0);
                    w.Write((short)1);
                    w.Write((short)32);
                    w.Write(images[i].Length);
                    w.Write(position);
                    position += images[i].Length;
                }
                foreach (byte[] image in images)
                    w.Write(image);
            }
            Console.WriteLine("Icône écrite : " + args[0]);
            return 0;
        }

        private static byte[] Png(Bitmap bmp)
        {
            using (MemoryStream m = new MemoryStream())
            {
                bmp.Save(m, ImageFormat.Png);
                return m.ToArray();
            }
        }

        /// <summary>Image d'icône au format DIB : en-tête, pixels BGRA de bas en haut, puis masque de transparence 1 bit.</summary>
        private static byte[] Dib(Bitmap bmp)
        {
            int w = bmp.Width, h = bmp.Height;
            int ligneMasque = ((w + 31) / 32) * 4;
            using (MemoryStream m = new MemoryStream())
            using (BinaryWriter o = new BinaryWriter(m))
            {
                o.Write(40);
                o.Write(w);
                o.Write(h * 2);
                o.Write((short)1);
                o.Write((short)32);
                o.Write(0);
                o.Write(w * h * 4 + ligneMasque * h);
                o.Write(0);
                o.Write(0);
                o.Write(0);
                o.Write(0);
                for (int y = h - 1; y >= 0; y--)
                    for (int x = 0; x < w; x++)
                    {
                        Color c = bmp.GetPixel(x, y);
                        o.Write(c.B);
                        o.Write(c.G);
                        o.Write(c.R);
                        o.Write(c.A);
                    }
                for (int y = h - 1; y >= 0; y--)
                {
                    byte[] ligne = new byte[ligneMasque];
                    for (int x = 0; x < w; x++)
                        if (bmp.GetPixel(x, y).A == 0)
                            ligne[x / 8] |= (byte)(0x80 >> (x % 8));
                    o.Write(ligne);
                }
                return m.ToArray();
            }
        }
    }
}
