import React from "react";
import { Play, Plus, Trash2 } from "lucide-react";
import type { AudioPresetItem, EqProfile, LanguageId } from "../types/sesle";

interface Props {
  lang: LanguageId;
  presets: AudioPresetItem[];
  eqProfiles: EqProfile[];
  activePresetId: string;
  onApply: (presetId: string) => void;
  onSavePresets: (next: AudioPresetItem[]) => void;
}

export const PresetsPanel: React.FC<Props> = ({
  lang,
  presets,
  eqProfiles,
  activePresetId,
  onApply,
  onSavePresets
}) => {
  const isTr = lang === "tr";

  const addPreset = () => {
    const id = `preset_${Date.now()}`;
    onSavePresets([
      ...presets,
      {
        id,
        name: isTr ? "Yeni Ön Ayar" : "New Preset",
        masterVolume: 60,
        applyVolume: true,
        eqProfileId: eqProfiles[0]?.id ?? "flat"
      }
    ]);
  };

  const updateItem = (id: string, patch: Partial<AudioPresetItem>) => {
    onSavePresets(presets.map((p) => (p.id === id ? { ...p, ...patch } : p)));
  };

  const removeItem = (id: string) => {
    onSavePresets(presets.filter((p) => p.id !== id));
  };

  return (
    <div style={{ display: "flex", flexDirection: "column", gap: 12 }}>
      <div style={{ display: "flex", justifyContent: "space-between", alignItems: "center" }}>
        <div>
          <div style={{ fontWeight: 600, fontSize: 15, color: "var(--text-strong)" }}>
            {isTr ? "Ön Ayarlar" : "Presets"}
          </div>
          <div style={{ fontSize: 12, color: "var(--text-muted)" }}>
            {isTr
              ? "Ses düzeyi ve ekolayzır profillerini tek tıkla uygulayın."
              : "Apply saved volume and EQ profiles in one click."}
          </div>
        </div>
        <button type="button" className="btn btn-primary btn-sm" onClick={addPreset}>
          <Plus size={14} />
          <span>{isTr ? "Ön Ayar Ekle" : "Add Preset"}</span>
        </button>
      </div>

      {presets.map((p) => {
        const isActive = p.id === activePresetId;
        return (
          <div
            key={p.id}
            className="card"
            style={{
              display: "flex",
              flexDirection: "column",
              gap: 10,
              borderColor: isActive ? "var(--accent)" : "var(--border-subtle)"
            }}
          >
            <div style={{ display: "flex", alignItems: "center", gap: 8 }}>
              <input
                type="text"
                className="tarus-input"
                value={p.name}
                onChange={(e) => updateItem(p.id, { name: e.target.value })}
                style={{ flex: 1 }}
              />
              <button type="button" className="btn btn-primary btn-sm" onClick={() => onApply(p.id)}>
                <Play size={13} />
                <span>{isTr ? "Şimdi Uygula" : "Apply Now"}</span>
              </button>
              <button
                type="button"
                className="btn btn-sm"
                onClick={() => removeItem(p.id)}
                title={isTr ? "Sil" : "Delete"}
              >
                <Trash2 size={13} />
              </button>
            </div>

            <div style={{ display: "grid", gridTemplateColumns: "1fr 1fr", gap: 12, alignItems: "center" }}>
              <label style={{ display: "flex", flexDirection: "column", gap: 6, fontSize: 12 }}>
                <span style={{ display: "flex", justifyContent: "space-between" }}>
                  <span>
                    <input
                      type="checkbox"
                      checked={p.applyVolume}
                      onChange={(e) => updateItem(p.id, { applyVolume: e.target.checked })}
                      style={{ marginRight: 6 }}
                    />
                    {isTr ? "Hedef Ses" : "Target Volume"}
                  </span>
                  <span style={{ color: "var(--accent)" }}>{p.masterVolume}%</span>
                </span>
                <input
                  type="range"
                  min={0}
                  max={100}
                  value={p.masterVolume}
                  disabled={!p.applyVolume}
                  onChange={(e) => updateItem(p.id, { masterVolume: Number(e.target.value) })}
                />
              </label>

              <label style={{ display: "flex", flexDirection: "column", gap: 6, fontSize: 12 }}>
                <span>{isTr ? "EQ Profili" : "EQ Profile"}</span>
                <select
                  className="tarus-select"
                  value={p.eqProfileId}
                  onChange={(e) => updateItem(p.id, { eqProfileId: e.target.value })}
                >
                  {eqProfiles.map((eq) => (
                    <option key={eq.id} value={eq.id}>
                      {eq.name}
                    </option>
                  ))}
                </select>
              </label>
            </div>
          </div>
        );
      })}
    </div>
  );
};
