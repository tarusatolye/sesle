using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Media.Effects;
using System.Windows.Shapes;
using System.Windows.Threading;
using Forms = System.Windows.Forms;

namespace Sesle
{
    internal class TrayFlyoutWindow : Window
    {
        private class SessionRowWidgets
        {
            public string SessionId;
            public Slider VolSlider;
            public TextBlock ValText;
            public Border MeterBar;
            public float SmoothedPeak;
        }

        private const int HOTKEY_BASE_ID = 9200;

        private AppSettings _settings;
        private AudioSnapshot _audio;
        private TarusPalette _pal;
        private readonly uint _showInstanceMessage;

        private SesleAppWindow _appWindow;
        private Forms.NotifyIcon _trayIcon;
        private HwndSource _hwndSource;
        private GlobalMouseHook _mouseHook;
        private OsdPopupWindow _osdPopup;
        private readonly DispatcherTimer _liveSyncTimer;
        private readonly DispatcherTimer _meterTimer;
        private DispatcherTimer _startupAutoHideTimer;
        private int _syncTickCounter;

        private Slider _masterSlider;
        private Border _masterMeterBar;
        private float _masterSmoothedPeak;
        private TextBlock _masterValText;
        private Button _masterMuteBtn;
        private Viewbox _masterIconView;
        private readonly Dictionary<string, SessionRowWidgets> _sessionRows = new Dictionary<string, SessionRowWidgets>();
        private string _lastTopologyKey = "";

        private bool _isUpdatingUi = false;
        private bool _isClosingForExit = false;
        private bool _cleanedUp = false;
        private bool _hasBeenPositioned = false;
        private double _anchorRight = 0;
        private double _anchorWorkTop = 0;
        private double _anchorWorkBottom = 0;
        private DateTime _lastDeactivatedUtc = DateTime.MinValue;
        private DateTime _lastShownUtc = DateTime.MinValue;

        private int _lastTrayBucket = -1;
        private bool _lastTrayLight = false;
        private int _lastObservedVol = -1;
        private bool _lastObservedMuted = false;
        private DateTime _lastSelfVolumeSetUtc = DateTime.MinValue;
        private readonly Dictionary<int, HotkeyBinding> _registeredHotkeys = new Dictionary<int, HotkeyBinding>();

        // Foreground app rules state
        private string _activeAppRuleId = null;
        private string _savedPreRuleEqId = "flat";
        private bool _savedPreRuleEqEnabled = true;
        private int[] _savedPreRuleBands = new int[10];
        private bool _savedPreRuleVolumeChanged = false;
        private int _savedPreRuleVolume = 100;

        private Border _cardBorder;
        private Button _settingsBtn;
        private Button _filterBtn;
        private Button _refreshBtn;
        private Border _filterOverlay;
        private Popup _filterPopup;
        private DateTime _filterPopupClosedUtc = DateTime.MinValue;

        private StackPanel _masterSection;
        private StackPanel _devicesSection;
        private StackPanel _appsSection;
        private StackPanel _eqSection;
        private CheckBox _eqToggleSwitch;
        private StackPanel _eqChipsWrap;
        private readonly Dictionary<string, Button> _eqChipButtons = new Dictionary<string, Button>();

        public TrayFlyoutWindow(AppSettings settings, uint showInstanceMessage, bool startMinimized)
        {
            _settings = settings;
            _showInstanceMessage = showInstanceMessage;
            _audio = AudioEngine.GetSnapshot();

            Title = "Sesle";
            Width = 376;
            SizeToContent = SizeToContent.Height;
            WindowStyle = WindowStyle.None;
            AllowsTransparency = true;
            Background = Brushes.Transparent;
            ResizeMode = ResizeMode.NoResize;
            Topmost = true;
            ShowInTaskbar = false;
            ShowActivated = true;
            FontFamily = TarusPalette.UiFont;
            UseLayoutRounding = true;
            SnapsToDevicePixels = true;
            Icon = IconFactory.CreateWpfAppIcon(128);

            Loaded += delegate
            {
                UpdateLayout();
                PositionNearTray();
                Opacity = GetTargetFlyoutOpacity();
            };
            SourceInitialized += OnSourceInitialized;
            SizeChanged += delegate
            {
                if (IsVisible && _hasBeenPositioned) AnchorToBottomRight();
            };
            Deactivated += delegate
            {
                if ((DateTime.UtcNow - _lastShownUtc).TotalMilliseconds < 350)
                {
                    return;
                }
                _lastDeactivatedUtc = DateTime.UtcNow;
                if (_filterPopup != null && _filterPopup.IsOpen) _filterPopup.IsOpen = false;
                if (IsVisible && !_isClosingForExit && _settings.AutoHideFlyout) Hide();
            };
            PreviewKeyDown += delegate(object s, KeyEventArgs e)
            {
                if (e.Key == Key.Escape)
                {
                    Hide();
                    e.Handled = true;
                }
            };

            SetupTrayIcon();
            ApplyActiveEqToEngine();
            RebuildUi();
            _osdPopup = new OsdPopupWindow(_pal) { WindowsStyle = IsWindowsStyle };

            _mouseHook = new GlobalMouseHook();
            _mouseHook.AttachTrayIcon(_trayIcon);
            _mouseHook.MouseInputHandler = OnGlobalMouseInput;
            _mouseHook.Start();

            _liveSyncTimer = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(250) };
            _liveSyncTimer.Tick += OnLiveSyncTick;
            _liveSyncTimer.Start();

            _meterTimer = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(45) };
            _meterTimer.Tick += OnMeterTick;
            _meterTimer.Start();
            if (_audio != null)
            {
                _lastObservedVol = _audio.MasterVolume;
                _lastObservedMuted = _audio.MasterMuted;
            }
        }

        private bool IsWindowsStyle
        {
            get { return _settings != null && string.Equals(_settings.FlyoutStyle, "windows", StringComparison.OrdinalIgnoreCase); }
        }

        private TarusPalette CreateFlyoutPalette()
        {
            return IsWindowsStyle
                ? TarusPalette.CreateWindows(_settings != null ? _settings.AccentColorHex : null)
                : TarusPalette.Create(_settings != null ? (_settings.ThemeMode ?? "system") : "system", _settings != null ? _settings.AccentColorHex : null);
        }

        private double GetTargetFlyoutOpacity()
        {
            int pct = _settings != null ? _settings.FlyoutOpacity : 100;
            if (pct < 45) pct = 45;
            if (pct > 100) pct = 100;
            return pct / 100.0;
        }

        private static string ComputeTopologyKey(AudioSnapshot snap)
        {
            if (snap == null) return "";
            System.Text.StringBuilder sb = new System.Text.StringBuilder();
            if (snap.Devices != null)
            {
                foreach (AudioDeviceItem d in snap.Devices)
                {
                    sb.Append(d.Id).Append(d.IsDefault ? "*|" : "|");
                }
            }
            sb.Append("#");
            if (snap.Sessions != null)
            {
                int count = 0;
                foreach (AudioSessionItem s in snap.Sessions)
                {
                    if (count >= 5) break;
                    sb.Append(s.Id).Append("|");
                    count++;
                }
            }
            sb.Append("#").Append(snap.EqualizerAvailable ? "1" : "0");
            return sb.ToString();
        }

        private void OnLiveSyncTick(object sender, EventArgs e)
        {
            _syncTickCounter++;
            if ((_syncTickCounter % 4) == 0 && _mouseHook != null)
            {
                _mouseHook.RefreshTrayRect();
            }
            if ((_syncTickCounter % 4) == 0 && Mouse.LeftButton != MouseButtonState.Pressed)
            {
                EvaluateAppRules();
            }
            bool visible = IsVisible;

            if (!visible)
            {
                int curVol;
                bool curMuted;
                if (AudioEngine.GetMasterVolumeState(out curVol, out curMuted))
                {
                    bool changed = (_lastObservedVol >= 0) && (curVol != _lastObservedVol || curMuted != _lastObservedMuted);
                    _lastObservedVol = curVol;
                    _lastObservedMuted = curMuted;
                    if (_audio != null)
                    {
                        _audio.MasterVolume = curVol;
                        _audio.MasterMuted = curMuted;
                    }
                    UpdateTrayIconForVolume(curVol, curMuted);

                    if (changed && _settings.ShowBrieflyOnLevelChange && _osdPopup != null &&
                        (DateTime.UtcNow - _lastSelfVolumeSetUtc).TotalMilliseconds > 500)
                    {
                        _osdPopup.ShowVolume(_pal, _settings.FlyoutOpacity / 100.0, Strings.Get("MasterVolume"), ResolveActiveDeviceName(), curVol, curMuted);
                    }
                }
                return;
            }

            if (Mouse.LeftButton == MouseButtonState.Pressed) return;

            AudioSnapshot latest = AudioEngine.GetSnapshot();
            if (latest == null) return;
            _lastObservedVol = latest.MasterVolume;
            _lastObservedMuted = latest.MasterMuted;

            UpdateTrayIconForVolume(latest.MasterVolume, latest.MasterMuted);

            string topo = ComputeTopologyKey(latest);
            if (!string.Equals(topo, _lastTopologyKey, StringComparison.Ordinal))
            {
                _audio = latest;
                RebuildUi();
                UpdateLayout();
                AnchorToBottomRight();
                return;
            }

            SyncAudioValuesInPlace(latest);
        }

        private void OnMeterTick(object sender, EventArgs e)
        {
            if (!IsVisible) return;
            if (_settings != null && !_settings.ShowLiveAudioMeter)
            {
                if (_masterMeterBar != null && _masterMeterBar.Width > 0) _masterMeterBar.Width = 0;
                foreach (KeyValuePair<string, SessionRowWidgets> kv in _sessionRows)
                {
                    if (kv.Value != null && kv.Value.MeterBar != null && kv.Value.MeterBar.Width > 0)
                        kv.Value.MeterBar.Width = 0;
                }
                return;
            }
            float masterPeak;
            Dictionary<string, float> sessionPeaks;
            AudioEngine.GetMeterLevels(out masterPeak, out sessionPeaks);

            if (_masterMeterBar != null && _masterSlider != null)
            {
                bool muted = _audio != null && _audio.MasterMuted;
                float target = muted ? 0f : masterPeak;
                _masterSmoothedPeak = target > _masterSmoothedPeak
                    ? _masterSmoothedPeak + (target - _masterSmoothedPeak) * 0.70f
                    : _masterSmoothedPeak * 0.78f;
                if (_masterSmoothedPeak < 0.006f) _masterSmoothedPeak = 0f;

                double trackW = Math.Max(0, _masterSlider.ActualWidth);
                double visualLevel = _masterSmoothedPeak <= 0f
                    ? 0.0
                    : Math.Max(0.0, Math.Min(1.0, Math.Pow(_masterSmoothedPeak, 0.55)));
                _masterMeterBar.Width = trackW * visualLevel;
            }

            if (_sessionRows.Count > 0)
            {
                foreach (KeyValuePair<string, SessionRowWidgets> kv in _sessionRows)
                {
                    SessionRowWidgets w = kv.Value;
                    if (w == null || w.MeterBar == null || w.VolSlider == null) continue;
                    float raw = 0f;
                    if (sessionPeaks != null) sessionPeaks.TryGetValue(kv.Key, out raw);
                    bool sMuted = false;
                    if (_audio != null && _audio.Sessions != null)
                    {
                        foreach (AudioSessionItem s in _audio.Sessions)
                        {
                            if (s.Id == kv.Key) { sMuted = s.Muted; break; }
                        }
                    }
                    float target = sMuted ? 0f : raw;
                    w.SmoothedPeak = target > w.SmoothedPeak
                        ? w.SmoothedPeak + (target - w.SmoothedPeak) * 0.70f
                        : w.SmoothedPeak * 0.78f;
                    if (w.SmoothedPeak < 0.006f) w.SmoothedPeak = 0f;

                    double trackW = Math.Max(0, w.VolSlider.ActualWidth);
                    double visualLevel = w.SmoothedPeak <= 0f
                        ? 0.0
                        : Math.Max(0.0, Math.Min(1.0, Math.Pow(w.SmoothedPeak, 0.55)));
                    w.MeterBar.Width = trackW * visualLevel;
                }
            }
        }

        private Grid WrapSliderWithMeter(Slider slider, out Border meterBar)
        {
            bool winStyle = IsWindowsStyle;
            Grid host = new Grid { VerticalAlignment = VerticalAlignment.Center };
            double barH = winStyle ? 2.0 : 6.0;
            byte alpha = winStyle ? (byte)90 : (byte)70;
            Color tint = _pal.IsLight ? Color.FromArgb(alpha, 0, 0, 0) : Color.FromArgb(alpha, 255, 255, 255);

            meterBar = new Border
            {
                Height = barH,
                CornerRadius = new CornerRadius(barH / 2.0),
                HorizontalAlignment = HorizontalAlignment.Left,
                VerticalAlignment = VerticalAlignment.Center,
                Margin = new Thickness(0),
                Width = 0,
                IsHitTestVisible = false,
                Background = new SolidColorBrush(tint)
            };

            Panel.SetZIndex(slider, 0);
            Panel.SetZIndex(meterBar, 1);
            host.Children.Add(slider);
            host.Children.Add(meterBar);
            return host;
        }

        private void SyncAudioValuesInPlace(AudioSnapshot latest)
        {
            if (latest == null) return;
            bool masterChanged = _audio == null || _audio.MasterVolume != latest.MasterVolume || _audio.MasterMuted != latest.MasterMuted;
            _audio = latest;

            _isUpdatingUi = true;
            try
            {
                if (_masterSlider != null && Math.Abs(_masterSlider.Value - latest.MasterVolume) > 0.5)
                {
                    _masterSlider.Value = latest.MasterVolume;
                }
                UpdateMasterVisuals(latest.MasterVolume, latest.MasterMuted);

                if (latest.Sessions != null)
                {
                    foreach (AudioSessionItem sess in latest.Sessions)
                    {
                        SessionRowWidgets w;
                        if (_sessionRows.TryGetValue(sess.Id, out w))
                        {
                            if (w.VolSlider != null && Math.Abs(w.VolSlider.Value - sess.Volume) > 0.5)
                            {
                                w.VolSlider.Value = sess.Volume;
                            }
                            if (w.ValText != null)
                            {
                                bool winStyle = IsWindowsStyle;
                                w.ValText.Text = sess.Muted ? Strings.Get("Muted") : (winStyle ? sess.Volume.ToString() : (sess.Volume + "%"));
                                if (winStyle) w.ValText.FontSize = sess.Muted ? 11.5 : 17;
                            }
                        }
                    }
                }
            }
            finally
            {
                _isUpdatingUi = false;
            }

            if (masterChanged)
            {
                RebuildTrayMenu();
            }
        }

        private void UpdateMasterVisuals(int volume, bool muted)
        {
            if (_masterValText != null)
            {
                bool winStyle = IsWindowsStyle;
                _masterValText.Text = muted ? Strings.Get("Muted") : (winStyle ? volume.ToString() : (volume + "%"));
                if (winStyle) _masterValText.FontSize = muted ? 12 : 21;
            }
            if (_masterIconView != null && _pal != null)
            {
                IconFactory.UpdateSpeakerView(_masterIconView, volume, muted, new SolidColorBrush(_pal.TextPrimary), new SolidColorBrush(_pal.TextMuted));
            }
            UpdateTrayIconForVolume(volume, muted);
        }

        private void UpdateTrayIconForVolume(int volume, bool muted)
        {
            if (_trayIcon == null) return;
            int bucket = IconFactory.GetVolumeBucket(volume, muted);
            bool light = IconFactory.IsLightTaskbar();
            if (bucket != _lastTrayBucket || light != _lastTrayLight)
            {
                _lastTrayBucket = bucket;
                _lastTrayLight = light;
                _trayIcon.Icon = IconFactory.GetCachedVolumeTrayIcon(volume, muted);
            }
        }

        private bool OnGlobalMouseInput(GlobalMouseEventArgs e)
        {
            if (e.IsOverTrayIcon && (e.Kind == MouseInputKind.WheelUp || e.Kind == MouseInputKind.WheelDown))
            {
                bool up = e.Kind == MouseInputKind.WheelUp;
                int configured = (_settings != null && _settings.TrayScrollStep >= 1 && _settings.TrayScrollStep <= 25)
                    ? _settings.TrayScrollStep
                    : 5;
                int step = e.Shift ? Math.Max(1, configured / 2) : configured;
                int delta = up ? step : -step;
                Dispatcher.BeginInvoke(new Action(delegate
                {
                    AdjustMasterVolumeBy(delta, true);
                }));
                e.Handled = true;
                return true;
            }
            return false;
        }

        private void AdjustMasterVolumeBy(int delta, bool showOsd)
        {
            AudioSnapshot snap = AudioEngine.GetSnapshot();
            int next = Math.Max(0, Math.Min(100, snap.MasterVolume + delta));
            _lastSelfVolumeSetUtc = DateTime.UtcNow;
            _lastObservedVol = next;
            _lastObservedMuted = false;
            AudioEngine.SetMasterVolume(next, false);
            snap.MasterVolume = next;
            snap.MasterMuted = false;

            SyncAudioValuesInPlace(snap);
            if (!IsVisible && showOsd && _settings.ShowBrieflyOnLevelChange && _osdPopup != null)
            {
                _osdPopup.ShowVolume(_pal, _settings.FlyoutOpacity / 100.0, Strings.Get("MasterVolume"), ResolveActiveDeviceName(), next, false);
            }
        }

        private string ResolveActiveDeviceName()
        {
            AudioSnapshot snap = _audio ?? AudioEngine.GetSnapshot();
            if (snap != null && snap.Devices != null)
            {
                AudioDeviceItem def = snap.Devices.Find(d => d.IsDefault);
                if (def != null && !string.IsNullOrEmpty(def.Name)) return def.Name;
            }
            return "";
        }

        private void OnSourceInitialized(object sender, EventArgs e)
        {
            IntPtr hwnd = new WindowInteropHelper(this).Handle;
            int ex = NativeMethods.GetWindowLong(hwnd, NativeMethods.GWL_EXSTYLE);
            NativeMethods.SetWindowLong(hwnd, NativeMethods.GWL_EXSTYLE, ex | NativeMethods.WS_EX_TOOLWINDOW);
            _hwndSource = HwndSource.FromHwnd(hwnd);
            if (_hwndSource != null)
            {
                _hwndSource.AddHook(WndProc);
            }
            RegisterAppHotkeys();
        }

        public void RegisterAppHotkeys()
        {
            if (_hwndSource == null) return;
            IntPtr hwnd = _hwndSource.Handle;
            UnregisterAppHotkeys();
            if (_settings == null || !_settings.EnableHotkeys || _settings.Hotkeys == null) return;
            if (_appWindow != null && _appWindow.IsRecordingHotkey) return;

            int id = HOTKEY_BASE_ID;
            foreach (HotkeyBinding hk in _settings.Hotkeys)
            {
                if (!hk.Enabled || hk.VirtualKey == 0) continue;
                uint mods = 0;
                if (hk.Ctrl) mods |= NativeMethods.MOD_CONTROL;
                if (hk.Alt) mods |= NativeMethods.MOD_ALT;
                if (hk.Shift) mods |= NativeMethods.MOD_SHIFT;
                if (hk.Action == "MuteToggle" || hk.Action == "CyclePresets" || hk.Action == "CycleDevices") mods |= NativeMethods.MOD_NOREPEAT;

                if (NativeMethods.RegisterHotKey(hwnd, id, mods, hk.VirtualKey))
                {
                    _registeredHotkeys[id] = hk;
                }
                id++;
            }
        }

        private void UnregisterAppHotkeys()
        {
            if (_hwndSource == null) return;
            IntPtr hwnd = _hwndSource.Handle;
            foreach (int id in _registeredHotkeys.Keys)
            {
                NativeMethods.UnregisterHotKey(hwnd, id);
            }
            _registeredHotkeys.Clear();
        }

        private void ExecuteHotkey(HotkeyBinding hk)
        {
            if (hk == null) return;
            int step = hk.Step > 0 ? hk.Step : 5;
            if (hk.Action == "VolUp")
            {
                AdjustMasterVolumeBy(step, true);
            }
            else if (hk.Action == "VolDown")
            {
                AdjustMasterVolumeBy(-step, true);
            }
            else if (hk.Action == "MuteToggle")
            {
                AudioSnapshot snap = AudioEngine.GetSnapshot();
                bool nextMute = !snap.MasterMuted;
                _lastSelfVolumeSetUtc = DateTime.UtcNow;
                _lastObservedVol = snap.MasterVolume;
                _lastObservedMuted = nextMute;
                AudioEngine.SetMasterVolume(snap.MasterVolume, nextMute);
                snap.MasterMuted = nextMute;
                SyncAudioValuesInPlace(snap);
                if (!IsVisible && _settings.ShowBrieflyOnLevelChange && _osdPopup != null)
                {
                    _osdPopup.ShowVolume(_pal, _settings.FlyoutOpacity / 100.0, Strings.Get("MasterVolume"), ResolveActiveDeviceName(), snap.MasterVolume, nextMute);
                }
            }
            else if (hk.Action == "CyclePresets")
            {
                if (_settings.Presets == null || _settings.Presets.Count == 0) return;
                int cur = -1;
                for (int i = 0; i < _settings.Presets.Count; i++)
                {
                    if (string.Equals(_settings.Presets[i].Id, _settings.ActivePresetId, StringComparison.OrdinalIgnoreCase))
                    {
                        cur = i;
                        break;
                    }
                }
                int nextIdx = (cur + 1) % _settings.Presets.Count;
                AudioPresetItem p = _settings.Presets[nextIdx];
                ApplyAudioPreset(p, true);
            }
            else if (hk.Action == "CycleDevices")
            {
                AudioSnapshot curSnap = AudioEngine.GetSnapshot();
                if (curSnap == null || curSnap.Devices == null || curSnap.Devices.Count == 0) return;
                int cur = curSnap.Devices.FindIndex(d => d.IsDefault);
                int nextIdx = (cur + 1) % curSnap.Devices.Count;
                AudioDeviceItem nextDev = curSnap.Devices[nextIdx];
                if (nextDev == null || string.IsNullOrEmpty(nextDev.Id)) return;

                _lastSelfVolumeSetUtc = DateTime.UtcNow;
                AudioEngine.SetDefaultDevice(nextDev.Id);
                AudioSnapshot fresh = AudioEngine.GetSnapshot();
                if (fresh != null)
                {
                    _lastObservedVol = fresh.MasterVolume;
                    _lastObservedMuted = fresh.MasterMuted;
                }
                RefreshAudioAndRebuild();
                if (!IsVisible && _settings.ShowBrieflyOnLevelChange && _osdPopup != null)
                {
                    int pct = fresh != null ? fresh.MasterVolume : 0;
                    bool muted = fresh != null && fresh.MasterMuted;
                    _osdPopup.ShowMode(_pal, _settings.FlyoutOpacity / 100.0, nextDev.Name, Strings.Get("OutputDevices"), pct, muted);
                }
            }
        }

        public void ApplyAudioPreset(AudioPresetItem p, bool showOsd)
        {
            if (p == null) return;
            _settings.ActivePresetId = p.Id;
            if (p.ApplyVolume)
            {
                _lastSelfVolumeSetUtc = DateTime.UtcNow;
                _lastObservedVol = p.MasterVolume;
                _lastObservedMuted = false;
                AudioEngine.SetMasterVolume(p.MasterVolume, false);
            }
            string eqName = "";
            if (!string.IsNullOrEmpty(p.EqProfileId) && _settings.EqProfiles != null)
            {
                EqProfile eq = _settings.EqProfiles.Find(x => x.Id == p.EqProfileId);
                if (eq != null)
                {
                    _settings.ActiveEqProfileId = eq.Id;
                    eqName = eq.Name;
                    AudioEngine.ApplyEqBands(eq.Bands, _settings.EqualizerEnabled);
                }
            }
            SettingsManager.Save(_settings);
            UpdateEqChipsVisualState();

            AudioSnapshot snap = AudioEngine.GetSnapshot();
            _lastObservedVol = snap.MasterVolume;
            _lastObservedMuted = snap.MasterMuted;
            SyncAudioValuesInPlace(snap);
            if (!IsVisible && showOsd && _settings.ShowBrieflyOnLevelChange && _osdPopup != null)
            {
                string eqDetail = !string.IsNullOrEmpty(eqName)
                    ? ("EQ: " + (_settings.EqualizerEnabled ? eqName : Strings.Get("EqStateOff")))
                    : "";
                _osdPopup.ShowMode(_pal, _settings.FlyoutOpacity / 100.0, p.Name, eqDetail, snap.MasterVolume, snap.MasterMuted);
            }
        }

        private IntPtr WndProc(IntPtr hwnd, int msg, IntPtr wParam, IntPtr lParam, ref bool handled)
        {
            if (msg == NativeMethods.WM_HOTKEY)
            {
                HotkeyBinding hk;
                if (_registeredHotkeys.TryGetValue(wParam.ToInt32(), out hk))
                {
                    ExecuteHotkey(hk);
                    handled = true;
                }
            }
            else if (msg == (int)_showInstanceMessage)
            {
                handled = true;
                Dispatcher.BeginInvoke(new Action(delegate { ShowFlyout(); }));
            }
            return IntPtr.Zero;
        }

        private void SetupTrayIcon()
        {
            _lastTrayLight = IconFactory.IsLightTaskbar();
            _lastTrayBucket = IconFactory.GetVolumeBucket(_audio != null ? _audio.MasterVolume : 100, _audio != null && _audio.MasterMuted);
            _trayIcon = new Forms.NotifyIcon
            {
                Text = "Sesle · Tarus",
                Visible = _settings == null || _settings.ShowTrayIcon,
                Icon = IconFactory.GetCachedVolumeTrayIcon(_audio != null ? _audio.MasterVolume : 100, _audio != null && _audio.MasterMuted)
            };
            RebuildTrayMenu();
            _trayIcon.MouseClick += delegate(object s, Forms.MouseEventArgs e)
            {
                if (e.Button == Forms.MouseButtons.Left)
                {
                    Dispatcher.BeginInvoke(new Action(delegate
                    {
                        if (IsVisible)
                        {
                            Hide();
                        }
                        else if ((DateTime.UtcNow - _lastDeactivatedUtc).TotalMilliseconds > 220)
                        {
                            ShowFlyout();
                        }
                    }));
                }
            };
        }

        private void RebuildTrayMenu()
        {
            if (_trayIcon == null) return;
            _pal = CreateFlyoutPalette();
            Forms.ContextMenuStrip menu = new Forms.ContextMenuStrip
            {
                Renderer = new TarusTrayMenuRenderer(_pal),
                ShowImageMargin = false,
                Font = new System.Drawing.Font("Segoe UI", 9.5f),
                Padding = new Forms.Padding(4, 6, 4, 6),
                MinimumSize = new System.Drawing.Size(210, 0)
            };

            Forms.ToolStripMenuItem openWin = new Forms.ToolStripMenuItem(Strings.Get("OpenWindow"));
            openWin.Padding = new Forms.Padding(8, 5, 12, 5);
            openWin.Click += delegate { OpenAppWindow(SesleTab.Mixer); };

            Forms.ToolStripMenuItem settingsItem = new Forms.ToolStripMenuItem(Strings.Get("OpenSettings"));
            settingsItem.Padding = new Forms.Padding(8, 5, 12, 5);
            settingsItem.Click += delegate { OpenAppWindow(SesleTab.General); };

            Forms.ToolStripMenuItem exitItem = new Forms.ToolStripMenuItem(Strings.Get("Exit"));
            exitItem.Padding = new Forms.Padding(8, 5, 12, 5);
            exitItem.Click += delegate { ExitApplication(); };

            Forms.ToolStripMenuItem winSound = new Forms.ToolStripMenuItem(Strings.Get("WindowsSound"));
            winSound.Padding = new Forms.Padding(8, 5, 12, 5);
            winSound.Click += delegate
            {
                try { Process.Start("ms-settings:sound"); } catch { }
            };

            Forms.ToolStripMenuItem refreshItem = new Forms.ToolStripMenuItem(Strings.Get("RefreshTooltip"));
            refreshItem.Padding = new Forms.Padding(8, 5, 12, 5);
            refreshItem.Click += delegate { RefreshAudioAndRebuild(); };

            Forms.ToolStripMenuItem muteItem = new Forms.ToolStripMenuItem(_audio.MasterMuted ? Strings.Get("UnmuteMaster") : Strings.Get("MuteMaster"));
            muteItem.Padding = new Forms.Padding(8, 5, 12, 5);
            muteItem.Click += delegate
            {
                AudioSnapshot snap = AudioEngine.GetSnapshot();
                bool nextMute = !snap.MasterMuted;
                AudioEngine.SetMasterVolume(snap.MasterVolume, nextMute);
                snap.MasterMuted = nextMute;
                SyncAudioValuesInPlace(snap);
            };

            menu.Items.Add(openWin);
            menu.Items.Add(settingsItem);
            menu.Items.Add(exitItem);
            menu.Items.Add(new Forms.ToolStripSeparator());
            menu.Items.Add(winSound);
            menu.Items.Add(refreshItem);
            menu.Items.Add(muteItem);
            _trayIcon.ContextMenuStrip = menu;
        }

        private void RebuildUi()
        {
            bool winStyle = IsWindowsStyle;
            _pal = CreateFlyoutPalette();
            if (_osdPopup != null) _osdPopup.WindowsStyle = winStyle;
            Resources.MergedDictionaries.Clear();
            Resources.MergedDictionaries.Add(ThemeResources.CreateResourceDictionary(_pal));
            _sessionRows.Clear();
            _lastTopologyKey = ComputeTopologyKey(_audio);

            Grid root = new Grid { Margin = new Thickness(12) };
            _cardBorder = new Border
            {
                CornerRadius = new CornerRadius(winStyle ? 6 : 10),
                Background = new SolidColorBrush(_pal.WindowBg),
                BorderBrush = new SolidColorBrush(_pal.WindowBorder),
                BorderThickness = new Thickness(1),
                Effect = new DropShadowEffect
                {
                    BlurRadius = winStyle ? 12 : 16,
                    ShadowDepth = winStyle ? 2 : 4,
                    Opacity = winStyle ? (_pal.IsLight ? 0.14 : 0.34) : (_pal.IsLight ? 0.18 : 0.48),
                    Color = Colors.Black
                }
            };

            Grid overlayWrap = new Grid();
            StackPanel stack = new StackPanel { Margin = winStyle ? new Thickness(16, 14, 16, 14) : new Thickness(14, 12, 14, 14) };

            // Header
            Grid header = new Grid { Margin = new Thickness(0, 0, 0, winStyle ? 14 : 12) };
            header.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
            header.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            header.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });

            if (!winStyle)
            {
                Image iconImg = new Image
                {
                    Source = IconFactory.CreateWpfAppIcon(64),
                    Width = 18,
                    Height = 18,
                    VerticalAlignment = VerticalAlignment.Center,
                    Margin = new Thickness(0, 0, 8, 0)
                };
                RenderOptions.SetBitmapScalingMode(iconImg, BitmapScalingMode.Fant);
                Grid.SetColumn(iconImg, 0);
                header.Children.Add(iconImg);

                StackPanel titleArea = new StackPanel { Orientation = Orientation.Horizontal, VerticalAlignment = VerticalAlignment.Center };
                titleArea.Children.Add(new TextBlock
                {
                    Text = "Sesle",
                    Foreground = new SolidColorBrush(_pal.TextWhite),
                    FontSize = 14,
                    FontWeight = FontWeights.SemiBold,
                    VerticalAlignment = VerticalAlignment.Center
                });
                Border modeBadge = new Border
                {
                    CornerRadius = new CornerRadius(4),
                    Background = new SolidColorBrush(Color.FromArgb(40, _pal.Accent.R, _pal.Accent.G, _pal.Accent.B)),
                    BorderBrush = new SolidColorBrush(Color.FromArgb(90, _pal.Accent.R, _pal.Accent.G, _pal.Accent.B)),
                    BorderThickness = new Thickness(1),
                    Padding = new Thickness(5, 1, 5, 1),
                    Margin = new Thickness(8, 1, 0, 0),
                    VerticalAlignment = VerticalAlignment.Center,
                    Visibility = (_settings == null || _settings.ShowModeBadge) ? Visibility.Visible : Visibility.Collapsed,
                    Child = new TextBlock
                    {
                        Text = _audio.EqualizerAvailable ? "APO" : "WASAPI",
                        Foreground = new SolidColorBrush(_pal.LinkBlue),
                        FontFamily = TarusPalette.MonoFont,
                        FontSize = 10,
                        FontWeight = FontWeights.Medium
                    }
                };
                titleArea.Children.Add(modeBadge);
                Grid.SetColumn(titleArea, 1);
                header.Children.Add(titleArea);
            }
            else
            {
                TextBlock winTitle = new TextBlock
                {
                    Text = Strings.Get("WinFlyoutTitle"),
                    Foreground = new SolidColorBrush(_pal.TextWhite),
                    FontSize = 16,
                    FontWeight = FontWeights.SemiBold,
                    VerticalAlignment = VerticalAlignment.Center
                };
                Grid.SetColumn(winTitle, 0);
                Grid.SetColumnSpan(winTitle, 2);
                header.Children.Add(winTitle);
            }

            StackPanel btns = new StackPanel { Orientation = Orientation.Horizontal, VerticalAlignment = VerticalAlignment.Center };
            _settingsBtn = MakeHeaderBtn("M 10.02,5.08 L 10.21,1.86 L 13.79,1.86 L 13.98,5.08 A 7.2,7.2 0 0 1 17,6.82 L 19.89,5.38 L 21.68,8.48 L 18.99,10.26 A 7.2,7.2 0 0 1 18.99,13.74 L 21.68,15.52 L 19.89,18.62 L 17,17.18 A 7.2,7.2 0 0 1 13.98,18.92 L 13.79,22.14 L 10.21,22.14 L 10.02,18.92 A 7.2,7.2 0 0 1 7,17.18 L 4.11,18.62 L 2.32,15.52 L 5.01,13.74 A 7.2,7.2 0 0 1 5.01,10.26 L 2.32,8.48 L 4.11,5.38 L 7,6.82 A 7.2,7.2 0 0 1 10.02,5.08 Z M 15.2,12 A 3.2,3.2 0 1 0 8.8,12 A 3.2,3.2 0 1 0 15.2,12");
            _settingsBtn.ToolTip = Strings.Get("Settings");
            _settingsBtn.Click += delegate { OpenAppWindow(SesleTab.Mixer); };

            _filterBtn = MakeHeaderBtn("M 2.5,3.5 L 13.5,3.5 L 9.5,8.2 L 9.5,12.5 L 6.5,11.2 L 6.5,8.2 Z");
            _filterBtn.Margin = new Thickness(2, 0, 0, 0);
            _filterBtn.ToolTip = Strings.Get("FilterTooltip");
            _filterBtn.Click += delegate
            {
                if (_filterPopup == null) return;
                if (_filterPopup.IsOpen)
                {
                    _filterPopup.IsOpen = false;
                    return;
                }
                if ((DateTime.UtcNow - _filterPopupClosedUtc).TotalMilliseconds < 220) return;
                _filterPopup.PlacementTarget = _filterBtn;
                _filterPopup.IsOpen = true;
            };

            _refreshBtn = MakeHeaderBtn("M13,8 A5,5 0 1 1 11.5,4.5 M11.8,2.2 L12,5 L9.2,4.8");
            _refreshBtn.Margin = new Thickness(2, 0, 0, 0);
            _refreshBtn.ToolTip = Strings.Get("RefreshTooltip");
            _refreshBtn.Click += delegate { RefreshAudioAndRebuild(); };

            if (winStyle)
            {
                _filterBtn.Margin = new Thickness(0, 0, 2, 0);
                _refreshBtn.Margin = new Thickness(2, 0, 2, 0);
                _settingsBtn.Margin = new Thickness(2, 0, 0, 0);
                btns.Children.Add(_filterBtn);
                btns.Children.Add(_refreshBtn);
                btns.Children.Add(_settingsBtn);
            }
            else
            {
                Button minBtn = MakeHeaderBtn("M3,8 L13,8");
                minBtn.Margin = new Thickness(2, 0, 0, 0);
                minBtn.Click += delegate { Hide(); };
                btns.Children.Add(_settingsBtn);
                btns.Children.Add(_filterBtn);
                btns.Children.Add(_refreshBtn);
                btns.Children.Add(minBtn);
            }
            Grid.SetColumn(btns, 2);
            header.Children.Add(btns);
            stack.Children.Add(header);

            // 1. Output devices tiles
            _devicesSection = new StackPanel { Margin = new Thickness(0, 0, 0, 12), Visibility = _settings.ShowDevicesInFlyout ? Visibility.Visible : Visibility.Collapsed };
            foreach (AudioDeviceItem dev in _audio.Devices)
            {
                AudioDeviceItem cdev = dev;
                Button db = new Button
                {
                    Style = (Style)FindResource(cdev.IsDefault ? "PrimaryBlueButton" : "SecondaryActionButton"),
                    Height = 28,
                    FontSize = 11.5,
                    Margin = new Thickness(0, 0, 0, 4),
                    Padding = new Thickness(9, 0, 9, 0),
                    HorizontalContentAlignment = HorizontalAlignment.Left,
                    Content = new TextBlock
                    {
                        Text = (cdev.IsDefault ? "● " : "○ ") + cdev.Name,
                        TextTrimming = TextTrimming.CharacterEllipsis
                    }
                };
                db.Click += delegate
                {
                    AudioEngine.SetDefaultDevice(cdev.Id);
                    RefreshAudioAndRebuild();
                };
                _devicesSection.Children.Add(db);
            }

            // 2. Master Volume slider + dynamic crisp speaker icon (0/1/2/3 waves)
            _masterSection = new StackPanel { Margin = new Thickness(0, 0, 0, 12), Visibility = _settings.ShowMasterInFlyout ? Visibility.Visible : Visibility.Collapsed };
            _masterIconView = IconFactory.CreateSpeakerView(
                winStyle ? 16 : 14,
                _audio.MasterVolume,
                _audio.MasterMuted,
                new SolidColorBrush(_pal.TextPrimary),
                new SolidColorBrush(_pal.TextMuted));

            Button mm = new Button
            {
                Content = _masterIconView,
                Style = (Style)FindResource(winStyle ? "HeaderIconButton" : "SecondaryActionButton"),
                Width = winStyle ? 24 : 28,
                Height = 24,
                Padding = new Thickness(0),
                Margin = new Thickness(0, 0, 8, 0),
                ToolTip = _audio.MasterMuted ? Strings.Get("UnmuteMaster") : Strings.Get("MuteMaster")
            };
            Slider ms = new Slider
            {
                Minimum = 0,
                Maximum = 100,
                Value = _audio.MasterVolume,
                Style = (Style)FindResource(winStyle ? "WinSliderStyle" : "BlueSliderStyle"),
                VerticalAlignment = VerticalAlignment.Center
            };
            TextBlock mv = new TextBlock
            {
                Text = _audio.MasterMuted ? Strings.Get("Muted") : (winStyle ? _audio.MasterVolume.ToString() : (_audio.MasterVolume + "%")),
                Foreground = new SolidColorBrush(winStyle ? _pal.TextWhite : _pal.LinkBlue),
                FontFamily = winStyle ? TarusPalette.UiFont : TarusPalette.MonoFont,
                FontSize = winStyle ? (_audio.MasterMuted ? 12 : 21) : 12,
                FontWeight = winStyle ? FontWeights.Normal : FontWeights.SemiBold,
                HorizontalAlignment = HorizontalAlignment.Right,
                VerticalAlignment = VerticalAlignment.Center
            };
            Border masterMeter;
            Grid msWrap = WrapSliderWithMeter(ms, out masterMeter);
            _masterSlider = ms;
            _masterMeterBar = masterMeter;
            _masterSmoothedPeak = 0f;
            _masterValText = mv;
            _masterMuteBtn = mm;

            mm.Click += delegate
            {
                _audio.MasterMuted = !_audio.MasterMuted;
                int v = (int)ms.Value;
                _lastSelfVolumeSetUtc = DateTime.UtcNow;
                _lastObservedVol = v;
                _lastObservedMuted = _audio.MasterMuted;
                AudioEngine.SetMasterVolume(v, _audio.MasterMuted);
                UpdateMasterVisuals(v, _audio.MasterMuted);
                RebuildTrayMenu();
            };
            ms.ValueChanged += delegate(object s, RoutedPropertyChangedEventArgs<double> e)
            {
                if (_isUpdatingUi) return;
                int v = (int)Math.Round(e.NewValue);
                _lastSelfVolumeSetUtc = DateTime.UtcNow;
                _lastObservedVol = v;
                _lastObservedMuted = false;
                _audio.MasterVolume = v;
                _audio.MasterMuted = false;
                AudioEngine.SetMasterVolume(v, false);
                UpdateMasterVisuals(v, false);
            };
            _masterSection.PreviewMouseWheel += delegate(object s, MouseWheelEventArgs e)
            {
                int step = (Keyboard.Modifiers & ModifierKeys.Shift) != 0 ? 5 : 2;
                double delta = e.Delta > 0 ? step : -step;
                ms.Value = Math.Max(0, Math.Min(100, ms.Value + delta));
                e.Handled = true;
            };

            if (winStyle)
            {
                string devName = ResolveActiveDeviceName();
                if (string.IsNullOrEmpty(devName)) devName = Strings.Get("MasterVolume");

                Grid mhWin = new Grid { Margin = new Thickness(0, 0, 0, 4) };
                mhWin.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
                mhWin.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
                Grid.SetColumn(mm, 0);
                mhWin.Children.Add(mm);
                TextBlock devLabel = new TextBlock
                {
                    Text = devName,
                    Foreground = new SolidColorBrush(_pal.TextPrimary),
                    FontSize = 13,
                    FontWeight = FontWeights.Normal,
                    TextTrimming = TextTrimming.CharacterEllipsis,
                    VerticalAlignment = VerticalAlignment.Center
                };
                Grid.SetColumn(devLabel, 1);
                mhWin.Children.Add(devLabel);
                _masterSection.Children.Add(mhWin);

                Grid mcWin = new Grid();
                mcWin.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
                mcWin.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto, MinWidth = 42 });
                Grid.SetColumn(msWrap, 0);
                mv.Margin = new Thickness(12, 0, 0, 0);
                Grid.SetColumn(mv, 1);
                mcWin.Children.Add(msWrap);
                mcWin.Children.Add(mv);
                _masterSection.Children.Add(mcWin);
            }
            else
            {
                Grid mh = new Grid { Margin = new Thickness(0, 0, 0, 4) };
                mh.Children.Add(new TextBlock
                {
                    Text = Strings.Get("MasterVolume"),
                    Foreground = new SolidColorBrush(_pal.TextPrimary),
                    FontSize = 12.5,
                    FontWeight = FontWeights.Medium,
                    HorizontalAlignment = HorizontalAlignment.Left
                });
                mh.Children.Add(mv);
                _masterSection.Children.Add(mh);

                Grid mc = new Grid();
                mc.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
                mc.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
                Grid.SetColumn(mm, 0);
                Grid.SetColumn(msWrap, 1);
                mc.Children.Add(mm);
                mc.Children.Add(msWrap);
                _masterSection.Children.Add(mc);
            }

            // 3. Per-app compact mixer
            _appsSection = new StackPanel { Margin = new Thickness(0, 0, 0, 12), Visibility = _settings.ShowAppsInFlyout ? Visibility.Visible : Visibility.Collapsed };
            _appsSection.Children.Add(new TextBlock
            {
                Text = Strings.Get("AppMixer"),
                Foreground = new SolidColorBrush(_pal.TextMuted),
                FontSize = 11.5,
                FontWeight = FontWeights.SemiBold,
                Margin = new Thickness(0, 0, 0, 6)
            });
            int shown = 0;
            foreach (AudioSessionItem sess in _audio.Sessions)
            {
                if (shown >= 5) break;
                shown++;
                AudioSessionItem cs = sess;
                StackPanel row = new StackPanel { Margin = new Thickness(0, 0, 0, winStyle ? 8 : 6) };
                TextBlock av = new TextBlock
                {
                    Text = cs.Muted ? Strings.Get("Muted") : (winStyle ? cs.Volume.ToString() : (cs.Volume + "%")),
                    Foreground = new SolidColorBrush(winStyle ? _pal.TextPrimary : _pal.TextMuted),
                    FontFamily = winStyle ? TarusPalette.UiFont : TarusPalette.MonoFont,
                    FontSize = winStyle ? (cs.Muted ? 11.5 : 17) : 11,
                    HorizontalAlignment = HorizontalAlignment.Right,
                    VerticalAlignment = VerticalAlignment.Center
                };
                Slider aslider = new Slider
                {
                    Minimum = 0,
                    Maximum = 100,
                    Value = cs.Volume,
                    Style = (Style)FindResource(winStyle ? "WinSliderStyle" : "BlueSliderStyle"),
                    Height = winStyle ? 22 : 20,
                    VerticalAlignment = VerticalAlignment.Center
                };
                aslider.ValueChanged += delegate(object s, RoutedPropertyChangedEventArgs<double> e)
                {
                    if (_isUpdatingUi) return;
                    int v = (int)Math.Round(e.NewValue);
                    cs.Volume = v;
                    cs.Muted = false;
                    AudioEngine.SetSessionVolume(cs.Id, v, false);
                    av.Text = winStyle ? v.ToString() : (v + "%");
                    if (winStyle) av.FontSize = 17;
                };
                row.PreviewMouseWheel += delegate(object s, MouseWheelEventArgs e)
                {
                    int step = (Keyboard.Modifiers & ModifierKeys.Shift) != 0 ? 5 : 2;
                    double delta = e.Delta > 0 ? step : -step;
                    aslider.Value = Math.Max(0, Math.Min(100, aslider.Value + delta));
                    e.Handled = true;
                };
                Border sessionMeter;
                Grid asliderWrap = WrapSliderWithMeter(aslider, out sessionMeter);
                _sessionRows[cs.Id] = new SessionRowWidgets { SessionId = cs.Id, VolSlider = aslider, ValText = av, MeterBar = sessionMeter, SmoothedPeak = 0f };

                if (winStyle)
                {
                    row.Children.Add(new TextBlock
                    {
                        Text = cs.Name,
                        Foreground = new SolidColorBrush(_pal.TextPrimary),
                        FontSize = 12.5,
                        TextTrimming = TextTrimming.CharacterEllipsis,
                        Margin = new Thickness(0, 0, 0, 2)
                    });
                    Grid acWin = new Grid();
                    acWin.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
                    acWin.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto, MinWidth = 42 });
                    Grid.SetColumn(asliderWrap, 0);
                    av.Margin = new Thickness(12, 0, 0, 0);
                    Grid.SetColumn(av, 1);
                    acWin.Children.Add(asliderWrap);
                    acWin.Children.Add(av);
                    row.Children.Add(acWin);
                }
                else
                {
                    Grid ah = new Grid();
                    ah.Children.Add(new TextBlock
                    {
                        Text = cs.Name,
                        Foreground = new SolidColorBrush(_pal.TextPrimary),
                        FontSize = 11.5,
                        HorizontalAlignment = HorizontalAlignment.Left
                    });
                    ah.Children.Add(av);
                    row.Children.Add(ah);
                    row.Children.Add(asliderWrap);
                }
                _appsSection.Children.Add(row);
            }
            if (shown == 0)
            {
                _appsSection.Children.Add(new TextBlock
                {
                    Text = Strings.Get("NoSessions"),
                    Foreground = new SolidColorBrush(_pal.TextMuted),
                    FontSize = 11
                });
            }

            if (winStyle)
            {
                stack.Children.Add(_masterSection);
                stack.Children.Add(_appsSection);
                stack.Children.Add(_devicesSection);
            }
            else
            {
                stack.Children.Add(_devicesSection);
                stack.Children.Add(_masterSection);
                stack.Children.Add(_appsSection);
            }

            // 4. EQ Mode chips + Enable/Disable switch + Custom ("Özel") fast switching
            _eqSection = new StackPanel { Visibility = _settings.ShowEqInFlyout ? Visibility.Visible : Visibility.Collapsed };
            Grid eqHead = new Grid { Margin = new Thickness(0, 0, 0, 7) };
            eqHead.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            eqHead.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
            eqHead.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });

            TextBlock eqTitle = new TextBlock
            {
                Text = Strings.Get("EqModes"),
                Foreground = new SolidColorBrush(_pal.TextMuted),
                FontSize = 11.5,
                FontWeight = FontWeights.SemiBold,
                VerticalAlignment = VerticalAlignment.Center
            };
            Grid.SetColumn(eqTitle, 0);
            eqHead.Children.Add(eqTitle);

            if (!_audio.EqualizerAvailable)
            {
                Button apoHintBtn = new Button
                {
                    Content = Strings.Get("EqApoNeededBadge"),
                    Style = (Style)FindResource("SecondaryActionButton"),
                    Height = 20,
                    FontSize = 10,
                    Padding = new Thickness(7, 0, 7, 0),
                    Margin = new Thickness(0, 0, 8, 0),
                    Foreground = new SolidColorBrush(Color.FromRgb(251, 191, 36)),
                    ToolTip = Strings.Get("EqApoMissing")
                };
                apoHintBtn.Click += delegate { OpenAppWindow(SesleTab.Equalizer); };
                Grid.SetColumn(apoHintBtn, 1);
                eqHead.Children.Add(apoHintBtn);
            }

            _eqToggleSwitch = new CheckBox
            {
                Style = (Style)FindResource("Win11ToggleSwitch"),
                IsChecked = _settings.EqualizerEnabled,
                VerticalAlignment = VerticalAlignment.Center,
                ToolTip = Strings.Get("EqEnabledLabel")
            };
            _eqToggleSwitch.Click += delegate
            {
                _settings.EqualizerEnabled = (_eqToggleSwitch.IsChecked == true);
                ApplyActiveEqToEngine();
                SettingsManager.Save(_settings);
                UpdateEqChipsVisualState();
            };
            Grid.SetColumn(_eqToggleSwitch, 2);
            eqHead.Children.Add(_eqToggleSwitch);
            _eqSection.Children.Add(eqHead);

            _eqChipsWrap = new StackPanel();
            _eqChipButtons.Clear();
            List<EqProfile> eqList = _settings.EqProfiles ?? new List<EqProfile>();
            const int maxPerRow = 5;
            for (int r = 0; r < eqList.Count; r += maxPerRow)
            {
                int rowCount = Math.Min(maxPerRow, eqList.Count - r);
                Grid rowGrid = new Grid { Margin = new Thickness(0, 0, 0, (r + maxPerRow < eqList.Count) ? 5 : 0) };
                for (int c = 0; c < rowCount; c++)
                {
                    if (c > 0) rowGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(5) });
                    EqProfile cp = eqList[r + c];
                    double weight = Math.Max(4.5, (cp.Name ?? "").Length + 3.5);
                    rowGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(weight, GridUnitType.Star) });

                    bool active = _settings.EqualizerEnabled && cp.Id == _settings.ActiveEqProfileId;
                    Button eb = new Button
                    {
                        Content = cp.Name,
                        Style = (Style)FindResource(active ? "PrimaryBlueButton" : "SecondaryActionButton"),
                        Height = 27,
                        FontSize = 11,
                        Padding = new Thickness(4, 0, 4, 0),
                        HorizontalAlignment = HorizontalAlignment.Stretch,
                        HorizontalContentAlignment = HorizontalAlignment.Center
                    };
                    eb.Click += delegate
                    {
                        _settings.EqualizerEnabled = true;
                        _settings.ActiveEqProfileId = cp.Id;
                        AudioEngine.ApplyEqBands(cp.Bands, true);
                        SettingsManager.Save(_settings);
                        UpdateEqChipsVisualState();
                    };
                    _eqChipButtons[cp.Id] = eb;
                    Grid.SetColumn(eb, c * 2);
                    rowGrid.Children.Add(eb);
                }
                _eqChipsWrap.Children.Add(rowGrid);
            }
            UpdateEqChipsVisualState();
            _eqSection.Children.Add(_eqChipsWrap);
            stack.Children.Add(_eqSection);

            _filterOverlay = BuildFilterOverlay();
            _filterOverlay.Resources = Resources;
            if (_filterPopup != null) _filterPopup.IsOpen = false;
            _filterPopup = new Popup
            {
                AllowsTransparency = true,
                StaysOpen = false,
                Focusable = false,
                PlacementTarget = _filterBtn,
                Placement = PlacementMode.Custom,
                Child = _filterOverlay,
                CustomPopupPlacementCallback = delegate(Size popupSize, Size targetSize, Point offset)
                {
                    double x = targetSize.Width - popupSize.Width + 6;
                    double y = targetSize.Height - 2;
                    return new CustomPopupPlacement[] { new CustomPopupPlacement(new Point(x, y), PopupPrimaryAxis.Horizontal) };
                }
            };
            _filterPopup.Closed += delegate { _filterPopupClosedUtc = DateTime.UtcNow; };

            overlayWrap.Children.Add(stack);
            overlayWrap.Children.Add(_filterPopup);

            _cardBorder.Child = overlayWrap;
            root.Children.Add(_cardBorder);
            Content = root;
        }

        private void ApplyActiveEqToEngine()
        {
            if (_settings == null || _settings.EqProfiles == null || _settings.EqProfiles.Count == 0) return;
            EqProfile eq = _settings.EqProfiles.Find(x => x.Id == _settings.ActiveEqProfileId) ?? _settings.EqProfiles[0];
            AudioEngine.ApplyEqBands(eq.Bands, _settings.EqualizerEnabled);
        }

        private void UpdateEqChipsVisualState()
        {
            if (_eqToggleSwitch != null)
            {
                _eqToggleSwitch.IsChecked = _settings.EqualizerEnabled;
            }
            if (_eqChipsWrap != null)
            {
                _eqChipsWrap.Opacity = _settings.EqualizerEnabled ? 1.0 : 0.45;
            }
            foreach (KeyValuePair<string, Button> kv in _eqChipButtons)
            {
                bool active = _settings.EqualizerEnabled && string.Equals(kv.Key, _settings.ActiveEqProfileId, StringComparison.OrdinalIgnoreCase);
                kv.Value.Style = (Style)FindResource(active ? "PrimaryBlueButton" : "SecondaryActionButton");
            }
        }

        private Border BuildFilterOverlay()
        {
            Border panel = new Border
            {
                Background = new SolidColorBrush(_pal.CardBg),
                BorderBrush = new SolidColorBrush(_pal.WindowBorder),
                BorderThickness = new Thickness(1),
                CornerRadius = new CornerRadius(IsWindowsStyle ? 6 : 8),
                Padding = new Thickness(12, 10, 12, 10),
                MinWidth = 172,
                Margin = new Thickness(6),
                Effect = new DropShadowEffect { BlurRadius = 12, ShadowDepth = 3, Opacity = 0.35, Color = Colors.Black }
            };
            StackPanel sp = new StackPanel();
            sp.Children.Add(new TextBlock
            {
                Text = Strings.Get("FilterTitle"),
                Foreground = new SolidColorBrush(_pal.TextWhite),
                FontSize = 11.5,
                FontWeight = FontWeights.SemiBold,
                Margin = new Thickness(0, 0, 0, 6)
            });
            sp.Children.Add(MakeFilterCb(Strings.Get("OutputDevices"), _settings.ShowDevicesInFlyout, v => { _settings.ShowDevicesInFlyout = v; SaveFilter(); }));
            sp.Children.Add(MakeFilterCb(Strings.Get("MasterVolume"), _settings.ShowMasterInFlyout, v => { _settings.ShowMasterInFlyout = v; SaveFilter(); }));
            sp.Children.Add(MakeFilterCb(Strings.Get("AppMixer"), _settings.ShowAppsInFlyout, v => { _settings.ShowAppsInFlyout = v; SaveFilter(); }));
            sp.Children.Add(MakeFilterCb(Strings.Get("EqModes"), _settings.ShowEqInFlyout, v => { _settings.ShowEqInFlyout = v; SaveFilter(); }));
            panel.Child = sp;
            return panel;
        }

        private CheckBox MakeFilterCb(string text, bool state, Action<bool> onChanged)
        {
            CheckBox cb = new CheckBox
            {
                Content = text,
                IsChecked = state,
                Style = (Style)FindResource("ModernCheckBox"),
                Foreground = new SolidColorBrush(_pal.TextPrimary),
                FontSize = 11.5,
                Margin = new Thickness(0, 3, 0, 3)
            };
            cb.Checked += delegate { onChanged(true); };
            cb.Unchecked += delegate { onChanged(false); };
            return cb;
        }

        private void SaveFilter()
        {
            SettingsManager.Save(_settings);
            _devicesSection.Visibility = _settings.ShowDevicesInFlyout ? Visibility.Visible : Visibility.Collapsed;
            _masterSection.Visibility = _settings.ShowMasterInFlyout ? Visibility.Visible : Visibility.Collapsed;
            _appsSection.Visibility = _settings.ShowAppsInFlyout ? Visibility.Visible : Visibility.Collapsed;
            _eqSection.Visibility = _settings.ShowEqInFlyout ? Visibility.Visible : Visibility.Collapsed;
            UpdateLayout();
            AnchorToBottomRight();
        }

        private Button MakeHeaderBtn(string data)
        {
            return new Button
            {
                Width = 26,
                Height = 26,
                Style = (Style)FindResource("HeaderIconButton"),
                Content = new Path
                {
                    Data = Geometry.Parse(data),
                    Stroke = new SolidColorBrush(_pal.TextMuted),
                    StrokeThickness = 1.5,
                    StrokeStartLineCap = PenLineCap.Round,
                    StrokeEndLineCap = PenLineCap.Round,
                    Width = 13.5,
                    Height = 13.5,
                    Stretch = Stretch.Uniform
                }
            };
        }

        public void ShowFlyout()
        {
            ShowFlyout(false);
        }

        public void ShowFlyout(bool autoHideAfter10Seconds)
        {
            if (_startupAutoHideTimer != null)
            {
                _startupAutoHideTimer.Stop();
            }
            _lastShownUtc = DateTime.UtcNow;
            AudioSnapshot latest = AudioEngine.GetSnapshot();
            string nextTopo = ComputeTopologyKey(latest);
            _audio = latest;

            Opacity = 0;
            if (!string.Equals(nextTopo, _lastTopologyKey, StringComparison.Ordinal))
            {
                RebuildUi();
                RebuildTrayMenu();
            }
            else
            {
                SyncAudioValuesInPlace(latest);
            }

            Show();
            WindowState = WindowState.Normal;
            UpdateLayout();
            PositionNearTray();
            Opacity = GetTargetFlyoutOpacity();

            try
            {
                IntPtr hwnd = new WindowInteropHelper(this).Handle;
                if (hwnd != IntPtr.Zero) NativeMethods.SetForegroundWindow(hwnd);
            }
            catch { }
            Activate();
            Focus();

            if (autoHideAfter10Seconds)
            {
                if (_startupAutoHideTimer == null)
                {
                    _startupAutoHideTimer = new DispatcherTimer { Interval = TimeSpan.FromSeconds(10) };
                    _startupAutoHideTimer.Tick += delegate
                    {
                        if (!IsVisible)
                        {
                            _startupAutoHideTimer.Stop();
                            return;
                        }
                        if (!IsMouseOver && Mouse.LeftButton != MouseButtonState.Pressed)
                        {
                            _startupAutoHideTimer.Stop();
                            Hide();
                        }
                    };
                }
                _startupAutoHideTimer.Stop();
                _startupAutoHideTimer.Start();
            }
        }

        private void RefreshAudioAndRebuild()
        {
            _audio = AudioEngine.GetSnapshot();
            RebuildUi();
            RebuildTrayMenu();
            UpdateTrayIconForVolume(_audio.MasterVolume, _audio.MasterMuted);
            if (IsVisible && _hasBeenPositioned)
            {
                UpdateLayout();
                AnchorToBottomRight();
            }
        }

        private void OpenAppWindow(SesleTab tab)
        {
            Hide();
            if (_appWindow != null)
            {
                try
                {
                    _appWindow.SyncExternalState(_settings);
                    _appWindow.SelectTab(tab);
                    if (_appWindow.WindowState == WindowState.Minimized)
                    {
                        _appWindow.WindowState = WindowState.Normal;
                    }
                    if (!_appWindow.IsVisible)
                    {
                        _appWindow.Show();
                    }
                    IntPtr hwnd = new WindowInteropHelper(_appWindow).Handle;
                    if (hwnd != IntPtr.Zero) NativeMethods.SetForegroundWindow(hwnd);
                    _appWindow.Activate();
                    _appWindow.Focus();
                    return;
                }
                catch
                {
                    _appWindow = null;
                }
            }
            _appWindow = new SesleAppWindow(
                _settings,
                tab,
                delegate(AppSettings updated)
                {
                    _settings = updated;
                    if (_trayIcon != null) _trayIcon.Visible = _settings.ShowTrayIcon;
                    RebuildUi();
                    RebuildTrayMenu();
                    RegisterAppHotkeys();
                    EvaluateAppRules();
                    Opacity = GetTargetFlyoutOpacity();
                },
                delegate { RefreshAudioAndRebuild(); }
            );
            _appWindow.Closed += delegate { _appWindow = null; RegisterAppHotkeys(); };
            _appWindow.Show();
            _appWindow.WindowState = WindowState.Normal;
            try
            {
                IntPtr hwnd = new WindowInteropHelper(_appWindow).Handle;
                if (hwnd != IntPtr.Zero) NativeMethods.SetForegroundWindow(hwnd);
            }
            catch { }
            _appWindow.Activate();
            _appWindow.Focus();
        }

        private void PositionNearTray()
        {
            try
            {
                Forms.Screen scr = Forms.Screen.FromPoint(Forms.Cursor.Position);
                PresentationSource src = PresentationSource.FromVisual(this);
                double dpiX = (src != null && src.CompositionTarget != null) ? src.CompositionTarget.TransformToDevice.M11 : 1.0;
                double dpiY = (src != null && src.CompositionTarget != null) ? src.CompositionTarget.TransformToDevice.M22 : 1.0;
                _anchorRight = (scr.WorkingArea.Right / dpiX) - 4;
                _anchorWorkBottom = (scr.WorkingArea.Bottom / dpiY) - 4;
                _anchorWorkTop = (scr.WorkingArea.Top / dpiY) + 6;
                _hasBeenPositioned = true;
                AnchorToBottomRight();
                return;
            }
            catch { }

            Rect wa = SystemParameters.WorkArea;
            _anchorRight = wa.Right - 4;
            _anchorWorkBottom = wa.Bottom - 4;
            _anchorWorkTop = wa.Top + 6;
            _hasBeenPositioned = true;
            AnchorToBottomRight();
        }

        private void AnchorToBottomRight()
        {
            if (!_hasBeenPositioned) return;
            double w = ActualWidth > 0 ? ActualWidth : Width;
            double h = ActualHeight > 0 ? ActualHeight : 340;
            Left = _anchorRight - w;
            Top = Math.Max(_anchorWorkTop, _anchorWorkBottom - h);
        }

        private static string GetForegroundProcessName()
        {
            try
            {
                IntPtr hwnd = NativeMethods.GetForegroundWindow();
                if (hwnd == IntPtr.Zero) return "";
                uint pid;
                NativeMethods.GetWindowThreadProcessId(hwnd, out pid);
                if (pid == 0) return "";
                using (Process proc = Process.GetProcessById((int)pid))
                {
                    return proc.ProcessName ?? "";
                }
            }
            catch
            {
                return "";
            }
        }

        private int[] ResolveRuleEqBands(AudioAppRuleItem rule)
        {
            if (rule == null) return new int[10];
            if (string.Equals(rule.EqProfileId, "rule_custom", StringComparison.OrdinalIgnoreCase))
            {
                return (rule.CustomBands != null && rule.CustomBands.Length == 10)
                    ? (int[])rule.CustomBands.Clone()
                    : new int[10];
            }
            if (_settings != null && _settings.EqProfiles != null)
            {
                EqProfile ep = _settings.EqProfiles.Find(x => string.Equals(x.Id, rule.EqProfileId, StringComparison.OrdinalIgnoreCase));
                if (ep != null && ep.Bands != null && ep.Bands.Length == 10)
                {
                    return (int[])ep.Bands.Clone();
                }
            }
            return SettingsManager.GetDefaultBandsForEqProfile(rule.EqProfileId);
        }

        private void EvaluateAppRules()
        {
            if (_settings == null || !_settings.EnableAppRules || _settings.AppRules == null || _settings.AppRules.Count == 0)
            {
                if (_activeAppRuleId != null) RestoreBeforeAppRule();
                return;
            }

            string fgProc = GetForegroundProcessName();
            if (string.IsNullOrEmpty(fgProc)) return;

            if (fgProc.Equals("Sesle", StringComparison.OrdinalIgnoreCase))
            {
                return;
            }

            AudioAppRuleItem matched = null;
            foreach (AudioAppRuleItem rule in _settings.AppRules)
            {
                if (rule == null || !rule.Enabled || string.IsNullOrWhiteSpace(rule.ProcessName)) continue;
                string normalized = rule.ProcessName.Trim();
                if (normalized.EndsWith(".exe", StringComparison.OrdinalIgnoreCase))
                {
                    normalized = normalized.Substring(0, normalized.Length - 4);
                }
                if (string.Equals(normalized, fgProc, StringComparison.OrdinalIgnoreCase))
                {
                    matched = rule;
                    break;
                }
            }

            if (matched != null)
            {
                if (string.Equals(_activeAppRuleId, matched.Id, StringComparison.Ordinal)) return;

                if (_activeAppRuleId == null)
                {
                    _savedPreRuleEqId = _settings.ActiveEqProfileId ?? "flat";
                    _savedPreRuleEqEnabled = _settings.EqualizerEnabled;
                    _savedPreRuleBands = new int[10];
                    if (_settings.EqProfiles != null)
                    {
                        EqProfile curEq = _settings.EqProfiles.Find(x => string.Equals(x.Id, _savedPreRuleEqId, StringComparison.OrdinalIgnoreCase));
                        if (curEq != null && curEq.Bands != null && curEq.Bands.Length == 10)
                        {
                            _savedPreRuleBands = (int[])curEq.Bands.Clone();
                        }
                    }
                    AudioSnapshot curSnap = AudioEngine.GetSnapshot();
                    _savedPreRuleVolume = curSnap != null ? curSnap.MasterVolume : 100;
                    _savedPreRuleVolumeChanged = false;
                }

                _activeAppRuleId = matched.Id;
                if (matched.ApplyEq)
                {
                    int[] bands = ResolveRuleEqBands(matched);
                    if (!string.Equals(matched.EqProfileId, "rule_custom", StringComparison.OrdinalIgnoreCase))
                    {
                        _settings.ActiveEqProfileId = matched.EqProfileId;
                    }
                    AudioEngine.ApplyEqBands(bands, true);
                    UpdateEqChipsVisualState();
                }
                if (matched.ApplyVolume)
                {
                    _savedPreRuleVolumeChanged = true;
                    _lastSelfVolumeSetUtc = DateTime.UtcNow;
                    int targetVol = Math.Max(0, Math.Min(100, matched.Volume));
                    AudioEngine.SetMasterVolume(targetVol, false);
                    _lastObservedVol = targetVol;
                    _lastObservedMuted = false;
                    SyncAudioValuesInPlace(AudioEngine.GetSnapshot());
                }
            }
            else if (_activeAppRuleId != null)
            {
                RestoreBeforeAppRule();
            }
        }

        private void RestoreBeforeAppRule()
        {
            _activeAppRuleId = null;
            _settings.ActiveEqProfileId = _savedPreRuleEqId;
            AudioEngine.ApplyEqBands(_savedPreRuleBands, _savedPreRuleEqEnabled);
            UpdateEqChipsVisualState();
            if (_savedPreRuleVolumeChanged)
            {
                _savedPreRuleVolumeChanged = false;
                _lastSelfVolumeSetUtc = DateTime.UtcNow;
                AudioEngine.SetMasterVolume(_savedPreRuleVolume, false);
                _lastObservedVol = _savedPreRuleVolume;
                SyncAudioValuesInPlace(AudioEngine.GetSnapshot());
            }
        }

        private void ExitApplication()
        {
            if (_cleanedUp) return;
            _cleanedUp = true;
            _isClosingForExit = true;
            if (_liveSyncTimer != null) _liveSyncTimer.Stop();
            UnregisterAppHotkeys();
            if (_mouseHook != null)
            {
                _mouseHook.Dispose();
                _mouseHook = null;
            }
            if (_osdPopup != null)
            {
                _osdPopup.Close();
                _osdPopup = null;
            }
            if (_trayIcon != null)
            {
                _trayIcon.Visible = false;
                _trayIcon.Dispose();
                _trayIcon = null;
            }
            if (_appWindow != null)
            {
                try { _appWindow.Close(); } catch { }
            }
            Close();
            Application.Current.Shutdown();
        }
    }
}
