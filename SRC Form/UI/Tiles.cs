using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

namespace SRC_Form.UI
{
    /// <summary>
    /// Big navy welcome area across the top of a dashboard, with rounded bottom corners
    /// (the "Option B" app-style look). Holds the date, greeting, a line of text and an optional round button.
    /// </summary>
    public class WelcomeHeader : Panel
    {
        private readonly Label _date;
        private readonly Label _greeting;
        private readonly WrapLabel _text;
        private Control _action;

        public WelcomeHeader(string eyebrow, string greeting, string text)
        {
            DoubleBuffered = true;
            ResizeRedraw = true;
            BackColor = Theme.Navy;
            Padding = Theme.P(44, 30, 44, 36);

            _date = Theme.Label(eyebrow, Theme.SemiBold(10f), Theme.Gold);
            _greeting = Theme.Label(greeting, Theme.SemiBold(26f), Color.White);
            _text = new WrapLabel(text, Theme.Font(11.5f), Theme.NavyText);
            Controls.Add(_date);
            Controls.Add(_greeting);
            Controls.Add(_text);
            Height = Theme.S(220);
        }

        /// <summary>The big round button on the right (e.g. SOS).</summary>
        public void SetAction(Control action)
        {
            _action = action;
            Controls.Add(action);
            Arrange();
        }

        protected override void OnSizeChanged(EventArgs e)
        {
            base.OnSizeChanged(e);
            Arrange();
        }

        private void Arrange()
        {
            if (_text == null) return;
            int left = Padding.Left;
            int right = Width - Padding.Right;
            if (_action != null)
            {
                _action.Location = new Point(right - _action.Width, Padding.Top);
                right = _action.Left - Theme.S(32);
            }
            int width = Math.Max(Theme.S(200), right - left);
            _date.SetBounds(left, Padding.Top, width, _date.Height);
            _greeting.SetBounds(left, _date.Bottom + Theme.S(4), width, _greeting.Height);
            _text.SetBounds(left, _greeting.Bottom + Theme.S(6), Math.Min(width, Theme.S(620)), _text.Height);
            _text.FitHeight();

            int contentBottom = _text.Bottom;
            if (_action != null) contentBottom = Math.Max(contentBottom, _action.Bottom);
            int height = contentBottom + Padding.Bottom;
            if (Height != height) Height = height;
        }

        protected override void OnPaintBackground(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.Clear(Card.OutsideColour(this));
            g.SmoothingMode = SmoothingMode.AntiAlias;
            int r = Theme.S(36);
            using (GraphicsPath path = new GraphicsPath())
            {
                // Square top corners, rounded bottom corners.
                path.AddLine(0, 0, Width, 0);
                path.AddLine(Width, 0, Width, Height - r);
                path.AddArc(Width - r * 2, Height - r * 2, r * 2, r * 2, 0, 90);
                path.AddLine(Width - r, Height, r, Height);
                path.AddArc(0, Height - r * 2, r * 2, r * 2, 90, 90);
                path.CloseFigure();
                using (SolidBrush brush = new SolidBrush(BackColor))
                {
                    g.FillPath(brush, path);
                }
            }
        }
    }

    /// <summary>A big round button with a soft halo, e.g. the red SOS button.</summary>
    public class RoundAction : Control
    {
        private static readonly Font BigFont = Theme.SemiBold(24f);
        private static readonly Font SmallFont = Theme.SemiBold(9f);
        private readonly string _caption;
        private readonly Color _fill;
        private readonly Color _textColour;
        private bool _hover;

        public RoundAction(string text, string caption, Color fill, Color textColour)
        {
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer |
                     ControlStyles.UserPaint | ControlStyles.Selectable, true);
            Text = text;
            _caption = caption;
            _fill = fill;
            _textColour = textColour;
            BackColor = Theme.Navy;
            Size = Theme.S(178, 178);
            Cursor = Cursors.Hand;
            TabStop = true;
            AccessibleRole = AccessibleRole.PushButton;
            AccessibleName = text + " - " + caption;
        }

        protected override void OnMouseEnter(EventArgs e)
        {
            base.OnMouseEnter(e);
            _hover = true;
            Invalidate();
        }

        protected override void OnMouseLeave(EventArgs e)
        {
            base.OnMouseLeave(e);
            _hover = false;
            Invalidate();
        }

        protected override void OnKeyDown(KeyEventArgs e)
        {
            base.OnKeyDown(e);
            if (e.KeyCode == Keys.Enter || e.KeyCode == Keys.Space) OnClick(EventArgs.Empty);
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.Clear(BackColor);
            g.SmoothingMode = SmoothingMode.AntiAlias;
            int halo = Theme.S(14);
            using (SolidBrush ring = new SolidBrush(Color.FromArgb(_hover ? 90 : 60, _fill)))
            {
                g.FillEllipse(ring, 0, 0, Width - 1, Height - 1);
            }
            Rectangle circle = new Rectangle(halo, halo, Width - halo * 2 - 1, Height - halo * 2 - 1);
            using (SolidBrush brush = new SolidBrush(_fill))
            {
                g.FillEllipse(brush, circle);
            }
            if (Focused && ShowFocusCues)
            {
                using (Pen pen = new Pen(Color.White, Theme.S(2)) { DashStyle = DashStyle.Dot })
                {
                    g.DrawEllipse(pen, circle);
                }
            }
            int big = Theme.LineHeight(BigFont);
            int small = Theme.LineHeight(SmallFont);
            int top = circle.Top + (circle.Height - big - small) / 2;
            TextRenderer.DrawText(g, Text, BigFont, new Rectangle(circle.Left, top, circle.Width, big), _textColour,
                TextFormatFlags.HorizontalCenter | TextFormatFlags.Top | TextFormatFlags.NoPrefix | TextFormatFlags.NoPadding);
            TextRenderer.DrawText(g, _caption, SmallFont, new Rectangle(circle.Left + Theme.S(8), top + big, circle.Width - Theme.S(16), small + Theme.S(2)),
                _textColour, TextFormatFlags.HorizontalCenter | TextFormatFlags.Top | TextFormatFlags.NoPrefix | TextFormatFlags.EndEllipsis);
        }
    }

    /// <summary>
    /// A large rounded tile: a coloured icon square, a bold title and a short live line
    /// (e.g. "2 new from the SRC"). The whole tile is one button.
    /// </summary>
    public class ActionTile : Control
    {
        private static readonly Font TitleFont = Theme.SemiBold(13f);
        private static readonly Font SubFont = Theme.Font(9.5f);
        private readonly string _glyph;
        private readonly Color _iconBack;
        private readonly Color _iconColour;
        private bool _hover;

        public string Subtitle { get; set; }

        /// <summary>When true the subtitle is shown in red (e.g. "3 overdue").</summary>
        public bool Alert { get; set; }

        public ActionTile(string glyph, string title, string subtitle, Color iconBack, Color iconColour)
        {
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer |
                     ControlStyles.UserPaint | ControlStyles.ResizeRedraw | ControlStyles.Selectable, true);
            _glyph = glyph;
            Text = title;
            Subtitle = subtitle;
            _iconBack = iconBack;
            _iconColour = iconColour;
            BackColor = Theme.Background;
            Cursor = Cursors.Hand;
            TabStop = true;
            Margin = Padding.Empty;
            AccessibleRole = AccessibleRole.PushButton;
            AccessibleName = title + ", " + subtitle;
            Height = PreferredTileHeight;
        }

        public static int PreferredTileHeight
        {
            get { return Math.Max(Theme.S(104), Theme.LineHeight(TitleFont) + Theme.LineHeight(SubFont) + Theme.S(52)); }
        }

        protected override void OnMouseEnter(EventArgs e)
        {
            base.OnMouseEnter(e);
            _hover = true;
            Invalidate();
        }

        protected override void OnMouseLeave(EventArgs e)
        {
            base.OnMouseLeave(e);
            _hover = false;
            Invalidate();
        }

        protected override void OnGotFocus(EventArgs e)
        {
            base.OnGotFocus(e);
            Invalidate();
        }

        protected override void OnLostFocus(EventArgs e)
        {
            base.OnLostFocus(e);
            Invalidate();
        }

        protected override void OnKeyDown(KeyEventArgs e)
        {
            base.OnKeyDown(e);
            if (e.KeyCode == Keys.Enter || e.KeyCode == Keys.Space) OnClick(EventArgs.Empty);
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.Clear(Card.OutsideColour(this));
            g.SmoothingMode = SmoothingMode.AntiAlias;

            int radius = Theme.S(24);
            Rectangle tile = new Rectangle(0, 0, Width - 1, Height - Theme.S(4));

            // Soft shadow under the tile.
            using (GraphicsPath shadow = Drawing.RoundedRect(new Rectangle(0, Theme.S(3), Width - 1, Height - Theme.S(4)), radius))
            using (SolidBrush brush = new SolidBrush(Color.FromArgb(_hover ? 40 : 22, Theme.Navy)))
            {
                g.FillPath(brush, shadow);
            }
            using (GraphicsPath path = Drawing.RoundedRect(tile, radius))
            {
                using (SolidBrush brush = new SolidBrush(Theme.Surface))
                {
                    g.FillPath(brush, path);
                }
                Color border = _hover || (Focused && ShowFocusCues) ? Theme.Gold : Color.FromArgb(232, 235, 241);
                using (Pen pen = new Pen(border, _hover ? Theme.S(2) : 1))
                {
                    g.DrawPath(pen, path);
                }
            }

            int iconSize = Theme.S(58);
            Rectangle icon = new Rectangle(Theme.S(22), (tile.Height - iconSize) / 2, iconSize, iconSize);
            using (GraphicsPath path = Drawing.RoundedRect(icon, Theme.S(18)))
            using (SolidBrush brush = new SolidBrush(_iconBack))
            {
                g.FillPath(brush, path);
            }
            g.SmoothingMode = SmoothingMode.Default;
            using (Font iconFont = Theme.IconFont(17f))
            {
                TextRenderer.DrawText(g, _glyph, iconFont, icon, _iconColour,
                    TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding);
            }

            int x = icon.Right + Theme.S(18);
            int width = tile.Width - x - Theme.S(14);
            int titleHeight = Theme.LineHeight(TitleFont);
            int subHeight = Theme.LineHeight(SubFont);
            int top = (tile.Height - titleHeight - subHeight - Theme.S(4)) / 2;
            TextRenderer.DrawText(g, Text, TitleFont, new Rectangle(x, top, width, titleHeight), Theme.Navy,
                TextFormatFlags.Left | TextFormatFlags.Top | TextFormatFlags.NoPrefix | TextFormatFlags.EndEllipsis);
            TextRenderer.DrawText(g, Subtitle, SubFont, new Rectangle(x, top + titleHeight + Theme.S(4), width, subHeight + Theme.S(2)),
                Alert ? Theme.Danger : Theme.Muted,
                TextFormatFlags.Left | TextFormatFlags.Top | TextFormatFlags.NoPrefix | TextFormatFlags.EndEllipsis);
        }
    }

    /// <summary>Lays tiles out in a grid with even gaps (three per row on wide windows, two on narrow ones).</summary>
    public class TileGrid : Panel
    {
        private bool _arranging;

        public TileGrid()
        {
            BackColor = Theme.Background;
            Margin = Theme.P(0, 0, 0, 24);
        }

        public void AddTile(ActionTile tile)
        {
            Controls.Add(tile);
            Arrange();
        }

        protected override void OnSizeChanged(EventArgs e)
        {
            base.OnSizeChanged(e);
            Arrange();
        }

        private void Arrange()
        {
            if (_arranging || Width <= 0 || Controls.Count == 0) return;
            _arranging = true;
            try
            {
                int gap = Theme.S(20);
                int columns = Width < Theme.S(760) ? 2 : 3;
                int tileWidth = (Width - gap * (columns - 1)) / columns;
                int tileHeight = ActionTile.PreferredTileHeight;
                for (int i = 0; i < Controls.Count; i++)
                {
                    int row = i / columns;
                    int col = i % columns;
                    Controls[i].SetBounds(col * (tileWidth + gap), row * (tileHeight + gap), tileWidth, tileHeight);
                }
                int rows = (Controls.Count + columns - 1) / columns;
                int height = rows * tileHeight + (rows - 1) * gap;
                if (Height != height) Height = height;
            }
            finally
            {
                _arranging = false;
            }
        }
    }
}
