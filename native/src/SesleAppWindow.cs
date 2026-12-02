using System;
using System.Collections.Generic;
using System.Windows;
using System.Windows.Controls;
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
        Equalizer,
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

        private Border _windowCard;
        private ScrollViewer _contentScroll;
        private StackPanel _contentStack;

        private readonly Dictionary<SesleTab, Button> _navButtons = new Dictionary<SesleTab, Button>();
        private readonly Dictionary<SesleTab, TextBlock> _navLabels = new Dictionary<SesleTab, TextBlock>();
        private readonly Dictionary<SesleTab, Path> _navIcons = new Dictionary<SesleTab, Path>();

        private static readonly string[] EqFreqLabels = { "31", "62", "125", "250", "500", "1k", "2k", "4k", "8k", "16k" };

        private static readonly Dictionary<SesleTab, string> NavIconPaths = new Dictionary<SesleTab, string>
        {
            { SesleTab.Mixer, "M2,6 L5,6 L9,3 L9,13 L5,10 L2,10 Z M11.5,5.5 A3.5,3.5 0 0 1 11.5,10.5 M13.5,3.5 A6,6 0 0 1 13.5,12.5" },
            { SesleTab.Equalizer, "M3,3 L3,13 M8,3 L8,13 M13,3 L13,13 M1.5,7 L4.5,7 M6.5,10 L9.5,10 M11.5,5 L14.5,5" },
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

            PreviewKeyDown += delegate(object s, KeyEventArgs e)
            {
                if (e.Key == Key.Escape)
                {
                    Close();
                    e.Handled = true;
                }
            };

            RebuildThemeAndShell(true);
            Loaded += delegate { ThemeResources.AnimateTarusEntry(_windowCard); };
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
            SesleTab prevTab = _activeTab;
            double savedLeft = Left;
            double savedTop = Top;
            bool hadPos = IsLoaded;

            _pal = TarusPalette.Create(_draft.ThemeMode, _draft.AccentColorHex);
            Resources.MergedDictionaries.Clear();
            Resources.MergedDictionaries.Add(ThemeResources.CreateResourceDictionary(_pal));

            _navButtons.Clear();
            _navLabels.Clear();
            _navIcons.Clear();

            BuildShell();

            if (hadPos)
            {
                Left = savedLeft;
                Top = savedTop;
            }
            SelectTab(preserveTab ? prevTab : SesleTab.Mixer);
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

            Border sidebar = new Border
            {
                Background = new SolidColorBrush(_pal.SidebarBg),
                BorderBrush = new SolidColorBrush(_pal.Divider),
                BorderThickness = new Thickness(0, 0, 1, 0),
                CornerRadius = new CornerRadius(0, 0, 0, 11),
                Padding = new Thickness(10, 14, 10, 14)
            };

            StackPanel navStack = new StackPanel();
            AddNavItem(navStack, SesleTab.Mixer, Strings.Get("TabMixer"));
            AddNavItem(navStack, SesleTab.Equalizer, Strings.Get("TabEq"));
            AddNavItem(navStack, SesleTab.General, Strings.Get("TabGeneral"));
            AddNavItem(navStack, SesleTab.About, Strings.Get("TabAbout"));
            sidebar.Child = navStack;
            Grid.SetColumn(sidebar, 0);
            body.Children.Add(sidebar);

            Border contentFrame = new Border
            {
                Background = new SolidColorBrush(_pal.ContentBg),
                CornerRadius = new CornerRadius(0, 0, 11, 0)
            };
            _contentScroll = new ScrollViewer
            {
                VerticalScrollBarVisibility = ScrollBarVisibility.Auto,
                Padding = new Thickness(20, 16, 20, 20)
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
            Button b = new Button
            {
                Width = 28,
                Height = 28,
                Style = (Style)FindResource("HeaderIconButton"),
                Content = new Path
                {
                    Data = Geometry.Parse(data),
                    Stroke = new SolidColorBrush(_pal.TextMuted),
                    StrokeThickness = 1.6,
                    StrokeStartLineCap = PenLineCap.Round,
                    StrokeEndLineCap = PenLineCap.Round,
                    Width = 14,
                    Height = 14,
                    Stretch = Stretch.Uniform
                }
            };
            return b;
        }

        private void AddNavItem(StackPanel parent, SesleTab tab, string label)
        {
            StackPanel row = new StackPanel { Orientation = Orientation.Horizontal, VerticalAlignment = VerticalAlignment.Center };
            Path icon = new Path
            {
                Data = Geometry.Parse(NavIconPaths[tab]),
                Stroke = new SolidColorBrush(_pal.TextMuted),
                StrokeThickness = 1.5,
                StrokeStartLineCap = PenLineCap.Round,
                StrokeEndLineCap = PenLineCap.Round,
                Width = 14,
                Height = 14,
                Stretch = Stretch.Uniform,
                Margin = new Thickness(0, 0, 10, 0)
            };
            TextBlock tb = new TextBlock
            {
                Text = label,
                Foreground = new SolidColorBrush(_pal.TextSecondary),
                FontSize = 12.5,
                FontWeight = FontWeights.Medium,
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
                Tag = tab
            };
            ControlTemplate tmpl = new ControlTemplate(typeof(Button));
            FrameworkElementFactory bf = new FrameworkElementFactory(typeof(Border));
            bf.SetValue(Border.CornerRadiusProperty, new CornerRadius(6));
            bf.SetValue(Border.PaddingProperty, new Thickness(10, 0, 10, 0));
            bf.SetBinding(Border.BackgroundProperty, new System.Windows.Data.Binding("Background") { RelativeSource = new System.Windows.Data.RelativeSource(System.Windows.Data.RelativeSourceMode.TemplatedParent) });
            FrameworkElementFactory cp = new FrameworkElementFactory(typeof(ContentPresenter));
            cp.SetValue(ContentPresenter.VerticalAlignmentProperty, VerticalAlignment.Center);
            bf.AppendChild(cp);
            tmpl.VisualTree = bf;
            btn.Template = tmpl;

            btn.Click += delegate { SelectTab(tab); };

            _navButtons[tab] = btn;
            _navLabels[tab] = tb;
            _navIcons[tab] = icon;
            parent.Children.Add(btn);
        }

        public void SelectTab(SesleTab tab)
        {
            _activeTab = tab;
            foreach (KeyValuePair<SesleTab, Button> kv in _navButtons)
            {
                bool active = kv.Key == tab;
                kv.Value.Background = active ? new SolidColorBrush(_pal.NavSelectedBg) : Brushes.Transparent;
                _navLabels[kv.Key].Foreground = new SolidColorBrush(active ? _pal.TextWhite : _pal.TextSecondary);
                _navIcons[kv.Key].Stroke = new SolidColorBrush(active ? _pal.Accent : _pal.TextMuted);
            }
            RenderActiveTab();
        }

        private void RenderActiveTab()
        {
            _contentStack.Children.Clear();
            switch (_activeTab)
            {
                case SesleTab.Mixer:
                    RenderMixerTab();
                    break;
                case SesleTab.Equalizer:
                    RenderEqTab();
                    break;
                case SesleTab.General:
                    RenderGeneralTab();
                    break;
                case SesleTab.About:
                    RenderAboutTab();
                    break;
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

        private TextBlock MakeHeading(string text)
        {
            return new TextBlock
            {
                Text = text,
                Foreground = new SolidColorBrush(_pal.TextWhite),
                FontSize = 15,
                FontWeight = FontWeights.SemiBold,
                Margin = new Thickness(0, 0, 0, 12)
            };
        }

        private void RenderMixerTab()
        {
            _audio = AudioEngine.GetSnapshot();
            _contentStack.Children.Add(MakeHeading(Strings.Get("TabMixer")));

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

            Button muteBtn = new Button
            {
                Content = _audio.MasterMuted ? Strings.Get("UnmuteMaster") : Strings.Get("MuteMaster"),
                Style = (Style)FindResource("SecondaryActionButton"),
                Height = 28,
                Padding = new Thickness(10, 0, 10, 0),
                Margin = new Thickness(0, 0, 10, 0)
            };
            Slider masterSlider = new Slider
            {
                Minimum = 0,
                Maximum = 100,
                Value = _audio.MasterVolume,
                Style = (Style)FindResource("BlueSliderStyle"),
                VerticalAlignment = VerticalAlignment.Center
            };
            bool syncing = false;
            muteBtn.Click += delegate
            {
                _audio.MasterMuted = !_audio.MasterMuted;
                AudioEngine.SetMasterVolume((int)masterSlider.Value, _audio.MasterMuted);
                muteBtn.Content = _audio.MasterMuted ? Strings.Get("UnmuteMaster") : Strings.Get("MuteMaster");
                mVal.Text = _audio.MasterMuted ? Strings.Get("Muted") : ((int)masterSlider.Value + "%");
                if (_onRefreshAudio != null) _onRefreshAudio();
            };
            masterSlider.ValueChanged += delegate(object s, RoutedPropertyChangedEventArgs<double> e)
            {
                if (syncing) return;
                int v = (int)Math.Round(e.NewValue);
                _audio.MasterMuted = false;
                AudioEngine.SetMasterVolume(v, false);
                mVal.Text = v + "%";
                muteBtn.Content = Strings.Get("MuteMaster");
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
                    Button sm = new Button
                    {
                        Content = cs.Muted ? "🔇" : "🔊",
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
                        AudioEngine.SetSessionVolume(cs.Id, (int)ss.Value, cs.Muted);
                        sm.Content = cs.Muted ? "🔇" : "🔊";
                        sv.Text = cs.Muted ? Strings.Get("Muted") : ((int)ss.Value + "%");
                        if (_onRefreshAudio != null) _onRefreshAudio();
                    };
                    ss.ValueChanged += delegate(object s, RoutedPropertyChangedEventArgs<double> e)
                    {
                        int v = (int)Math.Round(e.NewValue);
                        cs.Muted = false;
                        AudioEngine.SetSessionVolume(cs.Id, v, false);
                        sv.Text = v + "%";
                        sm.Content = "🔊";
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

        private void RenderEqTab()
        {
            _audio = AudioEngine.GetSnapshot();
            _contentStack.Children.Add(MakeHeading(Strings.Get("TabEq")));

            EqProfile active = _audio != null ? _draft.EqProfiles.Find(p => p.Id == _draft.ActiveEqProfileId) : null;
            if (active == null) active = _draft.EqProfiles[0];

            StackPanel eqStack = new StackPanel();
            WrapPanel presets = new WrapPanel { Margin = new Thickness(0, 0, 0, 10) };
            foreach (EqProfile p in _draft.EqProfiles)
            {
                EqProfile cp = p;
                Button pb = new Button
                {
                    Content = cp.Name,
                    Style = (Style)FindResource(cp.Id == active.Id ? "PrimaryBlueButton" : "SecondaryActionButton"),
                    Height = 28,
                    Padding = new Thickness(12, 0, 12, 0),
                    Margin = new Thickness(0, 0, 6, 6)
                };
                pb.Click += delegate
                {
                    _draft.ActiveEqProfileId = cp.Id;
                    AudioEngine.ApplyEqBands(cp.Bands);
                    Commit();
                    RenderActiveTab();
                };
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
                active.Bands = new[] { 0, 0, 0, 0, 0, 0, 0, 0, 0, 0 };
                AudioEngine.ApplyEqBands(active.Bands);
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
                    try { System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo("https://sourceforge.net/projects/equalizerapo/") { UseShellExecute = true }); } catch { }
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
                    if (active.Bands != null && idx < active.Bands.Length)
                    {
                        active.Bands[idx] = v;
                    }
                    dbText.Text = (v > 0 ? "+" : "") + v;
                    AudioEngine.ApplyEqBands(active.Bands);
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

        private void RenderGeneralTab()
        {
            _contentStack.Children.Add(MakeHeading(Strings.Get("TabGeneral")));

            // General card
            StackPanel gStack = new StackPanel();
            Grid langRow = new Grid { Margin = new Thickness(0, 0, 0, 12) };
            langRow.Children.Add(new TextBlock
            {
                Text = Strings.Get("Language"),
                Foreground = new SolidColorBrush(_pal.TextPrimary),
                FontSize = 12.5,
                VerticalAlignment = VerticalAlignment.Center,
                HorizontalAlignment = HorizontalAlignment.Left
            });
            ComboBox langBox = new ComboBox
            {
                Width = 140,
                HorizontalAlignment = HorizontalAlignment.Right,
                Style = (Style)FindResource("DarkComboBox")
            };
            langBox.Items.Add(new ComboBoxItem { Content = "Türkçe", Tag = "tr" });
            langBox.Items.Add(new ComboBoxItem { Content = "English", Tag = "en" });
            langBox.SelectedIndex = _draft.Language == "en" ? 1 : 0;
            langBox.SelectionChanged += delegate
            {
                ComboBoxItem item = langBox.SelectedItem as ComboBoxItem;
                if (item != null)
                {
                    _draft.Language = item.Tag.ToString();
                    Commit();
                    RebuildThemeAndShell(true);
                }
            };
            langRow.Children.Add(langBox);
            gStack.Children.Add(langRow);

            gStack.Children.Add(MakeToggleRow(Strings.Get("StartWithWindows"), _draft.StartWithWindows, v =>
            {
                _draft.StartWithWindows = v;
                Commit();
            }));
            gStack.Children.Add(MakeToggleRow(Strings.Get("StartInTray"), _draft.StartInTray, v =>
            {
                _draft.StartInTray = v;
                Commit();
            }));
            gStack.Children.Add(MakeToggleRow(Strings.Get("MinimizeToTrayOnClose"), _draft.MinimizeToTrayOnClose, v =>
            {
                _draft.MinimizeToTrayOnClose = v;
                Commit();
            }));
            _contentStack.Children.Add(MakeCard(gStack));

            // Exact 9 Tarus themes card
            StackPanel themeStack = new StackPanel();
            themeStack.Children.Add(new TextBlock
            {
                Text = Strings.Get("Theme"),
                Foreground = new SolidColorBrush(_pal.TextWhite),
                FontSize = 13,
                FontWeight = FontWeights.SemiBold,
                Margin = new Thickness(0, 0, 0, 10)
            });

            WrapPanel swatches = new WrapPanel();
            string normalized = TarusPalette.NormalizeThemeId(_draft.ThemeMode);
            foreach (ThemeDescriptor td in TarusPalette.GetAllThemes())
            {
                ThemeDescriptor ctd = td;
                bool active = ctd.Id == normalized;
                Button b = new Button
                {
                    Style = (Style)FindResource("SecondaryActionButton"),
                    Width = 148,
                    Height = 36,
                    Margin = new Thickness(0, 0, 8, 8),
                    Padding = new Thickness(10, 0, 10, 0),
                    BorderBrush = new SolidColorBrush(active ? _pal.Accent : _pal.CardBorder),
                    Background = new SolidColorBrush(active ? _pal.NavSelectedBg : _pal.InputBg),
                    HorizontalContentAlignment = HorizontalAlignment.Left
                };
                StackPanel row = new StackPanel { Orientation = Orientation.Horizontal, VerticalAlignment = VerticalAlignment.Center };
                row.Children.Add(new Ellipse
                {
                    Width = 12,
                    Height = 12,
                    Fill = new SolidColorBrush(ctd.AccentPreview),
                    Stroke = new SolidColorBrush(ctd.BgPreview),
                    StrokeThickness = 1.5,
                    Margin = new Thickness(0, 0, 8, 0)
                });
                row.Children.Add(new TextBlock
                {
                    Text = Strings.Get(ctd.NameKey),
                    Foreground = new SolidColorBrush(_pal.TextPrimary),
                    FontSize = 12
                });
                b.Content = row;
                b.Click += delegate
                {
                    _draft.ThemeMode = ctd.Id;
                    Commit();
                    RebuildThemeAndShell(true);
                };
                swatches.Children.Add(b);
            }
            themeStack.Children.Add(swatches);
            _contentStack.Children.Add(MakeCard(themeStack));
        }

        private CheckBox MakeToggleRow(string label, bool isChecked, Action<bool> onChanged)
        {
            CheckBox cb = new CheckBox
            {
                Content = label,
                IsChecked = isChecked,
                Style = (Style)FindResource("Win11ToggleSwitch"),
                Foreground = new SolidColorBrush(_pal.TextPrimary),
                FontSize = 12.5,
                Margin = new Thickness(0, 4, 0, 4)
            };
            cb.Checked += delegate { onChanged(true); };
            cb.Unchecked += delegate { onChanged(false); };
            return cb;
        }

        private void RenderAboutTab()
        {
            _contentStack.Children.Add(MakeHeading(Strings.Get("TabAbout")));

            StackPanel top = new StackPanel();
            top.Children.Add(new TextBlock
            {
                Text = "Sesle v0.2.0",
                Foreground = new SolidColorBrush(_pal.TextWhite),
                FontSize = 15,
                FontWeight = FontWeights.SemiBold,
                Margin = new Thickness(0, 0, 0, 4)
            });
            top.Children.Add(new TextBlock
            {
                Text = Strings.Get("AboutEngineTitle"),
                Foreground = new SolidColorBrush(_pal.TextWhite),
                FontSize = 13,
                FontWeight = FontWeights.SemiBold,
                Margin = new Thickness(0, 10, 0, 3)
            });
            top.Children.Add(new TextBlock
            {
                Text = Strings.Get("AboutEngineDesc"),
                Foreground = new SolidColorBrush(_pal.TextMuted),
                FontSize = 12,
                TextWrapping = TextWrapping.Wrap
            });
            _contentStack.Children.Add(MakeCard(top));

            StackPanel lic = new StackPanel();
            lic.Children.Add(new TextBlock
            {
                Text = Strings.Get("AboutLicenseTitle"),
                Foreground = new SolidColorBrush(_pal.TextWhite),
                FontSize = 13,
                FontWeight = FontWeights.SemiBold,
                Margin = new Thickness(0, 0, 0, 3)
            });
            lic.Children.Add(new TextBlock
            {
                Text = Strings.Get("AboutLicenseDesc"),
                Foreground = new SolidColorBrush(_pal.TextMuted),
                FontSize = 12,
                TextWrapping = TextWrapping.Wrap
            });
            _contentStack.Children.Add(MakeCard(lic));
        }
    }
}
