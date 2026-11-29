using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.IO;

namespace HordeCreator
{
    /// <summary>Capture d'écran et comparaison d'images (corrélation normalisée en niveaux de gris).</summary>
    public static class Vision
    {
        const int W = 64, H = 32;

        public static Bitmap Capture(Rectangle r)
        {
            Bitmap bmp = new Bitmap(Math.Max(1, r.Width), Math.Max(1, r.Height), PixelFormat.Format24bppRgb);
            using (Graphics g = Graphics.FromImage(bmp))
                g.CopyFromScreen(r.Location, Point.Empty, bmp.Size);
            return bmp;
        }

        public static Rectangle ToScreen(RectangleF rel, Rectangle client)
        {
            return new Rectangle(
                client.X + (int)Math.Round(rel.X * client.Width),
                client.Y + (int)Math.Round(rel.Y * client.Height),
                Math.Max(1, (int)Math.Round(rel.Width * client.Width)),
                Math.Max(1, (int)Math.Round(rel.Height * client.Height)));
        }

        /// <summary>Ressemblance entre l'image de référence et la zone actuelle de l'écran (0..1).</summary>
        public static double CompareScreen(Bitmap reference, RectangleF rel, Rectangle client)
        {
            using (Bitmap cur = Capture(ToScreen(rel, client)))
                return Similarity(reference, cur);
        }

        public static double Similarity(Bitmap a, Bitmap b)
        {
            double[] ga = Gray(a), gb = Gray(b);
            int n = ga.Length;
            double ma = 0, mb = 0;
            for (int i = 0; i < n; i++) { ma += ga[i]; mb += gb[i]; }
            ma /= n; mb /= n;
            double num = 0, da = 0, db = 0;
            for (int i = 0; i < n; i++)
            {
                double x = ga[i] - ma, y = gb[i] - mb;
                num += x * y; da += x * x; db += y * y;
            }
            double ncc;
            double den = Math.Sqrt(da * db);
            if (den < 1e-6) ncc = Math.Abs(ma - mb) < 10 ? 1.0 : 0.0; // zones unies
            else ncc = num / den;
            double brightness = 1.0 - Math.Abs(ma - mb) / 255.0;
            return Math.Max(0, ncc) * brightness;
        }

        static double[] Gray(Bitmap src)
        {
            double[] r = new double[W * H];
            using (Bitmap s = new Bitmap(W, H, PixelFormat.Format24bppRgb))
            {
                using (Graphics g = Graphics.FromImage(s))
                {
                    g.InterpolationMode = InterpolationMode.HighQualityBilinear;
                    g.DrawImage(src, new Rectangle(0, 0, W, H));
                }
                for (int y = 0; y < H; y++)
                    for (int x = 0; x < W; x++)
                    {
                        Color c = s.GetPixel(x, y);
                        r[y * W + x] = 0.299 * c.R + 0.587 * c.G + 0.114 * c.B;
                    }
            }
            return r;
        }

        /// <summary>Charge un PNG sans verrouiller le fichier.</summary>
        public static Bitmap Load(string path)
        {
            if (!File.Exists(path)) return null;
            try
            {
                using (MemoryStream ms = new MemoryStream(File.ReadAllBytes(path)))
                using (Bitmap tmp = new Bitmap(ms))
                    return new Bitmap(tmp);
            }
            catch { return null; }
        }
    }
}
