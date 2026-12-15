using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Effects;
using System.Windows.Shapes;
using System.Windows.Threading;

namespace Sesle
{
    internal enum SesleTab
    {
        Mixer,
        Presets,
        AppRules,
        Equalizer,
        Hotkeys,
        General,
        About
    }

    internal class SesleAppWindow : Window
    {
        private readonly Action<AppSettings> _onSettingsApplied;
        private readonly Action _onRefreshAudio;

        private AppSettings _draft;
        private AudioSnapshot _audio;
        private TarusPalette _pal;
        private SesleTab _activeTab = SesleTab.Mixer;
        private string _generalSubTab = "behavior"; // behavior | appearance

        private Border _windowCard;
        private ScrollViewer _contentScroll;
        private StackPanel _contentStack;

        private readonly Dictionary<SesleTab, Button> _navButtons = new Dictionary<SesleTab, Button>();
        private readonly Dictionary<SesleTab, TextBlock> _navLabels = new Dictionary<SesleTab, TextBlock>();
        private readonly Dictionary<SesleTab, Path> _navIcons = new Dictionary<SesleTab, Path>();

        // Hotkey capture state
        private int _recordingHotkeyIdx = -1;
        private int _expandedHotkeyIdx = -1;
        private bool _confirmingHotkeyReset = false;
        public bool IsRecordingHotkey { get { return _recordingHotkeyIdx >= 0; } }

        // Audio Test Playback state (built-in synth loop + local audio track)
        private System.Media.SoundPlayer _synthPlayer;
        private System.IO.MemoryStream _synthStream;
        private bool _isSynthPlaying = false;
        private readonly MediaPlayer _mediaPlayer = new MediaPlayer();
        private bool _isLocalPlaying = false;
        private bool _hasLoadedLocalTrack = false;
        private TextBlock _testStatusText;
        private Button _builtinPlayBtn;
        private Button _localPlayPauseBtn;

        private static readonly string[] EqFreqLabels = { "31", "62", "125", "250", "500", "1k", "2k", "4k", "8k", "16k" };

        private static readonly string[] AccentSwatches = new string[]
        {
            "", "#2F6FEB", "#287B52", "#059669", "#EA580C", "#D946EF", "#B45309"
        };

        private static readonly Dictionary<SesleTab, string> NavIconPaths = new Dictionary<SesleTab, string>
        {
            { SesleTab.Mixer, "M2,6 L5,6 L9,3 L9,13 L5,10 L2,10 Z M11.5,5.5 A3.5,3.5 0 0 1 11.5,10.5 M13.5,3.5 A6,6 0 0 1 13.5,12.5" },
            { SesleTab.Presets, "M8,2 L14.5,5.5 L8,9 L1.5,5.5 Z M1.5,8.5 L8,12 L14.5,8.5 M1.5,11.5 L8,15 L14.5,11.5" },
            { SesleTab.AppRules, "M2,2.5 L14,2.5 L14,13.5 L2,13.5 Z M2,5.8 L14,5.8 M5,9.5 L7.2,11.5 L11.2,7.8" },
            { SesleTab.Equalizer, "M3,3 L3,13 M8,3 L8,13 M13,3 L13,13 M1.5,7 L4.5,7 M6.5,10 L9.5,10 M11.5,5 L14.5,5" },
            { SesleTab.Hotkeys, "M1.5,4 L14.5,4 L14.5,12.5 L1.5,12.5 Z M4,6.5 L5.2,6.5 M7.2,6.5 L8.4,6.5 M10.4,6.5 L11.6,6.5 M4.5,9.8 L11.5,9.8" },
            { SesleTab.General, "M2,4.5 L14,4.5 M2,8.5 L14,8.5 M2,12.5 L14,12.5 M5,3 L5,6 M11,7 L11,10 M7,11 L7,14" },
            { SesleTab.About, "M8,2 A6,6 0 1 0 8.01,2 Z M8,7 L8,11.5 M8,4.6 L8,5.4" }
        };

        public SesleAppWindow(AppSettings currentSettings, SesleTab initialTab, Action<AppSettings> onSettingsApplied, Action onRefreshAudio)
        {
            _draft = SettingsManager.Clone(currentSettings);
            _activeTab = initialTab;
            _onSettingsApplied = onSettingsApplied;
            _onRefreshAudio = onRefreshAudio;
            _audio = AudioEngine.GetSnapshot();

            Title = "Sesle · " + Strings.Get("Settings");
            Width = 760;
            Height = 570;
            WindowStyle = WindowStyle.None;
            AllowsTransparency = true;
            Background = Brushes.Transparent;
            ResizeMode = ResizeMode.NoResize;
            ShowInTaskbar = true;
            WindowStartupLocation = WindowStartupLocation.CenterScreen;
            FontFamily = TarusPalette.UiFont;
            UseLayoutRounding = true;
            SnapsToDevicePixels = true;
            Icon = IconFactory.CreateWpfAppIcon(128);

            _mediaPlayer.MediaEnded += delegate
            {
                try
                {
                    _mediaPlayer.Position = TimeSpan.Zero;
                    _mediaPlayer.Play();
                }
                catch { }
            };

            PreviewKeyDown += OnWindowPreviewKeyDown;
            Closing += delegate { StopAllTestAudio(); };

            RebuildThemeAndShell(true);
        }

        private void OnWindowPreviewKeyDown(object sender, KeyEventArgs e)
        {
            if (_recordingHotkeyIdx >= 0 && _draft.Hotkeys != null && _recordingHotkeyIdx < _draft.Hotkeys.Count)
            {
                Key key = (e.Key == Key.System) ? e.SystemKey : e.Key;
                if (key == Key.LeftCtrl || key == Key.RightCtrl ||
                    key == Key.LeftAlt || key == Key.RightAlt ||
                    key == Key.LeftShift || key == Key.RightShift ||
                    key == Key.LWin || key == Key.RWin)
                {
                    e.Handled = true;
                    return;
                }

                if (key == Key.Escape)
                {
                    _recordingHotkeyIdx = -1;
                    RenderActiveTab();
                    e.Handled = true;
                    return;
                }

                HotkeyBinding hk = _draft.Hotkeys[_recordingHotkeyIdx];
                if (key == Key.Back || key == Key.Delete)
                {
                    hk.VirtualKey = 0;
                    hk.Ctrl = false;
                    hk.Alt = false;
                    hk.Shift = false;
                }
                else
                {
                    hk.VirtualKey = (uint)KeyInterop.VirtualKeyFromKey(key);
                    hk.Ctrl = (Keyboard.Modifiers & ModifierKeys.Control) != 0;
                    hk.Alt = (Keyboard.Modifiers & ModifierKeys.Alt) != 0;
                    hk.Shift = (Keyboard.Modifiers & ModifierKeys.Shift) != 0;
                    hk.Enabled = true;
                }
                _recordingHotkeyIdx = -1;
                Commit();
                RenderActiveTab();
                e.Handled = true;
                return;
            }

            if (e.Key == Key.Escape)
            {
                Close();
                e.Handled = true;
            }
        }

        public void SyncExternalState(AppSettings settings)
        {
            _draft = SettingsManager.Clone(settings);
            _audio = AudioEngine.GetSnapshot();
            RenderActiveTab();
        }

        private void Commit()
        {
            Strings.Current = _draft.Language == "en" ? AppLanguage.English : AppLanguage.Turkish;
            SettingsManager.SetStartupEnabled(_draft.StartWithWindows, _draft.StartInTray);
            SettingsManager.Save(_draft);
            if (_onSettingsApplied != null)
            {
                _onSettingsApplied(SettingsManager.Clone(_draft));
            }
        }

        private void RebuildThemeAndShell(bool preserveTab)
        {
            SesleTab tab = preserveTab ? _activeTab : SesleTab.Mixer;
            _pal = TarusPalette.Create(_draft.ThemeMode, _draft.AccentColorHex);
            Resources.MergedDictionaries.Clear();
            Resources.MergedDictionaries.Add(ThemeResources.CreateResourceDictionary(_pal));
            _navButtons.Clear();
            _navLabels.Clear();
            _navIcons.Clear();
            Title = "Sesle · " + Strings.Get("Settings");
            BuildShell();
            SelectTab(tab);
        }

        private void BuildShell()
        {
            Grid outer = new Grid { Margin = new Thickness(12) };

            Border shadowPlate = new Border
            {
                CornerRadius = new CornerRadius(12),
                Background = new SolidColorBrush(_pal.WindowBg),
                IsHitTestVisible = false,
                Effect = new DropShadowEffect
                {
                    BlurRadius = 22,
                    ShadowDepth = 6,
                    Opacity = _pal.IsLight ? 0.22 : 0.52,
                    Color = Colors.Black
                }
            };

            _windowCard = new Border
            {
                CornerRadius = new CornerRadius(12),
                Background = new SolidColorBrush(_pal.WindowBg),
                BorderBrush = new SolidColorBrush(_pal.WindowBorder),
                BorderThickness = new Thickness(1)
            };

            Grid mainGrid = new Grid();
            mainGrid.RowDefinitions.Add(new RowDefinition { Height = new GridLength(44) });
            mainGrid.RowDefinitions.Add(new RowDefinition { Height = new GridLength(1, GridUnitType.Star) });

            Border headerBar = new Border
            {
                Background = new SolidColorBrush(_pal.HeaderBg),
                BorderBrush = new SolidColorBrush(_pal.Divider),
                BorderThickness = new Thickness(0, 0, 0, 1),
                CornerRadius = new CornerRadius(11, 11, 0, 0),
                Padding = new Thickness(14, 0, 10, 0)
            };
            headerBar.MouseLeftButtonDown += delegate(object s, MouseButtonEventArgs e)
            {
                if (e.ButtonState == MouseButtonState.Pressed)
                {
                    try { DragMove(); } catch { }
                }
            };

            Grid header = new Grid();
            header.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
            header.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            header.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });

            Image logo = new Image
            {
                Source = IconFactory.CreateWpfAppIcon(128),
                Width = 20,
                Height = 20,
                VerticalAlignment = VerticalAlignment.Center,
                Margin = new Thickness(0, 0, 9, 0)
            };
            RenderOptions.SetBitmapScalingMode(logo, BitmapScalingMode.Fant);
            Grid.SetColumn(logo, 0);
            header.Children.Add(logo);

            StackPanel titleStack = new StackPanel { Orientation = Orientation.Horizontal, VerticalAlignment = VerticalAlignment.Center };
            titleStack.Children.Add(new TextBlock
            {
                Text = "Sesle",
                Foreground = new SolidColorBrush(_pal.TextWhite),
                FontSize = 13.5,
                FontWeight = FontWeights.SemiBold,
                VerticalAlignment = VerticalAlignment.Center
            });
            titleStack.Children.Add(new TextBlock
            {
                Text = " · Tarus",
                Foreground = new SolidColorBrush(_pal.TextMuted),
                FontSize = 12,
                VerticalAlignment = VerticalAlignment.Center
            });
            Grid.SetColumn(titleStack, 1);
            header.Children.Add(titleStack);

            StackPanel winBtns = new StackPanel { Orientation = Orientation.Horizontal, VerticalAlignment = VerticalAlignment.Center };
            Button minBtn = CreateVectorHeaderButton("M3,8 L13,8");
            minBtn.Click += delegate { WindowState = WindowState.Minimized; };
            Button closeBtn = CreateVectorHeaderButton("M3.5,3.5 L12.5,12.5 M12.5,3.5 L3.5,12.5");
            closeBtn.Margin = new Thickness(2, 0, 0, 0);
            closeBtn.Click += delegate { Close(); };
            winBtns.Children.Add(minBtn);
            winBtns.Children.Add(closeBtn);
            Grid.SetColumn(winBtns, 2);
            header.Children.Add(winBtns);

            headerBar.Child = header;
            Grid.SetRow(headerBar, 0);
            mainGrid.Children.Add(headerBar);

            Grid body = new Grid();
            body.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(184) });
            body.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });

            // Sidebar matching Parla SettingsWindow (top nav + dividers + bottom-pinned About)
            Border sidebar = new Border
            {
                Background = new SolidColorBrush(_pal.SidebarBg),
                BorderBrush = new SolidColorBrush(_pal.Divider),
                BorderThickness = new Thickness(0, 0, 1, 0),
                CornerRadius = new CornerRadius(0, 0, 0, 11),
                Padding = new Thickness(10, 10, 10, 12)
            };

            Grid sideGrid = new Grid();
            sideGrid.RowDefinitions.Add(new RowDefinition { Height = new GridLength(1, GridUnitType.Star) });
            sideGrid.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });

            StackPanel navStack = new StackPanel();
            AddNavItem(navStack, SesleTab.Mixer, Strings.Get("TabMixer"));
            AddNavItem(navStack, SesleTab.Presets, Strings.Get("TabPresets"));
            navStack.Children.Add(new Border { Height = 1, Background = new SolidColorBrush(_pal.Divider), Margin = new Thickness(6, 7, 6, 7) });
            AddNavItem(navStack, SesleTab.AppRules, Strings.Get("TabAppRules"));
            AddNavItem(navStack, SesleTab.Equalizer, Strings.Get("TabEq"));
            AddNavItem(navStack, SesleTab.Hotkeys, Strings.Get("TabHotkeys"));
            navStack.Children.Add(new Border { Height = 1, Background = new SolidColorBrush(_pal.Divider), Margin = new Thickness(6, 7, 6, 7) });
            AddNavItem(navStack, SesleTab.General, Strings.Get("TabGeneral"));
            Grid.SetRow(navStack, 0);
            sideGrid.Children.Add(navStack);

            StackPanel bottomNav = new StackPanel();
            AddNavItem(bottomNav, SesleTab.About, Strings.Get("TabAbout"));
            Grid.SetRow(bottomNav, 1);
            sideGrid.Children.Add(bottomNav);

            sidebar.Child = sideGrid;
            Grid.SetColumn(sidebar, 0);
            body.Children.Add(sidebar);

            Border contentFrame = new Border
            {
                Margin = new Thickness(14, 12, 14, 14),
                CornerRadius = new CornerRadius(10),
                Background = new SolidColorBrush(_pal.ContentBg),
                BorderBrush = new SolidColorBrush(_pal.CardBorder),
                BorderThickness = new Thickness(1),
                Padding = new Thickness(16, 14, 10, 14)
            };
            _contentScroll = new ScrollViewer
            {
                VerticalScrollBarVisibility = ScrollBarVisibility.Auto,
                HorizontalScrollBarVisibility = ScrollBarVisibility.Disabled,
                Padding = new Thickness(0, 0, 8, 0)
            };
            _contentStack = new StackPanel();
            _contentScroll.Content = _contentStack;
            contentFrame.Child = _contentScroll;
            Grid.SetColumn(contentFrame, 1);
            body.Children.Add(contentFrame);

            Grid.SetRow(body, 1);
            mainGrid.Children.Add(body);

            _windowCard.Child = mainGrid;
            outer.Children.Add(shadowPlate);
            outer.Children.Add(_windowCard);
            Content = outer;
        }

        private Button CreateVectorHeaderButton(string data)
        {
            Path icon = new Path
            {
                Data = Geometry.Parse(data),
                Stroke = new SolidColorBrush(_pal.TextMuted),
                StrokeThickness = 1.5,
                StrokeStartLineCap = PenLineCap.Round,
                StrokeEndLineCap = PenLineCap.Round,
                Width = 11,
                Height = 11,
                Stretch = Stretch.Uniform
            };
            Button btn = new Button
            {
                Content = icon,
                Style = (Style)FindResource("HeaderIconButton")
            };
            btn.MouseEnter += delegate { icon.Stroke = new SolidColorBrush(_pal.TextWhite); };
            btn.MouseLeave += delegate { icon.Stroke = new SolidColorBrush(_pal.TextMuted); };
            return btn;
        }

        private void AddNavItem(StackPanel parent, SesleTab tab, string label)
        {
            StackPanel row = new StackPanel { Orientation = Orientation.Horizontal, VerticalAlignment = VerticalAlignment.Center };
            Path icon = new Path
            {
                Data = Geometry.Parse(NavIconPaths[tab]),
                Stroke = new SolidColorBrush(_pal.TextMuted),
                StrokeThickness = 1.4,
                StrokeStartLineCap = PenLineCap.Round,
                StrokeEndLineCap = PenLineCap.Round,
                StrokeLineJoin = PenLineJoin.Round,
                Width = 15,
                Height = 15,
                Stretch = Stretch.Uniform,
                VerticalAlignment = VerticalAlignment.Center,
                Margin = new Thickness(0, 0, 10, 0)
            };
            TextBlock tb = new TextBlock
            {
                Text = label,
                Foreground = new SolidColorBrush(_pal.TextSecondary),
                FontSize = 12.5,
                VerticalAlignment = VerticalAlignment.Center
            };
            row.Children.Add(icon);
            row.Children.Add(tb);

            Button btn = new Button
            {
                Content = row,
                Height = 34,
                Margin = new Thickness(0, 1.5, 0, 1.5),
                Cursor = Cursors.Hand,
                HorizontalContentAlignment = HorizontalAlignment.Left,
                Background = Brushes.Transparent,
                BorderThickness = new Thickness(0),
                FocusVisualStyle = null,
                Tag = tab
            };

            ControlTemplate tmpl = new ControlTemplate(typeof(Button));
            FrameworkElementFactory bf = new FrameworkElementFactory(typeof(Border));
            bf.SetValue(Border.CornerRadiusProperty, new CornerRadius(6));
            bf.SetValue(Border.PaddingProperty, new Thickness(10, 0, 10, 0));
            bf.SetBinding(Border.BackgroundProperty, new System.Windows.Data.Binding("Background") { RelativeSource = new System.Windows.Data.RelativeSource(System.Windows.Data.RelativeSourceMode.TemplatedParent) });
            FrameworkElementFactory cp = new FrameworkElementFactory(typeof(ContentPresenter));
            cp.SetValue(ContentPresenter.VerticalAlignmentProperty, VerticalAlignment.Center);
            cp.SetValue(ContentPresenter.HorizontalAlignmentProperty, HorizontalAlignment.Left);
            bf.AppendChild(cp);
            tmpl.VisualTree = bf;
            btn.Template = tmpl;

            btn.MouseEnter += delegate
            {
                if (_activeTab != tab) btn.Background = new SolidColorBrush(_pal.NavHoverBg);
            };
            btn.MouseLeave += delegate
            {
                if (_activeTab != tab) btn.Background = Brushes.Transparent;
            };
            btn.Click += delegate { SelectTab(tab); };

            _navButtons[tab] = btn;
            _navLabels[tab] = tb;
            _navIcons[tab] = icon;
            parent.Children.Add(btn);
        }

        public void SelectTab(SesleTab tab)
        {
            if (tab != SesleTab.Hotkeys)
            {
                _recordingHotkeyIdx = -1;
                _confirmingHotkeyReset = false;
            }
            _activeTab = tab;
            foreach (KeyValuePair<SesleTab, Button> kv in _navButtons)
            {
                bool active = kv.Key == tab;
                kv.Value.Background = active ? new SolidColorBrush(_pal.Accent) : Brushes.Transparent;
                _navLabels[kv.Key].Foreground = active ? Brushes.White : new SolidColorBrush(_pal.TextSecondary);
                _navLabels[kv.Key].FontWeight = active ? FontWeights.Medium : FontWeights.Normal;
                _navIcons[kv.Key].Stroke = active ? Brushes.White : new SolidColorBrush(_pal.TextMuted);
            }
            RenderActiveTab();
        }

        private void RenderActiveTab()
        {
            _contentStack.Children.Clear();
            switch (_activeTab)
            {
                case SesleTab.Mixer: RenderMixerTab(); break;
                case SesleTab.Presets: RenderPresetsTab(); break;
                case SesleTab.AppRules: RenderAppRulesTab(); break;
                case SesleTab.Equalizer: RenderEqTab(); break;
                case SesleTab.Hotkeys: RenderHotkeysTab(); break;
                case SesleTab.General: RenderGeneralTab(); break;
                case SesleTab.About: RenderAboutTab(); break;
            }
        }

        private Border MakeCard(UIElement child)
        {
            return new Border
            {
                Background = new SolidColorBrush(_pal.CardBg),
                BorderBrush = new SolidColorBrush(_pal.CardBorder),
                BorderThickness = new Thickness(1),
                CornerRadius = new CornerRadius(10),
                Padding = new Thickness(14),
                Margin = new Thickness(0, 0, 0, 12),
                Child = child
            };
        }

        private UIElement MakeTabHeader(string title, string subtitle)
        {
            StackPanel sp = new StackPanel { Margin = new Thickness(0, 0, 0, 14) };
            sp.Children.Add(new TextBlock
            {
                Text = title,
                Foreground = new SolidColorBrush(_pal.TextWhite),
                FontSize = 18,
                FontWeight = FontWeights.SemiBold
            });
            if (!string.IsNullOrEmpty(subtitle))
            {
                sp.Children.Add(new TextBlock
                {
                    Text = subtitle,
                    Foreground = new SolidColorBrush(_pal.TextMuted),
                    FontSize = 12,
                    TextWrapping = TextWrapping.Wrap,
                    Margin = new Thickness(0, 3, 0, 0)
                });
            }
            return sp;
        }

        private Viewbox CreateDynamicSpeakerIcon(int volume, bool muted)
        {
            return IconFactory.CreateSpeakerView(
                14,
                volume,
                muted,
                new SolidColorBrush(_pal.TextPrimary),
                new SolidColorBrush(_pal.TextMuted));
        }

        private void UpdateSpeakerIconVisual(Viewbox icon, int volume, bool muted)
        {
            if (icon == null) return;
            IconFactory.UpdateSpeakerView(
                icon,
                volume,
                muted,
                new SolidColorBrush(_pal.TextPrimary),
                new SolidColorBrush(_pal.TextMuted));
        }

        private void RenderMixerTab()
        {
            _audio = AudioEngine.GetSnapshot();
            _contentStack.Children.Add(MakeTabHeader(Strings.Get("TabMixer"), null));

            // Master volume card
            StackPanel masterStack = new StackPanel();
            Grid mHead = new Grid { Margin = new Thickness(0, 0, 0, 8) };
            mHead.Children.Add(new TextBlock
            {
                Text = Strings.Get("MasterVolume"),
                Foreground = new SolidColorBrush(_pal.TextPrimary),
                FontSize = 13,
                FontWeight = FontWeights.SemiBold,
                HorizontalAlignment = HorizontalAlignment.Left
            });
            TextBlock mVal = new TextBlock
            {
                Text = _audio.MasterMuted ? Strings.Get("Muted") : (_audio.MasterVolume + "%"),
                Foreground = new SolidColorBrush(_pal.LinkBlue),
                FontFamily = TarusPalette.MonoFont,
                FontSize = 12,
                FontWeight = FontWeights.SemiBold,
                HorizontalAlignment = HorizontalAlignment.Right
            };
            mHead.Children.Add(mVal);
            masterStack.Children.Add(mHead);

            Grid mCtrl = new Grid();
            mCtrl.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
            mCtrl.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });

            Viewbox masterSpeaker = CreateDynamicSpeakerIcon(_audio.MasterVolume, _audio.MasterMuted);
            Button muteBtn = new Button
            {
                Content = masterSpeaker,
                Style = (Style)FindResource("SecondaryActionButton"),
                Width = 34,
                Height = 28,
                Padding = new Thickness(0),
                Margin = new Thickness(0, 0, 10, 0),
                ToolTip = _audio.MasterMuted ? Strings.Get("UnmuteMaster") : Strings.Get("MuteMaster")
            };
            Slider masterSlider = new Slider
            {
                Minimum = 0,
                Maximum = 100,
                Value = _audio.MasterVolume,
                Style = (Style)FindResource("BlueSliderStyle"),
                VerticalAlignment = VerticalAlignment.Center
            };
            muteBtn.Click += delegate
            {
                _audio.MasterMuted = !_audio.MasterMuted;
                int v = (int)Math.Round(masterSlider.Value);
                AudioEngine.SetMasterVolume(v, _audio.MasterMuted);
                UpdateSpeakerIconVisual(masterSpeaker, v, _audio.MasterMuted);
                mVal.Text = _audio.MasterMuted ? Strings.Get("Muted") : (v + "%");
                muteBtn.ToolTip = _audio.MasterMuted ? Strings.Get("UnmuteMaster") : Strings.Get("MuteMaster");
                if (_onRefreshAudio != null) _onRefreshAudio();
            };
            masterSlider.ValueChanged += delegate(object s, RoutedPropertyChangedEventArgs<double> e)
            {
                int v = (int)Math.Round(e.NewValue);
                _audio.MasterVolume = v;
                _audio.MasterMuted = false;
                AudioEngine.SetMasterVolume(v, false);
                UpdateSpeakerIconVisual(masterSpeaker, v, false);
                mVal.Text = v + "%";
                muteBtn.ToolTip = Strings.Get("MuteMaster");
            };
            masterSlider.PreviewMouseWheel += delegate(object s, MouseWheelEventArgs e)
            {
                double delta = e.Delta > 0 ? 2 : -2;
                masterSlider.Value = Math.Max(0, Math.Min(100, masterSlider.Value + delta));
                e.Handled = true;
            };

            Grid.SetColumn(muteBtn, 0);
            Grid.SetColumn(masterSlider, 1);
            mCtrl.Children.Add(muteBtn);
            mCtrl.Children.Add(masterSlider);
            masterStack.Children.Add(mCtrl);
            _contentStack.Children.Add(MakeCard(masterStack));

            // Output devices card
            StackPanel devStack = new StackPanel();
            Grid dHead = new Grid { Margin = new Thickness(0, 0, 0, 8) };
            dHead.Children.Add(new TextBlock
            {
                Text = Strings.Get("OutputDevices"),
                Foreground = new SolidColorBrush(_pal.TextPrimary),
                FontSize = 13,
                FontWeight = FontWeights.SemiBold,
                HorizontalAlignment = HorizontalAlignment.Left
            });
            Button refBtn = new Button
            {
                Content = Strings.Get("RefreshTooltip"),
                Style = (Style)FindResource("SecondaryActionButton"),
                Height = 26,
                Padding = new Thickness(10, 0, 10, 0),
                FontSize = 11.5,
                HorizontalAlignment = HorizontalAlignment.Right
            };
            refBtn.Click += delegate
            {
                RenderActiveTab();
                if (_onRefreshAudio != null) _onRefreshAudio();
            };
            dHead.Children.Add(refBtn);
            devStack.Children.Add(dHead);

            foreach (AudioDeviceItem dev in _audio.Devices)
            {
                AudioDeviceItem captured = dev;
                Button db = new Button
                {
                    Style = (Style)FindResource(dev.IsDefault ? "PrimaryBlueButton" : "SecondaryActionButton"),
                    Height = 32,
                    HorizontalContentAlignment = HorizontalAlignment.Left,
                    Padding = new Thickness(10, 0, 10, 0),
                    Margin = new Thickness(0, 0, 0, 6),
                    Content = (dev.IsDefault ? "●  " : "○  ") + dev.Name
                };
                db.Click += delegate
                {
                    AudioEngine.SetDefaultDevice(captured.Id);
                    RenderActiveTab();
                    if (_onRefreshAudio != null) _onRefreshAudio();
                };
                devStack.Children.Add(db);
            }
            _contentStack.Children.Add(MakeCard(devStack));

            // App mixer card
            StackPanel appStack = new StackPanel();
            appStack.Children.Add(new TextBlock
            {
                Text = Strings.Get("AppMixer"),
                Foreground = new SolidColorBrush(_pal.TextPrimary),
                FontSize = 13,
                FontWeight = FontWeights.SemiBold,
                Margin = new Thickness(0, 0, 0, 8)
            });

            if (_audio.Sessions.Count == 0)
            {
                appStack.Children.Add(new TextBlock
                {
                    Text = Strings.Get("NoSessions"),
                    Foreground = new SolidColorBrush(_pal.TextMuted),
                    FontSize = 12
                });
            }
            else
            {
                foreach (AudioSessionItem sess in _audio.Sessions)
                {
                    AudioSessionItem cs = sess;
                    StackPanel row = new StackPanel { Margin = new Thickness(0, 0, 0, 10) };
                    Grid rh = new Grid { Margin = new Thickness(0, 0, 0, 4) };
                    rh.Children.Add(new TextBlock
                    {
                        Text = cs.Name,
                        Foreground = new SolidColorBrush(_pal.TextPrimary),
                        FontSize = 12.5,
                        HorizontalAlignment = HorizontalAlignment.Left
                    });
                    TextBlock sv = new TextBlock
                    {
                        Text = cs.Muted ? Strings.Get("Muted") : (cs.Volume + "%"),
                        Foreground = new SolidColorBrush(_pal.TextMuted),
                        FontFamily = TarusPalette.MonoFont,
                        FontSize = 11.5,
                        HorizontalAlignment = HorizontalAlignment.Right
                    };
                    rh.Children.Add(sv);
                    row.Children.Add(rh);

                    Grid sc = new Grid();
                    sc.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
                    sc.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });

                    Viewbox sessSpeaker = CreateDynamicSpeakerIcon(cs.Volume, cs.Muted);
                    Button sm = new Button
                    {
                        Content = sessSpeaker,
                        Style = (Style)FindResource("SecondaryActionButton"),
                        Width = 30,
                        Height = 24,
                        Padding = new Thickness(0),
                        Margin = new Thickness(0, 0, 8, 0)
                    };
                    Slider ss = new Slider
                    {
                        Minimum = 0,
                        Maximum = 100,
                        Value = cs.Volume,
                        Style = (Style)FindResource("BlueSliderStyle"),
                        VerticalAlignment = VerticalAlignment.Center
                    };
                    sm.Click += delegate
                    {
                        cs.Muted = !cs.Muted;
                        int v = (int)Math.Round(ss.Value);
                        AudioEngine.SetSessionVolume(cs.Id, v, cs.Muted);
                        UpdateSpeakerIconVisual(sessSpeaker, v, cs.Muted);
                        sv.Text = cs.Muted ? Strings.Get("Muted") : (v + "%");
                        if (_onRefreshAudio != null) _onRefreshAudio();
                    };
                    ss.ValueChanged += delegate(object s, RoutedPropertyChangedEventArgs<double> e)
                    {
                        int v = (int)Math.Round(e.NewValue);
                        cs.Muted = false;
                        AudioEngine.SetSessionVolume(cs.Id, v, false);
                        UpdateSpeakerIconVisual(sessSpeaker, v, false);
                        sv.Text = v + "%";
                    };
                    ss.PreviewMouseWheel += delegate(object s, MouseWheelEventArgs e)
                    {
                        double delta = e.Delta > 0 ? 2 : -2;
                        ss.Value = Math.Max(0, Math.Min(100, ss.Value + delta));
                        e.Handled = true;
                    };
                    Grid.SetColumn(sm, 0);
                    Grid.SetColumn(ss, 1);
                    sc.Children.Add(sm);
                    sc.Children.Add(ss);
                    row.Children.Add(sc);
                    appStack.Children.Add(row);
                }
            }
            _contentStack.Children.Add(MakeCard(appStack));
        }

        private void RenderPresetsTab()
        {
            _contentStack.Children.Add(MakeTabHeader(Strings.Get("TabPresets"), Strings.Get("PresetsSubtitle")));

            // Audio Test & Local Track Preview Card
            _contentStack.Children.Add(BuildAudioTestCard());

            Grid topBar = new Grid { Margin = new Thickness(0, 4, 0, 12) };
            topBar.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
            topBar.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            topBar.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });

            Button resetDefaultsBtn = new Button
            {
                Style = (Style)FindResource("SecondaryActionButton"),
                Content = Strings.Get("ResetPresetsDefaults"),
                Padding = new Thickness(12, 0, 12, 0),
                Height = 32
            };
            resetDefaultsBtn.Click += delegate
            {
                _draft.Presets = SettingsManager.CreateDefaultPresets();
                _draft.ActivePresetId = _draft.Presets.Count > 0 ? _draft.Presets[0].Id : "balanced";
                Commit();
                RenderActiveTab();
            };
            Grid.SetColumn(resetDefaultsBtn, 0);
            topBar.Children.Add(resetDefaultsBtn);

            Button addBtn = new Button
            {
                Style = (Style)FindResource("PrimaryBlueButton"),
                Content = Strings.Get("AddPreset"),
                Padding = new Thickness(14, 0, 14, 0),
                Height = 32
            };
            addBtn.Click += delegate
            {
                if (_draft.Presets == null) _draft.Presets = new List<AudioPresetItem>();
                _draft.Presets.Add(new AudioPresetItem
                {
                    Id = "preset_" + Guid.NewGuid().ToString("N").Substring(0, 6),
                    Name = Strings.Get("TabPresets") + " " + (_draft.Presets.Count + 1),
                    MasterVolume = 60,
                    ApplyVolume = true,
                    EqProfileId = "flat"
                });
                Commit();
                RenderActiveTab();
            };
            Grid.SetColumn(addBtn, 2);
            topBar.Children.Add(addBtn);
            _contentStack.Children.Add(topBar);

            if (_draft.Presets != null)
            {
                for (int i = 0; i < _draft.Presets.Count; i++)
                {
                    _contentStack.Children.Add(BuildPresetCard(_draft.Presets[i]));
                }
            }
        }

        private Border BuildAudioTestCard()
        {
            StackPanel sp = new StackPanel();
            sp.Children.Add(new TextBlock
            {
                Text = Strings.Get("AudioTestTitle"),
                Foreground = new SolidColorBrush(_pal.TextWhite),
                FontSize = 13.5,
                FontWeight = FontWeights.SemiBold,
                Margin = new Thickness(0, 0, 0, 10)
            });

            string initTrackText = GetCurrentTestTrackLabel();
            _testStatusText = new TextBlock
            {
                Text = initTrackText,
                Foreground = new SolidColorBrush(_pal.LinkBlue),
                FontSize = 11.5,
                TextWrapping = TextWrapping.Wrap,
                Visibility = string.IsNullOrEmpty(initTrackText) ? Visibility.Collapsed : Visibility.Visible,
                Margin = new Thickness(0, 0, 0, 10)
            };
            sp.Children.Add(_testStatusText);

            WrapPanel btnRow = new WrapPanel();
            _builtinPlayBtn = new Button
            {
                Style = (Style)FindResource(_isSynthPlaying ? "PrimaryBlueButton" : "SecondaryActionButton"),
                Content = _isSynthPlaying ? Strings.Get("AudioTestBuiltinStop") : Strings.Get("AudioTestBuiltinPlay"),
                Height = 30,
                Padding = new Thickness(12, 0, 12, 0),
                Margin = new Thickness(0, 0, 8, 6)
            };
            _builtinPlayBtn.Click += delegate { ToggleBuiltInTestLoop(); };
            btnRow.Children.Add(_builtinPlayBtn);

            Button ytBtn = new Button
            {
                Style = (Style)FindResource("SecondaryActionButton"),
                Content = Strings.Get("AudioTestYouTubePlay"),
                Height = 30,
                Padding = new Thickness(12, 0, 12, 0),
                Margin = new Thickness(0, 0, 8, 6)
            };
            ytBtn.Click += delegate
            {
                try
                {
                    Process.Start(new ProcessStartInfo("https://www.youtube.com/watch?v=3jTjBt0Enyw&list=RD3jTjBt0Enyw&start_radio=1") { UseShellExecute = true });
                }
                catch { }
            };
            btnRow.Children.Add(ytBtn);

            Button pickBtn = new Button
            {
                Style = (Style)FindResource("SecondaryActionButton"),
                Content = Strings.Get("AudioTestPickFile"),
                Height = 30,
                Padding = new Thickness(12, 0, 12, 0),
                Margin = new Thickness(0, 0, 8, 6)
            };
            pickBtn.Click += delegate { PickAndPlayLocalTrack(); };
            btnRow.Children.Add(pickBtn);

            _localPlayPauseBtn = new Button
            {
                Style = (Style)FindResource(_isLocalPlaying ? "PrimaryBlueButton" : "SecondaryActionButton"),
                Content = _isLocalPlaying ? Strings.Get("AudioTestStop") : Strings.Get("AudioTestPlay"),
                Height = 30,
                Padding = new Thickness(12, 0, 12, 0),
                Margin = new Thickness(0, 0, 0, 6),
                IsEnabled = !string.IsNullOrEmpty(_draft.TestAudioFilePath) && System.IO.File.Exists(_draft.TestAudioFilePath)
            };
            _localPlayPauseBtn.Click += delegate { ToggleLocalTrackPlayStop(); };
            btnRow.Children.Add(_localPlayPauseBtn);

            sp.Children.Add(btnRow);
            return MakeCard(sp);
        }

        private string GetCurrentTestTrackLabel()
        {
            if (_isSynthPlaying) return Strings.Get("AudioTestPlayingBuiltin");
            if (!string.IsNullOrEmpty(_draft.TestAudioFilePath) && System.IO.File.Exists(_draft.TestAudioFilePath))
            {
                return (_isLocalPlaying ? "▶ " : "⏸ ") + System.IO.Path.GetFileName(_draft.TestAudioFilePath);
            }
            return "";
        }

        private void ToggleBuiltInTestLoop()
        {
            if (_isSynthPlaying)
            {
                StopBuiltInSynth();
                RefreshAudioTestButtons();
                return;
            }
            StopLocalTrack();
            try
            {
                _synthStream = GenerateReferenceTestWavStream();
                _synthPlayer = new System.Media.SoundPlayer(_synthStream);
                _synthPlayer.PlayLooping();
                _isSynthPlaying = true;
            }
            catch
            {
                _isSynthPlaying = false;
            }
            RefreshAudioTestButtons();
        }

        private void PickAndPlayLocalTrack()
        {
            Microsoft.Win32.OpenFileDialog dlg = new Microsoft.Win32.OpenFileDialog
            {
                Filter = "Audio Files|*.mp3;*.wav;*.flac;*.m4a;*.aac;*.wma;*.ogg|All Files|*.*"
            };
            if (dlg.ShowDialog() == true)
            {
                _draft.TestAudioFilePath = dlg.FileName;
                Commit();
                StopBuiltInSynth();
                try
                {
                    _mediaPlayer.Open(new Uri(dlg.FileName));
                    _mediaPlayer.Play();
                    _hasLoadedLocalTrack = true;
                    _isLocalPlaying = true;
                }
                catch { _isLocalPlaying = false; }
                RefreshAudioTestButtons();
            }
        }

        private void ToggleLocalTrackPlayStop()
        {
            if (_isLocalPlaying)
            {
                StopLocalTrack();
                RefreshAudioTestButtons();
                return;
            }
            if (string.IsNullOrEmpty(_draft.TestAudioFilePath) || !System.IO.File.Exists(_draft.TestAudioFilePath)) return;
            StopBuiltInSynth();
            try
            {
                if (!_hasLoadedLocalTrack)
                {
                    _mediaPlayer.Open(new Uri(_draft.TestAudioFilePath));
                    _hasLoadedLocalTrack = true;
                }
                _mediaPlayer.Play();
                _isLocalPlaying = true;
            }
            catch { _isLocalPlaying = false; }
            RefreshAudioTestButtons();
        }

        private void StopBuiltInSynth()
        {
            _isSynthPlaying = false;
            try
            {
                if (_synthPlayer != null) { _synthPlayer.Stop(); _synthPlayer.Dispose(); _synthPlayer = null; }
                if (_synthStream != null) { _synthStream.Dispose(); _synthStream = null; }
            }
            catch { }
        }

        private void StopLocalTrack()
        {
            _isLocalPlaying = false;
            try { _mediaPlayer.Stop(); _hasLoadedLocalTrack = false; } catch { }
        }

        private void StopAllTestAudio()
        {
            StopBuiltInSynth();
            StopLocalTrack();
        }

        private void RefreshAudioTestButtons()
        {
            if (_testStatusText != null)
            {
                string txt = GetCurrentTestTrackLabel();
                _testStatusText.Text = txt;
                _testStatusText.Visibility = string.IsNullOrEmpty(txt) ? Visibility.Collapsed : Visibility.Visible;
            }
            if (_builtinPlayBtn != null)
            {
                _builtinPlayBtn.Content = _isSynthPlaying ? Strings.Get("AudioTestBuiltinStop") : Strings.Get("AudioTestBuiltinPlay");
                _builtinPlayBtn.Style = (Style)FindResource(_isSynthPlaying ? "PrimaryBlueButton" : "SecondaryActionButton");
            }
            if (_localPlayPauseBtn != null)
            {
                _localPlayPauseBtn.Content = _isLocalPlaying ? Strings.Get("AudioTestStop") : Strings.Get("AudioTestPlay");
                _localPlayPauseBtn.Style = (Style)FindResource(_isLocalPlaying ? "PrimaryBlueButton" : "SecondaryActionButton");
                _localPlayPauseBtn.IsEnabled = !string.IsNullOrEmpty(_draft.TestAudioFilePath) && System.IO.File.Exists(_draft.TestAudioFilePath);
            }
        }

        /// <summary>
        /// Synthesizes a smooth 4-second stereo 44.1kHz WAV loop (sub-bass groove + warm pad + bright chimes)
        /// for testing volume and 10-band EQ changes with zero copyright restrictions.
        /// </summary>
        private static System.IO.MemoryStream GenerateReferenceTestWavStream()
        {
            const int sampleRate = 44100;
            const int durationSec = 4;
            int totalSamples = sampleRate * durationSec;
            int dataBytes = totalSamples * 4; // 16-bit stereo

            System.IO.MemoryStream ms = new System.IO.MemoryStream(44 + dataBytes);
            System.IO.BinaryWriter bw = new System.IO.BinaryWriter(ms, System.Text.Encoding.ASCII, true);
            bw.Write(System.Text.Encoding.ASCII.GetBytes("RIFF"));
            bw.Write(36 + dataBytes);
            bw.Write(System.Text.Encoding.ASCII.GetBytes("WAVE"));
            bw.Write(System.Text.Encoding.ASCII.GetBytes("fmt "));
            bw.Write(16);
            bw.Write((short)1);
            bw.Write((short)2);
            bw.Write(sampleRate);
            bw.Write(sampleRate * 4);
            bw.Write((short)4);
            bw.Write((short)16);
            bw.Write(System.Text.Encoding.ASCII.GetBytes("data"));
            bw.Write(dataBytes);

            double[] bassFreqs = { 55.0, 55.0, 65.41, 49.0 };
            for (int i = 0; i < totalSamples; i++)
            {
                double t = (double)i / sampleRate;
                int beat = Math.Min(3, (int)t);
                double beatPhase = t - beat;
                double env = Math.Min(1.0, beatPhase * 28.0) * Math.Exp(-beatPhase * 1.4);

                double bassFreq = bassFreqs[beat];
                double sub = 0.32 * Math.Sin(2.0 * Math.PI * bassFreq * t) * (0.65 + 0.35 * env);
                double pad = 0.14 * Math.Sin(2.0 * Math.PI * 220.0 * t)
                           + 0.12 * Math.Sin(2.0 * Math.PI * 277.18 * t)
                           + 0.10 * Math.Sin(2.0 * Math.PI * 329.63 * t);
                double air = 0.08 * Math.Sin(2.0 * Math.PI * 880.0 * t) * env
                           + 0.04 * Math.Sin(2.0 * Math.PI * 3520.0 * t) * env;

                double left = Math.Max(-0.95, Math.Min(0.95, sub + pad * 0.9 + air * 1.1));
                double right = Math.Max(-0.95, Math.Min(0.95, sub + pad * 1.1 + air * 0.9));

                bw.Write((short)(left * 28000));
                bw.Write((short)(right * 28000));
            }
            bw.Flush();
            bw.Dispose();
            ms.Position = 0;
            return ms;
        }

        private Border BuildPresetCard(AudioPresetItem preset)
        {
            StackPanel sp = new StackPanel();
            Grid top = new Grid { Margin = new Thickness(0, 0, 0, 10) };
            top.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            top.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });

            TextBox nameBox = new TextBox
            {
                Text = preset.Name,
                Style = (Style)FindResource("DarkTextBox"),
                Height = 30,
                Margin = new Thickness(0, 0, 10, 0)
            };
            nameBox.TextChanged += delegate { preset.Name = nameBox.Text; Commit(); };
            Grid.SetColumn(nameBox, 0);
            top.Children.Add(nameBox);

            StackPanel actions = new StackPanel { Orientation = Orientation.Horizontal };
            bool isActive = string.Equals(_draft.ActivePresetId, preset.Id, StringComparison.OrdinalIgnoreCase);
            Button applyBtn = new Button
            {
                Style = (Style)FindResource(isActive ? "PrimaryBlueButton" : "SecondaryActionButton"),
                Content = Strings.Get("ApplyNow"),
                Height = 30,
                Padding = new Thickness(12, 0, 12, 0),
                Margin = new Thickness(0, 0, 6, 0)
            };
            applyBtn.Click += delegate
            {
                _draft.ActivePresetId = preset.Id;
                if (preset.ApplyVolume) AudioEngine.SetMasterVolume(preset.MasterVolume, false);
                if (!string.IsNullOrEmpty(preset.EqProfileId) && _draft.EqProfiles != null)
                {
                    EqProfile eq = _draft.EqProfiles.Find(x => x.Id == preset.EqProfileId);
                    if (eq != null)
                    {
                        _draft.ActiveEqProfileId = eq.Id;
                        AudioEngine.ApplyEqBands(eq.Bands);
                    }
                }
                Commit();
                RenderActiveTab();
                if (_onRefreshAudio != null) _onRefreshAudio();
            };
            actions.Children.Add(applyBtn);

            if (_draft.Presets.Count > 1)
            {
                Button delBtn = new Button
                {
                    Style = (Style)FindResource("SecondaryActionButton"),
                    Content = Strings.Get("Delete"),
                    Height = 30,
                    Padding = new Thickness(10, 0, 10, 0)
                };
                delBtn.Click += delegate
                {
                    _draft.Presets.Remove(preset);
                    Commit();
                    RenderActiveTab();
                };
                actions.Children.Add(delBtn);
            }
            Grid.SetColumn(actions, 1);
            top.Children.Add(actions);
            sp.Children.Add(top);

            Grid opts = new Grid();
            opts.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1.4, GridUnitType.Star) });
            opts.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(14) });
            opts.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });

            StackPanel volCol = new StackPanel();
            Grid vh = new Grid();
            CheckBox applyVolCb = new CheckBox
            {
                Content = Strings.Get("TargetVolume"),
                IsChecked = preset.ApplyVolume,
                Style = (Style)FindResource("ModernCheckBox"),
                Foreground = new SolidColorBrush(_pal.TextPrimary),
                FontSize = 12
            };
            TextBlock volTxt = new TextBlock
            {
                Text = preset.MasterVolume + "%",
                Foreground = new SolidColorBrush(_pal.LinkBlue),
                FontFamily = TarusPalette.MonoFont,
                FontSize = 12,
                HorizontalAlignment = HorizontalAlignment.Right,
                VerticalAlignment = VerticalAlignment.Center
            };
            vh.Children.Add(applyVolCb);
            vh.Children.Add(volTxt);
            volCol.Children.Add(vh);

            Slider vs = new Slider
            {
                Minimum = 0,
                Maximum = 100,
                Value = preset.MasterVolume,
                IsEnabled = preset.ApplyVolume,
                Style = (Style)FindResource("BlueSliderStyle"),
                Margin = new Thickness(0, 4, 0, 0)
            };
            applyVolCb.Checked += delegate { preset.ApplyVolume = true; vs.IsEnabled = true; Commit(); };
            applyVolCb.Unchecked += delegate { preset.ApplyVolume = false; vs.IsEnabled = false; Commit(); };
            vs.ValueChanged += delegate(object s, RoutedPropertyChangedEventArgs<double> e)
            {
                int v = (int)Math.Round(e.NewValue);
                preset.MasterVolume = v;
                volTxt.Text = v + "%";
                Commit();
            };
            volCol.Children.Add(vs);
            Grid.SetColumn(volCol, 0);
            opts.Children.Add(volCol);

            StackPanel eqCol = new StackPanel();
            eqCol.Children.Add(new TextBlock
            {
                Text = Strings.Get("EqProfileLabel"),
                Foreground = new SolidColorBrush(_pal.TextPrimary),
                FontSize = 12,
                Margin = new Thickness(0, 0, 0, 4)
            });
            ComboBox eqCombo = new ComboBox { Style = (Style)FindResource("DarkComboBox") };
            int selIdx = 0;
            if (_draft.EqProfiles != null)
            {
                for (int i = 0; i < _draft.EqProfiles.Count; i++)
                {
                    EqProfile ep = _draft.EqProfiles[i];
                    eqCombo.Items.Add(new ComboBoxItem { Content = ep.Name, Tag = ep.Id });
                    if (ep.Id == preset.EqProfileId) selIdx = i;
                }
            }
            if (eqCombo.Items.Count > 0) eqCombo.SelectedIndex = selIdx;
            eqCombo.SelectionChanged += delegate
            {
                ComboBoxItem item = eqCombo.SelectedItem as ComboBoxItem;
                if (item != null)
                {
                    preset.EqProfileId = item.Tag.ToString();
                    Commit();
                }
            };
            eqCol.Children.Add(eqCombo);
            Grid.SetColumn(eqCol, 2);
            opts.Children.Add(eqCol);

            sp.Children.Add(opts);
            return MakeCard(sp);
        }

        private void RenderAppRulesTab()
        {
            if (_draft.AppRules == null) _draft.AppRules = new List<AudioAppRuleItem>();
            string sub = _draft.AppRules.Count == 0
                ? Strings.Get("NoAppRulesYet")
                : string.Format(Strings.Get("AppRulesCount"), _draft.AppRules.Count);
            _contentStack.Children.Add(MakeTabHeader(Strings.Get("TabAppRules"), sub));

            Grid topBar = new Grid { Margin = new Thickness(0, 0, 0, 12), Height = 34 };
            topBar.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            topBar.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });

            Button addBtn = new Button
            {
                Content = Strings.Get("AddRule"),
                Style = (Style)FindResource("PrimaryBlueButton"),
                Height = 34,
                VerticalAlignment = VerticalAlignment.Center,
                MinWidth = 136
            };
            addBtn.Click += delegate
            {
                _draft.AppRules.Add(new AudioAppRuleItem
                {
                    Enabled = true,
                    ProcessName = "spotify.exe",
                    ApplyEq = true,
                    EqProfileId = "bass",
                    CustomBands = new int[10],
                    ApplyVolume = false,
                    Volume = 70
                });
                Commit();
                RenderActiveTab();
            };
            Grid.SetColumn(addBtn, 1);
            topBar.Children.Add(addBtn);
            _contentStack.Children.Add(topBar);

            if (_draft.AppRules.Count == 0)
            {
                Border emptyBox = MakeHotkeySectionCard();
                emptyBox.Child = new TextBlock
                {
                    Text = Strings.Get("EmptyAppRulesHint"),
                    Foreground = new SolidColorBrush(_pal.TextMuted),
                    FontSize = 12,
                    TextWrapping = TextWrapping.Wrap
                };
                _contentStack.Children.Add(emptyBox);
                return;
            }

            foreach (AudioAppRuleItem rule in _draft.AppRules)
            {
                _contentStack.Children.Add(BuildAppRuleCard(rule));
            }
        }

        private Border BuildAppRuleCard(AudioAppRuleItem rule)
        {
            if (rule.CustomBands == null || rule.CustomBands.Length != 10) rule.CustomBands = new int[10];
            Border card = MakeHotkeySectionCard();
            StackPanel sp = new StackPanel();

            Grid headerRow = new Grid { Margin = new Thickness(0, 0, 0, 10) };
            headerRow.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
            headerRow.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(10) });
            headerRow.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            headerRow.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(8) });
            headerRow.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
            headerRow.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(6) });
            headerRow.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });

            CheckBox enToggle = new CheckBox { Style = (Style)FindResource("Win11ToggleSwitch"), IsChecked = rule.Enabled, VerticalAlignment = VerticalAlignment.Center };
            enToggle.Click += delegate { rule.Enabled = enToggle.IsChecked == true; Commit(); };
            Grid.SetColumn(enToggle, 0);
            headerRow.Children.Add(enToggle);

            TextBox procBox = new TextBox
            {
                Style = (Style)FindResource("DarkTextBox"),
                Text = rule.ProcessName ?? "",
                FontFamily = TarusPalette.MonoFont,
                Height = 32,
                ToolTip = Strings.Get("ProcessNameLabel")
            };
            procBox.TextChanged += delegate { rule.ProcessName = (procBox.Text ?? "").Trim(); Commit(); };
            Grid.SetColumn(procBox, 2);
            headerRow.Children.Add(procBox);

            Button pickBtn = new Button { Content = Strings.Get("PickRunningApp"), Style = (Style)FindResource("PillChoiceButton"), Height = 32 };
            pickBtn.Click += delegate
            {
                ContextMenu cm = new ContextMenu();
                HashSet<string> seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
                try
                {
                    foreach (Process p in Process.GetProcesses())
                    {
                        try
                        {
                            if (p.MainWindowHandle != IntPtr.Zero && !string.IsNullOrEmpty(p.ProcessName) && seen.Add(p.ProcessName))
                            {
                                string exeName = p.ProcessName + ".exe";
                                MenuItem mi = new MenuItem { Header = exeName };
                                mi.Click += delegate { procBox.Text = exeName; };
                                cm.Items.Add(mi);
                            }
                        }
                        catch { }
                    }
                }
                catch { }
                if (cm.Items.Count > 0)
                {
                    cm.PlacementTarget = pickBtn;
                    cm.IsOpen = true;
                }
            };
            Grid.SetColumn(pickBtn, 4);
            headerRow.Children.Add(pickBtn);

            Button del = CreateVectorHeaderButton("M3.5,3.5 L12.5,12.5 M12.5,3.5 L3.5,12.5");
            del.Width = 28;
            del.Height = 28;
            del.Click += delegate
            {
                _draft.AppRules.Remove(rule);
                Commit();
                RenderActiveTab();
            };
            Grid.SetColumn(del, 6);
            headerRow.Children.Add(del);
            sp.Children.Add(headerRow);

            // Equalizer profile / custom 10-band selector
            Grid eqRow = new Grid { Margin = new Thickness(0, 0, 0, 8) };
            eqRow.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
            eqRow.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(10) });
            eqRow.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });

            CheckBox eqCb = new CheckBox
            {
                Content = Strings.Get("AppRuleEqLabel"),
                Style = (Style)FindResource("ModernCheckBox"),
                IsChecked = rule.ApplyEq,
                VerticalAlignment = VerticalAlignment.Center
            };
            Grid.SetColumn(eqCb, 0);
            eqRow.Children.Add(eqCb);

            ComboBox eqCombo = new ComboBox
            {
                Style = (Style)FindResource("DarkComboBox"),
                Height = 32,
                IsEnabled = rule.ApplyEq
            };
            List<string> eqIds = new List<string>();
            if (_draft.EqProfiles != null)
            {
                foreach (EqProfile ep in _draft.EqProfiles)
                {
                    eqCombo.Items.Add(ep.Name);
                    eqIds.Add(ep.Id);
                }
            }
            eqCombo.Items.Add(Strings.Get("AppRuleCustomEqOption"));
            eqIds.Add("rule_custom");

            int selEq = eqIds.FindIndex(x => string.Equals(x, rule.EqProfileId, StringComparison.OrdinalIgnoreCase));
            eqCombo.SelectedIndex = selEq >= 0 ? selEq : 0;

            StackPanel customEqWrap = new StackPanel
            {
                Visibility = (rule.ApplyEq && string.Equals(rule.EqProfileId, "rule_custom", StringComparison.OrdinalIgnoreCase))
                    ? Visibility.Visible
                    : Visibility.Collapsed,
                Margin = new Thickness(0, 4, 0, 10)
            };

            Grid bandCols = new Grid();
            for (int i = 0; i < 10; i++)
            {
                bandCols.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
                int bIdx = i;
                StackPanel col = new StackPanel { HorizontalAlignment = HorizontalAlignment.Center };

                TextBlock dbTxt = new TextBlock
                {
                    Text = (rule.CustomBands[bIdx] > 0 ? "+" : "") + rule.CustomBands[bIdx],
                    Foreground = new SolidColorBrush(_pal.LinkBlue),
                    FontFamily = TarusPalette.MonoFont,
                    FontSize = 10,
                    HorizontalAlignment = HorizontalAlignment.Center
                };
                col.Children.Add(dbTxt);

                Slider bs = new Slider
                {
                    Orientation = Orientation.Vertical,
                    Minimum = -12,
                    Maximum = 12,
                    Height = 96,
                    Value = rule.CustomBands[bIdx],
                    TickFrequency = 1,
                    IsSnapToTickEnabled = true,
                    Style = (Style)FindResource("BlueSliderStyle"),
                    HorizontalAlignment = HorizontalAlignment.Center,
                    Margin = new Thickness(0, 4, 0, 4)
                };
                bs.ValueChanged += delegate(object s, RoutedPropertyChangedEventArgs<double> e)
                {
                    int v = (int)Math.Round(e.NewValue);
                    rule.CustomBands[bIdx] = v;
                    dbTxt.Text = (v > 0 ? "+" : "") + v;
                    Commit();
                };
                col.Children.Add(bs);

                col.Children.Add(new TextBlock
                {
                    Text = EqFreqLabels[bIdx],
                    Foreground = new SolidColorBrush(_pal.TextMuted),
                    FontFamily = TarusPalette.MonoFont,
                    FontSize = 9.5,
                    HorizontalAlignment = HorizontalAlignment.Center
                });
                Grid.SetColumn(col, bIdx);
                bandCols.Children.Add(col);
            }
            customEqWrap.Children.Add(bandCols);

            eqCb.Click += delegate
            {
                rule.ApplyEq = eqCb.IsChecked == true;
                eqCombo.IsEnabled = rule.ApplyEq;
                customEqWrap.Visibility = (rule.ApplyEq && string.Equals(rule.EqProfileId, "rule_custom", StringComparison.OrdinalIgnoreCase))
                    ? Visibility.Visible
                    : Visibility.Collapsed;
                Commit();
            };
            eqCombo.SelectionChanged += delegate
            {
                int idx = eqCombo.SelectedIndex;
                if (idx >= 0 && idx < eqIds.Count)
                {
                    rule.EqProfileId = eqIds[idx];
                    customEqWrap.Visibility = (rule.ApplyEq && string.Equals(rule.EqProfileId, "rule_custom", StringComparison.OrdinalIgnoreCase))
                        ? Visibility.Visible
                        : Visibility.Collapsed;
                    Commit();
                }
            };
            Grid.SetColumn(eqCombo, 2);
            eqRow.Children.Add(eqCombo);
            sp.Children.Add(eqRow);
            sp.Children.Add(customEqWrap);

            // Optional target master volume slider
            StackPanel volSp = new StackPanel();
            Grid volHead = new Grid();
            volHead.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            volHead.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });

            CheckBox volCb = new CheckBox
            {
                Content = Strings.Get("AppRuleVolumeLabel"),
                Style = (Style)FindResource("ModernCheckBox"),
                IsChecked = rule.ApplyVolume
            };
            Grid.SetColumn(volCb, 0);
            volHead.Children.Add(volCb);

            TextBlock volVal = new TextBlock
            {
                Text = rule.ApplyVolume ? (rule.Volume + "%") : Strings.Get("LeaveUnchanged"),
                Foreground = new SolidColorBrush(rule.ApplyVolume ? _pal.TextPrimary : _pal.TextMuted),
                FontFamily = rule.ApplyVolume ? TarusPalette.MonoFont : TarusPalette.UiFont,
                FontSize = 11.8,
                VerticalAlignment = VerticalAlignment.Center
            };
            Grid.SetColumn(volVal, 1);
            volHead.Children.Add(volVal);
            volSp.Children.Add(volHead);

            Slider volSlider = new Slider
            {
                Minimum = 0,
                Maximum = 100,
                Value = rule.Volume,
                IsEnabled = rule.ApplyVolume,
                Style = (Style)FindResource("BlueSliderStyle"),
                Margin = new Thickness(0, 3, 0, 0)
            };
            volCb.Click += delegate
            {
                rule.ApplyVolume = volCb.IsChecked == true;
                volSlider.IsEnabled = rule.ApplyVolume;
                volVal.Text = rule.ApplyVolume ? (rule.Volume + "%") : Strings.Get("LeaveUnchanged");
                volVal.Foreground = new SolidColorBrush(rule.ApplyVolume ? _pal.TextPrimary : _pal.TextMuted);
                volVal.FontFamily = rule.ApplyVolume ? TarusPalette.MonoFont : TarusPalette.UiFont;
                Commit();
            };
            volSlider.ValueChanged += delegate(object s, RoutedPropertyChangedEventArgs<double> e)
            {
                int v = (int)Math.Round(e.NewValue);
                rule.Volume = v;
                if (volSlider.IsEnabled) volVal.Text = v + "%";
                Commit();
            };
            volSp.Children.Add(volSlider);
            sp.Children.Add(volSp);

            card.Child = sp;
            return card;
        }

        private void RenderEqTab()
        {
            _audio = AudioEngine.GetSnapshot();
            _contentStack.Children.Add(MakeTabHeader(Strings.Get("TabEq"), null));

            EqProfile active = _draft.EqProfiles.Find(p => p.Id == _draft.ActiveEqProfileId);
            if (active == null) active = _draft.EqProfiles[0];

            StackPanel eqStack = new StackPanel();

            // Master Equalizer On/Off row
            eqStack.Children.Add(MakeToggleRow(Strings.Get("EqEnabledLabel") + " (" + (_draft.EqualizerEnabled ? Strings.Get("EqStateOn") : Strings.Get("EqStateOff")) + ")", _draft.EqualizerEnabled, v =>
            {
                _draft.EqualizerEnabled = v;
                AudioEngine.ApplyEqBands(active.Bands, v);
                Commit();
                RenderActiveTab();
            }));
            eqStack.Children.Add(new Border { Height = 1, Background = new SolidColorBrush(_pal.Divider), Margin = new Thickness(0, 6, 0, 10) });

            WrapPanel presets = new WrapPanel { Margin = new Thickness(0, 0, 0, 10) };
            Dictionary<string, Button> eqChipBtns = new Dictionary<string, Button>();
            foreach (EqProfile p in _draft.EqProfiles)
            {
                EqProfile cp = p;
                bool activeChip = _draft.EqualizerEnabled && cp.Id == active.Id;
                Button pb = new Button
                {
                    Content = cp.Name,
                    Style = (Style)FindResource(activeChip ? "PrimaryBlueButton" : "SecondaryActionButton"),
                    Height = 28,
                    Padding = new Thickness(12, 0, 12, 0),
                    Margin = new Thickness(0, 0, 6, 6)
                };
                pb.Click += delegate
                {
                    _draft.EqualizerEnabled = true;
                    _draft.ActiveEqProfileId = cp.Id;
                    AudioEngine.ApplyEqBands(cp.Bands, true);
                    Commit();
                    RenderActiveTab();
                };
                eqChipBtns[cp.Id] = pb;
                presets.Children.Add(pb);
            }

            Button resetBtn = new Button
            {
                Content = Strings.Get("ResetEq"),
                Style = (Style)FindResource("SecondaryActionButton"),
                Height = 28,
                Padding = new Thickness(12, 0, 12, 0),
                Margin = new Thickness(4, 0, 0, 6)
            };
            resetBtn.Click += delegate
            {
                active.Bands = SettingsManager.GetDefaultBandsForEqProfile(active.Id);
                AudioEngine.ApplyEqBands(active.Bands, _draft.EqualizerEnabled);
                Commit();
                RenderActiveTab();
            };
            presets.Children.Add(resetBtn);
            eqStack.Children.Add(presets);

            if (!_audio.EqualizerAvailable)
            {
                Border warnBox = new Border
                {
                    CornerRadius = new CornerRadius(8),
                    Background = new SolidColorBrush(Color.FromArgb(24, 245, 158, 11)),
                    BorderBrush = new SolidColorBrush(Color.FromArgb(140, 245, 158, 11)),
                    BorderThickness = new Thickness(1),
                    Padding = new Thickness(12, 10, 12, 10),
                    Margin = new Thickness(0, 0, 0, 14)
                };
                StackPanel wsp = new StackPanel();
                wsp.Children.Add(new TextBlock
                {
                    Text = Strings.Get("EqApoMissing"),
                    Foreground = new SolidColorBrush(Color.FromRgb(251, 191, 36)),
                    FontSize = 11.5,
                    TextWrapping = TextWrapping.Wrap,
                    Margin = new Thickness(0, 0, 0, 8)
                });
                StackPanel wBtns = new StackPanel { Orientation = Orientation.Horizontal };
                Button dlApo = new Button
                {
                    Content = Strings.Get("EqOpenApoBtn"),
                    Style = (Style)FindResource("PrimaryBlueButton"),
                    Height = 26,
                    FontSize = 11.5,
                    Padding = new Thickness(10, 0, 10, 0),
                    Margin = new Thickness(0, 0, 8, 0)
                };
                dlApo.Click += delegate
                {
                    try { Process.Start(new ProcessStartInfo("https://sourceforge.net/projects/equalizerapo/") { UseShellExecute = true }); } catch { }
                };
                Button recheckBtn = new Button
                {
                    Content = Strings.Get("EqRecheckBtn"),
                    Style = (Style)FindResource("SecondaryActionButton"),
                    Height = 26,
                    FontSize = 11.5,
                    Padding = new Thickness(10, 0, 10, 0)
                };
                recheckBtn.Click += delegate { RenderActiveTab(); };
                wBtns.Children.Add(dlApo);
                wBtns.Children.Add(recheckBtn);
                wsp.Children.Add(wBtns);
                warnBox.Child = wsp;
                eqStack.Children.Add(warnBox);
            }
            else
            {
                eqStack.Children.Add(new TextBlock
                {
                    Text = Strings.Get("EqApoActive"),
                    Foreground = new SolidColorBrush(_pal.SuccessGreen),
                    FontSize = 11.5,
                    TextWrapping = TextWrapping.Wrap,
                    Margin = new Thickness(0, 0, 0, 14)
                });
            }

            Grid bandsGrid = new Grid();
            for (int i = 0; i < 10; i++)
            {
                bandsGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
                int idx = i;
                int curVal = (active.Bands != null && idx < active.Bands.Length) ? active.Bands[idx] : 0;

                StackPanel col = new StackPanel { HorizontalAlignment = HorizontalAlignment.Center };
                TextBlock dbText = new TextBlock
                {
                    Text = (curVal > 0 ? "+" : "") + curVal,
                    Foreground = new SolidColorBrush(_pal.LinkBlue),
                    FontFamily = TarusPalette.MonoFont,
                    FontSize = 11,
                    HorizontalAlignment = HorizontalAlignment.Center,
                    Margin = new Thickness(0, 0, 0, 6)
                };
                Slider s = new Slider
                {
                    Orientation = Orientation.Vertical,
                    Minimum = -12,
                    Maximum = 12,
                    Value = curVal,
                    Height = 140,
                    IsSnapToTickEnabled = true,
                    TickFrequency = 1,
                    HorizontalAlignment = HorizontalAlignment.Center
                };
                s.ValueChanged += delegate(object sender, RoutedPropertyChangedEventArgs<double> e)
                {
                    int v = (int)Math.Round(e.NewValue);
                    if (active.Id != "custom")
                    {
                        EqProfile customProf = _draft.EqProfiles.Find(p => p.Id == "custom");
                        if (customProf != null)
                        {
                            int[] copy = new int[10];
                            for (int bi = 0; bi < 10; bi++)
                            {
                                copy[bi] = (active.Bands != null && bi < active.Bands.Length) ? active.Bands[bi] : 0;
                            }
                            customProf.Bands = copy;
                            active = customProf;
                            _draft.ActiveEqProfileId = "custom";
                            foreach (KeyValuePair<string, Button> kv in eqChipBtns)
                            {
                                kv.Value.Style = (Style)FindResource(kv.Key == "custom" ? "PrimaryBlueButton" : "SecondaryActionButton");
                            }
                        }
                    }
                    if (active.Bands != null && idx < active.Bands.Length) active.Bands[idx] = v;
                    dbText.Text = (v > 0 ? "+" : "") + v;
                    _draft.EqualizerEnabled = true;
                    AudioEngine.ApplyEqBands(active.Bands, true);
                    Commit();
                };
                s.PreviewMouseWheel += delegate(object sender, MouseWheelEventArgs e)
                {
                    double delta = e.Delta > 0 ? 1 : -1;
                    s.Value = Math.Max(-12, Math.Min(12, s.Value + delta));
                    e.Handled = true;
                };
                TextBlock fqText = new TextBlock
                {
                    Text = EqFreqLabels[idx],
                    Foreground = new SolidColorBrush(_pal.TextMuted),
                    FontFamily = TarusPalette.MonoFont,
                    FontSize = 10.5,
                    HorizontalAlignment = HorizontalAlignment.Center,
                    Margin = new Thickness(0, 6, 0, 0)
                };
                col.Children.Add(dbText);
                col.Children.Add(s);
                col.Children.Add(fqText);
                Grid.SetColumn(col, i);
                bandsGrid.Children.Add(col);
            }
            eqStack.Children.Add(bandsGrid);
            _contentStack.Children.Add(MakeCard(eqStack));
        }

        private string GetHotkeyActionLabel(string action)
        {
            switch (action)
            {
                case "VolUp": return Strings.Get("HotkeyVolUp");
                case "VolDown": return Strings.Get("HotkeyVolDown");
                case "MuteToggle": return Strings.Get("HotkeyMute");
                case "CyclePresets": return Strings.Get("HotkeyCyclePresets");
                case "CycleDevices": return Strings.Get("HotkeyCycleDevices");
                default: return action;
            }
        }

        private static string FormatHotkeyCombo(HotkeyBinding hk)
        {
            if (hk == null || hk.VirtualKey == 0) return Strings.Get("HotkeyUnassigned");
            List<string> parts = new List<string>();
            if (hk.Ctrl) parts.Add("Ctrl");
            if (hk.Alt) parts.Add("Alt");
            if (hk.Shift) parts.Add("Shift");
            Key wpfKey = KeyInterop.KeyFromVirtualKey((int)hk.VirtualKey);
            parts.Add(wpfKey.ToString());
            return string.Join(" + ", parts.ToArray());
        }

        private Border MakeHotkeySectionCard()
        {
            return new Border
            {
                CornerRadius = new CornerRadius(8),
                Background = new SolidColorBrush(_pal.CardBg),
                BorderBrush = new SolidColorBrush(_pal.CardBorder),
                BorderThickness = new Thickness(1),
                Padding = new Thickness(13, 11, 13, 11),
                Margin = new Thickness(0, 0, 0, 10)
            };
        }

        private UIElement CreateSplitResetControl(bool isConfirming, Action onStartConfirm, Action onConfirm, Action onCancel)
        {
            Grid slot = new Grid
            {
                Width = 176,
                Height = 34,
                HorizontalAlignment = HorizontalAlignment.Left,
                VerticalAlignment = VerticalAlignment.Center
            };

            if (!isConfirming)
            {
                Button resetDefBtn = new Button
                {
                    Content = Strings.Get("ResetHotkeys"),
                    Style = (Style)FindResource("DarkActionButton"),
                    Height = 34,
                    HorizontalAlignment = HorizontalAlignment.Stretch,
                    VerticalAlignment = VerticalAlignment.Center
                };
                resetDefBtn.Click += delegate { if (onStartConfirm != null) onStartConfirm(); };
                slot.Children.Add(resetDefBtn);
            }
            else
            {
                slot.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
                slot.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(6) });
                slot.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });

                Button cancelBtn = new Button
                {
                    Content = Strings.Get("Reject"),
                    Style = (Style)FindResource("DarkActionButton"),
                    Height = 34,
                    Padding = new Thickness(6, 0, 6, 0),
                    HorizontalAlignment = HorizontalAlignment.Stretch,
                    VerticalAlignment = VerticalAlignment.Center
                };
                cancelBtn.Click += delegate { if (onCancel != null) onCancel(); };
                Grid.SetColumn(cancelBtn, 0);
                slot.Children.Add(cancelBtn);

                Button confirmBtn = new Button
                {
                    Content = Strings.Get("Confirm"),
                    Style = (Style)FindResource("PrimaryBlueButton"),
                    Height = 34,
                    Padding = new Thickness(6, 0, 6, 0),
                    HorizontalAlignment = HorizontalAlignment.Stretch,
                    VerticalAlignment = VerticalAlignment.Center
                };
                confirmBtn.Click += delegate { if (onConfirm != null) onConfirm(); };
                Grid.SetColumn(confirmBtn, 2);
                slot.Children.Add(confirmBtn);
            }
            return slot;
        }

        private void RenderHotkeysTab()
        {
            if (_draft.Hotkeys == null) _draft.Hotkeys = new List<HotkeyBinding>();
            _contentStack.Children.Add(MakeTabHeader(
                Strings.Get("TabHotkeys"),
                string.Format(Strings.Get("HotkeysAddedCount"), _draft.Hotkeys.Count)));

            Grid topActionRow = new Grid { Margin = new Thickness(0, 0, 0, 12), Height = 34 };
            topActionRow.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
            topActionRow.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            topActionRow.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });

            UIElement resetSlot = CreateSplitResetControl(
                _confirmingHotkeyReset,
                delegate
                {
                    _confirmingHotkeyReset = true;
                    RenderActiveTab();
                },
                delegate
                {
                    _confirmingHotkeyReset = false;
                    _expandedHotkeyIdx = -1;
                    _recordingHotkeyIdx = -1;
                    _draft.Hotkeys = SettingsManager.CreateDefaultHotkeys();
                    Commit();
                    RenderActiveTab();
                },
                delegate
                {
                    _confirmingHotkeyReset = false;
                    RenderActiveTab();
                });
            Grid.SetColumn(resetSlot, 0);
            topActionRow.Children.Add(resetSlot);

            Button addBtn = new Button
            {
                Content = Strings.Get("AddHotkey"),
                Style = (Style)FindResource("PrimaryBlueButton"),
                Height = 34,
                VerticalAlignment = VerticalAlignment.Center,
                MinWidth = 136
            };
            addBtn.Click += delegate
            {
                _confirmingHotkeyReset = false;
                HotkeyBinding created = new HotkeyBinding
                {
                    Action = "VolUp",
                    VirtualKey = 0,
                    Ctrl = false,
                    Alt = false,
                    Shift = false,
                    Enabled = true,
                    Step = 5
                };
                _draft.Hotkeys.Add(created);
                _expandedHotkeyIdx = _draft.Hotkeys.Count - 1;
                _recordingHotkeyIdx = -1;
                Commit();
                RenderActiveTab();
            };
            Grid.SetColumn(addBtn, 2);
            topActionRow.Children.Add(addBtn);

            _contentStack.Children.Add(topActionRow);

            for (int i = 0; i < _draft.Hotkeys.Count; i++)
            {
                _contentStack.Children.Add(BuildHotkeyCard(_draft.Hotkeys[i], i));
            }
        }

        private Border BuildHotkeyCard(HotkeyBinding hk, int idx)
        {
            Border card = MakeHotkeySectionCard();
            StackPanel sp = new StackPanel();
            bool expanded = _expandedHotkeyIdx == idx;

            Grid row = new Grid { Cursor = Cursors.Hand, Background = Brushes.Transparent };
            row.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(32) });
            row.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            row.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
            row.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(22) });

            Path icon = new Path
            {
                Data = Geometry.Parse(NavIconPaths[SesleTab.Hotkeys]),
                Stroke = new SolidColorBrush(_pal.TextMuted),
                StrokeThickness = 1.4,
                Width = 18,
                Height = 18,
                Stretch = Stretch.Uniform,
                VerticalAlignment = VerticalAlignment.Center,
                HorizontalAlignment = HorizontalAlignment.Left
            };
            Grid.SetColumn(icon, 0);
            row.Children.Add(icon);

            bool needsStep = hk.Action == "VolUp" || hk.Action == "VolDown";
            string desc = needsStep
                ? string.Format("{0} · {1}%", GetHotkeyActionLabel(hk.Action), hk.Step > 0 ? hk.Step : 5)
                : GetHotkeyActionLabel(hk.Action);

            StackPanel textCol = new StackPanel { VerticalAlignment = VerticalAlignment.Center };
            textCol.Children.Add(new TextBlock
            {
                Text = FormatHotkeyCombo(hk),
                Foreground = new SolidColorBrush(_pal.TextWhite),
                FontFamily = TarusPalette.MonoFont,
                FontSize = 12.5,
                FontWeight = FontWeights.Medium
            });
            textCol.Children.Add(new TextBlock
            {
                Text = desc,
                Foreground = new SolidColorBrush(_pal.TextMuted),
                FontSize = 11.5,
                Margin = new Thickness(0, 2, 0, 0)
            });
            Grid.SetColumn(textCol, 1);
            row.Children.Add(textCol);

            CheckBox toggle = new CheckBox
            {
                Style = (Style)FindResource("Win11ToggleSwitch"),
                IsChecked = hk.Enabled,
                VerticalAlignment = VerticalAlignment.Center
            };
            toggle.Click += delegate(object s, RoutedEventArgs e)
            {
                e.Handled = true;
                hk.Enabled = toggle.IsChecked == true;
                Commit();
            };
            Grid.SetColumn(toggle, 2);
            row.Children.Add(toggle);

            TextBlock chevron = new TextBlock
            {
                Text = expanded ? "⌄" : "›",
                Foreground = new SolidColorBrush(_pal.TextMuted),
                FontSize = 16,
                HorizontalAlignment = HorizontalAlignment.Right,
                VerticalAlignment = VerticalAlignment.Center
            };
            Grid.SetColumn(chevron, 3);
            row.Children.Add(chevron);

            row.MouseLeftButtonUp += delegate
            {
                _expandedHotkeyIdx = expanded ? -1 : idx;
                if (expanded && _recordingHotkeyIdx == idx) _recordingHotkeyIdx = -1;
                RenderActiveTab();
            };
            sp.Children.Add(row);

            if (expanded)
            {
                StackPanel editor = new StackPanel { Margin = new Thickness(0, 12, 0, 0) };
                bool isRecording = _recordingHotkeyIdx == idx;

                Border recorderBox = new Border
                {
                    Height = 36,
                    CornerRadius = new CornerRadius(6),
                    Background = isRecording
                        ? new SolidColorBrush(Color.FromArgb(38, _pal.Accent.R, _pal.Accent.G, _pal.Accent.B))
                        : new SolidColorBrush(_pal.InputBg),
                    BorderBrush = isRecording
                        ? new SolidColorBrush(_pal.Accent)
                        : new SolidColorBrush(_pal.CardBorder),
                    BorderThickness = new Thickness(isRecording ? 1.8 : 1),
                    Padding = new Thickness(11, 0, 11, 0),
                    Margin = new Thickness(0, 0, 0, 10),
                    Cursor = Cursors.Hand
                };

                Grid recGrid = new Grid();
                recGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
                recGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });

                TextBlock recMainText = new TextBlock
                {
                    Text = isRecording ? Strings.Get("HotkeyRecording") : FormatHotkeyCombo(hk),
                    Foreground = new SolidColorBrush(_pal.TextWhite),
                    FontFamily = isRecording ? TarusPalette.UiFont : TarusPalette.MonoFont,
                    FontSize = isRecording ? 12 : 12.5,
                    FontWeight = isRecording ? FontWeights.Medium : FontWeights.Normal,
                    VerticalAlignment = VerticalAlignment.Center
                };
                Grid.SetColumn(recMainText, 0);
                recGrid.Children.Add(recMainText);

                if (!isRecording)
                {
                    TextBlock hintTb = new TextBlock
                    {
                        Text = Strings.Get("HotkeyClickHint"),
                        Foreground = new SolidColorBrush(_pal.TextMuted),
                        FontSize = 11,
                        VerticalAlignment = VerticalAlignment.Center,
                        Margin = new Thickness(8, 0, 0, 0)
                    };
                    Grid.SetColumn(hintTb, 1);
                    recGrid.Children.Add(hintTb);
                }

                recorderBox.Child = recGrid;
                recorderBox.MouseLeftButtonUp += delegate(object s, MouseButtonEventArgs e)
                {
                    e.Handled = true;
                    _recordingHotkeyIdx = isRecording ? -1 : idx;
                    RenderActiveTab();
                    Focus();
                };
                editor.Children.Add(recorderBox);

                Grid actGrid = new Grid { Margin = new Thickness(0, 0, 0, 10) };
                actGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
                actGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(needsStep ? 8 : 0) });
                actGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(needsStep ? 84 : 0) });

                string[] actionIds = new string[] { "VolUp", "VolDown", "MuteToggle", "CyclePresets", "CycleDevices" };
                ComboBox actCombo = new ComboBox { Style = (Style)FindResource("DarkComboBox"), Height = 32 };
                int selAct = 0;
                for (int ai = 0; ai < actionIds.Length; ai++)
                {
                    actCombo.Items.Add(GetHotkeyActionLabel(actionIds[ai]));
                    if (string.Equals(actionIds[ai], hk.Action, StringComparison.OrdinalIgnoreCase)) selAct = ai;
                }
                actCombo.SelectedIndex = selAct;
                actCombo.SelectionChanged += delegate
                {
                    if (actCombo.SelectedIndex >= 0 && actCombo.SelectedIndex < actionIds.Length)
                    {
                        hk.Action = actionIds[actCombo.SelectedIndex];
                        if ((hk.Action == "VolUp" || hk.Action == "VolDown") && hk.Step <= 0) hk.Step = 5;
                        Commit();
                        RenderActiveTab();
                    }
                };
                Grid.SetColumn(actCombo, 0);
                actGrid.Children.Add(actCombo);

                if (needsStep)
                {
                    int[] steps = new int[] { 1, 2, 5, 10 };
                    ComboBox stepCombo = new ComboBox { Style = (Style)FindResource("DarkComboBox"), Height = 32, FontFamily = TarusPalette.MonoFont };
                    int selStep = 2;
                    for (int si = 0; si < steps.Length; si++)
                    {
                        stepCombo.Items.Add(steps[si] + "%");
                        if (steps[si] == hk.Step) selStep = si;
                    }
                    stepCombo.SelectedIndex = selStep;
                    stepCombo.SelectionChanged += delegate
                    {
                        if (stepCombo.SelectedIndex >= 0 && stepCombo.SelectedIndex < steps.Length)
                        {
                            hk.Step = steps[stepCombo.SelectedIndex];
                            Commit();
                            RenderActiveTab();
                        }
                    };
                    Grid.SetColumn(stepCombo, 2);
                    actGrid.Children.Add(stepCombo);
                }
                editor.Children.Add(actGrid);

                Button delBtn = new Button
                {
                    Content = Strings.Get("Delete"),
                    Style = (Style)FindResource("PillChoiceButton"),
                    HorizontalAlignment = HorizontalAlignment.Right
                };
                delBtn.Click += delegate
                {
                    if (idx >= 0 && idx < _draft.Hotkeys.Count) _draft.Hotkeys.RemoveAt(idx);
                    if (_expandedHotkeyIdx == idx) _expandedHotkeyIdx = -1;
                    else if (_expandedHotkeyIdx > idx) _expandedHotkeyIdx--;
                    if (_recordingHotkeyIdx == idx) _recordingHotkeyIdx = -1;
                    else if (_recordingHotkeyIdx > idx) _recordingHotkeyIdx--;
                    Commit();
                    RenderActiveTab();
                };
                editor.Children.Add(delBtn);

                sp.Children.Add(editor);
            }

            card.Child = sp;
            return card;
        }

        private void RenderGeneralTab()
        {
            // Parla-style full-width 50/50 Segmented Sub-Tab Strip (Davranış | Görünüm)
            Border segBorder = new Border
            {
                CornerRadius = new CornerRadius(8),
                Background = new SolidColorBrush(_pal.CardBg),
                BorderBrush = new SolidColorBrush(_pal.CardBorder),
                BorderThickness = new Thickness(1),
                Padding = new Thickness(3),
                Margin = new Thickness(0, 0, 0, 14)
            };
            Grid segGrid = new Grid();
            segGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            segGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });

            Button behBtn = CreateSegmentedButton(Strings.Get("TabBehavior"), _generalSubTab == "behavior", delegate { _generalSubTab = "behavior"; RenderActiveTab(); });
            Grid.SetColumn(behBtn, 0);
            segGrid.Children.Add(behBtn);

            Button appBtn = CreateSegmentedButton(Strings.Get("TabAppearance"), _generalSubTab == "appearance", delegate { _generalSubTab = "appearance"; RenderActiveTab(); });
            Grid.SetColumn(appBtn, 1);
            segGrid.Children.Add(appBtn);

            segBorder.Child = segGrid;
            _contentStack.Children.Add(segBorder);

            if (_generalSubTab == "behavior")
            {
                Border appCard = MakeHotkeySectionCard();
                StackPanel appSp = new StackPanel();
                appSp.Children.Add(CreateGroupTitle(Strings.Get("AppBehaviorTitle"), Strings.Get("AppBehaviorDesc")));

                appSp.Children.Add(MakeToggleRow(Strings.Get("StartWithWindows"), _draft.StartWithWindows, v =>
                {
                    _draft.StartWithWindows = v;
                    Commit();
                }));

                StackPanel launchRadios = new StackPanel { Margin = new Thickness(18, 2, 0, 10) };
                launchRadios.Children.Add(new TextBlock
                {
                    Text = Strings.Get("LaunchBehavior"),
                    Foreground = new SolidColorBrush(_pal.TextMuted),
                    FontSize = 11.5,
                    Margin = new Thickness(0, 0, 0, 6)
                });
                RadioButton rbTray = new RadioButton
                {
                    Content = Strings.Get("StartInTray"),
                    Style = (Style)FindResource("ModernRadioButton"),
                    GroupName = "LaunchBehavior",
                    IsChecked = _draft.StartInTray,
                    Margin = new Thickness(0, 0, 0, 6)
                };
                rbTray.Click += delegate { _draft.StartInTray = true; Commit(); };
                RadioButton rbWin = new RadioButton
                {
                    Content = Strings.Get("ShowWindow"),
                    Style = (Style)FindResource("ModernRadioButton"),
                    GroupName = "LaunchBehavior",
                    IsChecked = !_draft.StartInTray
                };
                rbWin.Click += delegate { _draft.StartInTray = false; Commit(); };
                launchRadios.Children.Add(rbTray);
                launchRadios.Children.Add(rbWin);
                appSp.Children.Add(launchRadios);

                appSp.Children.Add(MakeToggleRow(Strings.Get("ShowTrayIcon"), _draft.ShowTrayIcon, v =>
                {
                    _draft.ShowTrayIcon = v;
                    Commit();
                }));

                StackPanel trayChecks = new StackPanel { Margin = new Thickness(18, 2, 0, 6) };
                trayChecks.Children.Add(CreateModernCheckRow(Strings.Get("AutoHideFlyout"), _draft.AutoHideFlyout, v =>
                {
                    _draft.AutoHideFlyout = v;
                    Commit();
                }));
                trayChecks.Children.Add(CreateModernCheckRow(Strings.Get("MinimizeToTrayOnClose"), _draft.MinimizeToTrayOnClose, v =>
                {
                    _draft.MinimizeToTrayOnClose = v;
                    Commit();
                }));
                appSp.Children.Add(trayChecks);

                appSp.Children.Add(MakeToggleRow(Strings.Get("BrieflyShowOnChange"), _draft.ShowBrieflyOnLevelChange, v =>
                {
                    _draft.ShowBrieflyOnLevelChange = v;
                    Commit();
                }));

                appSp.Children.Add(MakeToggleRow(Strings.Get("ShowLiveAudioMeter"), _draft.ShowLiveAudioMeter, v =>
                {
                    _draft.ShowLiveAudioMeter = v;
                    Commit();
                }));

                int scrollStep = (_draft.TrayScrollStep >= 1 && _draft.TrayScrollStep <= 25) ? _draft.TrayScrollStep : 5;
                StackPanel scrollRow = new StackPanel { Margin = new Thickness(0, 8, 0, 4) };
                Grid scrollHead = new Grid();
                scrollHead.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
                scrollHead.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
                scrollHead.Children.Add(new TextBlock
                {
                    Text = Strings.Get("TrayScrollStepLabel"),
                    Foreground = new SolidColorBrush(_pal.TextPrimary),
                    FontSize = 12
                });
                TextBlock scrollTxt = new TextBlock
                {
                    Text = scrollStep + "%",
                    Foreground = new SolidColorBrush(_pal.TextWhite),
                    FontFamily = TarusPalette.MonoFont,
                    FontSize = 12
                };
                Grid.SetColumn(scrollTxt, 1);
                scrollHead.Children.Add(scrollTxt);
                scrollRow.Children.Add(scrollHead);
                Slider scrollSlider = new Slider
                {
                    Minimum = 1,
                    Maximum = 25,
                    Value = scrollStep,
                    Style = (Style)FindResource("BlueSliderStyle"),
                    Margin = new Thickness(0, 2, 0, 0)
                };
                scrollSlider.ValueChanged += delegate(object s, RoutedPropertyChangedEventArgs<double> e)
                {
                    int v = (int)Math.Round(e.NewValue);
                    _draft.TrayScrollStep = v;
                    scrollTxt.Text = v + "%";
                    Commit();
                };
                scrollRow.Children.Add(scrollSlider);
                appSp.Children.Add(scrollRow);

                appCard.Child = appSp;
                _contentStack.Children.Add(appCard);

                Border autoCard = MakeHotkeySectionCard();
                StackPanel autoSp = new StackPanel();
                autoSp.Children.Add(CreateGroupTitle(Strings.Get("AutomationTitle"), Strings.Get("AutomationDesc")));
                autoSp.Children.Add(MakeToggleRow(Strings.Get("TabAppRules"), _draft.EnableAppRules, v =>
                {
                    _draft.EnableAppRules = v;
                    Commit();
                }));
                autoSp.Children.Add(MakeToggleRow(Strings.Get("TabHotkeys"), _draft.EnableHotkeys, v =>
                {
                    _draft.EnableHotkeys = v;
                    Commit();
                }));
                autoCard.Child = autoSp;
                _contentStack.Children.Add(autoCard);
            }
            else
            {
                // 1. Theme 3x3 UniformGrid matching Parla
                _contentStack.Children.Add(CreateGroupTitle(Strings.Get("Theme"), Strings.Get("ThemeDesc")));

                UniformGrid themeGrid = new UniformGrid { Columns = 3, Margin = new Thickness(0, 2, 0, 14) };
                string normalized = TarusPalette.NormalizeThemeId(_draft.ThemeMode);
                foreach (ThemeDescriptor td in TarusPalette.GetAllThemes())
                {
                    ThemeDescriptor ctd = td;
                    bool active = string.Equals(normalized, ctd.Id, StringComparison.OrdinalIgnoreCase);

                    Border cardBtn = new Border
                    {
                        CornerRadius = new CornerRadius(8),
                        Background = active
                            ? new SolidColorBrush(Color.FromArgb(30, _pal.Accent.R, _pal.Accent.G, _pal.Accent.B))
                            : new SolidColorBrush(_pal.CardBg),
                        BorderBrush = new SolidColorBrush(active ? _pal.Accent : _pal.CardBorder),
                        BorderThickness = new Thickness(active ? 1.5 : 1),
                        Padding = new Thickness(8, 7, 8, 7),
                        Margin = new Thickness(0, 0, 8, 8),
                        Cursor = Cursors.Hand
                    };

                    Grid g = new Grid();
                    g.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
                    g.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
                    g.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });

                    // Compact 40x28 split swatch matching Parla (50% bg + 50% card + 14x5 accent pill)
                    Border swatch = new Border
                    {
                        Width = 40,
                        Height = 28,
                        CornerRadius = new CornerRadius(5),
                        BorderBrush = new SolidColorBrush(_pal.ControlBorder),
                        BorderThickness = new Thickness(1),
                        ClipToBounds = true,
                        Margin = new Thickness(0, 0, 8, 0)
                    };
                    Grid swGrid = new Grid();
                    swGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
                    swGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
                    Border bgHalf = new Border { Background = new SolidColorBrush(ctd.BgPreview) };
                    Grid.SetColumn(bgHalf, 0);
                    swGrid.Children.Add(bgHalf);
                    Border cardHalf = new Border { Background = new SolidColorBrush(ctd.CardPreview) };
                    Grid.SetColumn(cardHalf, 1);
                    swGrid.Children.Add(cardHalf);
                    Border accentPill = new Border
                    {
                        Width = 14,
                        Height = 5,
                        CornerRadius = new CornerRadius(2.5),
                        Background = new SolidColorBrush(ctd.AccentPreview),
                        HorizontalAlignment = HorizontalAlignment.Center,
                        VerticalAlignment = VerticalAlignment.Center
                    };
                    Grid.SetColumnSpan(accentPill, 2);
                    swGrid.Children.Add(accentPill);
                    swatch.Child = swGrid;
                    Grid.SetColumn(swatch, 0);
                    g.Children.Add(swatch);

                    TextBlock nameTb = new TextBlock
                    {
                        Text = Strings.Get(ctd.NameKey),
                        Foreground = new SolidColorBrush(_pal.TextWhite),
                        FontSize = 12,
                        FontWeight = active ? FontWeights.SemiBold : FontWeights.Normal,
                        VerticalAlignment = VerticalAlignment.Center,
                        TextTrimming = TextTrimming.CharacterEllipsis
                    };
                    Grid.SetColumn(nameTb, 1);
                    g.Children.Add(nameTb);

                    if (active)
                    {
                        TextBlock chk = new TextBlock
                        {
                            Text = "✓",
                            Foreground = new SolidColorBrush(_pal.Accent),
                            FontSize = 12,
                            FontWeight = FontWeights.Bold,
                            VerticalAlignment = VerticalAlignment.Center,
                            Margin = new Thickness(4, 0, 0, 0)
                        };
                        Grid.SetColumn(chk, 2);
                        g.Children.Add(chk);
                    }

                    cardBtn.Child = g;
                    cardBtn.MouseLeftButtonUp += delegate
                    {
                        _draft.ThemeMode = ctd.Id;
                        _draft.AccentColorHex = "";
                        Commit();
                        RebuildThemeAndShell(true);
                    };
                    themeGrid.Children.Add(cardBtn);
                }
                _contentStack.Children.Add(themeGrid);

                _contentStack.Children.Add(CreateContentDivider());

                // Flyout window style: Tarus / Windows
                _contentStack.Children.Add(CreateGroupTitle(Strings.Get("FlyoutStyleLabel"), Strings.Get("FlyoutStyleDesc")));
                StackPanel stylePills = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(0, 4, 0, 14) };
                stylePills.Children.Add(CreateChoicePill(Strings.Get("FlyoutStyleTarus"), _draft.FlyoutStyle != "windows", delegate
                {
                    _draft.FlyoutStyle = "tarus";
                    Commit();
                    RebuildThemeAndShell(true);
                }));
                stylePills.Children.Add(CreateChoicePill(Strings.Get("FlyoutStyleWindows"), _draft.FlyoutStyle == "windows", delegate
                {
                    _draft.FlyoutStyle = "windows";
                    Commit();
                    RebuildThemeAndShell(true);
                }));
                _contentStack.Children.Add(stylePills);

                _contentStack.Children.Add(CreateContentDivider());

                // 2. Language selector
                _contentStack.Children.Add(CreateGroupTitle(Strings.Get("LanguageLabel"), Strings.Get("LanguageDesc")));
                StackPanel langPills = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(0, 4, 0, 14) };
                langPills.Children.Add(CreateChoicePill("Türkçe", _draft.Language != "en", delegate
                {
                    _draft.Language = "tr";
                    Commit();
                    RebuildThemeAndShell(true);
                }));
                langPills.Children.Add(CreateChoicePill("English", _draft.Language == "en", delegate
                {
                    _draft.Language = "en";
                    Commit();
                    RebuildThemeAndShell(true);
                }));
                _contentStack.Children.Add(langPills);

                _contentStack.Children.Add(CreateContentDivider());

                // 3. Flyout opacity slider
                StackPanel opRow = new StackPanel { Margin = new Thickness(0, 0, 0, 8) };
                Grid opHead = new Grid();
                opHead.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
                opHead.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
                opHead.Children.Add(new TextBlock
                {
                    Text = Strings.Get("FlyoutOpacityLabel"),
                    Foreground = new SolidColorBrush(_pal.TextPrimary),
                    FontSize = 12
                });
                TextBlock opTxt = new TextBlock
                {
                    Text = _draft.FlyoutOpacity + "%",
                    Foreground = new SolidColorBrush(_pal.TextWhite),
                    FontFamily = TarusPalette.MonoFont,
                    FontSize = 12
                };
                Grid.SetColumn(opTxt, 1);
                opHead.Children.Add(opTxt);
                opRow.Children.Add(opHead);

                Slider opSlider = new Slider
                {
                    Minimum = Math.Min(80, _draft.FlyoutOpacity),
                    Maximum = 100,
                    Value = _draft.FlyoutOpacity,
                    Style = (Style)FindResource("BlueSliderStyle"),
                    Margin = new Thickness(0, 2, 0, 0)
                };
                opSlider.ValueChanged += delegate(object s, RoutedPropertyChangedEventArgs<double> e)
                {
                    int v = (int)Math.Round(e.NewValue);
                    _draft.FlyoutOpacity = v;
                    opTxt.Text = v + "%";
                    Commit();
                };
                opRow.Children.Add(opSlider);
                _contentStack.Children.Add(opRow);

                _contentStack.Children.Add(CreateContentDivider());

                // 4. Accent color swatches + "Theme default" pill
                _contentStack.Children.Add(CreateGroupTitle(Strings.Get("AccentColorLabel"), ""));
                StackPanel swatchRow = new StackPanel { Orientation = Orientation.Horizontal, VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(0, 4, 0, 14) };
                foreach (string hex in AccentSwatches)
                {
                    string cHex = hex;
                    bool isSel = string.Equals(_draft.AccentColorHex ?? "", cHex, StringComparison.OrdinalIgnoreCase);
                    if (string.IsNullOrEmpty(cHex))
                    {
                        swatchRow.Children.Add(CreateChoicePill(Strings.Get("ThemeAccentDefault"), isSel, delegate
                        {
                            _draft.AccentColorHex = "";
                            Commit();
                            RebuildThemeAndShell(true);
                        }));
                    }
                    else
                    {
                        Color col = (Color)ColorConverter.ConvertFromString(cHex);
                        Border sw = new Border
                        {
                            Width = 26,
                            Height = 26,
                            CornerRadius = new CornerRadius(13),
                            Background = new SolidColorBrush(col),
                            BorderBrush = isSel ? new SolidColorBrush(_pal.TextWhite) : Brushes.Transparent,
                            BorderThickness = new Thickness(2.2),
                            Margin = new Thickness(0, 0, 8, 0),
                            Cursor = Cursors.Hand
                        };
                        sw.MouseLeftButtonUp += delegate
                        {
                            _draft.AccentColorHex = cHex;
                            Commit();
                            RebuildThemeAndShell(true);
                        };
                        swatchRow.Children.Add(sw);
                    }
                }
                _contentStack.Children.Add(swatchRow);

                // 5. Show header control mode badge checkbox
                _contentStack.Children.Add(CreateModernCheckRow(Strings.Get("ShowModeBadgeLabel"), _draft.ShowModeBadge, v =>
                {
                    _draft.ShowModeBadge = v;
                    Commit();
                }));
            }
        }

        private StackPanel CreateGroupTitle(string title, string subtitle)
        {
            StackPanel sp = new StackPanel { Margin = new Thickness(0, 0, 0, 9) };
            sp.Children.Add(new TextBlock { Text = title, Foreground = new SolidColorBrush(_pal.TextWhite), FontSize = 13.5, FontWeight = FontWeights.SemiBold });
            if (!string.IsNullOrEmpty(subtitle))
            {
                sp.Children.Add(new TextBlock
                {
                    Text = subtitle,
                    Foreground = new SolidColorBrush(_pal.TextMuted),
                    FontSize = 11.5,
                    TextWrapping = TextWrapping.Wrap,
                    Margin = new Thickness(0, 2, 0, 0)
                });
            }
            return sp;
        }

        private Border CreateContentDivider()
        {
            return new Border
            {
                Height = 1,
                Background = new SolidColorBrush(_pal.Divider),
                Margin = new Thickness(0, 10, 0, 13)
            };
        }

        private CheckBox CreateModernCheckRow(string label, bool isChecked, Action<bool> onChanged)
        {
            CheckBox cb = new CheckBox
            {
                Content = label,
                Style = (Style)FindResource("ModernCheckBox"),
                IsChecked = isChecked,
                Margin = new Thickness(0, 0, 0, 8)
            };
            cb.Click += delegate { if (onChanged != null) onChanged(cb.IsChecked == true); };
            return cb;
        }

        private Button CreateSegmentedButton(string label, bool active, RoutedEventHandler onClick)
        {
            Button btn = new Button
            {
                Content = label,
                Height = 29,
                Cursor = Cursors.Hand,
                FontSize = 12.5,
                FontWeight = active ? FontWeights.Medium : FontWeights.Normal,
                Foreground = active ? new SolidColorBrush(_pal.TextWhite) : new SolidColorBrush(_pal.TextMuted),
                Background = active ? new SolidColorBrush(_pal.NavSelectedBg) : Brushes.Transparent,
                BorderThickness = new Thickness(0)
            };
            ControlTemplate tmpl = new ControlTemplate(typeof(Button));
            FrameworkElementFactory b = new FrameworkElementFactory(typeof(Border));
            b.SetValue(Border.CornerRadiusProperty, new CornerRadius(6));
            b.SetBinding(Border.BackgroundProperty, new System.Windows.Data.Binding("Background") { RelativeSource = new System.Windows.Data.RelativeSource(System.Windows.Data.RelativeSourceMode.TemplatedParent) });
            FrameworkElementFactory cp = new FrameworkElementFactory(typeof(ContentPresenter));
            cp.SetValue(ContentPresenter.HorizontalAlignmentProperty, HorizontalAlignment.Center);
            cp.SetValue(ContentPresenter.VerticalAlignmentProperty, VerticalAlignment.Center);
            b.AppendChild(cp);
            tmpl.VisualTree = b;
            btn.Template = tmpl;
            btn.Click += onClick;
            return btn;
        }

        private Button CreateChoicePill(string label, bool active, RoutedEventHandler onClick)
        {
            Button b = new Button
            {
                Content = label,
                Style = (Style)FindResource("PillChoiceButton"),
                MinWidth = 84,
                Margin = new Thickness(0, 0, 8, 0)
            };
            if (active)
            {
                b.Background = new SolidColorBrush(_pal.Accent);
                b.Foreground = Brushes.White;
            }
            b.Click += onClick;
            return b;
        }

        private Grid MakeToggleRow(string label, bool isChecked, Action<bool> onChanged)
        {
            Grid g = new Grid { Margin = new Thickness(0, 5, 0, 5) };
            g.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            g.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });

            g.Children.Add(new TextBlock
            {
                Text = label,
                Foreground = new SolidColorBrush(_pal.TextPrimary),
                FontSize = 12.5,
                TextWrapping = TextWrapping.Wrap,
                VerticalAlignment = VerticalAlignment.Center,
                Margin = new Thickness(0, 0, 14, 0)
            });

            CheckBox tg = new CheckBox
            {
                Style = (Style)FindResource("Win11ToggleSwitch"),
                IsChecked = isChecked,
                VerticalAlignment = VerticalAlignment.Center
            };
            tg.Click += delegate { if (onChanged != null) onChanged(tg.IsChecked == true); };
            Grid.SetColumn(tg, 1);
            g.Children.Add(tg);
            return g;
        }

        private void RenderAboutTab()
        {
            _contentStack.Children.Add(MakeTabHeader(Strings.Get("TabAbout"), null));

            // Hero Card matching Parla SettingsWindow
            StackPanel hero = new StackPanel();
            StackPanel topRow = new StackPanel { Orientation = Orientation.Horizontal, VerticalAlignment = VerticalAlignment.Center };
            Image appImg = new Image
            {
                Source = IconFactory.CreateWpfAppIcon(128),
                Width = 42,
                Height = 42,
                Margin = new Thickness(0, 0, 12, 0)
            };
            RenderOptions.SetBitmapScalingMode(appImg, BitmapScalingMode.Fant);
            topRow.Children.Add(appImg);

            StackPanel titleCol = new StackPanel { VerticalAlignment = VerticalAlignment.Center };
            StackPanel nameLine = new StackPanel { Orientation = Orientation.Horizontal };
            nameLine.Children.Add(new TextBlock
            {
                Text = "Sesle",
                Foreground = new SolidColorBrush(_pal.TextWhite),
                FontSize = 18,
                FontWeight = FontWeights.SemiBold
            });
            nameLine.Children.Add(new Border
            {
                CornerRadius = new CornerRadius(4),
                Background = new SolidColorBrush(Color.FromArgb(40, _pal.Accent.R, _pal.Accent.G, _pal.Accent.B)),
                BorderBrush = new SolidColorBrush(Color.FromArgb(90, _pal.Accent.R, _pal.Accent.G, _pal.Accent.B)),
                BorderThickness = new Thickness(1),
                Padding = new Thickness(6, 1, 6, 1),
                Margin = new Thickness(8, 2, 0, 0),
                VerticalAlignment = VerticalAlignment.Center,
                Child = new TextBlock
                {
                    Text = "0.2.4",
                    Foreground = new SolidColorBrush(_pal.LinkBlue),
                    FontFamily = TarusPalette.MonoFont,
                    FontSize = 10.5,
                    FontWeight = FontWeights.SemiBold
                }
            });
            titleCol.Children.Add(nameLine);
            titleCol.Children.Add(new TextBlock
            {
                Text = Strings.Get("AboutPublisher") + "  ·  " + Strings.Get("AboutCopyright"),
                Foreground = new SolidColorBrush(_pal.TextMuted),
                FontSize = 11.5,
                Margin = new Thickness(0, 2, 0, 0)
            });
            topRow.Children.Add(titleCol);
            hero.Children.Add(topRow);

            hero.Children.Add(new TextBlock
            {
                Text = Strings.Get("AboutTagline"),
                Foreground = new SolidColorBrush(_pal.TextSecondary),
                FontSize = 12,
                TextWrapping = TextWrapping.Wrap,
                Margin = new Thickness(0, 10, 0, 0)
            });
            _contentStack.Children.Add(MakeCard(hero));

            // 2x2 Grid matching Parla
            Grid infoGrid = new Grid { Margin = new Thickness(0, 0, 0, 12) };
            infoGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            infoGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(12) });
            infoGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            infoGrid.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
            infoGrid.RowDefinitions.Add(new RowDefinition { Height = new GridLength(12) });
            infoGrid.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });

            Border licCard = BuildInfoMiniCard(Strings.Get("AboutLicenseTitle"), Strings.Get("AboutLicenseDesc"));
            Grid.SetRow(licCard, 0); Grid.SetColumn(licCard, 0);
            infoGrid.Children.Add(licCard);

            Border engCard = BuildInfoMiniCard(Strings.Get("AboutEngineTitle"), Strings.Get("AboutEngineDesc"));
            Grid.SetRow(engCard, 0); Grid.SetColumn(engCard, 2);
            infoGrid.Children.Add(engCard);

            Border privCard = BuildInfoMiniCard(Strings.Get("AboutPrivacyTitle"), Strings.Get("AboutPrivacyDesc"));
            Grid.SetRow(privCard, 2); Grid.SetColumn(privCard, 0);
            infoGrid.Children.Add(privCard);

            // Web & Feedback Card matching Parla
            StackPanel webStack = new StackPanel();
            webStack.Children.Add(new TextBlock
            {
                Text = Strings.Get("AboutContactTitle"),
                Foreground = new SolidColorBrush(_pal.TextWhite),
                FontSize = 13,
                FontWeight = FontWeights.SemiBold,
                Margin = new Thickness(0, 0, 0, 4)
            });
            webStack.Children.Add(new TextBlock
            {
                Text = Strings.Get("AboutContactDesc"),
                Foreground = new SolidColorBrush(_pal.TextMuted),
                FontSize = 11.5,
                TextWrapping = TextWrapping.Wrap,
                Margin = new Thickness(0, 0, 0, 8)
            });
            WrapPanel linksRow = new WrapPanel();
            Button webBtn = new Button
            {
                Style = (Style)FindResource("SecondaryActionButton"),
                Content = "tarus.tr",
                Height = 26,
                Padding = new Thickness(10, 0, 10, 0),
                Margin = new Thickness(0, 0, 6, 4)
            };
            webBtn.Click += delegate { try { Process.Start(new ProcessStartInfo("https://tarus.tr") { UseShellExecute = true }); } catch { } };
            Button mailBtn = new Button
            {
                Style = (Style)FindResource("SecondaryActionButton"),
                Content = "yazilim@tarus.tr",
                Height = 26,
                Padding = new Thickness(10, 0, 10, 0),
                Margin = new Thickness(0, 0, 0, 4)
            };
            mailBtn.Click += delegate { try { Process.Start(new ProcessStartInfo("mailto:yazilim@tarus.tr") { UseShellExecute = true }); } catch { } };
            Button eulaBtn = new Button
            {
                Style = (Style)FindResource("SecondaryActionButton"),
                Content = "Kullanım Sözleşmesi",
                Height = 26,
                Padding = new Thickness(10, 0, 10, 0),
                Margin = new Thickness(0, 0, 6, 4)
            };
            eulaBtn.Click += delegate { try { Process.Start(new ProcessStartInfo("https://github.com/tarusatolye/sesle/blob/main/KULLANIM-SOZLESMESI.md") { UseShellExecute = true }); } catch { } };
            linksRow.Children.Add(webBtn);
            linksRow.Children.Add(mailBtn);
            linksRow.Children.Add(eulaBtn);
            webStack.Children.Add(linksRow);

            Border contactCard = new Border
            {
                Background = new SolidColorBrush(_pal.CardBg),
                BorderBrush = new SolidColorBrush(_pal.CardBorder),
                BorderThickness = new Thickness(1),
                CornerRadius = new CornerRadius(10),
                Padding = new Thickness(14),
                Child = webStack
            };
            Grid.SetRow(contactCard, 2); Grid.SetColumn(contactCard, 2);
            infoGrid.Children.Add(contactCard);

            _contentStack.Children.Add(infoGrid);

            // Config path card
            Grid cfgRow = new Grid();
            cfgRow.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            cfgRow.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });

            StackPanel cfgText = new StackPanel();
            cfgText.Children.Add(new TextBlock
            {
                Text = Strings.Get("AboutConfigPath"),
                Foreground = new SolidColorBrush(_pal.TextWhite),
                FontSize = 13,
                FontWeight = FontWeights.SemiBold
            });
            cfgText.Children.Add(new TextBlock
            {
                Text = SettingsManager.GetConfigPath(),
                Foreground = new SolidColorBrush(_pal.TextMuted),
                FontFamily = TarusPalette.MonoFont,
                FontSize = 11,
                TextWrapping = TextWrapping.Wrap,
                Margin = new Thickness(0, 2, 10, 0)
            });
            Grid.SetColumn(cfgText, 0);
            cfgRow.Children.Add(cfgText);

            Button openDirBtn = new Button
            {
                Style = (Style)FindResource("SecondaryActionButton"),
                Content = Strings.Get("OpenConfigFolder"),
                Height = 30,
                Padding = new Thickness(12, 0, 12, 0),
                VerticalAlignment = VerticalAlignment.Center
            };
            openDirBtn.Click += delegate
            {
                try
                {
                    string dir = System.IO.Path.GetDirectoryName(SettingsManager.GetConfigPath());
                    if (!string.IsNullOrEmpty(dir))
                    {
                        if (!System.IO.Directory.Exists(dir)) System.IO.Directory.CreateDirectory(dir);
                        Process.Start("explorer.exe", dir);
                    }
                }
                catch { }
            };
            Grid.SetColumn(openDirBtn, 1);
            cfgRow.Children.Add(openDirBtn);

            _contentStack.Children.Add(MakeCard(cfgRow));
        }

        private Border BuildInfoMiniCard(string title, string desc)
        {
            StackPanel sp = new StackPanel();
            sp.Children.Add(new TextBlock
            {
                Text = title,
                Foreground = new SolidColorBrush(_pal.TextWhite),
                FontSize = 13,
                FontWeight = FontWeights.SemiBold,
                Margin = new Thickness(0, 0, 0, 4)
            });
            sp.Children.Add(new TextBlock
            {
                Text = desc,
                Foreground = new SolidColorBrush(_pal.TextMuted),
                FontSize = 11.5,
                TextWrapping = TextWrapping.Wrap
            });
            return new Border
            {
                Background = new SolidColorBrush(_pal.CardBg),
                BorderBrush = new SolidColorBrush(_pal.CardBorder),
                BorderThickness = new Thickness(1),
                CornerRadius = new CornerRadius(10),
                Padding = new Thickness(14),
                Child = sp
            };
        }
    }
}
