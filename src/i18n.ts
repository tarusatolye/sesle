import type { LanguageId } from "./types/sesle";

const TR: Record<string, string> = {
  appTitle: "Sesle",
  appSubtitle: "Sistem ses mikseri, çıkış cihazları ve 10-bant ekolayzır",
  navMixer: "Ses Mikseri",
  navEq: "10-Bant EQ",
  navSettings: "Ayarlar",
  navAbout: "Hakkında",
  masterVolume: "Ana Ses",
  outputDevice: "Çıkış Cihazı",
  appMixer: "Uygulama Sesleri",
  noSessions: "Şu anda aktif uygulama ses oturumu bulunmuyor.",
  refresh: "Yenile",
  equalizer: "10-Bant Ekolayzır",
  eqFlat: "Sıfırla",
  eqConnectedNote: "Equalizer APO bağlı — değişiklikler sistem genelinde uygulanır.",
  eqUnavailableNote:
    "Canlı sistem geneli EQ için Windows'ta Equalizer APO (veya Linux'ta PipeWire) gerekir; profiller burada kaydedilir.",
  themeLabel: "Tema",
  languageLabel: "Dil",
  startupLabel: "Sistem başlangıcında Sesle'yi başlat",
  minimizeTrayLabel: "Pencere kapatıldığında sistem tepsisine küçült",
  aboutDesc:
    "Sesle; Windows (WASAPI + Equalizer APO), Linux (PipeWire) ve macOS (CoreAudio) için bağımsız ses kontrolü ve 10-bant ekolayzır uygulamasıdır."
};

const EN: Record<string, string> = {
  appTitle: "Sesle",
  appSubtitle: "System audio mixer, output switching, and 10-band equalizer",
  navMixer: "Audio Mixer",
  navEq: "10-Band EQ",
  navSettings: "Settings",
  navAbout: "About",
  masterVolume: "Master Volume",
  outputDevice: "Output Device",
  appMixer: "Application Mixer",
  noSessions: "No active application audio sessions found.",
  refresh: "Refresh",
  equalizer: "10-Band Equalizer",
  eqFlat: "Reset",
  eqConnectedNote: "Equalizer APO linked — changes apply system-wide.",
  eqUnavailableNote:
    "System-wide EQ requires Equalizer APO on Windows (or PipeWire on Linux); profiles are persisted locally.",
  themeLabel: "Theme",
  languageLabel: "Language",
  startupLabel: "Start Sesle at login",
  minimizeTrayLabel: "Minimize to tray when window is closed",
  aboutDesc:
    "Sesle is a standalone cross-platform audio mixer, playback switcher, and 10-band equalizer built for Tarus."
};

export function t(lang: LanguageId, key: string): string {
  const dict = lang === "en" ? EN : TR;
  return dict[key] ?? key;
}
