import React from "react";
import { RotateCcw, Sliders } from "lucide-react";
import { saveEqProfile } from "../api/tauri";
import { t } from "../i18n";
import type { AudioState, EqProfile, LanguageId } from "../types/sesle";

const EQ_LABELS = ["31", "62", "125", "250", "500", "1k", "2k", "4k", "8k", "16k"];

interface Props {
  lang: LanguageId;
  audio: AudioState;
  onAudioChange: React.Dispatch<React.SetStateAction<AudioState | null>>;
}

export const EqPanel: React.FC<Props> = ({ lang, audio, onAudioChange }) => {
  const activeProfile: EqProfile =
    audio.eqProfiles.find((p) => p.id === audio.activeEqProfileId) ??
    audio.eqProfiles[0] ?? {
      id: "flat",
      name: "Düz",
      bands: [0, 0, 0, 0, 0, 0, 0, 0, 0, 0]
    };

  const handleEqBand = (idx: number, val: number) => {
    const nextBands = activeProfile.bands.map((v, i) => (i === idx ? val : v));
    onAudioChange((prev) =>
      prev
        ? {
            ...prev,
            eqProfiles: prev.eqProfiles.map((p) =>
              p.id === activeProfile.id ? { ...p, bands: nextBands } : p
            )
          }
        : prev
    );
    void saveEqProfile(activeProfile.id, nextBands).then(onAudioChange);
  };

  const handleSelectProfile = (p: EqProfile) => {
    void saveEqProfile(p.id, p.bands).then(onAudioChange);
  };

  return (
    <div style={{ display: "flex", flexDirection: "column", gap: 14 }}>
      <div className="card" style={{ display: "flex", flexDirection: "column", gap: 14 }}>
        <div style={{ display: "flex", justifyContent: "space-between", alignItems: "center", flexWrap: "wrap", gap: 8 }}>
          <div style={{ display: "flex", alignItems: "center", gap: 8 }}>
            <Sliders size={15} style={{ color: "var(--link-blue)" }} />
            <span style={{ fontWeight: 600, fontSize: 13.5, color: "var(--text-strong)" }}>
              {t(lang, "equalizer")}
            </span>
            <span className={`badge ${audio.equalizerAvailable ? "badge-success" : "badge-muted"}`}>
              {audio.equalizerBackend}
            </span>
          </div>
          <div style={{ display: "flex", gap: 6, flexWrap: "wrap" }}>
            {audio.eqProfiles.map((p) => (
              <button
                key={p.id}
                type="button"
                className={`btn btn-sm ${p.id === activeProfile.id ? "btn-primary" : ""}`}
                onClick={() => handleSelectProfile(p)}
              >
                {p.name}
              </button>
            ))}
            <button
              type="button"
              className="btn btn-sm"
              onClick={() => void saveEqProfile(activeProfile.id, new Array(10).fill(0)).then(onAudioChange)}
            >
              <RotateCcw size={12} />
              <span>{t(lang, "eqFlat")}</span>
            </button>
          </div>
        </div>

        <p style={{ fontSize: 11.5, color: audio.equalizerAvailable ? "var(--success)" : "var(--text-muted)" }}>
          {audio.equalizerAvailable ? t(lang, "eqConnectedNote") : t(lang, "eqUnavailableNote")}
        </p>

        <div style={{ display: "grid", gridTemplateColumns: "repeat(10, 1fr)", gap: 6, paddingTop: 6 }}>
          {activeProfile.bands.map((db, idx) => (
            <div key={EQ_LABELS[idx]} style={{ display: "flex", flexDirection: "column", alignItems: "center", gap: 6 }}>
              <span className="mono" style={{ fontSize: 10.5, color: "var(--text-muted)" }}>
                {db > 0 ? `+${db}` : db}
              </span>
              <input
                type="range"
                min={-12}
                max={12}
                value={db}
                onChange={(e) => handleEqBand(idx, Number(e.target.value))}
                style={{
                  writingMode: "vertical-lr",
                  direction: "rtl",
                  height: 120,
                  accentColor: "var(--accent)",
                  cursor: "pointer"
                }}
              />
              <span className="mono" style={{ fontSize: 10, color: "var(--text-muted)" }}>
                {EQ_LABELS[idx]}
              </span>
            </div>
          ))}
        </div>
      </div>
    </div>
  );
};
