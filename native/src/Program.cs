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

            if (args != null && args.Length >= 1 && args[0] == "--probe")
            {
                AudioSnapshot snap = AudioEngine.GetSnapshot();
                Console.WriteLine("Sesle 0.2.0 | Master={0}% (Muted={1}) | Backend={2} (EQ={3}) | Devices={4} | Sessions={5}",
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

            uint showMsg = NativeMethods.RegisterWindowMessage(ShowInstanceMessageName);
            bool createdNew;
            using (Mutex mutex = new Mutex(true, SingleInstanceMutexName, out createdNew))
            {
                if (!createdNew)
                {
                    NativeMethods.PostMessage((IntPtr)NativeMethods.HWND_BROADCAST, showMsg, IntPtr.Zero, IntPtr.Zero);
                    return;
                }

                bool startMinimized = false;
                if (args != null)
                {
                    foreach (string a in args)
                    {
                        if (string.Equals(a, "--minimized", StringComparison.OrdinalIgnoreCase))
                        {
                            startMinimized = true;
                        }
                    }
                }

                AppSettings settings = SettingsManager.Load();
                Strings.Current = settings.Language == "en" ? AppLanguage.English : AppLanguage.Turkish;

                Application app = new Application();
                app.ShutdownMode = ShutdownMode.OnExplicitShutdown;

                TrayFlyoutWindow flyout = new TrayFlyoutWindow(settings, showMsg, startMinimized);
                if (!startMinimized)
                {
                    app.Dispatcher.BeginInvoke(System.Windows.Threading.DispatcherPriority.Loaded, new Action(delegate
                    {
                        flyout.ShowFlyout();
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
    }
}
