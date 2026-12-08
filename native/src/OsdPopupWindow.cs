using System;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Media.Effects;
using System.Windows.Shapes;
using System.Windows.Threading;
using Forms = System.Windows.Forms;

namespace Sesle
{
    internal class OsdPopupWindow : Window
    {
        private TarusPalette _pal;
        private double _opacityFactor = 1.0;
        private readonly DispatcherTimer _hideTimer;

        private readonly Border _card;
        private readonly Grid _topRow;
        private readonly Viewbox _iconView;
        private readonly Path _modeIconPath;
        private readonly TextBlock _titleText;
        private readonly TextBlock _detailText;
        private readonly TextBlock _valueText;
        private readonly Border _trackBorder;
        private readonly Border _fillBorder;
        private readonly Grid _barGrid;

        public OsdPopupWindow(TarusPalette pal)
        {
            _pal = pal ?? TarusPalette.Create("karanlik", "");

            WindowStyle = WindowStyle.None;
            AllowsTransparency = true;
            Background = Brushes.Transparent;
            ShowInTaskbar = false;
            Topmost = true;
            ShowActivated = false;
            Focusable = false;
            IsHitTestVisible = false;
            ResizeMode = ResizeMode.NoResize;
            Width = 312;
            Height = 84;
            SizeToContent = SizeToContent.Manual;
            UseLayoutRounding = true;
            SnapsToDevicePixels = true;
            FontFamily = TarusPalette.UiFont;
            TextOptions.SetTextFormattingMode(this, TextFormattingMode.Display);
            TextOptions.SetTextRenderingMode(this, TextRenderingMode.ClearType);

            _hideTimer = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(1800) };
            _hideTimer.Tick += delegate
            {
                _hideTimer.Stop();
                Hide();
            };

            _card = new Border
            {
                CornerRadius = new CornerRadius(10),
                BorderThickness = new Thickness(1),
                Margin = new Thickness(6),
                Padding = new Thickness(13, 10, 13, 10),
                Effect = new DropShadowEffect
                {
                    Color = Colors.Black,
                    BlurRadius = 14,
                    ShadowDepth = 2,
                    Opacity = 0.36
                }
            };

            StackPanel stack = new StackPanel();
            _topRow = new Grid { Height = 19, Margin = new Thickness(0, 0, 0, 2) };
            _topRow.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
            _topRow.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            _topRow.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });

            Grid iconHost = new Grid
            {
                Width = 15,
                Height = 15,
                VerticalAlignment = VerticalAlignment.Center,
                Margin = new Thickness(0, 0, 8, 0)
            };
            _iconView = IconFactory.CreateSpeakerView(
                15,
                100,
                false,
                new SolidColorBrush(_pal.Accent),
                new SolidColorBrush(_pal.TextMuted));
            _modeIconPath = new Path
            {
                Data = Geometry.Parse("M8,2 L14.5,5.5 L8,9 L1.5,5.5 Z M1.5,8.5 L8,12 L14.5,8.5"),
                Width = 15,
                Height = 15,
                Stretch = Stretch.Uniform,
                StrokeThickness = 1.6,
                StrokeStartLineCap = PenLineCap.Round,
                StrokeEndLineCap = PenLineCap.Round,
                StrokeLineJoin = PenLineJoin.Round,
                Visibility = Visibility.Collapsed
            };
            iconHost.Children.Add(_iconView);
            iconHost.Children.Add(_modeIconPath);
            Grid.SetColumn(iconHost, 0);
            _topRow.Children.Add(iconHost);

            _titleText = new TextBlock
            {
                FontSize = 12.5,
                FontWeight = FontWeights.SemiBold,
                VerticalAlignment = VerticalAlignment.Center,
                TextTrimming = TextTrimming.CharacterEllipsis
            };
            Grid.SetColumn(_titleText, 1);
            _topRow.Children.Add(_titleText);

            _valueText = new TextBlock
            {
                FontFamily = TarusPalette.MonoFont,
                FontSize = 13,
                FontWeight = FontWeights.SemiBold,
                VerticalAlignment = VerticalAlignment.Center,
                Margin = new Thickness(12, 0, 0, 0)
            };
            Grid.SetColumn(_valueText, 2);
            _topRow.Children.Add(_valueText);
            stack.Children.Add(_topRow);

            _detailText = new TextBlock
            {
                Height = 15,
                FontSize = 11,
                TextTrimming = TextTrimming.CharacterEllipsis,
                VerticalAlignment = VerticalAlignment.Center,
                Margin = new Thickness(23, 0, 0, 7)
            };
            stack.Children.Add(_detailText);

            _barGrid = new Grid { Height = 6 };
            _trackBorder = new Border { CornerRadius = new CornerRadius(3), Height = 6 };
            _fillBorder = new Border { CornerRadius = new CornerRadius(3), Height = 6, HorizontalAlignment = HorizontalAlignment.Left, Width = 0 };
            _barGrid.Children.Add(_trackBorder);
            _barGrid.Children.Add(_fillBorder);
            stack.Children.Add(_barGrid);

            _card.Child = stack;
            Content = _card;

            SourceInitialized += delegate
            {
                ApplyClickThroughStyle();
            };
        }

        private void ApplyClickThroughStyle()
        {
            IntPtr hwnd = new WindowInteropHelper(this).Handle;
            if (hwnd == IntPtr.Zero) return;
            int ex = NativeMethods.GetWindowLong(hwnd, NativeMethods.GWL_EXSTYLE);
            NativeMethods.SetWindowLong(
                hwnd,
                NativeMethods.GWL_EXSTYLE,
                ex | NativeMethods.WS_EX_TRANSPARENT | NativeMethods.WS_EX_TOOLWINDOW | NativeMethods.WS_EX_NOACTIVATE);
        }

        public bool WindowsStyle { get; set; }

        public void ShowVolume(TarusPalette pal, string label, int pct, bool muted)
        {
            ShowVolume(pal, _opacityFactor, label, null, pct, muted);
        }

        public void ShowVolume(TarusPalette pal, double opacityFactor, string label, int pct, bool muted)
        {
            ShowVolume(pal, opacityFactor, label, null, pct, muted);
        }

        public void ShowVolume(TarusPalette pal, double opacityFactor, string label, string detailText, int pct, bool muted)
        {
            ShowCore(pal, opacityFactor, false, label, detailText, pct, muted);
        }

        public void ShowMode(TarusPalette pal, double opacityFactor, string modeName, string detailText, int pct, bool muted)
        {
            ShowCore(pal, opacityFactor, true, modeName, detailText, pct, muted);
        }

        private void ShowCore(TarusPalette pal, double opacityFactor, bool isMode, string label, string detailText, int pct, bool muted)
        {
            _pal = pal ?? _pal;
            _card.CornerRadius = new CornerRadius(10);
            _trackBorder.CornerRadius = new CornerRadius(3);
            _fillBorder.CornerRadius = new CornerRadius(3);
            _opacityFactor = Math.Max(0.45, Math.Min(1.0, opacityFactor));
            Color bg = _pal.WindowBg;
            byte a = (byte)Math.Round(255.0 * Math.Max(0.72, Math.Min(0.98, _opacityFactor)));
            _card.Background = new SolidColorBrush(Color.FromArgb(a, bg.R, bg.G, bg.B));
            _card.BorderBrush = new SolidColorBrush(_pal.WindowBorder);

            if (isMode)
            {
                _iconView.Visibility = Visibility.Collapsed;
                _modeIconPath.Visibility = Visibility.Visible;
                _modeIconPath.Stroke = new SolidColorBrush(_pal.Accent);
            }
            else
            {
                _modeIconPath.Visibility = Visibility.Collapsed;
                _iconView.Visibility = Visibility.Visible;
                IconFactory.UpdateSpeakerView(
                    _iconView,
                    pct,
                    muted,
                    new SolidColorBrush(_pal.Accent),
                    new SolidColorBrush(_pal.TextMuted));
            }

            _titleText.Foreground = new SolidColorBrush(_pal.TextWhite);
            _detailText.Foreground = new SolidColorBrush(_pal.TextMuted);
            _valueText.Foreground = new SolidColorBrush(muted ? _pal.TextMuted : _pal.TextWhite);
            _trackBorder.Background = new SolidColorBrush(_pal.CardBorder);
            _fillBorder.Background = new SolidColorBrush(muted ? _pal.TextMuted : _pal.Accent);

            _titleText.Text = label ?? "";
            bool hasDetail = !string.IsNullOrEmpty(detailText);
            _detailText.Text = detailText ?? "";
            _detailText.Visibility = hasDetail ? Visibility.Visible : Visibility.Hidden;
            _valueText.Text = muted ? Strings.Get("Muted") : (pct + "%");

            if (!IsVisible)
            {
                Show();
                ApplyClickThroughStyle();
            }
            UpdateLayout();
            double barW = _barGrid.ActualWidth > 0 ? _barGrid.ActualWidth : 272.0;
            double frac = Math.Max(0.0, Math.Min(1.0, (muted ? 0 : pct) / 100.0));
            _fillBorder.Width = muted ? 0 : Math.Max(4.0, barW * frac);

            double w = Width;
            double h = Height;
            try
            {
                Forms.Screen scr = Forms.Screen.FromPoint(Forms.Cursor.Position);
                PresentationSource src = PresentationSource.FromVisual(this);
                double dpiX = (src != null && src.CompositionTarget != null) ? src.CompositionTarget.TransformToDevice.M11 : 1.0;
                double dpiY = (src != null && src.CompositionTarget != null) ? src.CompositionTarget.TransformToDevice.M22 : 1.0;
                Left = (scr.WorkingArea.Right / dpiX) - w - 10;
                Top = (scr.WorkingArea.Bottom / dpiY) - h - 10;
            }
            catch
            {
                Rect wa = SystemParameters.WorkArea;
                Left = wa.Right - w - 10;
                Top = wa.Bottom - h - 10;
            }

            _hideTimer.Stop();
            _hideTimer.Start();
        }
    }
}
