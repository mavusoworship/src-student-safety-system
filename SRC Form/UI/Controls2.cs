using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Runtime.InteropServices;
using System.Windows.Forms;

namespace SRC_Form.UI
{
    /// <summary>A label whose height grows to fit its (word-wrapped) text whenever its width changes.</summary>
    public class WrapLabel : Label
    {
        private bool _sizing;

        public WrapLabel(string text, Font font, Color colour)
        {
            Text = text;
            Font = font;
            ForeColor = colour;
            BackColor = Color.Transparent;
            AutoSize = false;
            UseMnemonic = false;
            Margin = Theme.P(0, 0, 0, 10);
            Height = Theme.S(22);
        }

        protected override void OnSizeChanged(EventArgs e)
        {
            base.OnSizeChanged(e);
            FitHeight();
        }

        protected override void OnTextChanged(EventArgs e)
        {
            base.OnTextChanged(e);
            FitHeight();
        }

        public void FitHeight()
        {
            if (_sizing || Width <= 0) return;
            _sizing = true;
            try
            {
                int height = MeasureHeight(Text, Font, Width - Padding.Horizontal) + Padding.Vertical;
                if (Height != height) Height = height;
            }
            finally
            {
                _sizing = false;
            }
        }

        public static int MeasureHeight(string text, Font font, int width)
        {
            if (string.IsNullOrEmpty(text) || width <= 0) return Theme.S(4);
            Size size = TextRenderer.MeasureText(text, font, new Size(width, int.MaxValue),
                TextFormatFlags.WordBreak | TextFormatFlags.NoPrefix | TextFormatFlags.TextBoxControl);
            return size.Height + Theme.S(2);
        }
    }

    /// <summary>A thin horizontal line between sections.</summary>
    public class Divider : Control
    {
        public Divider()
        {
            Height = Theme.S(1);
            BackColor = Theme.Border;
            Margin = Theme.P(0, 6, 0, 16);
        }
    }

    /// <summary>
    /// A large clickable option with a title and description (like a radio button, but easier to read and click).
    /// Used for "Identified / Anonymous" on the report form.
    /// </summary>
    public class ChoiceCard : Control
    {
        private static readonly Font TitleFont = Theme.SemiBold(10.5f);
        private static readonly Font DescriptionFont = Theme.Font(9.5f);
        private bool _checked;
        private bool _hover;
        private bool _sizing;

        public string Description { get; set; }
        public event EventHandler CheckedChanged;

        /// <summary>True: behaves like a tick box (click again to untick) and draws a square instead of a circle.</summary>
        public bool IsCheckbox { get; set; }

        public bool Checked
        {
            get { return _checked; }
            set
            {
                if (_checked == value) return;
                _checked = value;
                Invalidate();
                EventHandler handler = CheckedChanged;
                if (handler != null) handler(this, EventArgs.Empty);
            }
        }

        public ChoiceCard(string title, string description)
        {
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer |
                     ControlStyles.UserPaint | ControlStyles.ResizeRedraw | ControlStyles.Selectable, true);
            Text = title;
            Description = description;
            BackColor = Theme.Surface;
            Height = Theme.S(84);
            Cursor = Cursors.Hand;
            TabStop = true;
            AccessibleRole = AccessibleRole.RadioButton;
        }

        /// <summary>Grows the card so the whole description is visible at the current width.</summary>
        protected override void OnSizeChanged(EventArgs e)
        {
            base.OnSizeChanged(e);
            if (_sizing || Width <= 0) return;
            _sizing = true;
            try
            {
                int top = Theme.S(14) + Theme.LineHeight(TitleFont) + Theme.S(4);
                int height = top + WrapLabel.MeasureHeight(Description, DescriptionFont, Width - Theme.S(58)) + Theme.S(14);
                if (Height != height) Height = height;
            }
            finally
            {
                _sizing = false;
            }
        }

        protected override void OnClick(EventArgs e)
        {
            Focus();
            Checked = IsCheckbox ? !Checked : true;
            base.OnClick(e);
        }

        protected override void OnKeyDown(KeyEventArgs e)
        {
            base.OnKeyDown(e);
            if (e.KeyCode == Keys.Space) Checked = IsCheckbox ? !Checked : true;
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

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.Clear(_checked ? Theme.GoldSoft : (_hover ? Theme.SurfaceAlt : Theme.Surface));

            Color border = _checked || Focused ? Theme.Gold : Theme.Border;
            int thickness = _checked ? Theme.S(2) : 1;
            using (Pen pen = new Pen(border, thickness) { Alignment = PenAlignment.Inset })
            {
                g.DrawRectangle(pen, 0, 0, Width - 1, Height - 1);
            }

            // Radio circle, or a tick box
            g.SmoothingMode = SmoothingMode.AntiAlias;
            int d = Theme.S(18);
            Rectangle circle = new Rectangle(Theme.S(16), Theme.S(14) + (Theme.LineHeight(TitleFont) - d) / 2, d, d);
            if (IsCheckbox)
            {
                using (GraphicsPath box = Drawing.RoundedRect(circle, Theme.S(4)))
                {
                    if (_checked)
                    {
                        using (SolidBrush brush = new SolidBrush(Theme.Navy))
                        {
                            g.FillPath(brush, box);
                        }
                    }
                    else
                    {
                        using (Pen pen = new Pen(Theme.Muted, Theme.S(2)))
                        {
                            g.DrawPath(pen, box);
                        }
                    }
                }
                if (_checked)
                {
                    using (Font tick = Theme.IconFont(8.5f))
                    {
                        TextRenderer.DrawText(g, Theme.Icons.Check, tick, circle, Color.White,
                            TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding);
                    }
                }
            }
            else
            {
                using (Pen pen = new Pen(_checked ? Theme.Navy : Theme.Muted, Theme.S(2)))
                {
                    g.DrawEllipse(pen, circle);
                }
                if (_checked)
                {
                    Rectangle dot = Rectangle.Inflate(circle, -Theme.S(5), -Theme.S(5));
                    using (SolidBrush brush = new SolidBrush(Theme.Navy))
                    {
                        g.FillEllipse(brush, dot);
                    }
                }
            }
            g.SmoothingMode = SmoothingMode.Default;

            int x = Theme.S(46);
            int titleHeight = Theme.LineHeight(TitleFont);
            TextRenderer.DrawText(g, Text, TitleFont, new Rectangle(x, Theme.S(14), Width - x - Theme.S(12), titleHeight),
                Theme.Text, TextFormatFlags.Left | TextFormatFlags.Top | TextFormatFlags.NoPrefix | TextFormatFlags.EndEllipsis);
            int descTop = Theme.S(14) + titleHeight + Theme.S(4);
            TextRenderer.DrawText(g, Description, DescriptionFont,
                new Rectangle(x, descTop, Width - x - Theme.S(12), Height - descTop),
                Theme.Muted, TextFormatFlags.Left | TextFormatFlags.WordBreak | TextFormatFlags.NoPrefix | TextFormatFlags.TextBoxControl);
        }
    }

    /// <summary>
    /// An icon in a soft circle next to a bold title and a short explanation (e.g. the POPIA "what we collect" points).
    /// Grows in height to fit the explanation.
    /// </summary>
    public class InfoPoint : Control
    {
        private static readonly Font TitleFont = Theme.SemiBold(10.5f);
        private static readonly Font BodyFont = Theme.Font(9.5f);
        private readonly string _glyph;
        private readonly string _body;
        private readonly Color _accent;
        private readonly Color _soft;
        private bool _sizing;

        public InfoPoint(string glyph, string title, string body, Color accent, Color soft)
        {
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer |
                     ControlStyles.UserPaint | ControlStyles.ResizeRedraw, true);
            _glyph = glyph;
            Text = title;
            _body = body;
            _accent = accent;
            _soft = soft;
            BackColor = Theme.Surface;
            Margin = Theme.P(0, 0, 0, 14);
            Height = Theme.S(56);
        }

        private int TextLeft
        {
            get { return Theme.S(56); }
        }

        protected override void OnSizeChanged(EventArgs e)
        {
            base.OnSizeChanged(e);
            if (_sizing || Width <= 0) return;
            _sizing = true;
            try
            {
                int height = Theme.LineHeight(TitleFont) + Theme.S(2) +
                             WrapLabel.MeasureHeight(_body, BodyFont, Width - TextLeft) + Theme.S(4);
                height = Math.Max(height, Theme.S(42));
                if (Height != height) Height = height;
            }
            finally
            {
                _sizing = false;
            }
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.Clear(BackColor);
            g.SmoothingMode = SmoothingMode.AntiAlias;
            Rectangle circle = new Rectangle(0, 0, Theme.S(40), Theme.S(40));
            using (SolidBrush brush = new SolidBrush(_soft))
            {
                g.FillEllipse(brush, circle);
            }
            g.SmoothingMode = SmoothingMode.Default;
            using (Font icon = Theme.IconFont(13f))
            {
                TextRenderer.DrawText(g, _glyph, icon, circle, _accent,
                    TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding);
            }

            int titleHeight = Theme.LineHeight(TitleFont);
            TextRenderer.DrawText(g, Text, TitleFont, new Rectangle(TextLeft, 0, Width - TextLeft, titleHeight),
                Theme.Text, TextFormatFlags.Left | TextFormatFlags.Top | TextFormatFlags.NoPrefix | TextFormatFlags.EndEllipsis);
            TextRenderer.DrawText(g, _body, BodyFont,
                new Rectangle(TextLeft, titleHeight + Theme.S(2), Width - TextLeft, Height - titleHeight),
                Theme.Muted, TextFormatFlags.Left | TextFormatFlags.WordBreak | TextFormatFlags.NoPrefix | TextFormatFlags.TextBoxControl);
        }
    }

    /// <summary>A row in a short list on the dashboard: title, subtitle and an optional pill. Clickable.</summary>
    public class ListRow : Control
    {
        private static readonly Font TitleFont = Theme.SemiBold(10f);
        private static readonly Font PillFont = Theme.SemiBold(8.5f);
        private bool _hover;
        private bool _selected;

        /// <summary>Highlights the row (e.g. the open conversation).</summary>
        public bool Selected
        {
            get { return _selected; }
            set { _selected = value; Invalidate(); }
        }
        private readonly string _subtitle;
        private readonly string _pillText;
        private readonly Color _pillFore;
        private readonly Color _pillBack;

        public ListRow(string title, string subtitle, string pillText, Color pillFore, Color pillBack)
        {
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer |
                     ControlStyles.UserPaint | ControlStyles.ResizeRedraw, true);
            Text = title;
            _subtitle = subtitle;
            _pillText = pillText;
            _pillFore = pillFore;
            _pillBack = pillBack;
            Height = Theme.LineHeight(TitleFont) + Theme.LineHeight(Theme.SmallFont) + Theme.S(24);
            Margin = Padding.Empty;
            BackColor = Theme.Surface;
            Cursor = Cursors.Hand;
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

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.Clear(_selected ? Theme.GoldSoft : (_hover ? Theme.SurfaceAlt : Theme.Surface));
            if (_selected)
            {
                using (SolidBrush gold = new SolidBrush(Theme.Gold))
                {
                    g.FillRectangle(gold, 0, 0, Theme.S(3), Height);
                }
            }

            int pillWidth = 0;
            if (!string.IsNullOrEmpty(_pillText))
            {
                Size text = TextRenderer.MeasureText(_pillText, PillFont);
                pillWidth = text.Width + Theme.S(16);
                int pillHeight = Math.Max(Theme.S(24), text.Height + Theme.S(6));
                Rectangle pill = new Rectangle(Width - pillWidth - Theme.S(8), (Height - pillHeight) / 2, pillWidth, pillHeight);
                Drawing.FillPill(g, pill, _pillBack);
                TextRenderer.DrawText(g, _pillText, PillFont, pill, _pillFore,
                    TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPrefix);
            }

            int textWidth = Width - pillWidth - Theme.S(28);
            int titleHeight = Theme.LineHeight(TitleFont);
            int subHeight = Theme.LineHeight(Theme.SmallFont);
            int top = (Height - titleHeight - subHeight - Theme.S(2)) / 2;
            TextRenderer.DrawText(g, Text, TitleFont, new Rectangle(Theme.S(8), top, textWidth, titleHeight),
                Theme.Text, TextFormatFlags.Left | TextFormatFlags.Top | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix);
            TextRenderer.DrawText(g, _subtitle, Theme.SmallFont, new Rectangle(Theme.S(8), top + titleHeight + Theme.S(2), textWidth, subHeight),
                Theme.Muted, TextFormatFlags.Left | TextFormatFlags.Top | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix);

            using (Pen pen = new Pen(Theme.Border))
            {
                g.DrawLine(pen, 0, Height - 1, Width, Height - 1);
            }
        }
    }

    /// <summary>Grey hint text inside an empty single-line text box ("Search...").</summary>
    public static class CueBanner
    {
        private const int EM_SETCUEBANNER = 0x1501;

        [DllImport("user32.dll", CharSet = CharSet.Unicode)]
        private static extern IntPtr SendMessage(IntPtr hWnd, int msg, IntPtr wParam, string lParam);

        public static void Set(TextBox box, string hint)
        {
            if (box.IsHandleCreated)
            {
                SendMessage(box.Handle, EM_SETCUEBANNER, IntPtr.Zero, hint);
            }
            else
            {
                box.HandleCreated += delegate { SendMessage(box.Handle, EM_SETCUEBANNER, IntPtr.Zero, hint); };
            }
        }
    }

    /// <summary>Layout helpers used by the pages.</summary>
    public static class UiLayout
    {
        /// <summary>Sets a card's height to fit the (fixed-height) controls stacked inside it.</summary>
        public static void FitCard(Card card, VStack inner)
        {
            int height = card.Padding.Vertical + inner.Padding.Vertical;
            foreach (Control child in inner.Controls)
            {
                if (child.Visible) height += child.Height + child.Margin.Vertical;
            }
            card.Height = height + Theme.S(12);
        }

        /// <summary>A card containing a vertical stack; add controls to the returned stack.</summary>
        public static Card StackCard(out VStack inner)
        {
            Card card = new Card();
            inner = new VStack { Dock = DockStyle.Fill, AutoScroll = false, BackColor = Theme.Surface };
            card.Controls.Add(inner);
            return card;
        }

        /// <summary>Two equal columns, e.g. two cards side by side.</summary>
        public static TableLayoutPanel Columns(float leftPercent, Control left, Control right)
        {
            TableLayoutPanel table = new TableLayoutPanel
            {
                ColumnCount = 2,
                RowCount = 1,
                BackColor = Color.Transparent,
                Margin = Padding.Empty,
                Padding = Padding.Empty
            };
            table.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, leftPercent));
            table.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100f - leftPercent));
            table.RowStyles.Add(new RowStyle(SizeType.Percent, 100f));
            left.Dock = DockStyle.Fill;
            right.Dock = DockStyle.Fill;
            left.Margin = Theme.P(0, 0, 8, 0);
            right.Margin = Theme.P(8, 0, 0, 0);
            table.Controls.Add(left, 0, 0);
            table.Controls.Add(right, 1, 0);
            return table;
        }

        /// <summary>"Label: value" line used in detail panels.</summary>
        public static Control Meta(string label, string value)
        {
            Panel row = new Panel { Height = Theme.LineHeight(Theme.SemiBold(9.5f)) + Theme.S(12), Margin = Padding.Empty, BackColor = Color.Transparent };
            Label name = Theme.Label(label, Theme.Font(9.5f), Theme.Muted);
            name.Dock = DockStyle.Left;
            name.Width = Theme.S(130);
            Label text = Theme.Label(value, Theme.SemiBold(9.5f), Theme.Text);
            text.Dock = DockStyle.Fill;
            row.Controls.Add(text);
            row.Controls.Add(name);
            return row;
        }

        /// <summary>Small upper-case heading inside a card ("HISTORY").</summary>
        public static Label Section(string text)
        {
            Label label = Theme.Label(text.ToUpperInvariant(), Theme.SemiBold(8.5f), Theme.Muted);
            label.Height = Theme.S(26);
            label.Margin = Theme.P(0, 4, 0, 4);
            return label;
        }

        /// <summary>Centered grey message for empty lists.</summary>
        public static Label Empty(string text)
        {
            Label label = Theme.Label(text, Theme.Font(10f), Theme.Muted);
            label.TextAlign = ContentAlignment.MiddleCenter;
            label.AutoEllipsis = false;
            label.Height = Theme.S(80);
            return label;
        }
    }
}
