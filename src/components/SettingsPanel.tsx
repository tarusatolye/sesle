import React from "react";
import { t } from "../i18n";
import type { LanguageId, SesleSettings, ThemeId } from "../types/sesle";

const THEMES: Array<{ id: ThemeId; label: string; color: string }> = [
  { id: "system", label: "Sistem", color: "#475569" },
  { id: "dark", label: "Tarus Koyu", color: "#2894b8" },
  { id: "light", label: "Tarus Açık", color: "#f8fafc" }
];

interface Props {
  lang: LanguageId;
  settings: SesleSettings;
  onChange: (next: SesleSettings) => void;
}

export const SettingsPanel: React.FC<Props> = ({ lang, settings, onChange }) => {
  const isTr = lang === "tr";

  const toggle = (key: keyof SesleSettings, label: string) => (
    <div style={{ display: "flex", justifyContent: "space-between", alignItems: "center" }}>
      <span>{label}</span>
      <button
        type="button"
        className={`switch ${settings[key] ? "on" : ""}`}
        onClick={() => onChange({ ...settings, [key]: !settings[key] })}
      >
        <span className="switch-knob" />
      </button>
    </div>
  );

  return (
    <div style={{ display: "flex", flexDirection: "column", gap: 14 }}>
      <div className="card" style={{ display: "flex", flexDirection: "column", gap: 12 }}>
        <div style={{ fontWeight: 600, fontSize: 13.5, color: "var(--text-strong)" }}>
          {isTr ? "Uygulama davranışı" : "Application Behavior"}
        </div>

        {toggle("startAtLogin", isTr ? "Sistemle birlikte başlat" : "Start at login")}
        {toggle("startInTray", isTr ? "Sistem tepsisinde başlat" : "Start minimized in tray")}
        {toggle("minimizeToTray", isTr ? "Kapatınca simge durumuna küçült" : "Minimize to tray on close")}
        {toggle("autoHideFlyout", isTr ? "Tepsiden açıldığında dışarı tıklayınca otomatik gizle" : "Auto-hide flyout on focus loss")}
        {toggle("showBrieflyOnLevelChange", isTr ? "Seviyeler değiştiğinde Sesle bildirimini kısaca göster" : "Show OSD briefly on volume change")}

        <div style={{ display: "flex", flexDirection: "column", gap: 6, marginTop: 4 }}>
          <div style={{ display: "flex", justifyContent: "space-between", fontSize: 12.5 }}>
            <span>{isTr ? "Tepsi İkonu Scroll Adımı" : "Tray Icon Scroll Step"}</span>
            <span style={{ color: "var(--accent)", fontWeight: 600 }}>{settings.trayScrollStep}%</span>
          </div>
          <input
            type="range"
            min={1}
            max={20}
            value={settings.trayScrollStep}
            onChange={(e) => onChange({ ...settings, trayScrollStep: Number(e.target.value) })}
          />
        </div>
      </div>

      <div className="card" style={{ display: "flex", flexDirection: "column", gap: 12 }}>
        <div style={{ fontWeight: 600, fontSize: 13.5, color: "var(--text-strong)" }}>
          {isTr ? "Tepsi Penceresi Görünümü" : "Tray Flyout"}
        </div>
        {toggle("showMasterInFlyout", isTr ? "Ana ses çubuğunu göster" : "Show master volume")}
        {toggle("showDevicesInFlyout", isTr ? "Çıkış cihazı seçicisini göster" : "Show output device selector")}
        {toggle("showEqInFlyout", isTr ? "Hızlı EQ profillerini göster" : "Show quick EQ presets")}
        {toggle("showAppsInFlyout", isTr ? "Uygulama mikserini göster" : "Show app mixer")}

        <div style={{ display: "flex", flexDirection: "column", gap: 6, marginTop: 4 }}>
          <div style={{ display: "flex", justifyContent: "space-between", fontSize: 12.5 }}>
            <span>{isTr ? "Pencere Opaklığı" : "Flyout Opacity"}</span>
            <span style={{ color: "var(--accent)", fontWeight: 600 }}>{settings.flyoutOpacity}%</span>
          </div>
          <input
            type="range"
            min={60}
            max={100}
            value={settings.flyoutOpacity}
            onChange={(e) => onChange({ ...settings, flyoutOpacity: Number(e.target.value) })}
          />
        </div>
      </div>

      <div className="card" style={{ display: "flex", flexDirection: "column", gap: 12 }}>
        <div style={{ display: "flex", justifyContent: "space-between", alignItems: "center" }}>
          <span style={{ fontWeight: 500 }}>{t(lang, "languageLabel")}</span>
          <select
            className="tarus-select"
            value={settings.language}
            onChange={(e) => onChange({ ...settings, language: e.target.value as LanguageId })}
          >
            <option value="tr">Türkçe</option>
            <option value="en">English</option>
          </select>
        </div>

        <div>
          <div style={{ fontWeight: 500, marginBottom: 8 }}>{t(lang, "themeLabel")}</div>
          <div style={{ display: "grid", gridTemplateColumns: "repeat(3, 1fr)", gap: 6 }}>
            {THEMES.map((th) => {
              const active = settings.theme === th.id;
              return (
                <button
                  key={th.id}
                  type="button"
                  className="card"
                  onClick={() => onChange({ ...settings, theme: th.id })}
                  style={{
                    padding: "8px 10px",
                    cursor: "pointer",
                    display: "flex",
                    alignItems: "center",
                    gap: 7,
                    borderColor: active ? "var(--accent)" : "var(--border-subtle)",
                    background: active ? "var(--accent-soft)" : "var(--bg-input)"
                  }}
                >
                  <span
                    style={{
                      width: 11,
                      height: 11,
                      borderRadius: "50%",
                      background: th.color,
                      border: "1px solid var(--border-strong)",
                      flexShrink: 0
                    }}
                  />
                  <span style={{ fontSize: 11.5, color: "var(--text-primary)" }}>{th.label}</span>
                </button>
              );
            })}
          </div>
        </div>
      </div>
    </div>
  );
};
