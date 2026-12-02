import React from "react";
import { RefreshCw, Speaker, Volume2, VolumeX } from "lucide-react";
import { setDefaultOutputDevice, setMasterVolume, setSessionVolume } from "../api/tauri";
import { t } from "../i18n";
import type { AudioAppSession, AudioDeviceInfo, AudioState, LanguageId } from "../types/sesle";

interface Props {
  lang: LanguageId;
  audio: AudioState;
  onAudioChange: React.Dispatch<React.SetStateAction<AudioState | null>>;
  onRefresh: () => void;
}

export const MixerPanel: React.FC<Props> = ({ lang, audio, onAudioChange, onRefresh }) => {
  const handleMaster = (volume: number, muted: boolean) => {
    onAudioChange((prev) => (prev ? { ...prev, masterVolume: volume, masterMuted: muted } : prev));
    void setMasterVolume(volume, muted);
  };

  const handleDeviceSwitch = (deviceId: string) => {
    onAudioChange((prev) =>
      prev
        ? {
            ...prev,
            devices: prev.devices.map((d: AudioDeviceInfo) => ({ ...d, isDefault: d.id === deviceId }))
          }
        : prev
    );
    void setDefaultOutputDevice(deviceId).then(onRefresh);
  };

  const handleSession = (sid: string, volume: number, muted: boolean) => {
    onAudioChange((prev) =>
      prev
        ? {
            ...prev,
            sessions: prev.sessions.map((s: AudioAppSession) =>
              s.id === sid ? { ...s, volume, muted } : s
            )
          }
        : prev
    );
    void setSessionVolume(sid, volume, muted);
  };

  return (
    <div style={{ display: "flex", flexDirection: "column", gap: 14 }}>
      <div className="card" style={{ display: "flex", flexDirection: "column", gap: 10 }}>
        <div style={{ display: "flex", justifyContent: "space-between", alignItems: "center" }}>
          <div style={{ display: "flex", alignItems: "center", gap: 8 }}>
            <button
              type="button"
              className="icon-btn"
              onClick={() => handleMaster(audio.masterVolume, !audio.masterMuted)}
            >
              {audio.masterMuted ? <VolumeX size={16} /> : <Volume2 size={16} />}
            </button>
            <span style={{ fontWeight: 600, color: "var(--text-strong)" }}>{t(lang, "masterVolume")}</span>
          </div>
          <span className="mono" style={{ fontWeight: 600 }}>
            {audio.masterMuted ? "Muted" : `${audio.masterVolume}%`}
          </span>
        </div>
        <input
          type="range"
          min={0}
          max={100}
          value={audio.masterVolume}
          className="tarus-slider"
          onChange={(e) => handleMaster(Number(e.target.value), false)}
        />
      </div>

      <div className="card" style={{ display: "flex", flexDirection: "column", gap: 8 }}>
        <div style={{ display: "flex", justifyContent: "space-between", alignItems: "center" }}>
          <span style={{ fontWeight: 600, fontSize: 12.5, color: "var(--text-strong)" }}>
            {t(lang, "outputDevice")}
          </span>
          <button type="button" className="btn btn-sm" onClick={onRefresh}>
            <RefreshCw size={12} />
            <span>{t(lang, "refresh")}</span>
          </button>
        </div>
        <div style={{ display: "flex", flexDirection: "column", gap: 6 }}>
          {audio.devices.map((d) => (
            <button
              key={d.id}
              type="button"
              onClick={() => handleDeviceSwitch(d.id)}
              style={{
                display: "flex",
                alignItems: "center",
                justifyContent: "space-between",
                padding: "8px 11px",
                borderRadius: 7,
                border: "1px solid",
                borderColor: d.isDefault ? "var(--accent)" : "var(--border-subtle)",
                background: d.isDefault ? "var(--accent-soft)" : "var(--bg-input)",
                color: "var(--text-primary)",
                cursor: "pointer",
                textAlign: "left"
              }}
            >
              <span style={{ display: "flex", alignItems: "center", gap: 8, fontSize: 12.5 }}>
                <Speaker size={14} style={{ color: d.isDefault ? "var(--link-blue)" : "var(--text-muted)" }} />
                <span>{d.name}</span>
              </span>
              {d.isDefault && <span className="badge badge-success">Aktif</span>}
            </button>
          ))}
        </div>
      </div>

      <div className="card" style={{ display: "flex", flexDirection: "column", gap: 10 }}>
        <span style={{ fontWeight: 600, fontSize: 12.5, color: "var(--text-strong)" }}>
          {t(lang, "appMixer")}
        </span>
        {audio.sessions.length === 0 ? (
          <span style={{ fontSize: 12, color: "var(--text-muted)" }}>{t(lang, "noSessions")}</span>
        ) : (
          audio.sessions.map((s) => (
            <div key={s.id} style={{ display: "flex", flexDirection: "column", gap: 4 }}>
              <div style={{ display: "flex", justifyContent: "space-between", alignItems: "center" }}>
                <div style={{ display: "flex", alignItems: "center", gap: 7 }}>
                  <button
                    type="button"
                    className="icon-btn"
                    style={{ width: 24, height: 24 }}
                    onClick={() => handleSession(s.id, s.volume, !s.muted)}
                  >
                    {s.muted ? <VolumeX size={13} /> : <Volume2 size={13} />}
                  </button>
                  <span style={{ fontSize: 12.5 }}>{s.name}</span>
                </div>
                <span className="mono" style={{ fontSize: 11.5, color: "var(--text-muted)" }}>
                  {s.muted ? "Muted" : `${s.volume}%`}
                </span>
              </div>
              <input
                type="range"
                min={0}
                max={100}
                value={s.volume}
                className="tarus-slider"
                onChange={(e) => handleSession(s.id, Number(e.target.value), false)}
              />
            </div>
          ))
        )}
      </div>
    </div>
  );
};
