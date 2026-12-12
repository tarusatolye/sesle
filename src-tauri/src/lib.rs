mod audio;
mod state;
#[cfg(target_os = "macos")]
mod tray_scroll_macos;

use crate::audio::AudioState;
use crate::state::{
    apply_startup, load_config, save_config, AudioAppRuleItem, AudioPresetItem, EqProfile,
    HotkeyBinding, SesleConfig, SesleSettings,
};
use std::process::Command;
use std::sync::Mutex;
use std::time::Duration;
use tauri::menu::{Menu, MenuItem, PredefinedMenuItem};
use tauri::tray::{MouseButton, TrayIconBuilder, TrayIconEvent};
use tauri::{AppHandle, Emitter, Manager, PhysicalPosition, Position, State};

pub struct AppState(pub Mutex<SesleConfig>);

#[tauri::command]
fn get_config(state: State<AppState>) -> SesleConfig {
    state.0.lock().unwrap().clone()
}

#[tauri::command]
fn get_settings(state: State<AppState>) -> SesleSettings {
    state.0.lock().unwrap().settings.clone()
}

#[tauri::command]
fn update_settings(state: State<AppState>, settings: SesleSettings) -> SesleSettings {
    let mut cfg = state.0.lock().unwrap();
    let prev_startup = cfg.settings.start_at_login;
    cfg.settings = settings;
    cfg.settings.tray_scroll_step = cfg.settings.tray_scroll_step.clamp(1, 20);
    cfg.settings.flyout_opacity = cfg.settings.flyout_opacity.clamp(50, 100);
    if cfg.settings.start_at_login != prev_startup {
        apply_startup(cfg.settings.start_at_login);
    }
    save_config(&cfg);
    cfg.settings.clone()
}

#[tauri::command]
fn save_full_config(app: AppHandle, state: State<AppState>, config: SesleConfig) -> SesleConfig {
    let mut cfg = state.0.lock().unwrap();
    let prev_startup = cfg.settings.start_at_login;
    *cfg = config;
    cfg.settings.tray_scroll_step = cfg.settings.tray_scroll_step.clamp(1, 20);
    cfg.settings.flyout_opacity = cfg.settings.flyout_opacity.clamp(50, 100);
    if cfg.settings.start_at_login != prev_startup {
        apply_startup(cfg.settings.start_at_login);
    }
    save_config(&cfg);
    let out = cfg.clone();
    drop(cfg);
    let _ = app.emit("sesle-config-changed", &out);
    out
}

#[tauri::command]
fn update_presets(state: State<AppState>, presets: Vec<AudioPresetItem>) -> Vec<AudioPresetItem> {
    let mut cfg = state.0.lock().unwrap();
    cfg.presets = presets;
    save_config(&cfg);
    cfg.presets.clone()
}

#[tauri::command]
fn update_app_rules(state: State<AppState>, rules: Vec<AudioAppRuleItem>) -> Vec<AudioAppRuleItem> {
    let mut cfg = state.0.lock().unwrap();
    cfg.app_rules = rules;
    save_config(&cfg);
    cfg.app_rules.clone()
}

#[tauri::command]
fn update_hotkeys(state: State<AppState>, hotkeys: Vec<HotkeyBinding>) -> Vec<HotkeyBinding> {
    let mut cfg = state.0.lock().unwrap();
    cfg.hotkeys = hotkeys;
    save_config(&cfg);
    cfg.hotkeys.clone()
}

#[tauri::command]
fn get_audio_state(state: State<AppState>) -> AudioState {
    let cfg = state.0.lock().unwrap();
    audio::get_state(&cfg.active_eq_profile_id, &cfg.eq_profiles)
}

#[tauri::command]
fn set_master_volume(app: AppHandle, volume: i32, muted: bool) -> Result<(), String> {
    audio::set_master_volume(volume, muted)?;
    let _ = app.emit("sesle-audio-changed", ());
    Ok(())
}

#[tauri::command]
fn set_default_device(app: AppHandle, device_id: String) -> Result<(), String> {
    audio::set_default_device(&device_id)?;
    let _ = app.emit("sesle-audio-changed", ());
    Ok(())
}

#[tauri::command]
fn set_session_volume(
    app: AppHandle,
    session_id: String,
    volume: i32,
    muted: bool,
) -> Result<(), String> {
    audio::set_session_volume(&session_id, volume, muted)?;
    let _ = app.emit("sesle-audio-changed", ());
    Ok(())
}

#[tauri::command]
fn set_eq_profile(
    app: AppHandle,
    state: State<AppState>,
    profile_id: String,
    bands: Vec<i32>,
) -> Result<AudioState, String> {
    let (active_id, profiles) = {
        let mut cfg = state.0.lock().unwrap();
        cfg.active_eq_profile_id = profile_id.clone();
        if let Some(p) = cfg.eq_profiles.iter_mut().find(|p| p.id == profile_id) {
            p.bands = bands.clone();
        } else {
            cfg.eq_profiles.push(EqProfile {
                id: profile_id.clone(),
                name: profile_id.clone(),
                bands: bands.clone(),
            });
        }
        save_config(&cfg);
        (cfg.active_eq_profile_id.clone(), cfg.eq_profiles.clone())
    };
    let _ = audio::apply_eq_bands(&bands)?;
    let st = audio::get_state(&active_id, &profiles);
    let _ = app.emit("sesle-audio-changed", ());
    Ok(st)
}

#[tauri::command]
fn apply_preset(
    app: AppHandle,
    state: State<AppState>,
    preset_id: String,
) -> Result<AudioState, String> {
    let (apply_vol, vol, eq_id, bands, profiles) = {
        let mut cfg = state.0.lock().unwrap();
        let Some(p) = cfg.presets.iter().find(|p| p.id == preset_id).cloned() else {
            return Err("Ön ayar bulunamadı".to_string());
        };
        cfg.active_preset_id = p.id.clone();
        cfg.active_eq_profile_id = p.eq_profile_id.clone();
        let bands = cfg
            .eq_profiles
            .iter()
            .find(|e| e.id == p.eq_profile_id)
            .map(|e| e.bands.clone())
            .unwrap_or_else(|| vec![0; 10]);
        save_config(&cfg);
        (
            p.apply_volume,
            p.master_volume,
            cfg.active_eq_profile_id.clone(),
            bands,
            cfg.eq_profiles.clone(),
        )
    };
    if apply_vol {
        let _ = audio::set_master_volume(vol, false);
    }
    let _ = audio::apply_eq_bands(&bands);
    let st = audio::get_state(&eq_id, &profiles);
    let _ = app.emit("sesle-audio-changed", ());
    Ok(st)
}

#[tauri::command]
fn open_main_window(app: AppHandle) {
    if let Some(w) = app.get_webview_window("main") {
        let _ = w.unminimize();
        let _ = w.show();
        let _ = w.set_focus();
    }
}

#[tauri::command]
fn hide_flyout(app: AppHandle) {
    if let Some(w) = app.get_webview_window("flyout") {
        let _ = w.hide();
    }
}

#[tauri::command]
fn open_system_sound_settings() {
    #[cfg(target_os = "macos")]
    {
        let _ = Command::new("open")
            .arg("x-apple.systempreferences:com.apple.Sound-Settings.extension")
            .spawn();
    }
    #[cfg(target_os = "windows")]
    {
        let _ = Command::new("cmd")
            .args(["/c", "start", "ms-settings:sound"])
            .spawn();
    }
}

fn position_flyout_near_tray(app: &AppHandle, w: &tauri::WebviewWindow) {
    let Some(tray) = app.tray_by_id("main") else {
        return;
    };
    let Ok(Some(rect)) = tray.rect() else {
        return;
    };
    let scale = app
        .primary_monitor()
        .ok()
        .flatten()
        .map(|m| m.scale_factor())
        .unwrap_or(1.0);
    let win_w = 360.0 * scale;
    let win_h = 470.0 * scale;

    let (rx, ry) = match rect.position {
        Position::Physical(p) => (p.x as f64, p.y as f64),
        Position::Logical(p) => (p.x * scale, p.y * scale),
    };
    let (rw, _rh) = match rect.size {
        tauri::Size::Physical(s) => (s.width as f64, s.height as f64),
        tauri::Size::Logical(s) => (s.width * scale, s.height * scale),
    };

    let mut x = rx + (rw / 2.0) - (win_w / 2.0);
    #[cfg(target_os = "macos")]
    let y = ry + _rh + (6.0 * scale);
    #[cfg(not(target_os = "macos"))]
    let y = (ry - win_h - (8.0 * scale)).max(12.0 * scale);

    if let Ok(Some(mon)) = app.primary_monitor() {
        let max_x = (mon.size().width as f64) - win_w - (12.0 * scale);
        x = x.clamp(12.0 * scale, max_x.max(12.0 * scale));
    }

    let _ = w.set_position(PhysicalPosition::new(x.round() as i32, y.round() as i32));
}

pub fn toggle_flyout_window(app: &AppHandle) {
    if let Some(w) = app.get_webview_window("flyout") {
        let visible = w.is_visible().unwrap_or(false);
        if visible {
            let _ = w.hide();
        } else {
            position_flyout_near_tray(app, &w);
            let _ = w.show();
            let _ = w.set_focus();
        }
    }
}

pub fn tray_step_volume(app: &AppHandle, ticks: i32) {
    if ticks == 0 {
        return;
    }
    let (step, show_osd, active_eq, eq_profiles) = {
        let state = app.state::<AppState>();
        let cfg = state.0.lock().unwrap();
        (
            cfg.settings.tray_scroll_step.clamp(1, 20),
            cfg.settings.show_briefly_on_level_change,
            cfg.active_eq_profile_id.clone(),
            cfg.eq_profiles.clone(),
        )
    };
    let st = audio::get_state(&active_eq, &eq_profiles);
    let next_vol = (st.master_volume + (ticks * step)).clamp(0, 100);
    let next_muted = next_vol == 0;
    if audio::set_master_volume(next_vol, next_muted).is_ok() {
        let _ = app.emit("sesle-audio-changed", ());
        if show_osd {
            let _ = app.emit(
                "sesle-osd",
                serde_json::json!({
                    "volume": next_vol,
                    "muted": next_muted
                }),
            );
            if let Some(osd) = app.get_webview_window("osd") {
                let _ = osd.show();
                let osd_clone = osd.clone();
                std::thread::spawn(move || {
                    std::thread::sleep(Duration::from_millis(1400));
                    let _ = osd_clone.hide();
                });
            }
        }
    }
}

#[cfg(target_os = "macos")]
fn get_frontmost_app_name() -> Option<String> {
    let out = Command::new("lsappinfo")
        .args(["info", "-only", "name", "-app", "front"])
        .output()
        .ok()?;
    let raw = String::from_utf8_lossy(&out.stdout);
    // Output like: "LSDisplayName"="Google Chrome"
    if let Some(eq_idx) = raw.find('=') {
        let val = raw[eq_idx + 1..].trim().trim_matches('"').trim();
        if !val.is_empty() {
            return Some(val.to_string());
        }
    }
    None
}

#[cfg(not(target_os = "macos"))]
fn get_frontmost_app_name() -> Option<String> {
    None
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
        println!(
            " - Session: {} [pid={}] Vol={}% Muted={}",
            s.name, s.process_id, s.volume, s.muted
        );
    }
}

#[cfg_attr(mobile, tauri::mobile_entry_point)]
pub fn run() {
    let initial = load_config();
    let start_in_tray = initial.settings.start_in_tray;

    tauri::Builder::default()
        .plugin(tauri_plugin_single_instance::init(|app, _args, _cwd| {
            open_main_window(app.clone());
        }))
        .plugin(tauri_plugin_global_shortcut::Builder::new().build())
        .plugin(tauri_plugin_process::init())
        .manage(AppState(Mutex::new(initial)))
        .setup(move |app| {
            let open_flyout_item =
                MenuItem::with_id(app, "open_flyout", "Sesle'yi Aç", true, None::<&str>)?;
            let open_settings_item =
                MenuItem::with_id(app, "open_settings", "Sesle Ayarları", true, None::<&str>)?;
            let quit_item =
                MenuItem::with_id(app, "quit", "Sesle'den Çık", true, None::<&str>)?;
            let sep = PredefinedMenuItem::separator(app)?;
            let sys_sound_item =
                MenuItem::with_id(app, "sys_sound", "Sistem Ses Ayarları", true, None::<&str>)?;

            let menu = Menu::with_items(
                app,
                &[
                    &open_flyout_item,
                    &open_settings_item,
                    &quit_item,
                    &sep,
                    &sys_sound_item,
                ],
            )?;

            let tray_bytes: &[u8] = include_bytes!("../icons/tray-white.png");
            let mut tray_builder = TrayIconBuilder::with_id("main")
                .menu(&menu)
                .show_menu_on_left_click(false)
                .tooltip("Sesle · Ses Mikseri & Ekolayzır");
            if let Ok(img) = tauri::image::Image::from_bytes(tray_bytes) {
                tray_builder = tray_builder.icon(img);
                #[cfg(target_os = "macos")]
                {
                    tray_builder = tray_builder.icon_as_template(true);
                }
            } else if let Some(icon) = app.default_window_icon() {
                tray_builder = tray_builder.icon(icon.clone());
            }

            tray_builder
                .on_menu_event(|app, event| match event.id.as_ref() {
                    "open_flyout" => toggle_flyout_window(app),
                    "open_settings" => open_main_window(app.clone()),
                    "quit" => app.exit(0),
                    "sys_sound" => open_system_sound_settings(),
                    _ => {}
                })
                .on_tray_icon_event(|tray, event| {
                    if let TrayIconEvent::Click {
                        button: MouseButton::Left,
                        ..
                    } = event
                    {
                        toggle_flyout_window(tray.app_handle());
                    }
                })
                .build(app)?;

            #[cfg(target_os = "macos")]
            {
                tray_scroll_macos::baslat(app.handle().clone());
            }

            if !start_in_tray {
                open_main_window(app.handle().clone());
            }

            // Background automation & live audio sync loop
            let app_bg = app.handle().clone();
            std::thread::spawn(move || {
                let mut last_rule_app = String::new();
                loop {
                    std::thread::sleep(Duration::from_millis(1200));
                    let (rules_enabled, rules, eq_profiles) = {
                        let st = app_bg.state::<AppState>();
                        let cfg = st.0.lock().unwrap();
                        (
                            cfg.settings.enable_app_rules,
                            cfg.app_rules.clone(),
                            cfg.eq_profiles.clone(),
                        )
                    };
                    if rules_enabled && !rules.is_empty() {
                        if let Some(front) = get_frontmost_app_name() {
                            let front_lower = front.to_lowercase();
                            if front_lower != last_rule_app {
                                last_rule_app = front_lower.clone();
                                if let Some(rule) = rules.iter().find(|r| {
                                    r.enabled
                                        && !r.process_name.trim().is_empty()
                                        && front_lower.contains(&r.process_name.trim().to_lowercase())
                                }) {
                                    if rule.apply_volume {
                                        let _ = audio::set_master_volume(rule.volume, false);
                                    }
                                    if rule.apply_eq {
                                        let bands = if rule.eq_profile_id == "rule_custom" {
                                            rule.custom_bands.clone()
                                        } else {
                                            eq_profiles
                                                .iter()
                                                .find(|e| e.id == rule.eq_profile_id)
                                                .map(|e| e.bands.clone())
                                                .unwrap_or_else(|| vec![0; 10])
                                        };
                                        let _ = audio::apply_eq_bands(&bands);
                                    }
                                    let _ = app_bg.emit("sesle-audio-changed", ());
                                }
                            }
                        }
                    }
                }
            });

            Ok(())
        })
        .on_window_event(|window, event| match event {
            tauri::WindowEvent::CloseRequested { api, .. } => {
                if window.label() == "main" {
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
                } else if window.label() == "flyout" {
                    api.prevent_close();
                    let _ = window.hide();
                }
            }
            tauri::WindowEvent::Focused(false) => {
                if window.label() == "flyout" {
                    let auto_hide = window
                        .state::<AppState>()
                        .0
                        .lock()
                        .map(|c| c.settings.auto_hide_flyout)
                        .unwrap_or(true);
                    if auto_hide {
                        let _ = window.hide();
                    }
                }
            }
            _ => {}
        })
        .invoke_handler(tauri::generate_handler![
            get_config,
            get_settings,
            update_settings,
            save_full_config,
            update_presets,
            update_app_rules,
            update_hotkeys,
            get_audio_state,
            set_master_volume,
            set_default_device,
            set_session_volume,
            set_eq_profile,
            apply_preset,
            open_main_window,
            hide_flyout,
            open_system_sound_settings
        ])
        .run(tauri::generate_context!())
        .expect("error while running sesle application");
}
