use crate::state::EqProfile;
use serde::{Deserialize, Serialize};

#[cfg(target_os = "linux")]
mod linux;
#[cfg(target_os = "macos")]
mod macos;
#[cfg(target_os = "windows")]
mod windows;

pub const EQ_FREQS: [u32; 10] = [31, 62, 125, 250, 500, 1000, 2000, 4000, 8000, 16000];

#[derive(Debug, Clone, Serialize, Deserialize)]
#[serde(rename_all = "camelCase")]
pub struct AudioDeviceInfo {
    pub id: String,
    pub name: String,
    pub is_default: bool,
    pub is_input: bool,
}

#[derive(Debug, Clone, Serialize, Deserialize)]
#[serde(rename_all = "camelCase")]
pub struct AudioAppSession {
    pub id: String,
    pub name: String,
    pub process_id: u32,
    pub volume: i32,
    pub muted: bool,
}

#[derive(Debug, Clone, Serialize, Deserialize)]
#[serde(rename_all = "camelCase")]
pub struct AudioState {
    pub master_volume: i32,
    pub master_muted: bool,
    pub devices: Vec<AudioDeviceInfo>,
    pub sessions: Vec<AudioAppSession>,
    pub equalizer_backend: String,
    pub equalizer_available: bool,
    pub active_eq_profile_id: String,
    pub eq_profiles: Vec<EqProfile>,
}

pub fn get_state(active_eq_profile_id: &str, eq_profiles: &[EqProfile]) -> AudioState {
    #[cfg(target_os = "windows")]
    {
        return windows::get_state(active_eq_profile_id, eq_profiles);
    }
    #[cfg(target_os = "linux")]
    {
        return linux::get_state(active_eq_profile_id, eq_profiles);
    }
    #[cfg(target_os = "macos")]
    {
        return macos::get_state(active_eq_profile_id, eq_profiles);
    }
    #[allow(unreachable_code)]
    AudioState {
        master_volume: 50,
        master_muted: false,
        devices: Vec::new(),
        sessions: Vec::new(),
        equalizer_backend: "ProfileOnly".to_string(),
        equalizer_available: false,
        active_eq_profile_id: active_eq_profile_id.to_string(),
        eq_profiles: eq_profiles.to_vec(),
    }
}

pub fn set_master_volume(volume: i32, muted: bool) -> Result<(), String> {
    let v = volume.clamp(0, 100);
    #[cfg(target_os = "windows")]
    {
        return windows::set_master_volume(v, muted);
    }
    #[cfg(target_os = "linux")]
    {
        return linux::set_master_volume(v, muted);
    }
    #[cfg(target_os = "macos")]
    {
        return macos::set_master_volume(v, muted);
    }
    #[allow(unreachable_code)]
    Ok(())
}

pub fn set_default_device(device_id: &str) -> Result<(), String> {
    #[cfg(target_os = "windows")]
    {
        return windows::set_default_device(device_id);
    }
    #[cfg(target_os = "linux")]
    {
        return linux::set_default_device(device_id);
    }
    #[cfg(target_os = "macos")]
    {
        return macos::set_default_device(device_id);
    }
    #[allow(unreachable_code)]
    Ok(())
}

pub fn set_session_volume(session_id: &str, volume: i32, muted: bool) -> Result<(), String> {
    let v = volume.clamp(0, 100);
    #[cfg(target_os = "windows")]
    {
        return windows::set_session_volume(session_id, v, muted);
    }
    #[cfg(target_os = "linux")]
    {
        return linux::set_session_volume(session_id, v, muted);
    }
    #[cfg(target_os = "macos")]
    {
        return macos::set_session_volume(session_id, v, muted);
    }
    #[allow(unreachable_code)]
    Ok(())
}

pub fn apply_eq_bands(bands: &[i32]) -> Result<bool, String> {
    #[cfg(target_os = "windows")]
    {
        return windows::apply_eq_bands(bands);
    }
    #[cfg(target_os = "linux")]
    {
        return linux::apply_eq_bands(bands);
    }
    #[cfg(target_os = "macos")]
    {
        return macos::apply_eq_bands(bands);
    }
    #[allow(unreachable_code)]
    Ok(false)
}
