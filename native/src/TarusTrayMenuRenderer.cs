using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using Forms = System.Windows.Forms;

namespace Sesle
{
    /// <summary>
    /// Renders a crisp, modern Windows 11 / Tarus-themed system tray ContextMenuStrip
    /// instead of the legacy Windows XP gray menu.
    /// </summary>
    internal class TarusTrayMenuRenderer : Forms.ToolStripProfessionalRenderer
    {
        private readonly Color _bg;
        private readonly Color _border;
        private readonly Color _hoverBg;
        private readonly Color _text;
        private readonly Color _sep;

        public TarusTrayMenuRenderer(TarusPalette pal)
        {
            _bg = ToDrawingColor(pal.CardBg);
            _border = ToDrawingColor(pal.WindowBorder);
            _hoverBg = ToDrawingColor(pal.NavHoverBg);
            _text = ToDrawingColor(pal.TextWhite);
            _sep = ToDrawingColor(pal.Divider);
            RoundedEdges = false;
        }

        private static Color ToDrawingColor(System.Windows.Media.Color c)
        {
            return Color.FromArgb(255, c.R, c.G, c.B);
        }

        protected override void OnRenderToolStripBackground(Forms.ToolStripRenderEventArgs e)
        {
            using (SolidBrush b = new SolidBrush(_bg))
            {
                e.Graphics.FillRectangle(b, e.AffectedBounds);
            }
        }

        protected override void OnRenderToolStripBorder(Forms.ToolStripRenderEventArgs e)
        {
            using (Pen p = new Pen(_border))
            {
                Rectangle r = new Rectangle(0, 0, e.AffectedBounds.Width - 1, e.AffectedBounds.Height - 1);
                e.Graphics.DrawRectangle(p, r);
            }
        }

        protected override void OnRenderImageMargin(Forms.ToolStripRenderEventArgs e)
        {
            // No legacy white/gray left gutter
            using (SolidBrush b = new SolidBrush(_bg))
            {
                e.Graphics.FillRectangle(b, e.AffectedBounds);
            }
        }

        protected override void OnRenderMenuItemBackground(Forms.ToolStripItemRenderEventArgs e)
        {
            if (e.Item.Selected && e.Item.Enabled)
            {
                e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
                Rectangle rect = new Rectangle(4, 1, e.Item.Bounds.Width - 8, e.Item.Bounds.Height - 2);
                using (SolidBrush b = new SolidBrush(_hoverBg))
                {
                    FillRoundedRect(e.Graphics, b, rect, 5);
                }
            }
        }

        protected override void OnRenderItemText(Forms.ToolStripItemTextRenderEventArgs e)
        {
            e.TextColor = _text;
            base.OnRenderItemText(e);
        }

        protected override void OnRenderSeparator(Forms.ToolStripSeparatorRenderEventArgs e)
        {
            int y = e.Item.ContentRectangle.Height / 2;
            using (Pen p = new Pen(_sep))
            {
                e.Graphics.DrawLine(p, 10, y, e.Item.Width - 10, y);
            }
        }

        private static void FillRoundedRect(Graphics g, Brush brush, Rectangle r, int radius)
        {
            int d = radius * 2;
            using (GraphicsPath path = new GraphicsPath())
            {
                path.AddArc(r.X, r.Y, d, d, 180, 90);
                path.AddArc(r.Right - d, r.Y, d, d, 270, 90);
                path.AddArc(r.Right - d, r.Bottom - d, d, d, 0, 90);
                path.AddArc(r.X, r.Bottom - d, d, d, 90, 90);
                path.CloseFigure();
                g.FillPath(brush, path);
            }
        }
    }
}

