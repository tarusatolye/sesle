using System.Collections.Generic;

namespace Sesle
{
    internal enum AppLanguage
    {
        Turkish,
        English
    }

    internal static class Strings
    {
        public static AppLanguage Current = AppLanguage.Turkish;

        private static readonly Dictionary<string, string> Tr = new Dictionary<string, string>
        {
            { "AppTitle", "Sesle" },
            { "Settings", "Ayarlar" },
            { "FilterTooltip", "Gösterilecek alanları seç" },
            { "FilterTitle", "Görünüm Filtresi" },
            { "RefreshTooltip", "Ses cihazlarını ve oturumları yenile" },
            { "OpenWindow", "Sesle Penceresini Aç" },
            { "OpenSettings", "Ayarlar & Ekolayzır" },
            { "WindowsSound", "Windows Ses Ayarları" },
            { "MuteMaster", "Ana Sesi Kapat" },
            { "UnmuteMaster", "Ana Sesi Aç" },
            { "Exit", "Çıkış" },
            { "MasterVolume", "Ana Ses" },
            { "OutputDevices", "Çıkış Cihazı" },
            { "AppMixer", "Uygulama Sesleri" },
            { "EqModes", "Ekolayzır Modları" },
            { "Muted", "Sessiz" },
            { "NoSessions", "Aktif ses oturumu yok" },
            { "SystemSounds", "Sistem Sesleri" },
            { "TabMixer", "Ses Mikseri" },
            { "TabEq", "10-Bant EQ" },
            { "TabGeneral", "Genel & Görünüm" },
            { "TabAbout", "Hakkında" },
            { "ResetEq", "Sıfırla" },
            { "EqApoActive", "Equalizer APO bağlı — değişiklikler sistem genelinde uygulanıyor." },
            { "EqApoMissing", "Sistem geneli canlı ekolayzır için Windows'ta Equalizer APO ses sürücüsü gereklidir (şu an sistemde bulunamadı). Profiller kaydedilir; sürücü kurulduğunda otomatik uygulanır." },
            { "EqApoNeededBadge", "APO Sürücüsü Gerekli" },
            { "EqOpenApoBtn", "Equalizer APO İndirme Sayfası" },
            { "EqRecheckBtn", "Yeniden Tara" },
            { "Language", "Dil" },
            { "Theme", "Tema" },
            { "StartWithWindows", "Windows açılışında başlat" },
            { "StartInTray", "Simge durumunda başlat" },
            { "MinimizeToTrayOnClose", "Kapatınca simge durumuna küçült" },
            { "Cancel", "Vazgeç" },
            { "Confirm", "Onayla" },
            { "ThemeSystem", "Sistem" },
            { "ThemeDark", "Karanlık" },
            { "ThemeModern", "Modern" },
            { "ThemeSage", "Adaçayı" },
            { "ThemeOcean", "Okyanus" },
            { "ThemeForest", "Orman" },
            { "ThemeSunset", "Günbatımı" },
            { "ThemeViolet", "Menekşe" },
            { "ThemeSand", "Kum" },
            { "AboutEngineTitle", "Ses Altyapısı" },
            { "AboutEngineDesc", "Windows WASAPI (IAudioEndpointVolume, IAudioSessionManager2, IPolicyConfig) ve Equalizer APO entegrasyonu." },
            { "AboutLicenseTitle", "Açık Kaynak Lisansı" },
            { "AboutLicenseDesc", "MIT Lisansı · Tarus Ekosistemi Modülü · github.com/tarusatolye/sesle" }
        };

        private static readonly Dictionary<string, string> En = new Dictionary<string, string>
        {
            { "AppTitle", "Sesle" },
            { "Settings", "Settings" },
            { "FilterTooltip", "Select visible sections" },
            { "FilterTitle", "View Filter" },
            { "RefreshTooltip", "Refresh audio devices and sessions" },
            { "OpenWindow", "Open Sesle Window" },
            { "OpenSettings", "Settings & Equalizer" },
            { "WindowsSound", "Windows Sound Settings" },
            { "MuteMaster", "Mute Master" },
            { "UnmuteMaster", "Unmute Master" },
            { "Exit", "Exit" },
            { "MasterVolume", "Master Volume" },
            { "OutputDevices", "Output Device" },
            { "AppMixer", "App Volume" },
            { "EqModes", "Equalizer Modes" },
            { "Muted", "Muted" },
            { "NoSessions", "No active audio sessions" },
            { "SystemSounds", "System Sounds" },
            { "TabMixer", "Audio Mixer" },
            { "TabEq", "10-Band EQ" },
            { "TabGeneral", "General & Theme" },
            { "TabAbout", "About" },
            { "ResetEq", "Reset" },
            { "EqApoActive", "Equalizer APO linked — changes apply system-wide." },
            { "EqApoMissing", "System-wide live equalizer requires Equalizer APO driver on Windows (currently not installed). Profiles are saved and will apply automatically once installed." },
            { "EqApoNeededBadge", "APO Driver Required" },
            { "EqOpenApoBtn", "Open Equalizer APO Download" },
            { "EqRecheckBtn", "Re-check Driver" },
            { "Language", "Language" },
            { "Theme", "Theme" },
            { "StartWithWindows", "Launch at Windows startup" },
            { "StartInTray", "Start minimized in tray" },
            { "MinimizeToTrayOnClose", "Minimize to tray on close" },
            { "Cancel", "Cancel" },
            { "Confirm", "Confirm" },
            { "ThemeSystem", "System" },
            { "ThemeDark", "Dark" },
            { "ThemeModern", "Modern" },
            { "ThemeSage", "Sage" },
            { "ThemeOcean", "Ocean" },
            { "ThemeForest", "Forest" },
            { "ThemeSunset", "Sunset" },
            { "ThemeViolet", "Violet" },
            { "ThemeSand", "Sand" },
            { "AboutEngineTitle", "Audio Architecture" },
            { "AboutEngineDesc", "Windows WASAPI (IAudioEndpointVolume, IAudioSessionManager2, IPolicyConfig) with Equalizer APO support." },
            { "AboutLicenseTitle", "Open Source License" },
            { "AboutLicenseDesc", "MIT License · Tarus Ecosystem Module · github.com/tarusatolye/sesle" }
        };

        public static string Get(string key)
        {
            Dictionary<string, string> dict = Current == AppLanguage.English ? En : Tr;
            string v;
            if (dict.TryGetValue(key, out v)) return v;
            return key;
        }
    }
}
