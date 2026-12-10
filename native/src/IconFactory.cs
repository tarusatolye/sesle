using System;
using System.Collections.Generic;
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
        private static readonly object _trayCacheLock = new object();
        private static readonly Dictionary<string, Icon> _trayCache = new Dictionary<string, Icon>();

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

        public static int GetVolumeBucket(int volume, bool muted)
        {
            if (muted || volume <= 0) return 0;
            if (volume <= 33) return 1;
            if (volume <= 66) return 2;
            return 3;
        }

        public static string GetSpeakerWavesGeometryPath(int volume, bool muted)
        {
            int b = GetVolumeBucket(volume, muted);
            switch (b)
            {
                case 0:
                    return "M11,5.5 L15,10.5 M15,5.5 L11,10.5";
                case 1:
                    return "M10.6,5.8 A3.0,3.0 0 0 1 10.6,10.2";
                case 2:
                    return "M10.5,5.8 A2.8,2.8 0 0 1 10.5,10.2 M12.6,3.8 A5.2,5.2 0 0 1 12.6,12.2";
                default:
                    return "M10.2,6.0 A2.5,2.5 0 0 1 10.2,10.0 M12.2,4.1 A4.8,4.8 0 0 1 12.2,11.9 M14.2,2.3 A7.1,7.1 0 0 1 14.2,13.7";
            }
        }

        public static string GetSpeakerGeometryPath(int volume, bool muted)
        {
            return "M1.5,5.8 L4.5,5.8 L8.5,2.5 L8.5,13.5 L4.5,10.2 L1.5,10.2 Z " + GetSpeakerWavesGeometryPath(volume, muted);
        }

        public static System.Windows.Controls.Viewbox CreateSpeakerView(double size, int volume, bool muted, System.Windows.Media.Brush activeBrush, System.Windows.Media.Brush mutedBrush)
        {
            System.Windows.Controls.Canvas canvas = new System.Windows.Controls.Canvas
            {
                Width = 16,
                Height = 16
            };

            System.Windows.Shapes.Path body = new System.Windows.Shapes.Path
            {
                Data = Geometry.Parse("M1.5,5.8 L4.5,5.8 L8.5,2.5 L8.5,13.5 L4.5,10.2 L1.5,10.2 Z"),
                StrokeThickness = 1.5,
                StrokeStartLineCap = PenLineCap.Round,
                StrokeEndLineCap = PenLineCap.Round,
                StrokeLineJoin = PenLineJoin.Round
            };
            System.Windows.Shapes.Path waves = new System.Windows.Shapes.Path
            {
                StrokeThickness = 1.6,
                StrokeStartLineCap = PenLineCap.Round,
                StrokeEndLineCap = PenLineCap.Round
            };
            canvas.Children.Add(body);
            canvas.Children.Add(waves);

            System.Windows.Controls.Viewbox vb = new System.Windows.Controls.Viewbox
            {
                Width = size,
                Height = size,
                Stretch = Stretch.Uniform,
                Child = canvas
            };
            UpdateSpeakerView(vb, volume, muted, activeBrush, mutedBrush);
            return vb;
        }

        public static void UpdateSpeakerView(System.Windows.Controls.Viewbox vb, int volume, bool muted, System.Windows.Media.Brush activeBrush, System.Windows.Media.Brush mutedBrush)
        {
            if (vb == null) return;
            System.Windows.Controls.Canvas canvas = vb.Child as System.Windows.Controls.Canvas;
            if (canvas == null || canvas.Children.Count < 2) return;

            System.Windows.Shapes.Path body = canvas.Children[0] as System.Windows.Shapes.Path;
            System.Windows.Shapes.Path waves = canvas.Children[1] as System.Windows.Shapes.Path;
            int bucket = GetVolumeBucket(volume, muted);
            bool isSilent = (bucket <= 0);
            System.Windows.Media.Brush strokeBrush = isSilent ? mutedBrush : activeBrush;

            if (body != null)
            {
                body.Stroke = strokeBrush;
                body.Fill = isSilent ? System.Windows.Media.Brushes.Transparent : activeBrush;
            }
            if (waves != null)
            {
                waves.Stroke = strokeBrush;
                waves.Data = Geometry.Parse(GetSpeakerWavesGeometryPath(volume, muted));
            }
        }

        private static Bitmap DrawSpeakerBitmap(int size, System.Drawing.Color fg, bool withDarkCard)
        {
            return DrawDynamicSpeakerBitmap(size, fg, withDarkCard, 3);
        }

        private static Bitmap DrawDynamicSpeakerBitmap(int size, System.Drawing.Color fg, bool withDarkCard, int bucket)
        {
            Bitmap bmp = new Bitmap(size, size, System.Drawing.Imaging.PixelFormat.Format32bppArgb);
            using (Graphics g = Graphics.FromImage(bmp))
            {
                g.SmoothingMode = SmoothingMode.AntiAlias;
                g.InterpolationMode = InterpolationMode.HighQualityBicubic;
                g.PixelOffsetMode = PixelOffsetMode.HighQuality;
                g.CompositingQuality = CompositingQuality.HighQuality;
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
                        using (SolidBrush bg = new SolidBrush(System.Drawing.Color.FromArgb(255, 220, 38, 38)))
                        {
                            g.FillPath(bg, gp);
                        }
                    }
                }

                float s = size;
                float penWidth = Math.Max(1.4f, s * 0.085f);
                // Crisp contour (outline) speaker megaphone matching Windows native tray scale
                PointF[] body = new PointF[]
                {
                    new PointF(s * 0.09f, s * 0.36f),
                    new PointF(s * 0.25f, s * 0.36f),
                    new PointF(s * 0.48f, s * 0.17f),
                    new PointF(s * 0.48f, s * 0.83f),
                    new PointF(s * 0.25f, s * 0.64f),
                    new PointF(s * 0.09f, s * 0.64f)
                };

                using (System.Drawing.Pen pen = new System.Drawing.Pen(fg, penWidth))
                {
                    pen.StartCap = LineCap.Round;
                    pen.EndCap = LineCap.Round;
                    pen.LineJoin = LineJoin.Round;

                    if (bucket <= 0)
                    {
                        // Zero / Muted: hollow contour megaphone + X
                        g.DrawPolygon(pen, body);
                        g.DrawLine(pen, s * 0.62f, s * 0.34f, s * 0.90f, s * 0.66f);
                        g.DrawLine(pen, s * 0.90f, s * 0.34f, s * 0.62f, s * 0.66f);
                    }
                    else
                    {
                        // Audible (> 0% & unmuted): solid filled megaphone + 1..3 waves
                        using (System.Drawing.Brush fillBrush = new SolidBrush(fg))
                        {
                            g.FillPolygon(fillBrush, body);
                        }
                        g.DrawPolygon(pen, body);

                        float cx = s * 0.45f;
                        float cy = s * 0.50f;
                        float r1 = s * 0.165f;
                        g.DrawArc(pen, cx - r1, cy - r1, r1 * 2f, r1 * 2f, -45f, 90f);
                        if (bucket >= 2)
                        {
                            float r2 = s * 0.31f;
                            g.DrawArc(pen, cx - r2, cy - r2, r2 * 2f, r2 * 2f, -48f, 96f);
                        }
                        if (bucket >= 3)
                        {
                            float r3 = s * 0.455f;
                            g.DrawArc(pen, cx - r3, cy - r3, r3 * 2f, r3 * 2f, -51f, 102f);
                        }
                    }
                }
            }
            return bmp;
        }

        public static Icon CreateTrayIcon(bool lightTaskbar)
        {
            return (Icon)GetCachedVolumeTrayIcon(100, false).Clone();
        }

        public static Icon GetCachedVolumeTrayIcon(int volume, bool muted)
        {
            int bucket = GetVolumeBucket(volume, muted);
            bool light = IsLightTaskbar();
            string key = bucket + "_" + (light ? "L" : "D");

            lock (_trayCacheLock)
            {
                Icon cached;
                if (_trayCache.TryGetValue(key, out cached) && cached != null)
                {
                    return cached;
                }

                System.Drawing.Color fg = light
                    ? System.Drawing.Color.FromArgb(255, 24, 24, 27)
                    : System.Drawing.Color.FromArgb(255, 245, 245, 245);

                int[] sizes = new int[] { 16, 20, 24, 32, 40, 48, 64 };
                byte[][] pngs = new byte[sizes.Length][];
                for (int i = 0; i < sizes.Length; i++)
                {
                    using (Bitmap bmp = DrawDynamicSpeakerBitmap(sizes[i], fg, false, bucket))
                    using (MemoryStream ms = new MemoryStream())
                    {
                        bmp.Save(ms, ImageFormat.Png);
                        pngs[i] = ms.ToArray();
                    }
                }

                using (MemoryStream icoStream = new MemoryStream())
                using (BinaryWriter bw = new BinaryWriter(icoStream, System.Text.Encoding.UTF8, true))
                {
                    bw.Write((ushort)0);
                    bw.Write((ushort)1);
                    bw.Write((ushort)sizes.Length);
                    int offset = 6 + 16 * sizes.Length;
                    for (int i = 0; i < sizes.Length; i++)
                    {
                        byte dim = sizes[i] >= 256 ? (byte)0 : (byte)sizes[i];
                        bw.Write(dim);
                        bw.Write(dim);
                        bw.Write((byte)0);
                        bw.Write((byte)0);
                        bw.Write((ushort)1);
                        bw.Write((ushort)32);
                        bw.Write((uint)pngs[i].Length);
                        bw.Write((uint)offset);
                        offset += pngs[i].Length;
                    }
                    for (int i = 0; i < sizes.Length; i++) bw.Write(pngs[i]);
                    bw.Flush();
                    icoStream.Position = 0;
                    using (Icon tmp = new Icon(icoStream))
                    {
                        cached = (Icon)tmp.Clone();
                    }
                }
                _trayCache[key] = cached;
                return cached;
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
