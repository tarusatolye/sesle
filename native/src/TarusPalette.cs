using System;
using System.Collections.Generic;
using System.Windows.Media;
using Microsoft.Win32;

namespace Sesle
{
    internal class ThemeDescriptor
    {
        public string Id { get; set; }
        public string NameKey { get; set; }
        public bool IsLight { get; set; }
        public Color BgPreview { get; set; }
        public Color CardPreview { get; set; }
        public Color AccentPreview { get; set; }
    }

    /// <summary>
    /// Full Tarus Ecosystem Theme Engine from ozluk/tarus-kabuk (tarus.css):
    /// System (Windows Taskbar Color) + Karanlik, Modern, Adacayi (Sage), Okyanus (Ocean),
    /// Orman (Forest), Gunbatimi (Sunset), Menekse (Violet), Kum (Sand).
    /// </summary>
    internal class TarusPalette
    {
        public string ThemeId { get; private set; }
        public bool IsLight { get; private set; }

        public static readonly FontFamily UiFont = new FontFamily("Inter, Segoe UI Variable Text, Segoe UI, Arial");
        public static readonly FontFamily MonoFont = new FontFamily("Cascadia Mono, JetBrains Mono, Consolas, Courier New");

        // Core Surfaces
        public Color WindowBg { get; private set; }
        public Color HeaderBg { get; private set; }
        public Color SidebarBg { get; private set; }
        public Color ContentBg { get; private set; }
        public Color CardBg { get; private set; }
        public Color InputBg { get; private set; }
        public Color ControlBg { get; private set; }
        public Color ControlHoverBg { get; private set; }
        public Color NavSelectedBg { get; private set; }
        public Color NavHoverBg { get; private set; }

        // Borders & Dividers
        public Color WindowBorder { get; private set; }
        public Color CardBorder { get; private set; }
        public Color Divider { get; private set; }
        public Color ControlBorder { get; private set; }

        // Text Hierarchy
        public Color TextWhite { get; private set; }
        public Color TextPrimary { get; private set; }
        public Color TextSecondary { get; private set; }
        public Color TextMuted { get; private set; }
        public Color TextSubtle { get; private set; }

        // Brand Accent
        public Color Accent { get; private set; }
        public Color AccentHover { get; private set; }
        public Color AccentBorder { get; private set; }
        public Color LinkBlue { get; private set; }
        public Color SuccessGreen { get; private set; }
        public Color TrackUnfilled { get; private set; }
        public Color ThumbFill { get; private set; }
        public Color ThumbStroke { get; private set; }

        public static List<ThemeDescriptor> GetAllThemes()
        {
            TarusPalette sysPal = Create("system", "");
            return new List<ThemeDescriptor>
            {
                new ThemeDescriptor { Id = "system",   NameKey = "ThemeSystem",   IsLight = sysPal.IsLight, BgPreview = sysPal.WindowBg, CardPreview = sysPal.CardBg, AccentPreview = sysPal.Accent },
                new ThemeDescriptor { Id = "karanlik", NameKey = "ThemeDark",     IsLight = false, BgPreview = Color.FromRgb(5, 5, 5),      CardPreview = Color.FromRgb(17, 17, 17),   AccentPreview = Color.FromRgb(37, 99, 235) },
                new ThemeDescriptor { Id = "modern",   NameKey = "ThemeModern",   IsLight = true,  BgPreview = Color.FromRgb(241, 245, 249),CardPreview = Color.FromRgb(255, 255, 255),AccentPreview = Color.FromRgb(37, 99, 235) },
                new ThemeDescriptor { Id = "sage",     NameKey = "ThemeSage",     IsLight = true,  BgPreview = Color.FromRgb(243, 247, 244),CardPreview = Color.FromRgb(251, 253, 251),AccentPreview = Color.FromRgb(40, 123, 82) },
                new ThemeDescriptor { Id = "ocean",    NameKey = "ThemeOcean",    IsLight = false, BgPreview = Color.FromRgb(15, 23, 42),   CardPreview = Color.FromRgb(30, 41, 59),   AccentPreview = Color.FromRgb(59, 130, 246) },
                new ThemeDescriptor { Id = "forest",   NameKey = "ThemeForest",   IsLight = false, BgPreview = Color.FromRgb(11, 19, 16),   CardPreview = Color.FromRgb(22, 36, 30),   AccentPreview = Color.FromRgb(5, 150, 105) },
                new ThemeDescriptor { Id = "sunset",   NameKey = "ThemeSunset",   IsLight = false, BgPreview = Color.FromRgb(22, 16, 13),   CardPreview = Color.FromRgb(38, 29, 24),   AccentPreview = Color.FromRgb(234, 88, 12) },
                new ThemeDescriptor { Id = "violet",   NameKey = "ThemeViolet",   IsLight = false, BgPreview = Color.FromRgb(15, 5, 24),    CardPreview = Color.FromRgb(42, 18, 72),   AccentPreview = Color.FromRgb(217, 70, 239) },
                new ThemeDescriptor { Id = "sand",     NameKey = "ThemeSand",     IsLight = true,  BgPreview = Color.FromRgb(244, 236, 224),CardPreview = Color.FromRgb(253, 248, 240),AccentPreview = Color.FromRgb(180, 83, 9) }
            };
        }

        public static string GetDefaultAccentForTheme(string themeMode)
        {
            string id = NormalizeThemeId(themeMode);
            switch (id)
            {
                case "system": return ToHex(ReadWindowsAccentColor(Color.FromRgb(47, 111, 235)));
                case "sage": return "#287B52";
                case "ocean": return "#3B82F6";
                case "forest": return "#059669";
                case "sunset": return "#EA580C";
                case "violet": return "#D946EF";
                case "sand": return "#B45309";
                case "modern": return "#2563EB";
                default: return "#2563EB";
            }
        }

        public static string NormalizeThemeId(string themeMode)
        {
            if (string.IsNullOrEmpty(themeMode)) return "system";
            string m = themeMode.Trim().ToLowerInvariant();
            if (m == "dark") return "karanlik";
            if (m == "light") return "modern";
            return m;
        }

        public static bool IsWindowsTaskbarLight()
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

        public static bool IsWindowsTaskbarColorized()
        {
            try
            {
                using (RegistryKey key = Registry.CurrentUser.OpenSubKey(
                    @"Software\Microsoft\Windows\CurrentVersion\Themes\Personalize", false))
                {
                    if (key != null)
                    {
                        object val = key.GetValue("ColorPrevalence");
                        if (val != null) return Convert.ToInt32(val) == 1;
                    }
                }
            }
            catch { }
            return false;
        }

        public static Color ReadWindowsAccentColor(Color fallback)
        {
            // Try DWM AccentColor (ABGR) first, then Explorer AccentColorMenu (ABGR), then DWM ColorizationColor (ARGB)
            try
            {
                using (RegistryKey key = Registry.CurrentUser.OpenSubKey(@"Software\Microsoft\Windows\DWM", false))
                {
                    if (key != null)
                    {
                        object ac = key.GetValue("AccentColor");
                        if (ac != null)
                        {
                            uint abgr = unchecked((uint)Convert.ToInt32(ac));
                            byte r = (byte)(abgr & 0xFF);
                            byte g = (byte)((abgr >> 8) & 0xFF);
                            byte b = (byte)((abgr >> 16) & 0xFF);
                            return Color.FromRgb(r, g, b);
                        }
                        object cc = key.GetValue("ColorizationColor");
                        if (cc != null)
                        {
                            uint argb = unchecked((uint)Convert.ToInt32(cc));
                            byte r = (byte)((argb >> 16) & 0xFF);
                            byte g = (byte)((argb >> 8) & 0xFF);
                            byte b = (byte)(argb & 0xFF);
                            return Color.FromRgb(r, g, b);
                        }
                    }
                }
            }
            catch { }
            return fallback;
        }

        public static bool IsWindowsAppsLight()
        {
            try
            {
                using (RegistryKey key = Registry.CurrentUser.OpenSubKey(
                    @"Software\Microsoft\Windows\CurrentVersion\Themes\Personalize", false))
                {
                    if (key != null)
                    {
                        object val = key.GetValue("AppsUseLightTheme");
                        if (val != null) return Convert.ToInt32(val) == 1;
                    }
                }
            }
            catch { }
            return false;
        }

        /// <summary>Windows-native flyout palette: follows Windows app light/dark mode and system accent.</summary>
        public static TarusPalette CreateWindows(string accentOverrideHex)
        {
            TarusPalette p = new TarusPalette();
            p.ThemeId = "windows";
            bool light = IsWindowsAppsLight();
            Color acc = ReadWindowsAccentColor(Rgb(0, 120, 212));
            if (light)
            {
                BuildFromTokens(p, true,
                    Rgb(243, 243, 243), Rgb(243, 243, 243), Rgb(255, 255, 255),
                    Rgb(204, 204, 204), Rgb(26, 26, 26), Rgb(64, 64, 64), Rgb(96, 96, 96),
                    acc, acc, Rgb(16, 124, 16), accentOverrideHex);
                p.TrackUnfilled = Rgb(140, 140, 140);
            }
            else
            {
                BuildFromTokens(p, false,
                    Rgb(32, 32, 32), Rgb(32, 32, 32), Rgb(45, 45, 45),
                    Rgb(66, 66, 66), Rgb(255, 255, 255), Rgb(224, 224, 224), Rgb(157, 157, 157),
                    acc, acc, Rgb(108, 203, 95), accentOverrideHex);
                p.TrackUnfilled = Rgb(118, 118, 118);
            }
            return p;
        }

        public static TarusPalette Create(string themeMode, string accentOverrideHex)
        {
            string id = NormalizeThemeId(themeMode);
            TarusPalette p = new TarusPalette();
            p.ThemeId = id;

            switch (id)
            {
                case "system":
                    BuildTaskbarSystemPalette(p, accentOverrideHex);
                    return p;
                case "modern":
                    BuildFromTokens(p, true,
                        Rgb(241, 245, 249), Rgb(226, 232, 240), Rgb(255, 255, 255),
                        Rgb(215, 223, 233), Rgb(15, 23, 42), Rgb(71, 85, 105), Rgb(100, 116, 139),
                        Rgb(37, 99, 235), Rgb(37, 99, 235), Rgb(16, 185, 129), accentOverrideHex);
                    return p;
                case "sage":
                    BuildFromTokens(p, true,
                        Rgb(243, 247, 244), Rgb(229, 238, 232), Rgb(251, 253, 251),
                        Rgb(215, 227, 219), Rgb(23, 35, 27), Rgb(77, 99, 85), Rgb(104, 125, 110),
                        Rgb(40, 123, 82), Rgb(36, 110, 74), Rgb(21, 128, 61), accentOverrideHex);
                    return p;
                case "ocean":
                    BuildFromTokens(p, false,
                        Rgb(15, 23, 42), Rgb(8, 12, 22), Rgb(30, 41, 59),
                        Rgb(51, 65, 85), Rgb(241, 245, 249), Rgb(197, 210, 224), Rgb(148, 163, 184),
                        Rgb(59, 130, 246), Rgb(96, 165, 250), Rgb(16, 185, 129), accentOverrideHex);
                    return p;
                case "forest":
                    BuildFromTokens(p, false,
                        Rgb(11, 19, 16), Rgb(15, 26, 22), Rgb(22, 36, 30),
                        Rgb(42, 62, 53), Rgb(233, 239, 236), Rgb(176, 194, 184), Rgb(133, 154, 143),
                        Rgb(5, 150, 105), Rgb(52, 211, 153), Rgb(52, 211, 153), accentOverrideHex);
                    return p;
                case "sunset":
                    BuildFromTokens(p, false,
                        Rgb(22, 16, 13), Rgb(30, 22, 19), Rgb(38, 29, 24),
                        Rgb(68, 55, 48), Rgb(243, 235, 229), Rgb(198, 180, 169), Rgb(154, 136, 125),
                        Rgb(234, 88, 12), Rgb(251, 146, 60), Rgb(52, 211, 153), accentOverrideHex);
                    return p;
                case "violet":
                    BuildFromTokens(p, false,
                        Rgb(15, 5, 24), Rgb(26, 10, 46), Rgb(42, 18, 72),
                        Rgb(94, 52, 132), Rgb(253, 244, 255), Rgb(233, 213, 255), Rgb(192, 132, 252),
                        Rgb(217, 70, 239), Rgb(232, 121, 249), Rgb(52, 211, 153), accentOverrideHex);
                    return p;
                case "sand":
                    BuildFromTokens(p, true,
                        Rgb(244, 236, 224), Rgb(231, 219, 201), Rgb(253, 248, 240),
                        Rgb(212, 196, 174), Rgb(43, 34, 26), Rgb(111, 92, 70), Rgb(151, 131, 106),
                        Rgb(180, 83, 9), Rgb(180, 83, 9), Rgb(4, 120, 87), accentOverrideHex);
                    return p;
                case "karanlik":
                default:
                    BuildFromTokens(p, false,
                        Rgb(10, 10, 12), Rgb(16, 16, 19), Rgb(24, 25, 29),
                        Rgb(46, 48, 56), Rgb(243, 244, 246), Rgb(184, 188, 196), Rgb(138, 138, 154),
                        Rgb(37, 99, 235), Rgb(96, 165, 250), Rgb(16, 185, 129), accentOverrideHex);
                    return p;
            }
        }

        /// <summary>
        /// Derives the System theme directly from the Windows Taskbar color & theme
        /// (SystemUsesLightTheme + ColorPrevalence + DWM Accent/Colorization color).
        /// </summary>
        private static void BuildTaskbarSystemPalette(TarusPalette p, string accentOverrideHex)
        {
            bool taskbarLight = IsWindowsTaskbarLight();
            bool colorized = IsWindowsTaskbarColorized();
            Color winAccent = ReadWindowsAccentColor(Rgb(47, 111, 235));

            if (colorized)
            {
                // Windows Taskbar shows user's chosen Windows accent color (typically darkened for taskbar legibility)
                Color taskbarBg = Blend(winAccent, taskbarLight ? Rgb(245, 247, 250) : Rgb(18, 20, 24), taskbarLight ? 0.65 : 0.48);
                bool effectiveLight = RelativeLuminance(taskbarBg) > 0.48;
                Color surface = effectiveLight ? Shift(taskbarBg, -12) : Shift(taskbarBg, -8);
                Color card = effectiveLight ? Shift(taskbarBg, 10) : Shift(taskbarBg, 14);
                Color border = effectiveLight ? Shift(taskbarBg, -34) : Shift(taskbarBg, 38);

                if (effectiveLight)
                {
                    BuildFromTokens(p, true, taskbarBg, surface, card, border,
                        Rgb(15, 23, 42), Rgb(51, 65, 85), Rgb(86, 102, 124),
                        winAccent, winAccent, Rgb(16, 185, 129), accentOverrideHex);
                }
                else
                {
                    Color link = Shift(winAccent, 50);
                    BuildFromTokens(p, false, taskbarBg, surface, card, border,
                        Rgb(248, 250, 252), Rgb(208, 216, 228), Rgb(156, 168, 186),
                        winAccent, link, Rgb(52, 211, 153), accentOverrideHex);
                }
            }
            else if (taskbarLight)
            {
                // Windows 11 Light Taskbar (#edf2f7 / #f3f6fa)
                BuildFromTokens(p, true,
                    Rgb(239, 244, 249), Rgb(228, 235, 243), Rgb(255, 255, 255),
                    Rgb(203, 213, 225), Rgb(15, 23, 42), Rgb(63, 76, 96), Rgb(93, 110, 133),
                    winAccent, winAccent, Rgb(16, 185, 129), accentOverrideHex);
            }
            else
            {
                // Windows 11 Dark Taskbar (#1c1f24 / #202329)
                BuildFromTokens(p, false,
                    Rgb(28, 31, 36), Rgb(24, 26, 30), Rgb(35, 39, 46),
                    Rgb(56, 62, 74), Rgb(245, 247, 250), Rgb(196, 202, 214), Rgb(142, 149, 165),
                    winAccent, Shift(winAccent, 42), Rgb(52, 211, 153), accentOverrideHex);
            }
        }

        private static void BuildFromTokens(
            TarusPalette p,
            bool isLight,
            Color bg,
            Color surface,
            Color card,
            Color border,
            Color text,
            Color muted2,
            Color muted,
            Color defaultAccent,
            Color linkBlue,
            Color success,
            string accentOverrideHex)
        {
            p.IsLight = isLight;
            Color accent = string.IsNullOrEmpty(accentOverrideHex)
                ? defaultAccent
                : ParseColor(accentOverrideHex, defaultAccent);

            p.Accent = accent;
            p.AccentHover = Shift(accent, isLight ? -16 : 16);
            p.AccentBorder = Shift(accent, 14);
            p.LinkBlue = string.IsNullOrEmpty(accentOverrideHex) ? linkBlue : (isLight ? accent : Shift(accent, 38));
            p.SuccessGreen = success;

            p.WindowBg = isLight ? bg : surface;
            p.HeaderBg = isLight ? surface : bg;
            p.SidebarBg = surface;
            p.ContentBg = bg;
            p.CardBg = card;
            p.InputBg = isLight ? Rgb(255, 255, 255) : Shift(bg, -4);
            p.ControlBg = isLight ? Blend(surface, border, 0.35) : Shift(card, 14);
            p.ControlHoverBg = isLight ? Blend(surface, border, 0.65) : Shift(card, 24);
            p.NavSelectedBg = isLight ? Blend(surface, border, 0.55) : Shift(card, 20);
            p.NavHoverBg = isLight ? Blend(surface, border, 0.25) : Shift(surface, 10);

            p.WindowBorder = border;
            p.CardBorder = border;
            p.Divider = isLight ? Blend(surface, border, 0.70) : Shift(border, -6);
            p.ControlBorder = isLight ? Shift(border, -10) : Shift(border, 10);

            p.TextWhite = text;
            p.TextPrimary = isLight ? text : Blend(text, muted2, 0.15);
            p.TextSecondary = muted2;
            p.TextMuted = muted;
            p.TextSubtle = isLight ? Shift(muted, 24) : Shift(muted, -24);

            p.TrackUnfilled = isLight ? border : Shift(card, 24);
            p.ThumbFill = isLight ? Rgb(255, 255, 255) : Rgb(242, 245, 250);
            p.ThumbStroke = isLight ? muted : bg;
        }

        private static Color Rgb(byte r, byte g, byte b) { return Color.FromRgb(r, g, b); }

        private static Color Shift(Color c, int delta)
        {
            return Color.FromRgb(
                (byte)Math.Max(0, Math.Min(255, c.R + delta)),
                (byte)Math.Max(0, Math.Min(255, c.G + delta)),
                (byte)Math.Max(0, Math.Min(255, c.B + delta)));
        }

        private static Color Blend(Color a, Color b, double weightB)
        {
            double wa = 1.0 - weightB;
            return Color.FromRgb(
                (byte)Math.Max(0, Math.Min(255, (int)Math.Round(a.R * wa + b.R * weightB))),
                (byte)Math.Max(0, Math.Min(255, (int)Math.Round(a.G * wa + b.G * weightB))),
                (byte)Math.Max(0, Math.Min(255, (int)Math.Round(a.B * wa + b.B * weightB))));
        }

        private static double RelativeLuminance(Color c)
        {
            return (0.299 * c.R + 0.587 * c.G + 0.114 * c.B) / 255.0;
        }

        public static string ToHex(Color c)
        {
            return string.Format("#{0:X2}{1:X2}{2:X2}", c.R, c.G, c.B);
        }

        public static string ToHexAlpha(Color c, byte alpha)
        {
            return string.Format("#{0:X2}{1:X2}{2:X2}{3:X2}", alpha, c.R, c.G, c.B);
        }

        private static Color ParseColor(string hex, Color fallback)
        {
            try
            {
                if (!string.IsNullOrEmpty(hex))
                {
                    object obj = ColorConverter.ConvertFromString(hex);
                    if (obj is Color) return (Color)obj;
                }
            }
            catch { }
            return fallback;
        }
    }
}

