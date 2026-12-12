use serde::{Deserialize, Serialize};
use std::fs;
use std::path::PathBuf;

#[derive(Debug, Clone, Serialize, Deserialize)]
#[serde(rename_all = "camelCase")]
pub struct EqProfile {
    pub id: String,
    pub name: String,
    pub bands: Vec<i32>,
}

#[derive(Debug, Clone, Serialize, Deserialize)]
#[serde(rename_all = "camelCase")]
pub struct AudioPresetItem {
    pub id: String,
    pub name: String,
    pub master_volume: i32,
    pub apply_volume: bool,
    pub eq_profile_id: String,
}

#[derive(Debug, Clone, Serialize, Deserialize)]
#[serde(rename_all = "camelCase")]
pub struct AudioAppRuleItem {
    pub id: String,
    pub enabled: bool,
    pub process_name: String,
    pub apply_eq: bool,
    pub eq_profile_id: String,
    pub custom_bands: Vec<i32>,
    pub apply_volume: bool,
    pub volume: i32,
}

#[derive(Debug, Clone, Serialize, Deserialize)]
#[serde(rename_all = "camelCase")]
pub struct HotkeyBinding {
    pub action: String, // "VolUp", "VolDown", "MuteToggle", "CyclePresets", "ToggleFlyout"
    pub shortcut: String,
    pub enabled: bool,
    pub step: i32,
}

#[derive(Debug, Clone, Serialize, Deserialize)]
#[serde(rename_all = "camelCase")]
pub struct SesleSettings {
    pub language: String,
    pub theme: String,
    pub start_at_login: bool,
    pub start_in_tray: bool,
    pub show_tray_icon: bool,
    pub minimize_to_tray: bool,
    pub auto_hide_flyout: bool,
    pub show_briefly_on_level_change: bool,
    pub enable_hotkeys: bool,
    pub enable_app_rules: bool,
    pub equalizer_enabled: bool,
    pub flyout_opacity: i32,
    pub tray_scroll_step: i32,
    pub show_master_in_flyout: bool,
    pub show_devices_in_flyout: bool,
    pub show_apps_in_flyout: bool,
    pub show_eq_in_flyout: bool,
}

#[derive(Debug, Clone, Serialize, Deserialize)]
#[serde(rename_all = "camelCase")]
pub struct SesleConfig {
    pub settings: SesleSettings,
    pub active_eq_profile_id: String,
    pub active_preset_id: String,
    pub eq_profiles: Vec<EqProfile>,
    pub presets: Vec<AudioPresetItem>,
    pub app_rules: Vec<AudioAppRuleItem>,
    pub hotkeys: Vec<HotkeyBinding>,
}

pub fn default_eq_profiles() -> Vec<EqProfile> {
    vec![
        EqProfile {
            id: "flat".to_string(),
            name: "Düz".to_string(),
            bands: vec![0, 0, 0, 0, 0, 0, 0, 0, 0, 0],
        },
        EqProfile {
            id: "bass".to_string(),
            name: "Derin Bas".to_string(),
            bands: vec![6, 5, 3, 1, 0, 0, 1, 2, 2, 1],
        },
        EqProfile {
            id: "vocal".to_string(),
            name: "Net Vokal".to_string(),
            bands: vec![-2, -1, 0, 2, 4, 4, 3, 1, 0, -1],
        },
        EqProfile {
            id: "clarity".to_string(),
            name: "Oyun / Netlik".to_string(),
            bands: vec![2, 1, -1, -1, 1, 3, 4, 4, 3, 2],
        },
        EqProfile {
            id: "cinema".to_string(),
            name: "Sinema".to_string(),
            bands: vec![4, 3, 1, 0, -1, 1, 2, 3, 4, 3],
        },
        EqProfile {
            id: "night".to_string(),
            name: "Gece".to_string(),
            bands: vec![-3, -2, 0, 2, 3, 3, 2, 0, -2, -3],
        },
    ]
}

pub fn default_presets() -> Vec<AudioPresetItem> {
    vec![
        AudioPresetItem {
            id: "balanced".to_string(),
            name: "Dengeli".to_string(),
            master_volume: 50,
            apply_volume: true,
            eq_profile_id: "flat".to_string(),
        },
        AudioPresetItem {
            id: "music".to_string(),
            name: "Müzik".to_string(),
            master_volume: 75,
            apply_volume: true,
            eq_profile_id: "bass".to_string(),
        },
        AudioPresetItem {
            id: "focus".to_string(),
            name: "Odak / Toplantı".to_string(),
            master_volume: 45,
            apply_volume: true,
            eq_profile_id: "vocal".to_string(),
        },
        AudioPresetItem {
            id: "gaming".to_string(),
            name: "Oyun".to_string(),
            master_volume: 80,
            apply_volume: true,
            eq_profile_id: "clarity".to_string(),
        },
    ]
}

pub fn default_hotkeys() -> Vec<HotkeyBinding> {
    vec![
        HotkeyBinding {
            action: "VolUp".to_string(),
            shortcut: "CommandOrControl+Shift+Up".to_string(),
            enabled: false,
            step: 5,
        },
        HotkeyBinding {
            action: "VolDown".to_string(),
            shortcut: "CommandOrControl+Shift+Down".to_string(),
            enabled: false,
            step: 5,
        },
        HotkeyBinding {
            action: "MuteToggle".to_string(),
            shortcut: "CommandOrControl+Shift+M".to_string(),
            enabled: false,
            step: 0,
        },
        HotkeyBinding {
            action: "CyclePresets".to_string(),
            shortcut: "CommandOrControl+Shift+P".to_string(),
            enabled: false,
            step: 0,
        },
        HotkeyBinding {
            action: "ToggleFlyout".to_string(),
            shortcut: "CommandOrControl+Shift+S".to_string(),
            enabled: false,
            step: 0,
        },
    ]
}

pub fn default_config() -> SesleConfig {
    SesleConfig {
        settings: SesleSettings {
            language: "tr".to_string(),
            theme: "dark".to_string(),
            start_at_login: false,
            start_in_tray: true,
            show_tray_icon: true,
            minimize_to_tray: true,
            auto_hide_flyout: true,
            show_briefly_on_level_change: true,
            enable_hotkeys: false,
            enable_app_rules: true,
            equalizer_enabled: true,
            flyout_opacity: 96,
            tray_scroll_step: 2,
            show_master_in_flyout: true,
            show_devices_in_flyout: true,
            show_apps_in_flyout: true,
            show_eq_in_flyout: true,
        },
        active_eq_profile_id: "flat".to_string(),
        active_preset_id: "balanced".to_string(),
        eq_profiles: default_eq_profiles(),
        presets: default_presets(),
        app_rules: Vec::new(),
        hotkeys: default_hotkeys(),
    }
}

pub fn config_path() -> PathBuf {
    #[cfg(target_os = "windows")]
    {
        if let Ok(appdata) = std::env::var("APPDATA") {
            return PathBuf::from(appdata).join("Sesle").join("config.json");
        }
    }
    #[cfg(target_os = "macos")]
    {
        if let Ok(home) = std::env::var("HOME") {
            return PathBuf::from(home)
                .join("Library")
                .join("Application Support")
                .join("Sesle")
                .join("config.json");
        }
    }
    if let Ok(home) = std::env::var("HOME") {
        return PathBuf::from(home)
            .join(".config")
            .join("sesle")
            .join("config.json");
    }
    PathBuf::from("sesle-config.json")
}

pub fn load_config() -> SesleConfig {
    let path = config_path();
    let def = default_config();
    if let Ok(raw) = fs::read_to_string(&path) {
        if let Ok(mut parsed) = serde_json::from_str::<SesleConfig>(&raw) {
            if parsed.eq_profiles.is_empty() {
                parsed.eq_profiles = def.eq_profiles;
            }
            if parsed.presets.is_empty() {
                parsed.presets = def.presets;
            }
            if parsed.hotkeys.is_empty() {
                parsed.hotkeys = def.hotkeys;
            }
            parsed.settings.tray_scroll_step = parsed.settings.tray_scroll_step.clamp(1, 20);
            parsed.settings.flyout_opacity = parsed.settings.flyout_opacity.clamp(50, 100);
            return parsed;
        }
    }
    def
}

pub fn save_config(cfg: &SesleConfig) {
    let path = config_path();
    if let Some(parent) = path.parent() {
        let _ = fs::create_dir_all(parent);
    }
    if let Ok(raw) = serde_json::to_string_pretty(cfg) {
        let _ = fs::write(path, raw);
    }
}

pub fn apply_startup(enabled: bool) {
    #[cfg(target_os = "windows")]
    apply_windows_startup(enabled);
    #[cfg(target_os = "macos")]
    apply_macos_startup(enabled);
}

#[cfg(target_os = "macos")]
fn apply_macos_startup(enabled: bool) {
    let Ok(home) = std::env::var("HOME") else { return };
    let agents_dir = PathBuf::from(home).join("Library").join("LaunchAgents");
    let plist_path = agents_dir.join("tr.tarus.sesle.plist");
    if enabled {
        let Ok(exe) = std::env::current_exe() else { return };
        let _ = fs::create_dir_all(&agents_dir);
        let plist = format!(
            "<?xml version=\"1.0\" encoding=\"UTF-8\"?>\n\
             <!DOCTYPE plist PUBLIC \"-//Apple//DTD PLIST 1.0//EN\" \"http://www.apple.com/DTDs/PropertyList-1.0.dtd\">\n\
             <plist version=\"1.0\">\n<dict>\n\
             \t<key>Label</key><string>tr.tarus.sesle</string>\n\
             \t<key>ProgramArguments</key><array><string>{}</string></array>\n\
             \t<key>RunAtLoad</key><true/>\n\
             </dict>\n</plist>\n",
            exe.display()
        );
        let _ = fs::write(plist_path, plist);
    } else {
        let _ = fs::remove_file(plist_path);
    }
}

#[cfg(target_os = "windows")]
pub fn apply_windows_startup(enabled: bool) {
    use windows::Win32::System::Registry::{
        RegCloseKey, RegDeleteValueW, RegOpenKeyExW, RegSetValueExW, HKEY, HKEY_CURRENT_USER,
        KEY_SET_VALUE, REG_SZ,
    };

    let subkey: Vec<u16> = "Software\\Microsoft\\Windows\\CurrentVersion\\Run\0"
        .encode_utf16()
        .collect();
    let value_name: Vec<u16> = "Sesle\0".encode_utf16().collect();

    unsafe {
        let mut hkey = HKEY::default();
        if RegOpenKeyExW(
            HKEY_CURRENT_USER,
            windows::core::PCWSTR(subkey.as_ptr()),
            0,
            KEY_SET_VALUE,
            &mut hkey,
        )
        .is_ok()
        {
            if enabled {
                if let Ok(exe) = std::env::current_exe() {
                    let cmd = format!("\"{}\" --minimized\0", exe.display());
                    let wide: Vec<u16> = cmd.encode_utf16().collect();
                    let bytes = std::slice::from_raw_parts(
                        wide.as_ptr() as *const u8,
                        wide.len() * std::mem::size_of::<u16>(),
                    );
                    let _ = RegSetValueExW(
                        hkey,
                        windows::core::PCWSTR(value_name.as_ptr()),
                        0,
                        REG_SZ,
                        Some(bytes),
                    );
                }
            } else {
                let _ = RegDeleteValueW(hkey, windows::core::PCWSTR(value_name.as_ptr()));
            }
            let _ = RegCloseKey(hkey);
        }
    }
}

#[cfg(not(target_os = "windows"))]
pub fn apply_windows_startup(_enabled: bool) {}
