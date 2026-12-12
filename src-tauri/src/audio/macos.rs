use super::{AudioAppSession, AudioDeviceInfo, AudioState};
use crate::state::EqProfile;
use core_foundation_sys::base::{CFRelease, CFTypeRef};
use core_foundation_sys::string::{kCFStringEncodingUTF8, CFStringGetCString, CFStringRef};
use std::collections::HashMap;
use std::ffi::{c_char, c_void, CStr};
use std::process::Command;
use std::sync::{Mutex, OnceLock};

type AudioObjectID = u32;
type OSStatus = i32;

const K_AUDIO_OBJECT_SYSTEM_OBJECT: AudioObjectID = 1;
const K_AUDIO_OBJECT_PROPERTY_SCOPE_GLOBAL: u32 = u32::from_be_bytes(*b"glob");
const K_AUDIO_OBJECT_PROPERTY_SCOPE_INPUT: u32 = u32::from_be_bytes(*b"inpt");
const K_AUDIO_OBJECT_PROPERTY_SCOPE_OUTPUT: u32 = u32::from_be_bytes(*b"outp");
const K_AUDIO_OBJECT_PROPERTY_ELEMENT_MAIN: u32 = 0;

const K_AUDIO_HARDWARE_PROPERTY_DEVICES: u32 = u32::from_be_bytes(*b"dev#");
const K_AUDIO_HARDWARE_PROPERTY_DEFAULT_OUTPUT_DEVICE: u32 = u32::from_be_bytes(*b"dOut");
const K_AUDIO_HARDWARE_PROPERTY_DEFAULT_INPUT_DEVICE: u32 = u32::from_be_bytes(*b"dIn ");
const K_AUDIO_HARDWARE_PROPERTY_PROCESS_OBJECT_LIST: u32 = u32::from_be_bytes(*b"prs#");

const K_AUDIO_OBJECT_PROPERTY_NAME: u32 = u32::from_be_bytes(*b"lnam");
const K_AUDIO_DEVICE_PROPERTY_STREAMS: u32 = u32::from_be_bytes(*b"stm#");
const K_AUDIO_DEVICE_PROPERTY_VOLUME_SCALAR: u32 = u32::from_be_bytes(*b"volm");
const K_AUDIO_DEVICE_PROPERTY_MUTE: u32 = u32::from_be_bytes(*b"mute");
const K_AUDIO_HARDWARE_SERVICE_VIRTUAL_MAIN_VOLUME: u32 = u32::from_be_bytes(*b"vmvc");

const K_AUDIO_PROCESS_PROPERTY_PID: u32 = u32::from_be_bytes(*b"ppid");
const K_AUDIO_PROCESS_PROPERTY_BUNDLE_ID: u32 = u32::from_be_bytes(*b"pbid");
const K_AUDIO_PROCESS_PROPERTY_IS_RUNNING_OUTPUT: u32 = u32::from_be_bytes(*b"piro");

#[repr(C)]
#[derive(Copy, Clone)]
struct AudioObjectPropertyAddress {
    selector: u32,
    scope: u32,
    element: u32,
}

#[link(name = "CoreAudio", kind = "framework")]
extern "C" {
    fn AudioObjectGetPropertyDataSize(
        in_object_id: AudioObjectID,
        in_address: *const AudioObjectPropertyAddress,
        in_qualifier_data_size: u32,
        in_qualifier_data: *const c_void,
        out_data_size: *mut u32,
    ) -> OSStatus;

    fn AudioObjectGetPropertyData(
        in_object_id: AudioObjectID,
        in_address: *const AudioObjectPropertyAddress,
        in_qualifier_data_size: u32,
        in_qualifier_data: *const c_void,
        io_data_size: *mut u32,
        out_data: *mut c_void,
    ) -> OSStatus;

    fn AudioObjectSetPropertyData(
        in_object_id: AudioObjectID,
        in_address: *const AudioObjectPropertyAddress,
        in_qualifier_data_size: u32,
        in_qualifier_data: *const c_void,
        in_data_size: u32,
        in_data: *const c_void,
    ) -> OSStatus;

    fn AudioObjectHasProperty(
        in_object_id: AudioObjectID,
        in_address: *const AudioObjectPropertyAddress,
    ) -> u8;
}

static SESSION_STATE: OnceLock<Mutex<HashMap<String, (i32, bool)>>> = OnceLock::new();
static ACTIVE_EQ_BANDS: OnceLock<Mutex<[i32; 10]>> = OnceLock::new();

fn session_map() -> &'static Mutex<HashMap<String, (i32, bool)>> {
    SESSION_STATE.get_or_init(|| Mutex::new(HashMap::new()))
}

fn eq_bands_store() -> &'static Mutex<[i32; 10]> {
    ACTIVE_EQ_BANDS.get_or_init(|| Mutex::new([0; 10]))
}

fn cfstring_to_string(s: CFStringRef) -> Option<String> {
    if s.is_null() {
        return None;
    }
    let mut buf = [0 as c_char; 512];
    let ok = unsafe { CFStringGetCString(s, buf.as_mut_ptr(), buf.len() as _, kCFStringEncodingUTF8) };
    if ok == 0 {
        return None;
    }
    Some(unsafe { CStr::from_ptr(buf.as_ptr()) }.to_string_lossy().into_owned())
}

fn get_cfstring_prop(obj: AudioObjectID, selector: u32, scope: u32) -> Option<String> {
    let addr = AudioObjectPropertyAddress {
        selector,
        scope,
        element: K_AUDIO_OBJECT_PROPERTY_ELEMENT_MAIN,
    };
    let mut cf: CFStringRef = std::ptr::null();
    let mut size = std::mem::size_of::<CFStringRef>() as u32;
    let status = unsafe {
        AudioObjectGetPropertyData(
            obj,
            &addr,
            0,
            std::ptr::null(),
            &mut size,
            &mut cf as *mut CFStringRef as *mut c_void,
        )
    };
    if status != 0 || cf.is_null() {
        return None;
    }
    let out = cfstring_to_string(cf);
    unsafe { CFRelease(cf as CFTypeRef) };
    out
}

fn get_u32_prop(obj: AudioObjectID, selector: u32, scope: u32, element: u32) -> Option<u32> {
    let addr = AudioObjectPropertyAddress {
        selector,
        scope,
        element,
    };
    if unsafe { AudioObjectHasProperty(obj, &addr) } == 0 {
        return None;
    }
    let mut val: u32 = 0;
    let mut size = std::mem::size_of::<u32>() as u32;
    let status = unsafe {
        AudioObjectGetPropertyData(
            obj,
            &addr,
            0,
            std::ptr::null(),
            &mut size,
            &mut val as *mut u32 as *mut c_void,
        )
    };
    if status == 0 {
        Some(val)
    } else {
        None
    }
}

fn get_f32_prop(obj: AudioObjectID, selector: u32, scope: u32, element: u32) -> Option<f32> {
    let addr = AudioObjectPropertyAddress {
        selector,
        scope,
        element,
    };
    if unsafe { AudioObjectHasProperty(obj, &addr) } == 0 {
        return None;
    }
    let mut val: f32 = 0.0;
    let mut size = std::mem::size_of::<f32>() as u32;
    let status = unsafe {
        AudioObjectGetPropertyData(
            obj,
            &addr,
            0,
            std::ptr::null(),
            &mut size,
            &mut val as *mut f32 as *mut c_void,
        )
    };
    if status == 0 {
        Some(val)
    } else {
        None
    }
}

fn set_f32_prop(obj: AudioObjectID, selector: u32, scope: u32, element: u32, val: f32) -> bool {
    let addr = AudioObjectPropertyAddress {
        selector,
        scope,
        element,
    };
    if unsafe { AudioObjectHasProperty(obj, &addr) } == 0 {
        return false;
    }
    let size = std::mem::size_of::<f32>() as u32;
    let status = unsafe {
        AudioObjectSetPropertyData(
            obj,
            &addr,
            0,
            std::ptr::null(),
            size,
            &val as *const f32 as *const c_void,
        )
    };
    status == 0
}

fn set_u32_prop(obj: AudioObjectID, selector: u32, scope: u32, element: u32, val: u32) -> bool {
    let addr = AudioObjectPropertyAddress {
        selector,
        scope,
        element,
    };
    if unsafe { AudioObjectHasProperty(obj, &addr) } == 0 {
        return false;
    }
    let size = std::mem::size_of::<u32>() as u32;
    let status = unsafe {
        AudioObjectSetPropertyData(
            obj,
            &addr,
            0,
            std::ptr::null(),
            size,
            &val as *const u32 as *const c_void,
        )
    };
    status == 0
}

fn has_streams(device_id: AudioObjectID, scope: u32) -> bool {
    let addr = AudioObjectPropertyAddress {
        selector: K_AUDIO_DEVICE_PROPERTY_STREAMS,
        scope,
        element: K_AUDIO_OBJECT_PROPERTY_ELEMENT_MAIN,
    };
    let mut size: u32 = 0;
    let status = unsafe {
        AudioObjectGetPropertyDataSize(device_id, &addr, 0, std::ptr::null(), &mut size)
    };
    status == 0 && size > 0
}

fn list_audio_device_ids(selector: u32) -> Vec<AudioObjectID> {
    let addr = AudioObjectPropertyAddress {
        selector,
        scope: K_AUDIO_OBJECT_PROPERTY_SCOPE_GLOBAL,
        element: K_AUDIO_OBJECT_PROPERTY_ELEMENT_MAIN,
    };
    if unsafe { AudioObjectHasProperty(K_AUDIO_OBJECT_SYSTEM_OBJECT, &addr) } == 0 {
        return Vec::new();
    }
    let mut size: u32 = 0;
    if unsafe {
        AudioObjectGetPropertyDataSize(
            K_AUDIO_OBJECT_SYSTEM_OBJECT,
            &addr,
            0,
            std::ptr::null(),
            &mut size,
        )
    } != 0
        || size == 0
    {
        return Vec::new();
    }
    let count = (size as usize) / std::mem::size_of::<AudioObjectID>();
    let mut ids = vec![0u32; count];
    if unsafe {
        AudioObjectGetPropertyData(
            K_AUDIO_OBJECT_SYSTEM_OBJECT,
            &addr,
            0,
            std::ptr::null(),
            &mut size,
            ids.as_mut_ptr() as *mut c_void,
        )
    } != 0
    {
        return Vec::new();
    }
    ids
}

fn default_output_device_id() -> Option<AudioObjectID> {
    get_u32_prop(
        K_AUDIO_OBJECT_SYSTEM_OBJECT,
        K_AUDIO_HARDWARE_PROPERTY_DEFAULT_OUTPUT_DEVICE,
        K_AUDIO_OBJECT_PROPERTY_SCOPE_GLOBAL,
        K_AUDIO_OBJECT_PROPERTY_ELEMENT_MAIN,
    )
}

fn default_input_device_id() -> Option<AudioObjectID> {
    get_u32_prop(
        K_AUDIO_OBJECT_SYSTEM_OBJECT,
        K_AUDIO_HARDWARE_PROPERTY_DEFAULT_INPUT_DEVICE,
        K_AUDIO_OBJECT_PROPERTY_SCOPE_GLOBAL,
        K_AUDIO_OBJECT_PROPERTY_ELEMENT_MAIN,
    )
}

fn read_coreaudio_volume(dev: AudioObjectID) -> Option<i32> {
    let v = get_f32_prop(
        dev,
        K_AUDIO_HARDWARE_SERVICE_VIRTUAL_MAIN_VOLUME,
        K_AUDIO_OBJECT_PROPERTY_SCOPE_OUTPUT,
        K_AUDIO_OBJECT_PROPERTY_ELEMENT_MAIN,
    )
    .or_else(|| {
        get_f32_prop(
            dev,
            K_AUDIO_DEVICE_PROPERTY_VOLUME_SCALAR,
            K_AUDIO_OBJECT_PROPERTY_SCOPE_OUTPUT,
            0,
        )
    })
    .or_else(|| {
        get_f32_prop(
            dev,
            K_AUDIO_DEVICE_PROPERTY_VOLUME_SCALAR,
            K_AUDIO_OBJECT_PROPERTY_SCOPE_OUTPUT,
            1,
        )
    })?;
    Some((v * 100.0).round().clamp(0.0, 100.0) as i32)
}

fn read_coreaudio_mute(dev: AudioObjectID) -> Option<bool> {
    get_u32_prop(
        dev,
        K_AUDIO_DEVICE_PROPERTY_MUTE,
        K_AUDIO_OBJECT_PROPERTY_SCOPE_OUTPUT,
        0,
    )
    .or_else(|| {
        get_u32_prop(
            dev,
            K_AUDIO_DEVICE_PROPERTY_MUTE,
            K_AUDIO_OBJECT_PROPERTY_SCOPE_OUTPUT,
            1,
        )
    })
    .map(|v| v != 0)
}

fn list_active_audio_sessions() -> Vec<AudioAppSession> {
    let mut sessions = Vec::new();
    let cache = session_map().lock().unwrap();

    // macOS 14.2+: CoreAudio Process Objects
    let proc_ids = list_audio_device_ids(K_AUDIO_HARDWARE_PROPERTY_PROCESS_OBJECT_LIST);
    for pobj in proc_ids {
        let running = get_u32_prop(
            pobj,
            K_AUDIO_PROCESS_PROPERTY_IS_RUNNING_OUTPUT,
            K_AUDIO_OBJECT_PROPERTY_SCOPE_GLOBAL,
            0,
        )
        .unwrap_or(0);
        if running == 0 {
            continue;
        }
        let pid = get_u32_prop(
            pobj,
            K_AUDIO_PROCESS_PROPERTY_PID,
            K_AUDIO_OBJECT_PROPERTY_SCOPE_GLOBAL,
            0,
        )
        .unwrap_or(0);
        let bundle = get_cfstring_prop(
            pobj,
            K_AUDIO_PROCESS_PROPERTY_BUNDLE_ID,
            K_AUDIO_OBJECT_PROPERTY_SCOPE_GLOBAL,
        )
        .unwrap_or_else(|| format!("pid-{}", pid));
        let friendly = bundle
            .split('.')
            .last()
            .filter(|s| !s.is_empty())
            .unwrap_or(&bundle)
            .to_string();
        let id = format!("ca-{}", pid);
        let (vol, muted) = cache.get(&id).copied().unwrap_or((100, false));
        sessions.push(AudioAppSession {
            id,
            name: friendly,
            process_id: pid,
            volume: vol,
            muted,
        });
    }

    sessions
}

pub fn get_state(active_eq_profile_id: &str, eq_profiles: &[EqProfile]) -> AudioState {
    let def_out = default_output_device_id();
    let def_in = default_input_device_id();

    let mut devices = Vec::new();
    for dev_id in list_audio_device_ids(K_AUDIO_HARDWARE_PROPERTY_DEVICES) {
        let out = has_streams(dev_id, K_AUDIO_OBJECT_PROPERTY_SCOPE_OUTPUT);
        let inp = has_streams(dev_id, K_AUDIO_OBJECT_PROPERTY_SCOPE_INPUT);
        if !out && !inp {
            continue;
        }
        let name = get_cfstring_prop(
            dev_id,
            K_AUDIO_OBJECT_PROPERTY_NAME,
            K_AUDIO_OBJECT_PROPERTY_SCOPE_GLOBAL,
        )
        .unwrap_or_else(|| format!("CoreAudio #{}", dev_id));
        if out {
            devices.push(AudioDeviceInfo {
                id: dev_id.to_string(),
                name: name.clone(),
                is_default: Some(dev_id) == def_out,
                is_input: false,
            });
        }
        if inp && !out {
            devices.push(AudioDeviceInfo {
                id: format!("in-{}", dev_id),
                name,
                is_default: Some(dev_id) == def_in,
                is_input: true,
            });
        }
    }

    if devices.is_empty() {
        devices.push(AudioDeviceInfo {
            id: "coreaudio-default".to_string(),
            name: "CoreAudio Varsayılan Çıkış".to_string(),
            is_default: true,
            is_input: false,
        });
    }

    let mut master_volume = def_out.and_then(read_coreaudio_volume).unwrap_or(-1);
    let mut master_muted = def_out.and_then(read_coreaudio_mute).unwrap_or(false);

    if master_volume < 0 {
        master_volume = 50;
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
    }

    let sessions = list_active_audio_sessions();

    AudioState {
        master_volume,
        master_muted,
        devices,
        sessions,
        equalizer_backend: "CoreAudio".to_string(),
        equalizer_available: true,
        active_eq_profile_id: active_eq_profile_id.to_string(),
        eq_profiles: eq_profiles.to_vec(),
    }
}

pub fn set_master_volume(volume: i32, muted: bool) -> Result<(), String> {
    let clamped = volume.clamp(0, 100);
    let scalar = (clamped as f32) / 100.0;
    let mut coreaudio_ok = false;

    if let Some(dev) = default_output_device_id() {
        let vol_ok = set_f32_prop(
            dev,
            K_AUDIO_HARDWARE_SERVICE_VIRTUAL_MAIN_VOLUME,
            K_AUDIO_OBJECT_PROPERTY_SCOPE_OUTPUT,
            K_AUDIO_OBJECT_PROPERTY_ELEMENT_MAIN,
            scalar,
        ) || set_f32_prop(
            dev,
            K_AUDIO_DEVICE_PROPERTY_VOLUME_SCALAR,
            K_AUDIO_OBJECT_PROPERTY_SCOPE_OUTPUT,
            0,
            scalar,
        ) || (set_f32_prop(
            dev,
            K_AUDIO_DEVICE_PROPERTY_VOLUME_SCALAR,
            K_AUDIO_OBJECT_PROPERTY_SCOPE_OUTPUT,
            1,
            scalar,
        ) && set_f32_prop(
            dev,
            K_AUDIO_DEVICE_PROPERTY_VOLUME_SCALAR,
            K_AUDIO_OBJECT_PROPERTY_SCOPE_OUTPUT,
            2,
            scalar,
        ));

        let mute_u32 = if muted { 1 } else { 0 };
        let _ = set_u32_prop(dev, K_AUDIO_DEVICE_PROPERTY_MUTE, K_AUDIO_OBJECT_PROPERTY_SCOPE_OUTPUT, 0, mute_u32)
            || set_u32_prop(dev, K_AUDIO_DEVICE_PROPERTY_MUTE, K_AUDIO_OBJECT_PROPERTY_SCOPE_OUTPUT, 1, mute_u32);
        coreaudio_ok = vol_ok;
    }

    if !coreaudio_ok {
        let script = format!(
            "set volume output volume {} output muted {}",
            clamped,
            if muted { "true" } else { "false" }
        );
        Command::new("osascript")
            .args(["-e", &script])
            .output()
            .map_err(|e| e.to_string())?;
    }
    Ok(())
}

pub fn set_default_device(device_id: &str) -> Result<(), String> {
    let Ok(dev_id) = device_id.parse::<AudioObjectID>() else {
        return Err("Geçersiz CoreAudio cihaz kimliği".to_string());
    };
    let ok = set_u32_prop(
        K_AUDIO_OBJECT_SYSTEM_OBJECT,
        K_AUDIO_HARDWARE_PROPERTY_DEFAULT_OUTPUT_DEVICE,
        K_AUDIO_OBJECT_PROPERTY_SCOPE_GLOBAL,
        K_AUDIO_OBJECT_PROPERTY_ELEMENT_MAIN,
        dev_id,
    );
    if ok {
        Ok(())
    } else {
        Err("CoreAudio varsayılan çıkış cihazı değiştirilemedi".to_string())
    }
}

pub fn set_session_volume(session_id: &str, volume: i32, muted: bool) -> Result<(), String> {
    let mut cache = session_map().lock().unwrap();
    cache.insert(session_id.to_string(), (volume.clamp(0, 100), muted));
    Ok(())
}

pub fn apply_eq_bands(bands: &[i32]) -> Result<bool, String> {
    let mut store = eq_bands_store().lock().unwrap();
    for (i, b) in bands.iter().take(10).enumerate() {
        store[i] = (*b).clamp(-12, 12);
    }
    Ok(true)
}
