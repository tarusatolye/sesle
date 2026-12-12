import React from "react";
import { Plus, Trash2 } from "lucide-react";
import type { AudioAppRuleItem, EqProfile, LanguageId } from "../types/sesle";

interface Props {
  lang: LanguageId;
  rules: AudioAppRuleItem[];
  eqProfiles: EqProfile[];
  enabled: boolean;
  onToggleEnabled: (val: boolean) => void;
  onSaveRules: (next: AudioAppRuleItem[]) => void;
}

export const AppRulesPanel: React.FC<Props> = ({
  lang,
  rules,
  eqProfiles,
  enabled,
  onToggleEnabled,
  onSaveRules
}) => {
  const isTr = lang === "tr";

  const addRule = () => {
    onSaveRules([
      ...rules,
      {
        id: `rule_${Date.now()}`,
        enabled: true,
        processName: "Spotify",
        applyEq: true,
        eqProfileId: eqProfiles[0]?.id ?? "flat",
        customBands: [0, 0, 0, 0, 0, 0, 0, 0, 0, 0],
        applyVolume: false,
        volume: 70
      }
    ]);
  };

  const updateRule = (id: string, patch: Partial<AudioAppRuleItem>) => {
    onSaveRules(rules.map((r) => (r.id === id ? { ...r, ...patch } : r)));
  };

  const removeRule = (id: string) => {
    onSaveRules(rules.filter((r) => r.id !== id));
  };

  return (
    <div style={{ display: "flex", flexDirection: "column", gap: 12 }}>
      <div className="card" style={{ display: "flex", justifyContent: "space-between", alignItems: "center" }}>
        <div>
          <div style={{ fontWeight: 600, fontSize: 14, color: "var(--text-strong)" }}>
            {isTr ? "Uygulama Kuralları" : "App Rules"}
          </div>
          <div style={{ fontSize: 12, color: "var(--text-muted)" }}>
            {isTr
              ? "Ön plandaki uygulamaya göre otomatik ses düzeyi ve EQ profili uygulayın."
              : "Automatically apply volume and EQ profile when a matching app is focused."}
          </div>
        </div>
        <div style={{ display: "flex", alignItems: "center", gap: 10 }}>
          <button
            type="button"
            className={`switch ${enabled ? "on" : ""}`}
            onClick={() => onToggleEnabled(!enabled)}
          >
            <span className="switch-knob" />
          </button>
          <button type="button" className="btn btn-primary btn-sm" onClick={addRule}>
            <Plus size={14} />
            <span>{isTr ? "Kural Ekle" : "Add Rule"}</span>
          </button>
        </div>
      </div>

      {rules.length === 0 ? (
        <div className="card" style={{ color: "var(--text-muted)", fontSize: 12.5, textAlign: "center", padding: 24 }}>
          {isTr
            ? "Henüz uygulama kuralı eklenmedi. Örnek: Spotify, Safari, VLC."
            : "No app rules yet. Example: Spotify, Safari, VLC."}
        </div>
      ) : (
        rules.map((r) => (
          <div key={r.id} className="card" style={{ display: "flex", flexDirection: "column", gap: 10 }}>
            <div style={{ display: "flex", alignItems: "center", gap: 8 }}>
              <button
                type="button"
                className={`switch ${r.enabled ? "on" : ""}`}
                onClick={() => updateRule(r.id, { enabled: !r.enabled })}
              >
                <span className="switch-knob" />
              </button>
              <input
                type="text"
                className="tarus-input"
                value={r.processName}
                placeholder={isTr ? "Uygulama adı (ör. Spotify)" : "App name (e.g. Spotify)"}
                onChange={(e) => updateRule(r.id, { processName: e.target.value })}
                style={{ flex: 1 }}
              />
              <button type="button" className="btn btn-sm" onClick={() => removeRule(r.id)}>
                <Trash2 size={13} />
              </button>
            </div>

            <div style={{ display: "grid", gridTemplateColumns: "1fr 1fr", gap: 12 }}>
              <label style={{ display: "flex", flexDirection: "column", gap: 6, fontSize: 12 }}>
                <span>
                  <input
                    type="checkbox"
                    checked={r.applyVolume}
                    onChange={(e) => updateRule(r.id, { applyVolume: e.target.checked })}
                    style={{ marginRight: 6 }}
                  />
                  {isTr ? `Ses Seviyesi (${r.volume}%)` : `Volume (${r.volume}%)`}
                </span>
                <input
                  type="range"
                  min={0}
                  max={100}
                  value={r.volume}
                  disabled={!r.applyVolume}
                  onChange={(e) => updateRule(r.id, { volume: Number(e.target.value) })}
                />
              </label>

              <label style={{ display: "flex", flexDirection: "column", gap: 6, fontSize: 12 }}>
                <span>
                  <input
                    type="checkbox"
                    checked={r.applyEq}
                    onChange={(e) => updateRule(r.id, { applyEq: e.target.checked })}
                    style={{ marginRight: 6 }}
                  />
                  {isTr ? "EQ Profili" : "EQ Profile"}
                </span>
                <select
                  className="tarus-select"
                  value={r.eqProfileId}
                  disabled={!r.applyEq}
                  onChange={(e) => updateRule(r.id, { eqProfileId: e.target.value })}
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
        ))
      )}
    </div>
  );
};
