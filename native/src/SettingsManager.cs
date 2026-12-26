using System;
using System.Collections.Generic;
using System.IO;
using System.Web.Script.Serialization;
using Microsoft.Win32;

namespace Sesle
{
    public class EqProfile
    {
        public string Id { get; set; }
        public string Name { get; set; }
        public int[] Bands { get; set; }
    }

    public class AudioPresetItem
    {
        public string Id { get; set; }
        public string Name { get; set; }
        public int MasterVolume { get; set; }
        public bool ApplyVolume { get; set; }
        public string EqProfileId { get; set; }
    }

    public class HotkeyBinding
    {
        public string Action { get; set; } // VolUp, VolDown, MuteToggle, CyclePresets, CycleDevices
        public uint VirtualKey { get; set; }
        public bool Ctrl { get; set; }
        public bool Alt { get; set; }
        public bool Shift { get; set; }
        public bool Enabled { get; set; }
        public int Step { get; set; }
    }

    public class AudioAppRuleItem
    {
        public string Id { get; set; }
        public bool Enabled { get; set; }
        public string ProcessName { get; set; }
        public bool ApplyEq { get; set; }
        public string EqProfileId { get; set; } // profile id or "rule_custom"
        public int[] CustomBands { get; set; }
        public bool ApplyVolume { get; set; }
        public int Volume { get; set; }

        public AudioAppRuleItem()
        {
            Id = Guid.NewGuid().ToString("N");
            Enabled = true;
            ProcessName = "spotify.exe";
            ApplyEq = true;
            EqProfileId = "bass";
            CustomBands = new int[10];
            ApplyVolume = false;
            Volume = 70;
        }
    }

    public class AppSettings
    {
        public string Language { get; set; }
        public string ThemeMode { get; set; }
        public string FlyoutStyle { get; set; }
        public string AccentColorHex { get; set; }
        public bool StartWithWindows { get; set; }
        public bool StartInTray { get; set; }
        public bool ShowTrayIcon { get; set; }
        public bool MinimizeToTrayOnClose { get; set; }
        public bool AutoHideFlyout { get; set; }
        public bool ShowBrieflyOnLevelChange { get; set; }
        public bool ShowLiveAudioMeter { get; set; }
        public bool ShowModeBadge { get; set; }
        public bool EnableHotkeys { get; set; }
        public bool EnableAppRules { get; set; }
        public bool EqualizerEnabled { get; set; }
        public int FlyoutOpacity { get; set; }
        public int TrayScrollStep { get; set; }
        public string TestAudioFilePath { get; set; }

        public bool ShowMasterInFlyout { get; set; }
        public bool ShowDevicesInFlyout { get; set; }
        public bool ShowAppsInFlyout { get; set; }
        public bool ShowEqInFlyout { get; set; }

        public string ActiveEqProfileId { get; set; }
        public string ActivePresetId { get; set; }
        public int EqPresetRevision { get; set; }
        public List<EqProfile> EqProfiles { get; set; }
        public List<AudioPresetItem> Presets { get; set; }
        public List<AudioAppRuleItem> AppRules { get; set; }
        public List<HotkeyBinding> Hotkeys { get; set; }

        public AppSettings()
        {
            Language = "tr";
            ThemeMode = "system";
            FlyoutStyle = "tarus";
            AccentColorHex = "";
            StartWithWindows = false;
            StartInTray = true;
            ShowTrayIcon = true;
            MinimizeToTrayOnClose = true;
            AutoHideFlyout = true;
            ShowBrieflyOnLevelChange = true;
            ShowLiveAudioMeter = true;
            ShowModeBadge = true;
            EnableHotkeys = true;
            EnableAppRules = true;
            EqualizerEnabled = true;
            FlyoutOpacity = 100;
            TrayScrollStep = 5;
            TestAudioFilePath = "";
            ShowMasterInFlyout = true;
            ShowDevicesInFlyout = true;
            ShowAppsInFlyout = true;
            ShowEqInFlyout = true;
            ActiveEqProfileId = "flat";
            ActivePresetId = "balanced";
            EqPresetRevision = 3;
        }
    }

    internal static class SettingsManager
    {
        private const string RunSubKey = @"Software\Microsoft\Windows\CurrentVersion\Run";
        private const string RunValueName = "Sesle";

        public static string GetConfigPath()
        {
            try
            {
                string exeDir = AppDomain.CurrentDomain.BaseDirectory;
                if (!string.IsNullOrEmpty(exeDir) && File.Exists(Path.Combine(exeDir, "portable.flag")))
                {
                    return Path.Combine(exeDir, "data", "settings.json");
                }
            }
            catch { }
            string appData = Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData);
            return Path.Combine(appData, "Sesle", "settings.json");
        }

        public static AppSettings CreateDefaults()
        {
            return new AppSettings
            {
                Language = "tr",
                ThemeMode = "system",
                FlyoutStyle = "tarus",
                AccentColorHex = "",
                StartWithWindows = false,
                StartInTray = true,
                ShowTrayIcon = true,
                MinimizeToTrayOnClose = true,
                AutoHideFlyout = true,
                ShowBrieflyOnLevelChange = true,
                ShowModeBadge = true,
                EnableHotkeys = true,
                EnableAppRules = true,
                EqualizerEnabled = true,
                FlyoutOpacity = 100,
                TrayScrollStep = 5,
                TestAudioFilePath = "",
                ShowMasterInFlyout = true,
                ShowDevicesInFlyout = true,
                ShowAppsInFlyout = true,
                ShowEqInFlyout = true,
                ActiveEqProfileId = "flat",
                ActivePresetId = "balanced",
                EqPresetRevision = 3,
                EqProfiles = CreateDefaultEqProfiles(),
                Presets = CreateDefaultPresets(),
                AppRules = new List<AudioAppRuleItem>(),
                Hotkeys = CreateDefaultHotkeys()
            };
        }

        public static int[] GetDefaultBandsForEqProfile(string id)
        {
            // 10-band centers: 31, 62, 125, 250, 500, 1k, 2k, 4k, 8k, 16k Hz
            switch (id)
            {
                case "bass":
                    // Deep tight sub-bass (+5/+6/+4), clean 250-500Hz pocket (-2/-2), crisp air (+1/+2/+2/+1)
                    return new[] { 5, 6, 4, -2, -2, 0, 1, 2, 2, 1 };
                case "vocal":
                    // Tamed rumble (-4/-3/-2), warm presence & forward vocals (+2/+4/+5/+4), smooth high
                    return new[] { -4, -3, -2, 0, 2, 4, 5, 4, 2, 0 };
                case "clarity":
                    // Gaming: controlled impact (+2/+1), anti-mud cut (-2/-3/-1), crisp footsteps & imaging (+1/+4/+5/+4/+3)
                    return new[] { 2, 1, -2, -3, -1, 1, 4, 5, 4, 3 };
                case "custom":
                case "flat":
                default:
                    return new[] { 0, 0, 0, 0, 0, 0, 0, 0, 0, 0 };
            }
        }

        public static List<EqProfile> CreateDefaultEqProfiles()
        {
            return new List<EqProfile>
            {
                new EqProfile { Id = "flat", Name = "Düz", Bands = GetDefaultBandsForEqProfile("flat") },
                new EqProfile { Id = "bass", Name = "Derin Bas", Bands = GetDefaultBandsForEqProfile("bass") },
                new EqProfile { Id = "vocal", Name = "Net Vokal", Bands = GetDefaultBandsForEqProfile("vocal") },
                new EqProfile { Id = "clarity", Name = "Oyun", Bands = GetDefaultBandsForEqProfile("clarity") },
                new EqProfile { Id = "custom", Name = "Özel", Bands = GetDefaultBandsForEqProfile("custom") }
            };
        }

        public static List<AudioPresetItem> CreateDefaultPresets()
        {
            return new List<AudioPresetItem>
            {
                new AudioPresetItem { Id = "balanced", Name = "Dengeli", MasterVolume = 60, ApplyVolume = true, EqProfileId = "flat" },
                new AudioPresetItem { Id = "music", Name = "Müzik", MasterVolume = 75, ApplyVolume = true, EqProfileId = "bass" },
                new AudioPresetItem { Id = "podcast", Name = "Konuşma", MasterVolume = 65, ApplyVolume = true, EqProfileId = "vocal" },
                new AudioPresetItem { Id = "night", Name = "Gece", MasterVolume = 30, ApplyVolume = true, EqProfileId = "flat" }
            };
        }

        public static List<HotkeyBinding> CreateDefaultHotkeys()
        {
            return new List<HotkeyBinding>
            {
                new HotkeyBinding { Action = "VolUp", VirtualKey = 0x26, Ctrl = true, Alt = true, Shift = false, Enabled = true, Step = 5 },
                new HotkeyBinding { Action = "VolDown", VirtualKey = 0x28, Ctrl = true, Alt = true, Shift = false, Enabled = true, Step = 5 },
                new HotkeyBinding { Action = "MuteToggle", VirtualKey = 0x50, Ctrl = true, Alt = true, Shift = false, Enabled = true, Step = 5 },
                new HotkeyBinding { Action = "CyclePresets", VirtualKey = 0x45, Ctrl = true, Alt = true, Shift = false, Enabled = true, Step = 5 },
                new HotkeyBinding { Action = "CycleDevices", VirtualKey = 0x43, Ctrl = true, Alt = true, Shift = false, Enabled = true, Step = 5 }
            };
        }

        public static AppSettings Load()
        {
            AppSettings def = CreateDefaults();
            try
            {
                string path = GetConfigPath();
                if (File.Exists(path))
                {
                    string raw = File.ReadAllText(path);
                    JavaScriptSerializer ser = new JavaScriptSerializer();
                    AppSettings loaded = ser.Deserialize<AppSettings>(raw);
                    if (loaded != null)
                    {
                        if (string.IsNullOrEmpty(loaded.Language)) loaded.Language = def.Language;
                        if (string.IsNullOrEmpty(loaded.ThemeMode)) loaded.ThemeMode = def.ThemeMode;
                        if (loaded.FlyoutStyle != "windows") loaded.FlyoutStyle = "tarus";
                        if (!raw.Contains("\"ShowTrayIcon\"")) loaded.ShowTrayIcon = true;
                        if (!raw.Contains("\"AutoHideFlyout\"")) loaded.AutoHideFlyout = true;
                        if (!raw.Contains("\"ShowBrieflyOnLevelChange\"")) loaded.ShowBrieflyOnLevelChange = true;
                        if (!raw.Contains("\"ShowLiveAudioMeter\"")) loaded.ShowLiveAudioMeter = true;
                        if (!raw.Contains("\"ShowModeBadge\"")) loaded.ShowModeBadge = true;
                        if (!raw.Contains("\"EnableHotkeys\"")) loaded.EnableHotkeys = true;
                        if (!raw.Contains("\"EnableAppRules\"")) loaded.EnableAppRules = true;
                        if (!raw.Contains("\"EqualizerEnabled\"")) loaded.EqualizerEnabled = true;
                        if (loaded.AppRules == null) loaded.AppRules = new List<AudioAppRuleItem>();
                        foreach (AudioAppRuleItem r in loaded.AppRules)
                        {
                            if (r.CustomBands == null || r.CustomBands.Length != 10) r.CustomBands = new int[10];
                        }
                        if (loaded.FlyoutOpacity < 45 || loaded.FlyoutOpacity > 100) loaded.FlyoutOpacity = def.FlyoutOpacity;
                        if (loaded.TrayScrollStep < 1 || loaded.TrayScrollStep > 25) loaded.TrayScrollStep = def.TrayScrollStep;
                        if (loaded.EqProfiles == null || loaded.EqProfiles.Count == 0) loaded.EqProfiles = def.EqProfiles;
                        if (loaded.EqProfiles.Find(x => x.Id == "custom") == null)
                        {
                            loaded.EqProfiles.Add(new EqProfile { Id = "custom", Name = "Özel", Bands = GetDefaultBandsForEqProfile("custom") });
                        }
                        if (!raw.Contains("\"EqPresetRevision\"") || loaded.EqPresetRevision < 3)
                        {
                            if (!raw.Contains("\"EqPresetRevision\"") || loaded.EqPresetRevision < 2)
                            {
                                string[] builtInIds = new string[] { "flat", "bass", "vocal", "clarity" };
                                foreach (string bid in builtInIds)
                                {
                                    EqProfile ep = loaded.EqProfiles.Find(x => x.Id == bid);
                                    if (ep != null) ep.Bands = GetDefaultBandsForEqProfile(bid);
                                }
                            }
                            loaded.ShowBrieflyOnLevelChange = true;
                            loaded.EqPresetRevision = 3;
                            Save(loaded);
                        }
                        if (string.IsNullOrEmpty(loaded.ActiveEqProfileId)) loaded.ActiveEqProfileId = def.ActiveEqProfileId;
                        if (loaded.Presets == null || loaded.Presets.Count == 0) loaded.Presets = CreateDefaultPresets();
                        if (loaded.Hotkeys == null || loaded.Hotkeys.Count == 0) loaded.Hotkeys = CreateDefaultHotkeys();
                        if (loaded.Hotkeys.Find(x => x.Action == "CycleDevices") == null && !raw.Contains("\"CycleDevices\""))
                        {
                            loaded.Hotkeys.Add(new HotkeyBinding { Action = "CycleDevices", VirtualKey = 0x43, Ctrl = true, Alt = true, Shift = false, Enabled = true, Step = 5 });
                            Save(loaded);
                        }
                        if (string.IsNullOrEmpty(loaded.ActivePresetId)) loaded.ActivePresetId = def.ActivePresetId;
                        return loaded;
                    }
                }
            }
            catch { }
            return def;
        }

        public static void Save(AppSettings s)
        {
            try
            {
                string path = GetConfigPath();
                string dir = Path.GetDirectoryName(path);
                if (!Directory.Exists(dir)) Directory.CreateDirectory(dir);
                JavaScriptSerializer ser = new JavaScriptSerializer();
                File.WriteAllText(path, ser.Serialize(s));
            }
            catch { }
        }

        public static AppSettings Clone(AppSettings s)
        {
            JavaScriptSerializer ser = new JavaScriptSerializer();
            return ser.Deserialize<AppSettings>(ser.Serialize(s));
        }

        public static void SetStartupEnabled(bool enabled, bool startMinimized)
        {
            try
            {
                using (RegistryKey key = Registry.CurrentUser.CreateSubKey(RunSubKey))
                {
                    if (key == null) return;
                    if (enabled)
                    {
                        string exe = null;
                        try { exe = System.Diagnostics.Process.GetCurrentProcess().MainModule.FileName; } catch { }
                        if (string.IsNullOrEmpty(exe)) exe = System.Reflection.Assembly.GetExecutingAssembly().Location;
                        string arg = startMinimized ? " --minimized" : "";
                        if (StartupTask.Enable(exe, arg.Trim()))
                        {
                            key.DeleteValue(RunValueName, false);
                            return;
                        }
                        key.SetValue(RunValueName, "\"" + exe + "\"" + arg);
                        EnsureStartupApproved(RunValueName);
                    }
                    else
                    {
                        StartupTask.Disable();
                        key.DeleteValue(RunValueName, false);
                    }
                }
            }
            catch { }
        }

        private static void EnsureStartupApproved(string valueName)
        {
            try
            {
                using (RegistryKey approved = Registry.CurrentUser.OpenSubKey(@"Software\Microsoft\Windows\CurrentVersion\Explorer\StartupApproved\Run", true))
                {
                    if (approved == null) return;
                    byte[] existing = approved.GetValue(valueName) as byte[];
                    if (existing != null && existing.Length > 0 && existing[0] != 0x02)
                    {
                        approved.SetValue(valueName, new byte[] { 2, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0 }, RegistryValueKind.Binary);
                    }
                }
            }
            catch { }
        }
    }
}
