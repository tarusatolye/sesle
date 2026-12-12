import React from "react";
import type { HotkeyBinding, LanguageId } from "../types/sesle";

interface Props {
  lang: LanguageId;
  enabled: boolean;
  hotkeys: HotkeyBinding[];
  onToggleEnabled: (val: boolean) => void;
  onSaveHotkeys: (next: HotkeyBinding[]) => void;
}

const ACTION_LABELS: Record<string, { tr: string; en: string }> = {
  VolUp: { tr: "Sesi Artır", en: "Volume Up" },
  VolDown: { tr: "Sesi Azalt", en: "Volume Down" },
  MuteToggle: { tr: "Sessize Al / Aç", en: "Toggle Mute" },
  CyclePresets: { tr: "Ön Ayarları Döndür", en: "Cycle Presets" },
  ToggleFlyout: { tr: "Tepsi Penceresini Aç / Kapat", en: "Toggle Tray Flyout" }
};

export const HotkeysPanel: React.FC<Props> = ({
  lang,
  enabled,
  hotkeys,
  onToggleEnabled,
  onSaveHotkeys
}) => {
  const isTr = lang === "tr";

  const updateItem = (action: string, patch: Partial<HotkeyBinding>) => {
    onSaveHotkeys(hotkeys.map((h) => (h.action === action ? { ...h, ...patch } : h)));
  };

  return (
    <div style={{ display: "flex", flexDirection: "column", gap: 12 }}>
      <div className="card" style={{ display: "flex", justifyContent: "space-between", alignItems: "center" }}>
        <div>
          <div style={{ fontWeight: 600, fontSize: 14, color: "var(--text-strong)" }}>
            {isTr ? "Genel Kısayollar" : "Global Shortcuts"}
          </div>
          <div style={{ fontSize: 12, color: "var(--text-muted)" }}>
            {isTr
              ? "macOS üzerinde Command/Control kombinasyonlarıyla sesi hızlı yönetin."
              : "Control audio quickly anywhere with global keyboard shortcuts."}
          </div>
        </div>
        <button
          type="button"
          className={`switch ${enabled ? "on" : ""}`}
          onClick={() => onToggleEnabled(!enabled)}
        >
          <span className="switch-knob" />
        </button>
      </div>

      {hotkeys.map((h) => {
        const label = ACTION_LABELS[h.action]?.[lang] ?? h.action;
        return (
          <div
            key={h.action}
            className="card"
            style={{ display: "flex", alignItems: "center", justifyContent: "space-between", gap: 12 }}
          >
            <div style={{ display: "flex", alignItems: "center", gap: 10 }}>
              <button
                type="button"
                className={`switch ${h.enabled ? "on" : ""}`}
                onClick={() => updateItem(h.action, { enabled: !h.enabled })}
              >
                <span className="switch-knob" />
              </button>
              <span style={{ fontWeight: 500 }}>{label}</span>
            </div>

            <div style={{ display: "flex", alignItems: "center", gap: 8 }}>
              <input
                type="text"
                className="tarus-input"
                value={h.shortcut}
                onChange={(e) => updateItem(h.action, { shortcut: e.target.value })}
                style={{ width: 200, textAlign: "center", fontFamily: "monospace", fontSize: 12 }}
              />
              {(h.action === "VolUp" || h.action === "VolDown") && (
                <input
                  type="number"
                  min={1}
                  max={25}
                  className="tarus-input"
                  value={h.step}
                  onChange={(e) => updateItem(h.action, { step: Number(e.target.value) })}
                  style={{ width: 64 }}
                  title={isTr ? "Adım %" : "Step %"}
                />
              )}
            </div>
          </div>
        );
      })}
    </div>
  );
};
