use super::{AudioDeviceInfo, AudioState};
use crate::state::EqProfile;
use std::ffi::c_void;
use std::process::Command;

// ---- Minimal CoreAudio / CoreFoundation FFI (no extra crates) ----
#[repr(C)]
struct PropertyAddress {
    selector: u32,
    scope: u32,
    element: u32,
}

#[link(name = "CoreAudio", kind = "framework")]
extern "C" {
    fn AudioObjectGetPropertyDataSize(
        id: u32,
        addr: *const PropertyAddress,
        qual_size: u32,
        qual: *const c_void,
        size: *mut u32,
    ) -> i32;
    fn AudioObjectGetPropertyData(
        id: u32,
        addr: *const PropertyAddress,
        qual_size: u32,
        qual: *const c_void,
        size: *mut u32,
        data: *mut c_void,
    ) -> i32;
    fn AudioObjectSetPropertyData(
        id: u32,
        addr: *const PropertyAddress,
        qual_size: u32,
        qual: *const c_void,
        size: u32,
        data: *const c_void,
    ) -> i32;
}

#[link(name = "CoreFoundation", kind = "framework")]
extern "C" {
    fn CFStringGetCString(s: *const c_void, buf: *mut u8, size: isize, enc: u32) -> u8;
    fn CFRelease(cf: *const c_void);
}

const SYSTEM_OBJECT: u32 = 1;
const K_DEVICES: u32 = 0x6465_7623; // 'dev#'
const K_DEFAULT_OUT: u32 = 0x644F_7574; // 'dOut'
const K_STREAMS: u32 = 0x7374_6D23; // 'stm#'
const K_NAME: u32 = 0x6C6E_616D; // 'lnam'
const SCOPE_GLOBAL: u32 = 0x676C_6F62; // 'glob'
const SCOPE_OUTPUT: u32 = 0x6F75_7470; // 'outp'
const SCOPE_INPUT: u32 = 0x696E_7074; // 'inpt'
const UTF8: u32 = 0x0800_0100;

fn addr(selector: u32, scope: u32) -> PropertyAddress {
    PropertyAddress { selector, scope, element: 0 }
}

fn device_ids() -> Vec<u32> {
    let a = addr(K_DEVICES, SCOPE_GLOBAL);
    let mut size: u32 = 0;
    unsafe {
        if AudioObjectGetPropertyDataSize(SYSTEM_OBJECT, &a, 0, std::ptr::null(), &mut size) != 0 || size == 0 {
            return Vec::new();
        }
        let mut ids = vec![0u32; size as usize / 4];
        if AudioObjectGetPropertyData(SYSTEM_OBJECT, &a, 0, std::ptr::null(), &mut size, ids.as_mut_ptr() as *mut c_void) != 0 {
            return Vec::new();
        }
        ids
    }
}

fn stream_count(id: u32, scope: u32) -> usize {
    let a = addr(K_STREAMS, scope);
    let mut size: u32 = 0;
    unsafe {
        if AudioObjectGetPropertyDataSize(id, &a, 0, std::ptr::null(), &mut size) != 0 {
            return 0;
        }
    }
    size as usize / 4
}

fn device_name(id: u32) -> String {
    let a = addr(K_NAME, SCOPE_GLOBAL);
    let mut cf: *const c_void = std::ptr::null();
    let mut size = std::mem::size_of::<*const c_void>() as u32;
    unsafe {
        if AudioObjectGetPropertyData(id, &a, 0, std::ptr::null(), &mut size, &mut cf as *mut _ as *mut c_void) != 0 || cf.is_null() {
            return format!("Aygıt {}", id);
        }
        let mut buf = [0u8; 256];
        let ok = CFStringGetCString(cf, buf.as_mut_ptr(), buf.len() as isize, UTF8);
        CFRelease(cf);
        if ok == 0 {
            return format!("Aygıt {}", id);
        }
        let end = buf.iter().position(|&b| b == 0).unwrap_or(buf.len());
        String::from_utf8_lossy(&buf[..end]).to_string()
    }
}

fn default_output() -> u32 {
    let a = addr(K_DEFAULT_OUT, SCOPE_GLOBAL);
    let mut id: u32 = 0;
    let mut size = 4u32;
    unsafe {
        AudioObjectGetPropertyData(SYSTEM_OBJECT, &a, 0, std::ptr::null(), &mut size, &mut id as *mut _ as *mut c_void);
    }
    id
}

fn osascript(script: &str) -> String {
    Command::new("osascript")
        .args(["-e", script])
        .output()
        .map(|o| String::from_utf8_lossy(&o.stdout).trim().to_string())
        .unwrap_or_default()
}

pub fn get_state(active_eq_profile_id: &str, eq_profiles: &[EqProfile]) -> AudioState {
    let master_volume = osascript("output volume of (get volume settings)")
        .parse::<i32>()
        .map(|v| v.clamp(0, 100))
        .unwrap_or(50);
    let master_muted = osascript("output muted of (get volume settings)") == "true";

    let def = default_output();
    let mut devices = Vec::new();
    for id in device_ids() {
        let out = stream_count(id, SCOPE_OUTPUT) > 0;
        let inp = stream_count(id, SCOPE_INPUT) > 0;
        if !out && !inp {
            continue;
        }
        devices.push(AudioDeviceInfo {
            id: id.to_string(),
            name: device_name(id),
            is_default: out && id == def,
            is_input: !out && inp,
        });
    }

    AudioState {
        master_volume,
        master_muted,
        devices,
        // macOS has no public per-application volume API; the mixer stays empty.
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
        volume.clamp(0, 100),
        if muted { "true" } else { "false" }
    );
    Command::new("osascript")
        .args(["-e", &script])
        .output()
        .map_err(|e| e.to_string())?;
    Ok(())
}

pub fn set_default_device(device_id: &str) -> Result<(), String> {
    let id: u32 = device_id.parse().map_err(|_| "Geçersiz aygıt kimliği".to_string())?;
    let a = addr(K_DEFAULT_OUT, SCOPE_GLOBAL);
    let status = unsafe {
        AudioObjectSetPropertyData(SYSTEM_OBJECT, &a, 0, std::ptr::null(), 4, &id as *const _ as *const c_void)
    };
    if status == 0 {
        Ok(())
    } else {
        Err(format!("Çıkış aygıtı değiştirilemedi (CoreAudio {})", status))
    }
}

pub fn set_session_volume(_session_id: &str, _volume: i32, _muted: bool) -> Result<(), String> {
    Err("macOS uygulama bazlı ses seviyesini desteklemez".to_string())
}

pub fn apply_eq_bands(_bands: &[i32]) -> Result<bool, String> {
    // 10-band EQ needs a system-wide audio driver on macOS; not available yet.
    Ok(false)
}
