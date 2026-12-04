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
pub struct SesleSettings {
    pub language: String,
    pub theme: String,
    pub start_at_login: bool,
    pub minimize_to_tray: bool,
}

#[derive(Debug, Clone, Serialize, Deserialize)]
#[serde(rename_all = "camelCase")]
pub struct SesleConfig {
    pub settings: SesleSettings,
    pub active_eq_profile_id: String,
    pub eq_profiles: Vec<EqProfile>,
}

pub fn default_config() -> SesleConfig {
    SesleConfig {
        settings: SesleSettings {
            language: "tr".to_string(),
            theme: "dark".to_string(),
            start_at_login: false,
            minimize_to_tray: true,
        },
        active_eq_profile_id: "flat".to_string(),
        eq_profiles: vec![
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
        ],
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
    if let Ok(json) = serde_json::to_string_pretty(cfg) {
        let _ = fs::write(path, json);
    }
}

pub fn apply_windows_startup(enabled: bool) {
    #[cfg(target_os = "windows")]
    {
        use windows::Win32::System::Registry::{
            RegCloseKey, RegDeleteValueW, RegOpenKeyExW, RegSetValueExW, HKEY, HKEY_CURRENT_USER,
            KEY_SET_VALUE, REG_SZ,
        };
        let sub: Vec<u16> = "Software\\Microsoft\\Windows\\CurrentVersion\\Run\0"
            .encode_utf16()
            .collect();
        let val_name: Vec<u16> = "Sesle\0".encode_utf16().collect();
        let mut hkey = HKEY::default();
        unsafe {
            if RegOpenKeyExW(
                HKEY_CURRENT_USER,
                windows::core::PCWSTR(sub.as_ptr()),
                0,
                KEY_SET_VALUE,
                &mut hkey,
            )
            .is_ok()
            {
                if enabled {
                    if let Ok(exe) = std::env::current_exe() {
                        let cmd = format!("\"{}\"", exe.to_string_lossy());
                        let mut wide: Vec<u16> = cmd.encode_utf16().collect();
                        wide.push(0);
                        let bytes = std::slice::from_raw_parts(
                            wide.as_ptr() as *const u8,
                            wide.len() * std::mem::size_of::<u16>(),
                        );
                        let _ = RegSetValueExW(
                            hkey,
                            windows::core::PCWSTR(val_name.as_ptr()),
                            0,
                            REG_SZ,
                            Some(bytes),
                        );
                    }
                } else {
                    let _ = RegDeleteValueW(hkey, windows::core::PCWSTR(val_name.as_ptr()));
                }
                let _ = RegCloseKey(hkey);
            }
        }
    }
    #[cfg(target_os = "macos")]
    {
        // Login item via a per-user LaunchAgent.
        if let Some(home) = std::env::var_os("HOME") {
            let dir = std::path::Path::new(&home).join("Library/LaunchAgents");
            let plist = dir.join("tr.tarus.sesle.plist");
            if enabled {
                if let Ok(exe) = std::env::current_exe() {
                    let _ = std::fs::create_dir_all(&dir);
                    let body = format!(
                        "<?xml version=\"1.0\" encoding=\"UTF-8\"?>\n<!DOCTYPE plist PUBLIC \"-//Apple//DTD PLIST 1.0//EN\" \"http://www.apple.com/DTDs/PropertyList-1.0.dtd\">\n<plist version=\"1.0\"><dict>\n<key>Label</key><string>tr.tarus.sesle</string>\n<key>ProgramArguments</key><array><string>{}</string></array>\n<key>RunAtLoad</key><true/>\n</dict></plist>\n",
                        exe.to_string_lossy()
                    );
                    let _ = std::fs::write(&plist, body);
                }
            } else {
                let _ = std::fs::remove_file(&plist);
            }
        }
    }
    #[cfg(not(any(target_os = "windows", target_os = "macos")))]
    let _ = enabled;
}
