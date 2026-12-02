use super::{AudioDeviceInfo, AudioState};
use crate::state::EqProfile;
use std::process::Command;

pub fn get_state(active_eq_profile_id: &str, eq_profiles: &[EqProfile]) -> AudioState {
    let mut master_volume = 50;
    let mut master_muted = false;
    let mut devices = Vec::new();

    if let Ok(out) = Command::new("pactl").args(["get-sink-volume", "@DEFAULT_SINK@"]).output() {
        let text = String::from_utf8_lossy(&out.stdout);
        for token in text.split_whitespace() {
            if let Some(pct) = token.strip_suffix('%') {
                if let Ok(val) = pct.parse::<i32>() {
                    master_volume = val.clamp(0, 100);
                    break;
                }
            }
        }
    }

    if let Ok(out) = Command::new("pactl").args(["get-sink-mute", "@DEFAULT_SINK@"]).output() {
        master_muted = String::from_utf8_lossy(&out.stdout).contains("yes");
    }

    let default_sink = Command::new("pactl")
        .args(["get-default-sink"])
        .output()
        .map(|o| String::from_utf8_lossy(&o.stdout).trim().to_string())
        .unwrap_or_default();

    if let Ok(out) = Command::new("pactl").args(["list", "short", "sinks"]).output() {
        for line in String::from_utf8_lossy(&out.stdout).lines() {
            let cols: Vec<&str> = line.split('\t').collect();
            if cols.len() >= 2 {
                let name = cols[1].trim().to_string();
                devices.push(AudioDeviceInfo {
                    is_default: name == default_sink,
                    id: name.clone(),
                    name,
                    is_input: false,
                });
            }
        }
    }

    AudioState {
        master_volume,
        master_muted,
        devices,
        sessions: Vec::new(),
        equalizer_backend: "PipeWire".to_string(),
        equalizer_available: false,
        active_eq_profile_id: active_eq_profile_id.to_string(),
        eq_profiles: eq_profiles.to_vec(),
    }
}

pub fn set_master_volume(volume: i32, muted: bool) -> Result<(), String> {
    let _ = Command::new("pactl")
        .args(["set-sink-volume", "@DEFAULT_SINK@", &format!("{}%", volume)])
        .output();
    let _ = Command::new("pactl")
        .args(["set-sink-mute", "@DEFAULT_SINK@", if muted { "1" } else { "0" }])
        .output();
    Ok(())
}

pub fn set_default_device(device_id: &str) -> Result<(), String> {
    Command::new("pactl")
        .args(["set-default-sink", device_id])
        .output()
        .map_err(|e| e.to_string())?;
    Ok(())
}

pub fn set_session_volume(session_id: &str, volume: i32, muted: bool) -> Result<(), String> {
    let _ = Command::new("pactl")
        .args(["set-sink-input-volume", session_id, &format!("{}%", volume)])
        .output();
    let _ = Command::new("pactl")
        .args(["set-sink-input-mute", session_id, if muted { "1" } else { "0" }])
        .output();
    Ok(())
}

pub fn apply_eq_bands(_bands: &[i32]) -> Result<bool, String> {
    Ok(false)
}
