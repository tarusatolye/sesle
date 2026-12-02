import React from "react";
import { t } from "../i18n";
import type { LanguageId, SesleSettings, ThemeId } from "../types/sesle";

const THEMES: Array<{ id: ThemeId; label: string; color: string }> = [
  { id: "system", label: "Sistem", color: "#475569" },
  { id: "dark", label: "Tarus Koyu", color: "#2563eb" },
  { id: "light", label: "Tarus Açık", color: "#f8fafc" },
  { id: "emerald", label: "Zümrüt", color: "#10b981" },
  { id: "amethyst", label: "Ametist", color: "#8b5cf6" },
  { id: "amber", label: "Kehribar", color: "#f59e0b" },
  { id: "rose", label: "Gül", color: "#f43f5e" },
  { id: "ocean", label: "Okyanus", color: "#0ea5e9" },
  { id: "cyber", label: "Siber", color: "#06b6d4" },
  { id: "coffee", label: "Kahve", color: "#c08457" }
];

interface Props {
  lang: LanguageId;
  settings: SesleSettings;
  onChange: (next: SesleSettings) => void;
}

export const SettingsPanel: React.FC<Props> = ({ lang, settings, onChange }) => {
  return (
    <div style={{ display: "flex", flexDirection: "column", gap: 14 }}>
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
          <div style={{ display: "grid", gridTemplateColumns: "repeat(5, 1fr)", gap: 6 }}>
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

      <div className="card" style={{ display: "flex", flexDirection: "column", gap: 12 }}>
        <div style={{ display: "flex", justifyContent: "space-between", alignItems: "center" }}>
          <span>{t(lang, "startupLabel")}</span>
          <button
            type="button"
            className={`switch ${settings.startAtLogin ? "on" : ""}`}
            onClick={() => onChange({ ...settings, startAtLogin: !settings.startAtLogin })}
          >
            <span className="switch-knob" />
          </button>
        </div>

        <div style={{ display: "flex", justifyContent: "space-between", alignItems: "center" }}>
          <span>{t(lang, "minimizeTrayLabel")}</span>
          <button
            type="button"
            className={`switch ${settings.minimizeToTray ? "on" : ""}`}
            onClick={() => onChange({ ...settings, minimizeToTray: !settings.minimizeToTray })}
          >
            <span className="switch-knob" />
          </button>
        </div>
      </div>
    </div>
  );
};
