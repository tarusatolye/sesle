import { invoke } from "@tauri-apps/api/core";
import type {
  AudioAppRuleItem,
  AudioPresetItem,
  AudioState,
  HotkeyBinding,
  SesleConfig,
  SesleSettings
} from "../types/sesle";

function isTauriRuntime(): boolean {
  return typeof window !== "undefined" && "__TAURI_INTERNALS__" in window;
}

const FALLBACK_CONFIG: SesleConfig = {
  settings: {
    language: "tr",
    theme: "dark",
    startAtLogin: false,
    startInTray: true,
    showTrayIcon: true,
    minimizeToTray: true,
    autoHideFlyout: true,
    showBrieflyOnLevelChange: true,
    enableHotkeys: false,
    enableAppRules: true,
    equalizerEnabled: true,
    flyoutOpacity: 96,
    trayScrollStep: 2,
    showMasterInFlyout: true,
    showDevicesInFlyout: true,
    showAppsInFlyout: true,
    showEqInFlyout: true
  },
  activeEqProfileId: "flat",
  activePresetId: "balanced",
  eqProfiles: [
    { id: "flat", name: "Düz", bands: [0, 0, 0, 0, 0, 0, 0, 0, 0, 0] },
    { id: "bass", name: "Derin Bas", bands: [6, 5, 3, 1, 0, 0, 1, 2, 2, 1] },
    { id: "vocal", name: "Net Vokal", bands: [-2, -1, 0, 2, 4, 4, 3, 1, 0, -1] },
    { id: "clarity", name: "Oyun / Netlik", bands: [2, 1, -1, -1, 1, 3, 4, 4, 3, 2] }
  ],
  presets: [
    { id: "balanced", name: "Dengeli", masterVolume: 50, applyVolume: true, eqProfileId: "flat" },
    { id: "music", name: "Müzik", masterVolume: 75, applyVolume: true, eqProfileId: "bass" }
  ],
  appRules: [],
  hotkeys: []
};

export async function getConfig(): Promise<SesleConfig> {
  if (!isTauriRuntime()) return FALLBACK_CONFIG;
  return invoke<SesleConfig>("get_config");
}

export async function getSettings(): Promise<SesleSettings> {
  if (!isTauriRuntime()) return FALLBACK_CONFIG.settings;
  return invoke<SesleSettings>("get_settings");
}

export async function updateSettings(settings: SesleSettings): Promise<SesleSettings> {
  if (!isTauriRuntime()) return settings;
  return invoke<SesleSettings>("update_settings", { settings });
}

export async function saveFullConfig(config: SesleConfig): Promise<SesleConfig> {
  if (!isTauriRuntime()) return config;
  return invoke<SesleConfig>("save_full_config", { config });
}

export async function updatePresets(presets: AudioPresetItem[]): Promise<AudioPresetItem[]> {
  if (!isTauriRuntime()) return presets;
  return invoke<AudioPresetItem[]>("update_presets", { presets });
}

export async function updateAppRules(rules: AudioAppRuleItem[]): Promise<AudioAppRuleItem[]> {
  if (!isTauriRuntime()) return rules;
  return invoke<AudioAppRuleItem[]>("update_app_rules", { rules });
}

export async function updateHotkeys(hotkeys: HotkeyBinding[]): Promise<HotkeyBinding[]> {
  if (!isTauriRuntime()) return hotkeys;
  return invoke<HotkeyBinding[]>("update_hotkeys", { hotkeys });
}

export async function getAudioState(): Promise<AudioState> {
  if (!isTauriRuntime()) {
    return {
      masterVolume: 64,
      masterMuted: false,
      devices: [{ id: "coreaudio-default", name: "MacBook Pro Hoparlör", isDefault: true, isInput: false }],
      sessions: [],
      equalizerBackend: "CoreAudio",
      equalizerAvailable: true,
      activeEqProfileId: "flat",
      eqProfiles: FALLBACK_CONFIG.eqProfiles
    };
  }
  return invoke<AudioState>("get_audio_state");
}

export async function setMasterVolume(volume: number, muted: boolean): Promise<void> {
  if (!isTauriRuntime()) return;
  await invoke("set_master_volume", { volume, muted });
}

export async function setDefaultOutputDevice(deviceId: string): Promise<void> {
  if (!isTauriRuntime()) return;
  await invoke("set_default_device", { deviceId });
}

export async function setSessionVolume(sessionId: string, volume: number, muted: boolean): Promise<void> {
  if (!isTauriRuntime()) return;
  await invoke("set_session_volume", { sessionId, volume, muted });
}

export async function saveEqProfile(profileId: string, bands: number[]): Promise<AudioState> {
  if (!isTauriRuntime()) return getAudioState();
  return invoke<AudioState>("set_eq_profile", { profileId, bands });
}

export async function applyPreset(presetId: string): Promise<AudioState> {
  if (!isTauriRuntime()) return getAudioState();
  return invoke<AudioState>("apply_preset", { presetId });
}

export async function openMainWindow(): Promise<void> {
  if (!isTauriRuntime()) return;
  await invoke("open_main_window");
}

export async function hideFlyout(): Promise<void> {
  if (!isTauriRuntime()) return;
  await invoke("hide_flyout");
}

export async function openSystemSoundSettings(): Promise<void> {
  if (!isTauriRuntime()) return;
  await invoke("open_system_sound_settings");
}
