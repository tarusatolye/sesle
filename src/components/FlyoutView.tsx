import React from "react";
import { Settings, Sliders, Volume2, VolumeX, X } from "lucide-react";
import {
  hideFlyout,
  openMainWindow,
  saveEqProfile,
  setDefaultOutputDevice,
  setMasterVolume,
  setSessionVolume
} from "../api/tauri";
import type { AudioState, SesleConfig } from "../types/sesle";

interface Props {
  config: SesleConfig;
  audio: AudioState;
  onRefresh: () => void;
}

export const FlyoutView: React.FC<Props> = ({ config, audio, onRefresh }) => {
  const isTr = config.settings.language === "tr";
  const outputs = audio.devices.filter((d) => !d.isInput);
  const currentOut = outputs.find((d) => d.isDefault) ?? outputs[0];
  const opacity = Math.max(0.6, Math.min(1, config.settings.flyoutOpacity / 100));

  return (
    <div
      className="flyout-shell"
      style={{
        opacity,
        height: "100vh",
        display: "flex",
        flexDirection: "column",
        padding: 12,
        background: "var(--bg-window)",
        border: "1px solid var(--border-strong)",
        borderRadius: 14,
        boxSizing: "border-box",
        gap: 10
      }}
    >
      <div style={{ display: "flex", justifyContent: "space-between", alignItems: "center" }}>
        <div style={{ display: "flex", alignItems: "center", gap: 8 }}>
          <Volume2 size={16} color="var(--accent)" />
          <span style={{ fontWeight: 700, fontSize: 13.5, color: "var(--text-strong)" }}>Sesle</span>
          <span style={{ fontSize: 11, color: "var(--text-muted)" }}>CoreAudio</span>
        </div>
        <div style={{ display: "flex", alignItems: "center", gap: 6 }}>
          <button
            type="button"
            className="btn btn-sm"
            onClick={() => void openMainWindow()}
            title={isTr ? "Ayarlar" : "Settings"}
          >
            <Settings size={13} />
          </button>
          <button
            type="button"
            className="btn btn-sm"
            onClick={() => void hideFlyout()}
            title={isTr ? "Kapat" : "Close"}
          >
            <X size={13} />
          </button>
        </div>
      </div>

      {config.settings.showDevicesInFlyout && outputs.length > 0 && (
        <select
          className="tarus-select"
          value={currentOut?.id ?? ""}
          onChange={(e) => void setDefaultOutputDevice(e.target.value).then(onRefresh)}
        >
          {outputs.map((d) => (
            <option key={d.id} value={d.id}>
              {d.name}
            </option>
          ))}
        </select>
      )}

      {config.settings.showMasterInFlyout && (
        <div className="card" style={{ padding: 10, display: "flex", flexDirection: "column", gap: 8 }}>
          <div style={{ display: "flex", justifyContent: "space-between", alignItems: "center" }}>
            <button
              type="button"
              className="btn btn-sm"
              onClick={() => void setMasterVolume(audio.masterVolume, !audio.masterMuted).then(onRefresh)}
              style={{ gap: 6 }}
            >
              {audio.masterMuted ? <VolumeX size={14} /> : <Volume2 size={14} />}
              <span>{isTr ? "Ana Ses" : "Master"}</span>
            </button>
            <span style={{ fontWeight: 700, fontSize: 13.5, color: "var(--accent)" }}>
              {audio.masterMuted ? (isTr ? "Sessiz" : "Muted") : `${audio.masterVolume}%`}
            </span>
          </div>
          <input
            type="range"
            min={0}
            max={100}
            value={audio.masterVolume}
            onChange={(e) =>
              void setMasterVolume(Number(e.target.value), Number(e.target.value) === 0).then(onRefresh)
            }
          />
        </div>
      )}

      {config.settings.showEqInFlyout && (
        <div className="card" style={{ padding: 10, display: "flex", flexDirection: "column", gap: 6 }}>
          <div style={{ display: "flex", alignItems: "center", gap: 6, fontSize: 11.5, color: "var(--text-muted)" }}>
            <Sliders size={12} />
            <span>{isTr ? "Hızlı EQ Profili" : "Quick EQ Profile"}</span>
          </div>
          <div style={{ display: "flex", flexWrap: "wrap", gap: 6 }}>
            {audio.eqProfiles.slice(0, 4).map((p) => {
              const active = p.id === audio.activeEqProfileId;
              return (
                <button
                  key={p.id}
                  type="button"
                  className={`btn btn-sm ${active ? "btn-primary" : ""}`}
                  onClick={() => void saveEqProfile(p.id, p.bands).then(onRefresh)}
                >
                  {p.name}
                </button>
              );
            })}
          </div>
        </div>
      )}

      {config.settings.showAppsInFlyout && (
        <div
          className="card"
          style={{
            padding: 10,
            flex: 1,
            overflowY: "auto",
            display: "flex",
            flexDirection: "column",
            gap: 8
          }}
        >
          <div style={{ fontSize: 11.5, color: "var(--text-muted)" }}>
            {isTr ? "Uygulama Sesleri" : "App Mixer"}
          </div>
          {audio.sessions.length === 0 ? (
            <div style={{ fontSize: 11.5, color: "var(--text-muted)", padding: "8px 0" }}>
              {isTr ? "Şu an aktif ses çıkışı yapan uygulama yok." : "No active audio apps."}
            </div>
          ) : (
            audio.sessions.map((s) => (
              <div key={s.id} style={{ display: "flex", flexDirection: "column", gap: 4 }}>
                <div style={{ display: "flex", justifyContent: "space-between", fontSize: 12 }}>
                  <span>{s.name}</span>
                  <span style={{ color: "var(--accent)" }}>{s.muted ? "0%" : `${s.volume}%`}</span>
                </div>
                <input
                  type="range"
                  min={0}
                  max={100}
                  value={s.volume}
                  onChange={(e) =>
                    void setSessionVolume(s.id, Number(e.target.value), Number(e.target.value) === 0).then(onRefresh)
                  }
                />
              </div>
            ))
          )}
        </div>
      )}
    </div>
  );
};
