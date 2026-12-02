import { invoke } from "@tauri-apps/api/core";
import type { AudioState, SesleSettings } from "../types/sesle";

function isTauriRuntime(): boolean {
  return typeof window !== "undefined" && "__TAURI_INTERNALS__" in window;
}

const FALLBACK_SETTINGS: SesleSettings = {
  language: "tr",
  theme: "dark",
  startAtLogin: false,
  minimizeToTray: true
};

export async function getSettings(): Promise<SesleSettings> {
  if (!isTauriRuntime()) return FALLBACK_SETTINGS;
  return invoke<SesleSettings>("get_settings");
}

export async function updateSettings(settings: SesleSettings): Promise<SesleSettings> {
  if (!isTauriRuntime()) return settings;
  return invoke<SesleSettings>("update_settings", { settings });
}

export async function getAudioState(): Promise<AudioState> {
  if (!isTauriRuntime()) {
    return {
      masterVolume: 64,
      masterMuted: false,
      devices: [{ id: "default", name: "Hoparlör (Realtek Audio)", isDefault: true, isInput: false }],
      sessions: [],
      equalizerBackend: "ProfileOnly",
      equalizerAvailable: false,
      activeEqProfileId: "flat",
      eqProfiles: [
        { id: "flat", name: "Düz", bands: [0, 0, 0, 0, 0, 0, 0, 0, 0, 0] },
        { id: "bass", name: "Derin Bas", bands: [6, 5, 3, 1, 0, 0, 1, 2, 2, 1] },
        { id: "vocal", name: "Net Vokal", bands: [-2, -1, 0, 2, 4, 4, 3, 1, 0, -1] }
      ]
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
