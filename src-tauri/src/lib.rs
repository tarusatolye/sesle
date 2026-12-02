mod audio;
mod state;

use crate::audio::AudioState;
use crate::state::{apply_windows_startup, load_config, save_config, SesleConfig, SesleSettings};
use std::sync::Mutex;
use tauri::menu::{Menu, MenuItem};
use tauri::tray::{MouseButton, TrayIconBuilder, TrayIconEvent};
use tauri::{Manager, State};

struct AppState(Mutex<SesleConfig>);

#[tauri::command]
fn get_settings(state: State<AppState>) -> SesleSettings {
    let cfg = state.0.lock().unwrap();
    cfg.settings.clone()
}

#[tauri::command]
fn update_settings(state: State<AppState>, settings: SesleSettings) -> SesleSettings {
    let mut cfg = state.0.lock().unwrap();
    let prev_startup = cfg.settings.start_at_login;
    cfg.settings = settings;
    if cfg.settings.start_at_login != prev_startup {
        apply_windows_startup(cfg.settings.start_at_login);
    }
    save_config(&cfg);
    cfg.settings.clone()
}

#[tauri::command]
fn get_audio_state(state: State<AppState>) -> AudioState {
    let cfg = state.0.lock().unwrap();
    audio::get_state(&cfg.active_eq_profile_id, &cfg.eq_profiles)
}

#[tauri::command]
fn set_master_volume(volume: i32, muted: bool) -> Result<(), String> {
    audio::set_master_volume(volume, muted)
}

#[tauri::command]
fn set_default_device(device_id: String) -> Result<(), String> {
    audio::set_default_device(&device_id)
}

#[tauri::command]
fn set_session_volume(session_id: String, volume: i32, muted: bool) -> Result<(), String> {
    audio::set_session_volume(&session_id, volume, muted)
}

#[tauri::command]
fn set_eq_profile(state: State<AppState>, profile_id: String, bands: Vec<i32>) -> Result<AudioState, String> {
    let (active_id, profiles) = {
        let mut cfg = state.0.lock().unwrap();
        cfg.active_eq_profile_id = profile_id.clone();
        for p in &mut cfg.eq_profiles {
            if p.id == profile_id {
                p.bands = bands.clone();
            }
        }
        save_config(&cfg);
        (cfg.active_eq_profile_id.clone(), cfg.eq_profiles.clone())
    };
    let _ = audio::apply_eq_bands(&bands)?;
    Ok(audio::get_state(&active_id, &profiles))
}

pub fn probe_cli() {
    let cfg = load_config();
    let st = audio::get_state(&cfg.active_eq_profile_id, &cfg.eq_profiles);
    println!(
        "Sesle v{} | Master={}% (Muted={}) | EQ={} (Available={}) | Devices={} | Sessions={}",
        env!("CARGO_PKG_VERSION"),
        st.master_volume,
        st.master_muted,
        st.equalizer_backend,
        st.equalizer_available,
        st.devices.len(),
        st.sessions.len()
    );
    for d in &st.devices {
        println!(" - Device: {} (Default={})", d.name, d.is_default);
    }
    for s in &st.sessions {
        println!(" - Session: {} [pid={}] Vol={}% Muted={}", s.name, s.process_id, s.volume, s.muted);
    }
}

#[cfg_attr(mobile, tauri::mobile_entry_point)]
pub fn run() {
    let initial = load_config();
    tauri::Builder::default()
        .manage(AppState(Mutex::new(initial)))
        .setup(|app| {
            let open_item = MenuItem::with_id(app, "open_sesle", "Sesle'yi Aç", true, None::<&str>)?;
            let quit_item = MenuItem::with_id(app, "quit", "Çıkış", true, None::<&str>)?;
            let menu = Menu::with_items(app, &[&open_item, &quit_item])?;

            let tray_bytes: &[u8] = {
                #[cfg(target_os = "windows")]
                {
                    let light_taskbar = {
                        use windows::Win32::System::Registry::{
                            RegGetValueW, HKEY_CURRENT_USER, RRF_RT_REG_DWORD,
                        };
                        let sub: Vec<u16> =
                            "Software\\Microsoft\\Windows\\CurrentVersion\\Themes\\Personalize\0"
                                .encode_utf16()
                                .collect();
                        let val_name: Vec<u16> =
                            "SystemUsesLightTheme\0".encode_utf16().collect();
                        let mut data: u32 = 0;
                        let mut cb: u32 = std::mem::size_of::<u32>() as u32;
                        let ok = unsafe {
                            RegGetValueW(
                                HKEY_CURRENT_USER,
                                windows::core::PCWSTR(sub.as_ptr()),
                                windows::core::PCWSTR(val_name.as_ptr()),
                                RRF_RT_REG_DWORD,
                                None,
                                Some(&mut data as *mut u32 as *mut std::ffi::c_void),
                                Some(&mut cb),
                            )
                        };
                        ok.is_ok() && data == 1
                    };
                    if light_taskbar {
                        include_bytes!("../icons/tray-dark.png")
                    } else {
                        include_bytes!("../icons/tray-white.png")
                    }
                }
                #[cfg(not(target_os = "windows"))]
                {
                    include_bytes!("../icons/tray-white.png")
                }
            };

            let mut tray_builder = TrayIconBuilder::new()
                .menu(&menu)
                .tooltip("Sesle · Ses Mikseri & Ekolayzır");
            if let Ok(img) = tauri::image::Image::from_bytes(tray_bytes) {
                tray_builder = tray_builder.icon(img);
            } else if let Some(icon) = app.default_window_icon() {
                tray_builder = tray_builder.icon(icon.clone());
            }

            tray_builder
                .on_menu_event(|app, event| match event.id.as_ref() {
                    "open_sesle" => {
                        if let Some(w) = app.get_webview_window("main") {
                            let _ = w.unminimize();
                            let _ = w.show();
                            let _ = w.set_focus();
                        }
                    }
                    "quit" => app.exit(0),
                    _ => {}
                })
                .on_tray_icon_event(|tray, event| {
                    if let TrayIconEvent::Click {
                        button: MouseButton::Left,
                        ..
                    } = event
                    {
                        let app = tray.app_handle();
                        if let Some(w) = app.get_webview_window("main") {
                            let _ = w.unminimize();
                            let _ = w.show();
                            let _ = w.set_focus();
                        }
                    }
                })
                .build(app)?;

            Ok(())
        })
        .on_window_event(|window, event| {
            if let tauri::WindowEvent::CloseRequested { api, .. } = event {
                let app_state = window.state::<AppState>();
                let to_tray = app_state
                    .0
                    .lock()
                    .map(|c| c.settings.minimize_to_tray)
                    .unwrap_or(true);
                if to_tray {
                    api.prevent_close();
                    let _ = window.hide();
                }
            }
        })
        .invoke_handler(tauri::generate_handler![
            get_settings,
            update_settings,
            get_audio_state,
            set_master_volume,
            set_default_device,
            set_session_volume,
            set_eq_profile
        ])
        .run(tauri::generate_context!())
        .expect("error while running sesle application");
}
