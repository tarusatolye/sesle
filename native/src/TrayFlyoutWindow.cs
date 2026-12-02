using System;
using System.Diagnostics;
using System.Windows;
using System.Windows.Controls;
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
        private AppSettings _settings;
        private AudioSnapshot _audio;
        private TarusPalette _pal;
        private readonly uint _showInstanceMessage;

        private SesleAppWindow _appWindow;
        private Forms.NotifyIcon _trayIcon;
        private HwndSource _hwndSource;
        private GlobalMouseHook _mouseHook;
        private OsdPopupWindow _osdPopup;
        private Slider _masterSlider;
        private TextBlock _masterValText;
        private Button _masterMuteBtn;

        private bool _isClosingForExit = false;
        private bool _cleanedUp = false;
        private bool _hasBeenPositioned = false;
        private double _anchorRight = 0;
        private double _anchorWorkTop = 0;
        private double _anchorWorkBottom = 0;
        private DateTime _lastDeactivatedUtc = DateTime.MinValue;
        private DateTime _lastShownUtc = DateTime.MinValue;

        private Border _cardBorder;
        private Button _settingsBtn;
        private Button _filterBtn;
        private Button _refreshBtn;
        private Border _filterOverlay;

        private StackPanel _masterSection;
        private StackPanel _devicesSection;
        private StackPanel _appsSection;
        private StackPanel _eqSection;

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
                PositionNearTray();
                ThemeResources.AnimateTarusEntry(_cardBorder);
            };
            SourceInitialized += OnSourceInitialized;
            SizeChanged += delegate
            {
                if (IsVisible && _hasBeenPositioned) AnchorToBottomRight();
            };
            Deactivated += delegate
            {
                if ((DateTime.UtcNow - _lastShownUtc).TotalMilliseconds < 500)
                {
                    return;
                }
                _lastDeactivatedUtc = DateTime.UtcNow;
                if (_filterOverlay != null) _filterOverlay.Visibility = Visibility.Collapsed;
                if (IsVisible && !_isClosingForExit) Hide();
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
            RebuildUi();
            _osdPopup = new OsdPopupWindow(_pal);
            _mouseHook = new GlobalMouseHook();
            _mouseHook.AttachTrayIcon(_trayIcon);
            _mouseHook.MouseInputHandler = OnGlobalMouseInput;
            _mouseHook.Start();
        }

        private bool OnGlobalMouseInput(GlobalMouseEventArgs e)
        {
            if (e.IsOverTrayIcon && (e.Kind == MouseInputKind.WheelUp || e.Kind == MouseInputKind.WheelDown))
            {
                bool up = e.Kind == MouseInputKind.WheelUp;
                int step = e.Shift ? 2 : 5;
                int delta = up ? step : -step;
                Dispatcher.BeginInvoke(new Action(delegate
                {
                    AudioSnapshot snap = AudioEngine.GetSnapshot();
                    int next = Math.Max(0, Math.Min(100, snap.MasterVolume + delta));
                    AudioEngine.SetMasterVolume(next, false);
                    _audio = AudioEngine.GetSnapshot();
                    _audio.MasterVolume = next;
                    _audio.MasterMuted = false;

                    if (IsVisible && _masterSlider != null)
                    {
                        _masterSlider.Value = next;
                        if (_masterValText != null) _masterValText.Text = next + "%";
                        if (_masterMuteBtn != null) _masterMuteBtn.Content = "🔊";
                    }
                    else if (_osdPopup != null)
                    {
                        _osdPopup.ShowVolume(_pal, Strings.Get("MasterVolume"), next, false);
                    }
                }));
                e.Handled = true;
                return true;
            }
            return false;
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
        }

        private IntPtr WndProc(IntPtr hwnd, int msg, IntPtr wParam, IntPtr lParam, ref bool handled)
        {
            if (msg == (int)_showInstanceMessage)
            {
                handled = true;
                Dispatcher.BeginInvoke(new Action(delegate { ShowFlyout(); }));
            }
            return IntPtr.Zero;
        }

        private void SetupTrayIcon()
        {
            _trayIcon = new Forms.NotifyIcon
            {
                Text = "Sesle",
                Visible = true,
                Icon = IconFactory.CreateTrayIcon(IconFactory.IsLightTaskbar())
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
            _pal = TarusPalette.Create(_settings.Language != null ? _settings.ThemeMode : "system", _settings.AccentColorHex);
            Forms.ContextMenuStrip menu = new Forms.ContextMenuStrip
            {
                Renderer = new TarusTrayMenuRenderer(_pal),
                ShowImageMargin = false
            };

            Forms.ToolStripMenuItem openWin = new Forms.ToolStripMenuItem(Strings.Get("OpenWindow"));
            openWin.Click += delegate { OpenAppWindow(SesleTab.Mixer); };

            Forms.ToolStripMenuItem settingsItem = new Forms.ToolStripMenuItem(Strings.Get("OpenSettings"));
            settingsItem.Click += delegate { OpenAppWindow(SesleTab.General); };

            Forms.ToolStripMenuItem muteItem = new Forms.ToolStripMenuItem(_audio.MasterMuted ? Strings.Get("UnmuteMaster") : Strings.Get("MuteMaster"));
            muteItem.Click += delegate
            {
                _audio = AudioEngine.GetSnapshot();
                AudioEngine.SetMasterVolume(_audio.MasterVolume, !_audio.MasterMuted);
                RefreshAudioAndRebuild();
            };

            Forms.ToolStripMenuItem refreshItem = new Forms.ToolStripMenuItem(Strings.Get("RefreshTooltip"));
            refreshItem.Click += delegate { RefreshAudioAndRebuild(); };

            Forms.ToolStripMenuItem winSound = new Forms.ToolStripMenuItem(Strings.Get("WindowsSound"));
            winSound.Click += delegate
            {
                try { Process.Start("ms-settings:sound"); } catch { }
            };

            Forms.ToolStripMenuItem exitItem = new Forms.ToolStripMenuItem(Strings.Get("Exit"));
            exitItem.Click += delegate { ExitApplication(); };

            menu.Items.Add(openWin);
            menu.Items.Add(settingsItem);
            menu.Items.Add(new Forms.ToolStripSeparator());
            menu.Items.Add(muteItem);
            menu.Items.Add(refreshItem);
            menu.Items.Add(winSound);
            menu.Items.Add(new Forms.ToolStripSeparator());
            menu.Items.Add(exitItem);
            _trayIcon.ContextMenuStrip = menu;
        }

        private void RebuildUi()
        {
            _pal = TarusPalette.Create(_settings.ThemeMode, _settings.AccentColorHex);
            Resources.MergedDictionaries.Clear();
            Resources.MergedDictionaries.Add(ThemeResources.CreateResourceDictionary(_pal));

            Grid root = new Grid { Margin = new Thickness(12) };
            _cardBorder = new Border
            {
                CornerRadius = new CornerRadius(10),
                Background = new SolidColorBrush(_pal.WindowBg),
                BorderBrush = new SolidColorBrush(_pal.WindowBorder),
                BorderThickness = new Thickness(1),
                Effect = new DropShadowEffect
                {
                    BlurRadius = 16,
                    ShadowDepth = 4,
                    Opacity = _pal.IsLight ? 0.18 : 0.48,
                    Color = Colors.Black
                }
            };

            Grid overlayWrap = new Grid();
            StackPanel stack = new StackPanel { Margin = new Thickness(14, 12, 14, 14) };

            // Header matching Parla MainWindow
            Grid header = new Grid { Margin = new Thickness(0, 0, 0, 12) };
            header.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
            header.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            header.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });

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
            titleArea.Children.Add(new Border
            {
                CornerRadius = new CornerRadius(4),
                Background = new SolidColorBrush(Color.FromArgb(40, _pal.Accent.R, _pal.Accent.G, _pal.Accent.B)),
                BorderBrush = new SolidColorBrush(Color.FromArgb(90, _pal.Accent.R, _pal.Accent.G, _pal.Accent.B)),
                BorderThickness = new Thickness(1),
                Padding = new Thickness(5, 1, 5, 1),
                Margin = new Thickness(8, 1, 0, 0),
                VerticalAlignment = VerticalAlignment.Center,
                Child = new TextBlock
                {
                    Text = _audio.EqualizerAvailable ? "APO" : "WASAPI",
                    Foreground = new SolidColorBrush(_pal.LinkBlue),
                    FontFamily = TarusPalette.MonoFont,
                    FontSize = 10,
                    FontWeight = FontWeights.Medium
                }
            });
            Grid.SetColumn(titleArea, 1);
            header.Children.Add(titleArea);

            StackPanel btns = new StackPanel { Orientation = Orientation.Horizontal, VerticalAlignment = VerticalAlignment.Center };
            _settingsBtn = MakeHeaderBtn("M 10.02,5.08 L 10.21,1.86 L 13.79,1.86 L 13.98,5.08 A 7.2,7.2 0 0 1 17,6.82 L 19.89,5.38 L 21.68,8.48 L 18.99,10.26 A 7.2,7.2 0 0 1 18.99,13.74 L 21.68,15.52 L 19.89,18.62 L 17,17.18 A 7.2,7.2 0 0 1 13.98,18.92 L 13.79,22.14 L 10.21,22.14 L 10.02,18.92 A 7.2,7.2 0 0 1 7,17.18 L 4.11,18.62 L 2.32,15.52 L 5.01,13.74 A 7.2,7.2 0 0 1 5.01,10.26 L 2.32,8.48 L 4.11,5.38 L 7,6.82 A 7.2,7.2 0 0 1 10.02,5.08 Z M 15.2,12 A 3.2,3.2 0 1 0 8.8,12 A 3.2,3.2 0 1 0 15.2,12");
            _settingsBtn.ToolTip = Strings.Get("Settings");
            _settingsBtn.Click += delegate { OpenAppWindow(SesleTab.Mixer); };

            _filterBtn = MakeHeaderBtn("M 2.5,3.5 L 13.5,3.5 L 9.5,8.2 L 9.5,12.5 L 6.5,11.2 L 6.5,8.2 Z");
            _filterBtn.Margin = new Thickness(2, 0, 0, 0);
            _filterBtn.ToolTip = Strings.Get("FilterTooltip");
            _filterBtn.Click += delegate
            {
                _filterOverlay.Visibility = _filterOverlay.Visibility == Visibility.Visible ? Visibility.Collapsed : Visibility.Visible;
            };

            _refreshBtn = MakeHeaderBtn("M13,8 A5,5 0 1 1 11.5,4.5 M11.8,2.2 L12,5 L9.2,4.8");
            _refreshBtn.Margin = new Thickness(2, 0, 0, 0);
            _refreshBtn.ToolTip = Strings.Get("RefreshTooltip");
            _refreshBtn.Click += delegate { RefreshAudioAndRebuild(); };

            Button minBtn = MakeHeaderBtn("M3,8 L13,8");
            minBtn.Margin = new Thickness(2, 0, 0, 0);
            minBtn.Click += delegate { Hide(); };

            btns.Children.Add(_settingsBtn);
            btns.Children.Add(_filterBtn);
            btns.Children.Add(_refreshBtn);
            btns.Children.Add(minBtn);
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
            stack.Children.Add(_devicesSection);

            // 2. Master Volume slider
            _masterSection = new StackPanel { Margin = new Thickness(0, 0, 0, 12), Visibility = _settings.ShowMasterInFlyout ? Visibility.Visible : Visibility.Collapsed };
            Grid mh = new Grid { Margin = new Thickness(0, 0, 0, 4) };
            mh.Children.Add(new TextBlock
            {
                Text = Strings.Get("MasterVolume"),
                Foreground = new SolidColorBrush(_pal.TextPrimary),
                FontSize = 12.5,
                FontWeight = FontWeights.Medium,
                HorizontalAlignment = HorizontalAlignment.Left
            });
            TextBlock mv = new TextBlock
            {
                Text = _audio.MasterMuted ? Strings.Get("Muted") : (_audio.MasterVolume + "%"),
                Foreground = new SolidColorBrush(_pal.LinkBlue),
                FontFamily = TarusPalette.MonoFont,
                FontSize = 12,
                FontWeight = FontWeights.SemiBold,
                HorizontalAlignment = HorizontalAlignment.Right
            };
            mh.Children.Add(mv);
            _masterSection.Children.Add(mh);

            Grid mc = new Grid();
            mc.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
            mc.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            Button mm = new Button
            {
                Content = _audio.MasterMuted ? "🔇" : "🔊",
                Style = (Style)FindResource("SecondaryActionButton"),
                Width = 28,
                Height = 24,
                Padding = new Thickness(0),
                Margin = new Thickness(0, 0, 8, 0)
            };
            Slider ms = new Slider
            {
                Minimum = 0,
                Maximum = 100,
                Value = _audio.MasterVolume,
                Style = (Style)FindResource("BlueSliderStyle")
            };
            _masterSlider = ms;
            _masterValText = mv;
            _masterMuteBtn = mm;

            mm.Click += delegate
            {
                _audio.MasterMuted = !_audio.MasterMuted;
                AudioEngine.SetMasterVolume((int)ms.Value, _audio.MasterMuted);
                mm.Content = _audio.MasterMuted ? "🔇" : "🔊";
                mv.Text = _audio.MasterMuted ? Strings.Get("Muted") : ((int)ms.Value + "%");
                RebuildTrayMenu();
            };
            ms.ValueChanged += delegate(object s, RoutedPropertyChangedEventArgs<double> e)
            {
                int v = (int)Math.Round(e.NewValue);
                _audio.MasterMuted = false;
                AudioEngine.SetMasterVolume(v, false);
                mv.Text = v + "%";
                mm.Content = "🔊";
            };
            _masterSection.PreviewMouseWheel += delegate(object s, MouseWheelEventArgs e)
            {
                int step = (Keyboard.Modifiers & ModifierKeys.Shift) != 0 ? 5 : 2;
                double delta = e.Delta > 0 ? step : -step;
                ms.Value = Math.Max(0, Math.Min(100, ms.Value + delta));
                e.Handled = true;
            };
            Grid.SetColumn(mm, 0);
            Grid.SetColumn(ms, 1);
            mc.Children.Add(mm);
            mc.Children.Add(ms);
            _masterSection.Children.Add(mc);
            stack.Children.Add(_masterSection);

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
                StackPanel row = new StackPanel { Margin = new Thickness(0, 0, 0, 6) };
                Grid ah = new Grid();
                ah.Children.Add(new TextBlock
                {
                    Text = cs.Name,
                    Foreground = new SolidColorBrush(_pal.TextPrimary),
                    FontSize = 11.5,
                    HorizontalAlignment = HorizontalAlignment.Left
                });
                TextBlock av = new TextBlock
                {
                    Text = cs.Muted ? Strings.Get("Muted") : (cs.Volume + "%"),
                    Foreground = new SolidColorBrush(_pal.TextMuted),
                    FontFamily = TarusPalette.MonoFont,
                    FontSize = 11,
                    HorizontalAlignment = HorizontalAlignment.Right
                };
                ah.Children.Add(av);
                row.Children.Add(ah);

                Slider aslider = new Slider
                {
                    Minimum = 0,
                    Maximum = 100,
                    Value = cs.Volume,
                    Style = (Style)FindResource("BlueSliderStyle"),
                    Height = 20
                };
                aslider.ValueChanged += delegate(object s, RoutedPropertyChangedEventArgs<double> e)
                {
                    int v = (int)Math.Round(e.NewValue);
                    cs.Muted = false;
                    AudioEngine.SetSessionVolume(cs.Id, v, false);
                    av.Text = v + "%";
                };
                row.PreviewMouseWheel += delegate(object s, MouseWheelEventArgs e)
                {
                    int step = (Keyboard.Modifiers & ModifierKeys.Shift) != 0 ? 5 : 2;
                    double delta = e.Delta > 0 ? step : -step;
                    aslider.Value = Math.Max(0, Math.Min(100, aslider.Value + delta));
                    e.Handled = true;
                };
                row.Children.Add(aslider);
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
            stack.Children.Add(_appsSection);

            // 4. EQ Mode chips
            _eqSection = new StackPanel { Visibility = _settings.ShowEqInFlyout ? Visibility.Visible : Visibility.Collapsed };
            Grid eqHead = new Grid { Margin = new Thickness(0, 0, 0, 6) };
            eqHead.Children.Add(new TextBlock
            {
                Text = Strings.Get("EqModes"),
                Foreground = new SolidColorBrush(_pal.TextMuted),
                FontSize = 11.5,
                FontWeight = FontWeights.SemiBold,
                HorizontalAlignment = HorizontalAlignment.Left,
                VerticalAlignment = VerticalAlignment.Center
            });
            if (!_audio.EqualizerAvailable)
            {
                Button apoHintBtn = new Button
                {
                    Content = Strings.Get("EqApoNeededBadge"),
                    Style = (Style)FindResource("SecondaryActionButton"),
                    Height = 20,
                    FontSize = 10,
                    Padding = new Thickness(7, 0, 7, 0),
                    HorizontalAlignment = HorizontalAlignment.Right,
                    Foreground = new SolidColorBrush(Color.FromRgb(251, 191, 36)),
                    ToolTip = Strings.Get("EqApoMissing")
                };
                apoHintBtn.Click += delegate { OpenAppWindow(SesleTab.Equalizer); };
                eqHead.Children.Add(apoHintBtn);
            }
            _eqSection.Children.Add(eqHead);
            WrapPanel eqChips = new WrapPanel();
            foreach (EqProfile p in _settings.EqProfiles)
            {
                EqProfile cp = p;
                bool active = cp.Id == _settings.ActiveEqProfileId;
                Button eb = new Button
                {
                    Content = cp.Name,
                    Style = (Style)FindResource(active ? "PrimaryBlueButton" : "SecondaryActionButton"),
                    Height = 25,
                    FontSize = 11,
                    Padding = new Thickness(9, 0, 9, 0),
                    Margin = new Thickness(0, 0, 5, 5)
                };
                eb.Click += delegate
                {
                    _settings.ActiveEqProfileId = cp.Id;
                    AudioEngine.ApplyEqBands(cp.Bands);
                    SettingsManager.Save(_settings);
                    RebuildUi();
                };
                eqChips.Children.Add(eb);
            }
            _eqSection.Children.Add(eqChips);
            stack.Children.Add(_eqSection);

            // Filter overlay menu (anchored top-right inside flyout)
            _filterOverlay = BuildFilterOverlay();
            overlayWrap.Children.Add(stack);
            overlayWrap.Children.Add(_filterOverlay);

            _cardBorder.Child = overlayWrap;
            root.Children.Add(_cardBorder);
            Content = root;
        }

        private Border BuildFilterOverlay()
        {
            Border panel = new Border
            {
                Visibility = Visibility.Collapsed,
                Background = new SolidColorBrush(_pal.CardBg),
                BorderBrush = new SolidColorBrush(_pal.WindowBorder),
                BorderThickness = new Thickness(1),
                CornerRadius = new CornerRadius(8),
                Padding = new Thickness(12, 10, 12, 10),
                HorizontalAlignment = HorizontalAlignment.Right,
                VerticalAlignment = VerticalAlignment.Top,
                Margin = new Thickness(0, 40, 12, 0),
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
            _lastShownUtc = DateTime.UtcNow;
            RefreshAudioAndRebuild();
            Show();
            WindowState = WindowState.Normal;
            UpdateLayout();
            PositionNearTray();
            ThemeResources.AnimateTarusEntry(_cardBorder);
            try
            {
                IntPtr hwnd = new WindowInteropHelper(this).Handle;
                if (hwnd != IntPtr.Zero) NativeMethods.SetForegroundWindow(hwnd);
            }
            catch { }
            Activate();
            Focus();
        }

        private void RefreshAudioAndRebuild()
        {
            _audio = AudioEngine.GetSnapshot();
            RebuildUi();
            RebuildTrayMenu();
            if (IsVisible && _hasBeenPositioned)
            {
                UpdateLayout();
                AnchorToBottomRight();
            }
        }

        private void OpenAppWindow(SesleTab tab)
        {
            Hide();
            if (_appWindow != null && _appWindow.IsVisible)
            {
                _appWindow.SyncExternalState(_settings);
                _appWindow.SelectTab(tab);
                _appWindow.Activate();
                return;
            }
            _appWindow = new SesleAppWindow(
                _settings,
                tab,
                updated =>
                {
                    _settings = updated;
                    RebuildUi();
                    RebuildTrayMenu();
                },
                () => RefreshAudioAndRebuild()
            );
            _appWindow.Show();
            _appWindow.Activate();
        }

        private void PositionNearTray()
        {
            try
            {
                Forms.Screen scr = Forms.Screen.PrimaryScreen;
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

        private void ExitApplication()
        {
            if (_cleanedUp) return;
            _cleanedUp = true;
            _isClosingForExit = true;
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
            if (_appWindow != null) _appWindow.Close();
            Close();
            Application.Current.Shutdown();
        }
    }
}
