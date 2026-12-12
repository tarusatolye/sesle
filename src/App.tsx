import React, { useCallback, useEffect, useState } from "react";
import { CheckSquare, Info, Keyboard, Layers, RefreshCw, Settings, Sliders, Volume2 } from "lucide-react";
import {
  applyPreset,
  getAudioState,
  getConfig,
  updateAppRules,
  updateHotkeys,
  updatePresets,
  updateSettings
} from "./api/tauri";
import { AppRulesPanel } from "./components/AppRulesPanel";
import { EqPanel } from "./components/EqPanel";
import { FlyoutView } from "./components/FlyoutView";
import { HotkeysPanel } from "./components/HotkeysPanel";
import { MixerPanel } from "./components/MixerPanel";
import { OsdView } from "./components/OsdView";
import { PresetsPanel } from "./components/PresetsPanel";
import { SettingsPanel } from "./components/SettingsPanel";
import { t } from "./i18n";
import type { AudioState, SesleConfig, SesleSettings, ThemeId } from "./types/sesle";

type TabId = "mixer" | "presets" | "rules" | "eq" | "hotkeys" | "settings" | "about";

function resolveDomTheme(theme: ThemeId): string {
  if (theme === "system") {
    return window.matchMedia && window.matchMedia("(prefers-color-scheme: light)").matches
      ? "light"
      : "dark";
  }
  return theme;
}

function getWindowLabel(): string {
  try {
    if (typeof window !== "undefined" && "__TAURI_INTERNALS__" in window) {
      const meta = (window as unknown as { __TAURI_INTERNALS__?: { metadata?: { currentWindow?: { label?: string } } } })
        .__TAURI_INTERNALS__?.metadata?.currentWindow?.label;
      if (meta) return meta;
    }
  } catch {
    // ignore
  }
  return "main";
}

export const App: React.FC = () => {
  const [windowLabel] = useState<string>(() => getWindowLabel());
  const [config, setConfig] = useState<SesleConfig | null>(null);
  const [audio, setAudio] = useState<AudioState | null>(null);
  const [tab, setTab] = useState<TabId>("mixer");

  const loadAll = useCallback(async () => {
    const [cfg, aud] = await Promise.all([getConfig(), getAudioState()]);
    setConfig(cfg);
    setAudio(aud);
    document.documentElement.setAttribute("data-theme", resolveDomTheme(cfg.settings.theme));
  }, []);

  const refreshAudio = useCallback(async () => {
    const aud = await getAudioState();
    setAudio(aud);
  }, []);

  useEffect(() => {
    void loadAll();
    let unlistenAudio: (() => void) | undefined;
    let unlistenCfg: (() => void) | undefined;
    if (typeof window !== "undefined" && "__TAURI_INTERNALS__" in window) {
      void import("@tauri-apps/api/event").then(async ({ listen }) => {
        unlistenAudio = await listen("sesle-audio-changed", () => void refreshAudio());
        unlistenCfg = await listen<SesleConfig>("sesle-config-changed", (ev) => {
          setConfig(ev.payload);
          document.documentElement.setAttribute("data-theme", resolveDomTheme(ev.payload.settings.theme));
        });
      });
    }
    return () => {
      if (unlistenAudio) unlistenAudio();
      if (unlistenCfg) unlistenCfg();
    };
  }, [loadAll, refreshAudio]);

  if (windowLabel === "osd") {
    return <OsdView />;
  }

  if (!config || !audio) return null;

  if (windowLabel === "flyout") {
    return <FlyoutView config={config} audio={audio} onRefresh={() => void refreshAudio()} />;
  }

  const lang = config.settings.language;
  const isTr = lang === "tr";

  const handleSettingsChange = async (next: SesleSettings) => {
    document.documentElement.setAttribute("data-theme", resolveDomTheme(next.theme));
    const saved = await updateSettings(next);
    setConfig({ ...config, settings: saved });
  };

  const navItems: Array<{ id: TabId; label: string; icon: React.ReactNode }> = [
    { id: "mixer", label: t(lang, "navMixer"), icon: <Volume2 size={16} /> },
    { id: "presets", label: isTr ? "Ön Ayarlar" : "Presets", icon: <Layers size={16} /> },
    { id: "rules", label: isTr ? "Uygulama Kuralları" : "App Rules", icon: <CheckSquare size={16} /> },
    { id: "eq", label: t(lang, "navEq"), icon: <Sliders size={16} /> },
    { id: "hotkeys", label: isTr ? "Kısayollar" : "Shortcuts", icon: <Keyboard size={16} /> },
    { id: "settings", label: isTr ? "Genel" : "General", icon: <Settings size={16} /> },
    { id: "about", label: t(lang, "navAbout"), icon: <Info size={16} /> }
  ];

  return (
    <div className="hub-shell">
      <aside className="hub-sidebar">
        <div className="hub-brand">
          <div className="hub-logo-badge" style={{ background: "#c81e1e" }}>
            <Volume2 size={18} color="#ffffff" />
          </div>
          <div>
            <div style={{ fontWeight: 700, fontSize: 13.5, color: "var(--text-strong)" }}>
              {t(lang, "appTitle")}
            </div>
            <div style={{ fontSize: 11, color: "var(--text-muted)" }}>0.2.3</div>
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

        <div style={{ padding: "8px 10px", fontSize: 11, color: "var(--text-muted)" }}>
          tarus.tr · Sesle
        </div>
      </aside>

      <main className="hub-main">
        <header className="hub-topbar">
          <span style={{ fontSize: 12.5, color: "var(--text-muted)" }}>{t(lang, "appSubtitle")}</span>
          <div className="hub-topbar-actions">
            <button type="button" className="btn btn-sm" onClick={() => void refreshAudio()}>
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
              onRefresh={() => void refreshAudio()}
            />
          )}

          {tab === "presets" && (
            <PresetsPanel
              lang={lang}
              presets={config.presets}
              eqProfiles={audio.eqProfiles}
              activePresetId={config.activePresetId}
              onApply={(presetId) => {
                void applyPreset(presetId).then((st) => {
                  setAudio(st);
                  setConfig({ ...config, activePresetId: presetId, activeEqProfileId: st.activeEqProfileId });
                });
              }}
              onSavePresets={(presets) => {
                setConfig({ ...config, presets });
                void updatePresets(presets);
              }}
            />
          )}

          {tab === "rules" && (
            <AppRulesPanel
              lang={lang}
              rules={config.appRules}
              eqProfiles={audio.eqProfiles}
              enabled={config.settings.enableAppRules}
              onToggleEnabled={(val) => void handleSettingsChange({ ...config.settings, enableAppRules: val })}
              onSaveRules={(appRules) => {
                setConfig({ ...config, appRules });
                void updateAppRules(appRules);
              }}
            />
          )}

          {tab === "eq" && (
            <EqPanel lang={lang} audio={audio} onAudioChange={setAudio} />
          )}

          {tab === "hotkeys" && (
            <HotkeysPanel
              lang={lang}
              enabled={config.settings.enableHotkeys}
              hotkeys={config.hotkeys}
              onToggleEnabled={(val) => void handleSettingsChange({ ...config.settings, enableHotkeys: val })}
              onSaveHotkeys={(hotkeys) => {
                setConfig({ ...config, hotkeys });
                void updateHotkeys(hotkeys);
              }}
            />
          )}

          {tab === "settings" && (
            <SettingsPanel
              lang={lang}
              settings={config.settings}
              onChange={(s) => void handleSettingsChange(s)}
            />
          )}

          {tab === "about" && (
            <div className="card" style={{ display: "flex", flexDirection: "column", gap: 10 }}>
              <div style={{ fontWeight: 700, fontSize: 16, color: "var(--text-strong)" }}>Sesle · Tarus</div>
              <div style={{ fontSize: 12.5, color: "var(--text-muted)" }}>
                {isTr ? "Sürüm" : "Version"}: 0.2.3 · {audio.equalizerBackend}
              </div>
              <div style={{ fontSize: 13, lineHeight: 1.55, color: "var(--text-primary)" }}>
                {t(lang, "aboutDesc")}
              </div>
              <div style={{ fontSize: 12, color: "var(--text-muted)" }}>
                github.com/tarusatolye/sesle · MIT
              </div>
            </div>
          )}
        </div>
      </main>
    </div>
  );
};
