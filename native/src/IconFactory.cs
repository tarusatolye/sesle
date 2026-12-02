using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.IO;
using System.Reflection;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using Microsoft.Win32;

namespace Sesle
{
    internal static class IconFactory
    {
        private const string LogoResourceName = "Sesle.logo.png";

        private static Bitmap LoadSourceLogo()
        {
            Assembly asm = Assembly.GetExecutingAssembly();
            using (Stream stream = asm.GetManifestResourceStream(LogoResourceName))
            {
                if (stream != null)
                {
                    using (Image img = Image.FromStream(stream))
                    {
                        return new Bitmap(img);
                    }
                }
            }

            string baseDir = Path.GetDirectoryName(asm.Location);
            string[] candidates = new string[]
            {
                Path.Combine(baseDir, "logo.png"),
                Path.Combine(baseDir, "..", "assets", "logo.png")
            };
            foreach (string p in candidates)
            {
                if (File.Exists(p))
                {
                    using (Image img = Image.FromFile(p))
                    {
                        return new Bitmap(img);
                    }
                }
            }
            return DrawSpeakerBitmap(128, System.Drawing.Color.White, true);
        }

        public static bool IsLightTaskbar()
        {
            try
            {
                using (RegistryKey key = Registry.CurrentUser.OpenSubKey(
                    @"Software\Microsoft\Windows\CurrentVersion\Themes\Personalize", false))
                {
                    if (key != null)
                    {
                        object val = key.GetValue("SystemUsesLightTheme");
                        if (val != null) return Convert.ToInt32(val) == 1;
                    }
                }
            }
            catch { }
            return false;
        }

        private static Bitmap DrawSpeakerBitmap(int size, System.Drawing.Color fg, bool withDarkCard)
        {
            Bitmap bmp = new Bitmap(size, size, System.Drawing.Imaging.PixelFormat.Format32bppArgb);
            using (Graphics g = Graphics.FromImage(bmp))
            {
                g.SmoothingMode = SmoothingMode.AntiAlias;
                g.Clear(System.Drawing.Color.Transparent);

                if (withDarkCard)
                {
                    float pad = size * 0.06f;
                    float side = size - 2f * pad;
                    float r = size * 0.22f;
                    float d = r * 2f;
                    using (GraphicsPath gp = new GraphicsPath())
                    {
                        gp.AddArc(pad, pad, d, d, 180, 90);
                        gp.AddArc(pad + side - d, pad, d, d, 270, 90);
                        gp.AddArc(pad + side - d, pad + side - d, d, d, 0, 90);
                        gp.AddArc(pad, pad + side - d, d, d, 90, 90);
                        gp.CloseFigure();
                        using (SolidBrush bg = new SolidBrush(System.Drawing.Color.FromArgb(255, 22, 24, 29)))
                        {
                            g.FillPath(bg, gp);
                        }
                    }
                }

                float s = size;
                PointF[] body = new PointF[]
                {
                    new PointF(s * 0.20f, s * 0.40f),
                    new PointF(s * 0.34f, s * 0.40f),
                    new PointF(s * 0.52f, s * 0.25f),
                    new PointF(s * 0.52f, s * 0.75f),
                    new PointF(s * 0.34f, s * 0.60f),
                    new PointF(s * 0.20f, s * 0.60f)
                };
                using (SolidBrush b = new SolidBrush(fg))
                {
                    g.FillPolygon(b, body);
                }

                float penWidth = Math.Max(2f, s * 0.09f);
                using (System.Drawing.Pen pen = new System.Drawing.Pen(fg, penWidth))
                {
                    pen.StartCap = LineCap.Round;
                    pen.EndCap = LineCap.Round;
                    float cx = s * 0.52f;
                    float cy = s * 0.50f;
                    float r1 = s * 0.14f;
                    g.DrawArc(pen, cx - r1, cy - r1, r1 * 2f, r1 * 2f, -48f, 96f);
                    float r2 = s * 0.27f;
                    g.DrawArc(pen, cx - r2, cy - r2, r2 * 2f, r2 * 2f, -52f, 104f);
                }
            }
            return bmp;
        }

        public static Icon CreateTrayIcon(bool lightTaskbar)
        {
            System.Drawing.Color fg = lightTaskbar
                ? System.Drawing.Color.FromArgb(255, 24, 24, 27)
                : System.Drawing.Color.White;
            using (Bitmap bmp = DrawSpeakerBitmap(32, fg, false))
            {
                IntPtr hIcon = bmp.GetHicon();
                using (Icon tmp = Icon.FromHandle(hIcon))
                {
                    Icon clone = (Icon)tmp.Clone();
                    return clone;
                }
            }
        }

        public static ImageSource CreateWpfAppIcon(int size)
        {
            using (Bitmap raw = LoadSourceLogo())
            using (Bitmap sized = new Bitmap(size, size, System.Drawing.Imaging.PixelFormat.Format32bppArgb))
            {
                using (Graphics g = Graphics.FromImage(sized))
                {
                    g.InterpolationMode = InterpolationMode.HighQualityBicubic;
                    g.SmoothingMode = SmoothingMode.AntiAlias;
                    g.Clear(System.Drawing.Color.Transparent);
                    g.DrawImage(raw, new Rectangle(0, 0, size, size));
                }
                using (MemoryStream ms = new MemoryStream())
                {
                    sized.Save(ms, ImageFormat.Png);
                    ms.Position = 0;
                    BitmapImage bi = new BitmapImage();
                    bi.BeginInit();
                    bi.CacheOption = BitmapCacheOption.OnLoad;
                    bi.StreamSource = ms;
                    bi.EndInit();
                    bi.Freeze();
                    return bi;
                }
            }
        }

        public static void SaveMultiSizeIco(string outputPath)
        {
            int[] sizes = new int[] { 16, 32, 48, 256 };
            byte[][] pngData = new byte[sizes.Length][];
            using (Bitmap raw = LoadSourceLogo())
            {
                for (int i = 0; i < sizes.Length; i++)
                {
                    int sz = sizes[i];
                    using (Bitmap bmp = new Bitmap(sz, sz, System.Drawing.Imaging.PixelFormat.Format32bppArgb))
                    {
                        using (Graphics g = Graphics.FromImage(bmp))
                        {
                            g.InterpolationMode = InterpolationMode.HighQualityBicubic;
                            g.SmoothingMode = SmoothingMode.AntiAlias;
                            g.Clear(System.Drawing.Color.Transparent);
                            g.DrawImage(raw, new Rectangle(0, 0, sz, sz));
                        }
                        using (MemoryStream pms = new MemoryStream())
                        {
                            bmp.Save(pms, ImageFormat.Png);
                            pngData[i] = pms.ToArray();
                        }
                    }
                }
            }

            using (FileStream fs = new FileStream(outputPath, FileMode.Create, FileAccess.Write))
            using (BinaryWriter bw = new BinaryWriter(fs))
            {
                bw.Write((ushort)0);
                bw.Write((ushort)1);
                bw.Write((ushort)sizes.Length);
                int offset = 6 + 16 * sizes.Length;
                for (int i = 0; i < sizes.Length; i++)
                {
                    int sz = sizes[i];
                    byte[] data = pngData[i];
                    bw.Write((byte)(sz >= 256 ? 0 : sz));
                    bw.Write((byte)(sz >= 256 ? 0 : sz));
                    bw.Write((byte)0);
                    bw.Write((byte)0);
                    bw.Write((ushort)1);
                    bw.Write((ushort)32);
                    bw.Write((uint)data.Length);
                    bw.Write((uint)offset);
                    offset += data.Length;
                }
                for (int i = 0; i < sizes.Length; i++)
                {
                    bw.Write(pngData[i]);
                }
            }
        }
    }
}
