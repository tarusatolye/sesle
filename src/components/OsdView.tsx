import React, { useEffect, useState } from "react";
import { Volume2, VolumeX } from "lucide-react";

export const OsdView: React.FC = () => {
  const [volume, setVolume] = useState(50);
  const [muted, setMuted] = useState(false);

  useEffect(() => {
    let unlisten: (() => void) | undefined;
    void import("@tauri-apps/api/event").then(async ({ listen }) => {
      unlisten = await listen<{ volume: number; muted: boolean }>("sesle-osd", (ev) => {
        setVolume(ev.payload.volume);
        setMuted(ev.payload.muted);
      });
    });
    return () => {
      if (unlisten) unlisten();
    };
  }, []);

  return (
    <div
      style={{
        height: "100vh",
        display: "flex",
        flexDirection: "column",
        justifyContent: "center",
        padding: "10px 14px",
        background: "var(--bg-window)",
        border: "1px solid var(--border-strong)",
        borderRadius: 14,
        boxSizing: "border-box",
        gap: 8
      }}
    >
      <div style={{ display: "flex", justifyContent: "space-between", alignItems: "center" }}>
        <span style={{ display: "flex", alignItems: "center", gap: 6, fontSize: 12.5, fontWeight: 600 }}>
          {muted ? <VolumeX size={15} color="var(--accent)" /> : <Volume2 size={15} color="var(--accent)" />}
          <span>Sesle</span>
        </span>
        <span style={{ fontWeight: 700, fontSize: 13.5, color: "var(--accent)" }}>
          {muted ? "Sessiz" : `${volume}%`}
        </span>
      </div>
      <div
        style={{
          height: 6,
          borderRadius: 99,
          background: "var(--slider-track)",
          overflow: "hidden"
        }}
      >
        <div
          style={{
            width: `${muted ? 0 : volume}%`,
            height: "100%",
            background: "var(--accent)",
            transition: "width 120ms ease"
          }}
        />
      </div>
    </div>
  );
};
