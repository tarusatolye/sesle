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
        private readonly DispatcherTimer _hideTimer;

        private readonly Border _card;
        private readonly Path _iconPath;
        private readonly TextBlock _titleText;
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
            Width = 264;
            SizeToContent = SizeToContent.Height;
            UseLayoutRounding = true;
            SnapsToDevicePixels = true;
            FontFamily = TarusPalette.UiFont;

            _hideTimer = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(1600) };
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
                Padding = new Thickness(13, 10, 13, 11),
                Effect = new DropShadowEffect
                {
                    Color = Colors.Black,
                    BlurRadius = 14,
                    ShadowDepth = 2,
                    Opacity = 0.36
                }
            };

            StackPanel stack = new StackPanel();
            Grid topRow = new Grid { Margin = new Thickness(0, 0, 0, 8) };
            topRow.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
            topRow.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            topRow.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });

            _iconPath = new Path
            {
                Width = 15,
                Height = 15,
                Stretch = Stretch.Uniform,
                StrokeThickness = 1.6,
                StrokeStartLineCap = PenLineCap.Round,
                StrokeEndLineCap = PenLineCap.Round,
                VerticalAlignment = VerticalAlignment.Center,
                Margin = new Thickness(0, 0, 8, 0),
                Data = Geometry.Parse("M2,6 L5,6 L9,3 L9,13 L5,10 L2,10 Z M11.5,5.5 A3.5,3.5 0 0 1 11.5,10.5")
            };
            Grid.SetColumn(_iconPath, 0);
            topRow.Children.Add(_iconPath);

            _titleText = new TextBlock
            {
                FontSize = 12,
                FontWeight = FontWeights.SemiBold,
                VerticalAlignment = VerticalAlignment.Center
            };
            Grid.SetColumn(_titleText, 1);
            topRow.Children.Add(_titleText);

            _valueText = new TextBlock
            {
                FontFamily = TarusPalette.MonoFont,
                FontSize = 12,
                FontWeight = FontWeights.SemiBold,
                VerticalAlignment = VerticalAlignment.Center
            };
            Grid.SetColumn(_valueText, 2);
            topRow.Children.Add(_valueText);
            stack.Children.Add(topRow);

            _barGrid = new Grid { Height = 6 };
            _trackBorder = new Border { CornerRadius = new CornerRadius(3), Height = 6 };
            _fillBorder = new Border { CornerRadius = new CornerRadius(3), Height = 6, HorizontalAlignment = HorizontalAlignment.Left };
            _barGrid.Children.Add(_trackBorder);
            _barGrid.Children.Add(_fillBorder);
            stack.Children.Add(_barGrid);

            _card.Child = stack;
            Content = _card;

            SourceInitialized += delegate
            {
                IntPtr hwnd = new WindowInteropHelper(this).Handle;
                int ex = NativeMethods.GetWindowLong(hwnd, NativeMethods.GWL_EXSTYLE);
                NativeMethods.SetWindowLong(hwnd, NativeMethods.GWL_EXSTYLE, ex | NativeMethods.WS_EX_TOOLWINDOW | NativeMethods.WS_EX_TRANSPARENT | NativeMethods.WS_EX_NOACTIVATE);
            };
        }

        public void ShowVolume(TarusPalette pal, string label, int pct, bool muted)
        {
            _pal = pal ?? _pal;
            _card.Background = new SolidColorBrush(_pal.WindowBg);
            _card.BorderBrush = new SolidColorBrush(_pal.WindowBorder);
            _iconPath.Stroke = new SolidColorBrush(_pal.Accent);
            _titleText.Foreground = new SolidColorBrush(_pal.TextWhite);
            _valueText.Foreground = new SolidColorBrush(_pal.LinkBlue);
            _trackBorder.Background = new SolidColorBrush(_pal.TrackUnfilled);
            _fillBorder.Background = new SolidColorBrush(muted ? _pal.TextMuted : _pal.Accent);

            _titleText.Text = label;
            _valueText.Text = muted ? Strings.Get("Muted") : (pct + "%");

            Show();
            UpdateLayout();
            double barW = _barGrid.ActualWidth > 0 ? _barGrid.ActualWidth : 226;
            _fillBorder.Width = barW * Math.Max(0.0, Math.Min(1.0, (muted ? 0 : pct) / 100.0));

            try
            {
                Forms.Screen scr = Forms.Screen.FromPoint(Forms.Cursor.Position);
                PresentationSource src = PresentationSource.FromVisual(this);
                double dpiX = (src != null && src.CompositionTarget != null) ? src.CompositionTarget.TransformToDevice.M11 : 1.0;
                double dpiY = (src != null && src.CompositionTarget != null) ? src.CompositionTarget.TransformToDevice.M22 : 1.0;
                Left = (scr.WorkingArea.Right / dpiX) - Width - 4;
                Top = (scr.WorkingArea.Bottom / dpiY) - (ActualHeight > 0 ? ActualHeight : 64) - 6;
            }
            catch
            {
                Rect wa = SystemParameters.WorkArea;
                Left = wa.Right - Width - 4;
                Top = wa.Bottom - 70;
            }

            _hideTimer.Stop();
            _hideTimer.Start();
        }
    }
}
