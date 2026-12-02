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

    public class AppSettings
    {
        public string Language { get; set; }
        public string ThemeMode { get; set; }
        public string AccentColorHex { get; set; }
        public bool StartWithWindows { get; set; }
        public bool StartInTray { get; set; }
        public bool MinimizeToTrayOnClose { get; set; }

        public bool ShowMasterInFlyout { get; set; }
        public bool ShowDevicesInFlyout { get; set; }
        public bool ShowAppsInFlyout { get; set; }
        public bool ShowEqInFlyout { get; set; }

        public string ActiveEqProfileId { get; set; }
        public List<EqProfile> EqProfiles { get; set; }
    }

    internal static class SettingsManager
    {
        private const string RunSubKey = @"Software\Microsoft\Windows\CurrentVersion\Run";
        private const string RunValueName = "Sesle";

        public static string GetConfigPath()
        {
            string appData = Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData);
            return Path.Combine(appData, "Sesle", "settings.json");
        }

        public static AppSettings CreateDefaults()
        {
            return new AppSettings
            {
                Language = "tr",
                ThemeMode = "system",
                AccentColorHex = "",
                StartWithWindows = false,
                StartInTray = true,
                MinimizeToTrayOnClose = true,
                ShowMasterInFlyout = true,
                ShowDevicesInFlyout = true,
                ShowAppsInFlyout = true,
                ShowEqInFlyout = true,
                ActiveEqProfileId = "flat",
                EqProfiles = new List<EqProfile>
                {
                    new EqProfile { Id = "flat", Name = "Düz", Bands = new[] { 0, 0, 0, 0, 0, 0, 0, 0, 0, 0 } },
                    new EqProfile { Id = "bass", Name = "Derin Bas", Bands = new[] { 6, 5, 3, 1, 0, 0, 1, 2, 2, 1 } },
                    new EqProfile { Id = "vocal", Name = "Net Vokal", Bands = new[] { -2, -1, 0, 2, 4, 4, 3, 1, 0, -1 } },
                    new EqProfile { Id = "clarity", Name = "Oyun", Bands = new[] { 2, 1, -1, -1, 1, 3, 4, 4, 3, 2 } }
                }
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
                        if (loaded.EqProfiles == null || loaded.EqProfiles.Count == 0) loaded.EqProfiles = def.EqProfiles;
                        if (string.IsNullOrEmpty(loaded.ActiveEqProfileId)) loaded.ActiveEqProfileId = def.ActiveEqProfileId;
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
                using (RegistryKey key = Registry.CurrentUser.OpenSubKey(RunSubKey, true))
                {
                    if (key == null) return;
                    if (enabled)
                    {
                        string exe = System.Reflection.Assembly.GetExecutingAssembly().Location;
                        string arg = startMinimized ? " --minimized" : "";
                        key.SetValue(RunValueName, "\"" + exe + "\"" + arg);
                    }
                    else
                    {
                        key.DeleteValue(RunValueName, false);
                    }
                }
            }
            catch { }
        }
    }
}
