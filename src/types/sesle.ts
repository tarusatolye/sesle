export type ThemeId = "system" | "dark" | "light";
export type LanguageId = "tr" | "en";

export interface AudioDeviceInfo {
  id: string;
  name: string;
  isDefault: boolean;
  isInput: boolean;
}

export interface AudioAppSession {
  id: string;
  name: string;
  processId: number;
  volume: number;
  muted: boolean;
}

export interface EqProfile {
  id: string;
  name: string;
  bands: number[];
}

export interface AudioPresetItem {
  id: string;
  name: string;
  masterVolume: number;
  applyVolume: boolean;
  eqProfileId: string;
}

export interface AudioAppRuleItem {
  id: string;
  enabled: boolean;
  processName: string;
  applyEq: boolean;
  eqProfileId: string;
  customBands: number[];
  applyVolume: boolean;
  volume: number;
}

export interface HotkeyBinding {
  action: string;
  shortcut: string;
  enabled: boolean;
  step: number;
}

export interface AudioState {
  masterVolume: number;
  masterMuted: boolean;
  devices: AudioDeviceInfo[];
  sessions: AudioAppSession[];
  equalizerBackend: string;
  equalizerAvailable: boolean;
  activeEqProfileId: string;
  eqProfiles: EqProfile[];
}

export interface SesleSettings {
  language: LanguageId;
  theme: ThemeId;
  startAtLogin: boolean;
  startInTray: boolean;
  showTrayIcon: boolean;
  minimizeToTray: boolean;
  autoHideFlyout: boolean;
  showBrieflyOnLevelChange: boolean;
  enableHotkeys: boolean;
  enableAppRules: boolean;
  equalizerEnabled: boolean;
  flyoutOpacity: number;
  trayScrollStep: number;
  showMasterInFlyout: boolean;
  showDevicesInFlyout: boolean;
  showAppsInFlyout: boolean;
  showEqInFlyout: boolean;
}

export interface SesleConfig {
  settings: SesleSettings;
  activeEqProfileId: string;
  activePresetId: string;
  eqProfiles: EqProfile[];
  presets: AudioPresetItem[];
  appRules: AudioAppRuleItem[];
  hotkeys: HotkeyBinding[];
}
