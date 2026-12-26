using System;
using System.Threading;
using System.Windows;

namespace Sesle
{
    internal static class Program
    {
        private const string SingleInstanceMutexName = "Local\\Sesle_SingleInstance_v1";
        private const string ShowInstanceMessageName = "Sesle_ShowExistingInstance_v1";

        [STAThread]
        public static void Main(string[] args)
        {
            if (args != null && args.Length == 2 && args[0] == "--generate-icon")
            {
                IconFactory.SaveMultiSizeIco(args[1]);
                return;
            }

            if (args != null && args.Length >= 1 && args[0] == "--self-test")
            {
                RunSelfTest();
                return;
            }

            if (args != null && args.Length >= 2 && args[0] == "--screenshots")
            {
                ExportScreenshots(args[1]);
                return;
            }

            if (args != null && args.Length >= 1 && args[0] == "--probe")
            {
                AudioSnapshot snap = AudioEngine.GetSnapshot();
                Console.WriteLine("Sesle 0.2.6 | Master={0}% (Muted={1}) | Backend={2} (EQ={3}) | Devices={4} | Sessions={5}",
                    snap.MasterVolume, snap.MasterMuted, snap.EqualizerBackend, snap.EqualizerAvailable, snap.Devices.Count, snap.Sessions.Count);
                foreach (AudioDeviceItem d in snap.Devices)
                {
                    Console.WriteLine(" - Device: {0} (Default={1})", d.Name, d.IsDefault);
                }
                foreach (AudioSessionItem s in snap.Sessions)
                {
                    Console.WriteLine(" - Session: {0} [pid={1}] Vol={2}% Muted={3}", s.Name, s.ProcessId, s.Volume, s.Muted);
                }
                return;
            }

            if (args != null && args.Length >= 1 && args[0] == "--self-test")
            {
                RunSelfTest();
                return;
            }

            if (args != null && args.Length >= 2 && args[0] == "--screenshots")
            {
                ExportScreenshots(args[1]);
                return;
            }

            try
            {
                if (!NativeMethods.SetProcessDpiAwarenessContext(NativeMethods.DPI_AWARENESS_CONTEXT_PER_MONITOR_AWARE_V2))
                {
                    NativeMethods.SetProcessDPIAware();
                }
            }
            catch
            {
                try { NativeMethods.SetProcessDPIAware(); } catch { }
            }

            bool startMinimized = args != null && Array.Exists(args, a => string.Equals(a, "--minimized", StringComparison.OrdinalIgnoreCase));
            uint showMsg = NativeMethods.RegisterWindowMessage(ShowInstanceMessageName);
            bool createdNew;
            using (Mutex mutex = new Mutex(true, SingleInstanceMutexName, out createdNew))
            {
                if (!createdNew)
                {
                    if (startMinimized) return;
                    NativeMethods.PostMessage((IntPtr)NativeMethods.HWND_BROADCAST, showMsg, IntPtr.Zero, IntPtr.Zero);
                    return;
                }

                AppSettings settings = SettingsManager.Load();
                if (settings.StartWithWindows) ThreadPool.QueueUserWorkItem(delegate { SettingsManager.SetStartupEnabled(true, settings.StartInTray); });
                Strings.Current = settings.Language == "en" ? AppLanguage.English : AppLanguage.Turkish;

                Application app = new Application();
                app.ShutdownMode = ShutdownMode.OnExplicitShutdown;

                TrayFlyoutWindow flyout = new TrayFlyoutWindow(settings, showMsg, startMinimized);
                LocalPipe.Start(raw => LocalCommands.Answer(raw, delegate { flyout.Dispatcher.BeginInvoke(new Action(flyout.ShowFlyout)); }));
                if (!startMinimized)
                {
                    app.Dispatcher.BeginInvoke(System.Windows.Threading.DispatcherPriority.Loaded, new Action(delegate
                    {
                        flyout.ShowFlyout(true);
                    }));
                }

                app.Run();
            }
        }

        private static void RunSelfTest()
        {
            AppSettings s = SettingsManager.Load();
            Application app = new Application();
            TrayFlyoutWindow flyout = new TrayFlyoutWindow(s, 0, true);
            AppSettings winFlyoutSettings = SettingsManager.Clone(s);
            winFlyoutSettings.FlyoutStyle = "windows";
            TrayFlyoutWindow winFlyout = new TrayFlyoutWindow(winFlyoutSettings, 0, true);
            winFlyout.Close();
            string[] themes = { "system", "karanlik", "modern", "sage", "ocean", "forest", "sunset", "violet", "sand" };
            foreach (string th in themes)
            {
                AppSettings clone = SettingsManager.Clone(s);
                clone.ThemeMode = th;
                SesleAppWindow win = new SesleAppWindow(clone, SesleTab.Mixer, null, null);
                win.SelectTab(SesleTab.Mixer);
                win.SelectTab(SesleTab.Presets);
                win.SelectTab(SesleTab.AppRules);
                win.SelectTab(SesleTab.Equalizer);
                win.SelectTab(SesleTab.Hotkeys);
                win.SelectTab(SesleTab.General);
                win.SelectTab(SesleTab.About);
                win.Close();
            }
            Console.WriteLine("Self-test OK (TrayFlyout + 6 SesleAppWindow tabs + 9 Tarus themes verified) | FlyoutWidth=" + flyout.Width);
        }

        private static void SaveWindowContentPng(Window win, double width, double height, string outPath)
        {
            FrameworkElement el = win.Content as FrameworkElement;
            if (el == null) return;
            win.ShowInTaskbar = false;
            win.Left = -20000;
            win.Top = -20000;
            win.Show();
            el.Measure(new Size(width, height > 0 ? height : 1200));
            double h = height > 0 ? height : Math.Ceiling(el.DesiredSize.Height);
            el.Arrange(new Rect(0, 0, width, h));
            el.UpdateLayout();
            var rtb = new System.Windows.Media.Imaging.RenderTargetBitmap(
                Math.Max(1, (int)Math.Ceiling(width)),
                Math.Max(1, (int)h),
                96, 96, System.Windows.Media.PixelFormats.Pbgra32);
            rtb.Render(el);
            var enc = new System.Windows.Media.Imaging.PngBitmapEncoder();
            enc.Frames.Add(System.Windows.Media.Imaging.BitmapFrame.Create(rtb));
            System.IO.Directory.CreateDirectory(System.IO.Path.GetDirectoryName(outPath));
            using (var fs = System.IO.File.Create(outPath)) { enc.Save(fs); }
        }

        private static void ExportScreenshots(string outDir)
        {
            Application app = new Application();
            app.ShutdownMode = ShutdownMode.OnExplicitShutdown;

            ExportScreenshotsForLang(outDir, "tr", "");
            ExportScreenshotsForLang(outDir, "en", "-en");
            Console.WriteLine("Screenshots exported to " + outDir);
        }

        private static void LocalizeEqNamesForLang(AppSettings s, string lang)
        {
            if (s == null || s.EqProfiles == null || lang != "en") return;
            foreach (EqProfile p in s.EqProfiles)
            {
                if (p.Name == "Düz") p.Name = "Flat";
                else if (p.Name == "Derin Bas") p.Name = "Bass Boost";
                else if (p.Name == "Net Vokal") p.Name = "Vocal Clear";
                else if (p.Name == "Oyun") p.Name = "Game";
                else if (p.Name == "Özel") p.Name = "Custom";
            }
        }

        private static void ExportScreenshotsForLang(string outDir, string lang, string suffix)
        {
            Strings.Current = lang == "en" ? AppLanguage.English : AppLanguage.Turkish;

            AppSettings sTarus = SettingsManager.Load();
            sTarus.Language = lang;
            sTarus.FlyoutStyle = "tarus";
            if (string.IsNullOrEmpty(sTarus.ThemeMode) || sTarus.ThemeMode == "system") sTarus.ThemeMode = "karanlik";
            LocalizeEqNamesForLang(sTarus, lang);

            TrayFlyoutWindow fTarus = new TrayFlyoutWindow(sTarus, 0, true);
            SaveWindowContentPng(fTarus, fTarus.Width, 0, System.IO.Path.Combine(outDir, "sesle-flyout" + suffix + ".png"));
            fTarus.Close();

            AppSettings sWin = SettingsManager.Clone(sTarus);
            sWin.FlyoutStyle = "windows";
            TrayFlyoutWindow fWin = new TrayFlyoutWindow(sWin, 0, true);
            SaveWindowContentPng(fWin, fWin.Width, 0, System.IO.Path.Combine(outDir, "sesle-windows" + suffix + ".png"));
            fWin.Close();

            SesleAppWindow sw = new SesleAppWindow(sTarus, SesleTab.Equalizer, null, null);
            sw.SelectTab(SesleTab.Equalizer);
            SaveWindowContentPng(sw, sw.Width > 0 ? sw.Width : 780, sw.Height > 0 ? sw.Height : 580, System.IO.Path.Combine(outDir, "sesle-eq" + suffix + ".png"));
            sw.Close();
        }
    }
}
