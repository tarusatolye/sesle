use super::{AudioDeviceInfo, AudioState};
use crate::state::EqProfile;
use std::process::Command;

pub fn get_state(active_eq_profile_id: &str, eq_profiles: &[EqProfile]) -> AudioState {
    let mut master_volume = 50;
    let mut master_muted = false;

    if let Ok(out) = Command::new("osascript")
        .args(["-e", "output volume of (get volume settings)"])
        .output()
    {
        if let Ok(v) = String::from_utf8_lossy(&out.stdout).trim().parse::<i32>() {
            master_volume = v.clamp(0, 100);
        }
    }

    if let Ok(out) = Command::new("osascript")
        .args(["-e", "output muted of (get volume settings)"])
        .output()
    {
        master_muted = String::from_utf8_lossy(&out.stdout).trim() == "true";
    }

    let devices = vec![AudioDeviceInfo {
        id: "coreaudio-default".to_string(),
        name: "CoreAudio Varsayılan Çıkış".to_string(),
        is_default: true,
        is_input: false,
    }];

    AudioState {
        master_volume,
        master_muted,
        devices,
        sessions: Vec::new(),
        equalizer_backend: "CoreAudio".to_string(),
        equalizer_available: false,
        active_eq_profile_id: active_eq_profile_id.to_string(),
        eq_profiles: eq_profiles.to_vec(),
    }
}

pub fn set_master_volume(volume: i32, muted: bool) -> Result<(), String> {
    let script = format!(
        "set volume output volume {} output muted {}",
        volume,
        if muted { "true" } else { "false" }
    );
    Command::new("osascript")
        .args(["-e", &script])
        .output()
        .map_err(|e| e.to_string())?;
    Ok(())
}

pub fn set_default_device(_device_id: &str) -> Result<(), String> {
    Ok(())
}

pub fn set_session_volume(_session_id: &str, _volume: i32, _muted: bool) -> Result<(), String> {
    Ok(())
}

pub fn apply_eq_bands(_bands: &[i32]) -> Result<bool, String> {
    Ok(false)
}
