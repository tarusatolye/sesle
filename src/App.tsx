import React, { useEffect, useState } from "react";
import { Info, RefreshCw, Settings, Sliders, Volume2 } from "lucide-react";
import { getAudioState, getSettings, updateSettings } from "./api/tauri";
import { EqPanel } from "./components/EqPanel";
import { MixerPanel } from "./components/MixerPanel";
import { SettingsPanel } from "./components/SettingsPanel";
import { t } from "./i18n";
import type { AudioState, SesleSettings, ThemeId } from "./types/sesle";

type TabId = "mixer" | "eq" | "settings" | "about";

function resolveDomTheme(theme: ThemeId): string {
  if (theme === "system") {
    return window.matchMedia && window.matchMedia("(prefers-color-scheme: light)").matches
      ? "light"
      : "dark";
  }
  return theme;
}

export const App: React.FC = () => {
  const [settings, setSettings] = useState<SesleSettings | null>(null);
  const [audio, setAudio] = useState<AudioState | null>(null);
  const [tab, setTab] = useState<TabId>("mixer");

  const loadAll = async () => {
    const [cfg, aud] = await Promise.all([getSettings(), getAudioState()]);
    setSettings(cfg);
    setAudio(aud);
    document.documentElement.setAttribute("data-theme", resolveDomTheme(cfg.theme));
  };

  useEffect(() => {
    void loadAll();
  }, []);

  if (!settings || !audio) return null;

  const lang = settings.language;

  const handleSettingsChange = async (next: SesleSettings) => {
    document.documentElement.setAttribute("data-theme", resolveDomTheme(next.theme));
    const saved = await updateSettings(next);
    setSettings(saved);
  };

  const navItems: Array<{ id: TabId; label: string; icon: React.ReactNode }> = [
    { id: "mixer", label: t(lang, "navMixer"), icon: <Volume2 size={16} /> },
    { id: "eq", label: t(lang, "navEq"), icon: <Sliders size={16} /> },
    { id: "settings", label: t(lang, "navSettings"), icon: <Settings size={16} /> },
    { id: "about", label: t(lang, "navAbout"), icon: <Info size={16} /> }
  ];

  return (
    <div className="hub-shell">
      <aside className="hub-sidebar">
        <div className="hub-brand">
          <div className="hub-logo-badge">
            <Volume2 size={18} />
          </div>
          <div>
            <div style={{ fontWeight: 700, fontSize: 13.5, color: "var(--text-strong)" }}>
              {t(lang, "appTitle")}
            </div>
            <div style={{ fontSize: 11, color: "var(--text-muted)" }}>v0.1.0</div>
          </div>
        </div>

        <nav className="hub-nav">
          {navItems.map((n) => (
            <button
              key={n.id}
              type="button"
              className={`nav-item ${tab === n.id ? "active" : ""}`}
              onClick={() => setTab(n.id)}
            >
              <span className="nav-item-left">
                {n.icon}
                <span>{n.label}</span>
              </span>
            </button>
          ))}
        </nav>

        <div style={{ padding: "8px 10px", fontSize: 11, color: "var(--text-muted)", borderTop: "1px solid var(--border-subtle)" }}>
          tarus.tr · Sesle
        </div>
      </aside>

      <main className="hub-main">
        <header className="hub-topbar">
          <span style={{ fontSize: 12.5, color: "var(--text-muted)" }}>{t(lang, "appSubtitle")}</span>
          <div className="hub-topbar-actions">
            <button type="button" className="btn btn-sm" onClick={() => void getAudioState().then(setAudio)}>
              <RefreshCw size={13} />
              <span>{t(lang, "refresh")}</span>
            </button>
          </div>
        </header>

        <div className="hub-content">
          {tab === "mixer" && (
            <MixerPanel
              lang={lang}
              audio={audio}
              onAudioChange={setAudio}
              onRefresh={() => void getAudioState().then(setAudio)}
            />
          )}

          {tab === "eq" && <EqPanel lang={lang} audio={audio} onAudioChange={setAudio} />}

          {tab === "settings" && (
            <SettingsPanel
              lang={lang}
              settings={settings}
              onChange={(next) => void handleSettingsChange(next)}
            />
          )}

          {tab === "about" && (
            <div className="card" style={{ display: "flex", flexDirection: "column", gap: 10 }}>
              <div style={{ fontWeight: 700, fontSize: 15, color: "var(--text-strong)" }}>
                Sesle v0.1.0
              </div>
              <p style={{ fontSize: 12.5, color: "var(--text-muted)" }}>{t(lang, "aboutDesc")}</p>
              <div className="mono" style={{ fontSize: 11.5, color: "var(--link-blue)" }}>
                https://github.com/tarusatolye/sesle
              </div>
            </div>
          )}
        </div>
      </main>
    </div>
  );
};
