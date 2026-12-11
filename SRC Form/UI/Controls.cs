using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

namespace SRC_Form.UI
{
    /// <summary>White panel with a thin border: the basic building block of every page.</summary>
    public class Card : Panel
    {
        public Color BorderColour { get; set; }

        /// <summary>Optional coloured strip on the left edge (used for highlights).</summary>
        public Color AccentColour { get; set; }

        /// <summary>Corner radius in pixels (already scaled). 0 = square corners.</summary>
        public int Radius { get; set; }

        public Card()
        {
            DoubleBuffered = true;
            ResizeRedraw = true;
            BackColor = Theme.Surface;
            BorderColour = Theme.Border;
            AccentColour = Color.Empty;
            Radius = Theme.S(18);
            Padding = Theme.P(24);
            Margin = Theme.P(0, 0, 0, 20);
        }

        /// <summary>The colour behind the card (the first parent that isn't transparent), used for the corners.</summary>
        internal static Color OutsideColour(Control control)
        {
            for (Control parent = control.Parent; parent != null; parent = parent.Parent)
            {
                if (parent.BackColor.A == 255) return parent.BackColor;
            }
            return Theme.Background;
        }

        protected override void OnPaintBackground(PaintEventArgs e)
        {
            if (Radius <= 0)
            {
                base.OnPaintBackground(e);
                return;
            }
            Graphics g = e.Graphics;
            g.Clear(OutsideColour(this));
            g.SmoothingMode = SmoothingMode.AntiAlias;
            using (GraphicsPath path = Drawing.RoundedRect(new Rectangle(0, 0, Width - 1, Height - 1), Radius))
            using (SolidBrush brush = new SolidBrush(BackColor))
            {
                g.FillPath(brush, path);
            }
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            base.OnPaint(e);
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            using (GraphicsPath path = Drawing.RoundedRect(new Rectangle(0, 0, Width - 1, Height - 1), Math.Max(0, Radius)))
            {
                if (AccentColour != Color.Empty)
                {
                    Region old = g.Clip;
                    g.SetClip(path);
                    using (SolidBrush brush = new SolidBrush(AccentColour))
                    {
                        g.FillRectangle(brush, 0, 0, Theme.S(5), Height);
                    }
                    g.Clip = old;
                }
                using (Pen pen = new Pen(BorderColour))
                {
                    g.DrawPath(pen, path);
                }
            }
        }

        protected override void OnResize(EventArgs eventargs)
        {
            base.OnResize(eventargs);
            Invalidate();
        }
    }

    /// <summary>
    /// A vertical stack: children are placed top to bottom and stretched to the panel's width
    /// (up to MaxChildWidth). Child heights stay as set. Scrolls when the content is taller than the panel.
    /// </summary>
    public class VStack : FlowLayoutPanel
    {
        private bool _stretching;

        /// <summary>0 means no limit.</summary>
        public int MaxChildWidth { get; set; }

        public VStack()
        {
            FlowDirection = FlowDirection.TopDown;
            WrapContents = false;
            BackColor = Color.Transparent;
            DoubleBuffered = true;
            Margin = Padding.Empty;

            // Vertical scrolling only: switch off the horizontal scrollbar before turning scrolling on.
            AutoScroll = false;
            HorizontalScroll.Maximum = 0;
            HorizontalScroll.Visible = false;
            HorizontalScroll.Enabled = false;
            AutoScroll = true;
        }

        protected override void OnControlAdded(ControlEventArgs e)
        {
            base.OnControlAdded(e);
            StretchChildren();
        }

        protected override void OnClientSizeChanged(EventArgs e)
        {
            base.OnClientSizeChanged(e);
            StretchChildren();
        }

        public void StretchChildren()
        {
            if (_stretching) return;
            _stretching = true;
            try
            {
                int available = ClientSize.Width - Padding.Horizontal;
                if (VerticalScroll.Visible) available -= Theme.S(4); // keep clear of the scrollbar edge
                SuspendLayout();
                foreach (Control child in Controls)
                {
                    if ("nostretch".Equals(child.Tag)) continue;
                    int width = available - child.Margin.Horizontal;
                    if (MaxChildWidth > 0) width = Math.Min(width, MaxChildWidth);
                    if (width > 0 && child.Width != width) child.Width = width;
                }
                ResumeLayout(true);
            }
            finally
            {
                _stretching = false;
            }
        }
    }

    /// <summary>Horizontal row of controls (buttons, chips) that keep their own size.</summary>
    public class HStack : FlowLayoutPanel
    {
        public HStack()
        {
            FlowDirection = FlowDirection.LeftToRight;
            WrapContents = false;
            BackColor = Color.Transparent;
            Margin = Padding.Empty;
            Padding = Padding.Empty;
        }
    }

    /// <summary>A row of buttons that wraps onto a second line when there isn't room, growing in height.</summary>
    public class WrapRow : FlowLayoutPanel
    {
        private bool _sizing;

        public WrapRow()
        {
            FlowDirection = FlowDirection.LeftToRight;
            WrapContents = true;
            BackColor = Color.Transparent;
            Margin = Padding.Empty;
            Padding = Padding.Empty;
            Height = Theme.S(52);
        }

        protected override void OnSizeChanged(EventArgs e)
        {
            base.OnSizeChanged(e);
            Fit();
        }

        protected override void OnControlAdded(ControlEventArgs e)
        {
            base.OnControlAdded(e);
            Fit();
        }

        private void Fit()
        {
            if (_sizing || Width <= 0) return;
            _sizing = true;
            try
            {
                int height = GetPreferredSize(new Size(Width, 0)).Height;
                if (height > 0 && Height != height) Height = height;
            }
            finally
            {
                _sizing = false;
            }
        }
    }

    /// <summary>A text box with padding and a border that turns gold when focused.</summary>
    public class InputBox : Panel
    {
        private readonly TextBox _box;
        private bool _focused;

        public InputBox() : this(false)
        {
        }

        public InputBox(bool multiline)
        {
            DoubleBuffered = true;
            BackColor = Theme.Surface;
            Cursor = Cursors.IBeam;

            _box = new TextBox
            {
                BorderStyle = BorderStyle.None,
                Font = Theme.Font(10.5f),
                ForeColor = Theme.Text,
                BackColor = Theme.Surface,
                Multiline = multiline,
                Dock = DockStyle.Fill
            };
            if (multiline)
            {
                _box.ScrollBars = ScrollBars.Vertical;
                _box.AcceptsReturn = true;
                Padding = Theme.P(12, 10, 6, 10);
                MinimumSize = new Size(0, Theme.S(60));
                Height = Theme.S(120);
            }
            else
            {
                Padding = Theme.P(12, 10, 12, 4);
                Height = Math.Max(Theme.S(42), Theme.LineHeight(Theme.Font(10.5f)) + Theme.S(20));
            }

            _box.GotFocus += delegate { _focused = true; Invalidate(); };
            _box.LostFocus += delegate { _focused = false; Invalidate(); };
            Click += delegate { _box.Focus(); };
            Controls.Add(_box);
        }

        public TextBox Box
        {
            get { return _box; }
        }

        public string Value
        {
            get { return _box.Text; }
            set { _box.Text = value; }
        }

        public bool Password
        {
            get { return _box.UseSystemPasswordChar; }
            set { _box.UseSystemPasswordChar = value; }
        }

        public bool ReadOnly
        {
            get { return _box.ReadOnly; }
            set
            {
                _box.ReadOnly = value;
                Color back = value ? Theme.SurfaceAlt : Theme.Surface;
                _box.BackColor = back;
                BackColor = back;
            }
        }

        public int MaxLength
        {
            get { return _box.MaxLength; }
            set { _box.MaxLength = value; }
        }

        public new void Focus()
        {
            _box.Focus();
        }

        /// <summary>Grey hint shown while a single-line box is empty.</summary>
        public void SetHint(string hint)
        {
            CueBanner.Set(_box, hint);
        }

        protected override void OnPaintBackground(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.Clear(Card.OutsideColour(this));
            g.SmoothingMode = SmoothingMode.AntiAlias;
            using (GraphicsPath path = Drawing.RoundedRect(new Rectangle(0, 0, Width - 1, Height - 1), Theme.S(10)))
            using (SolidBrush brush = new SolidBrush(BackColor))
            {
                g.FillPath(brush, path);
            }
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            base.OnPaint(e);
            Color colour = _focused ? Theme.Gold : Theme.Border;
            int thickness = _focused ? Theme.S(2) : 1;
            e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
            int inset = thickness / 2;
            using (GraphicsPath path = Drawing.RoundedRect(
                new Rectangle(inset, inset, Width - 1 - thickness + 1, Height - 1 - thickness + 1), Theme.S(10)))
            using (Pen pen = new Pen(colour, thickness))
            {
                e.Graphics.DrawPath(pen, path);
            }
        }

        protected override void OnResize(EventArgs eventargs)
        {
            base.OnResize(eventargs);
            Invalidate();
        }
    }

    /// <summary>A label above an input, as one block that can be stacked in a VStack.</summary>
    public class Field : Panel
    {
        public Control Input { get; private set; }
        public Label Caption { get; private set; }

        public Field(string caption, Control input)
        {
            BackColor = Color.Transparent;
            Margin = Theme.P(0, 0, 0, 18);
            Input = input;
            Caption = Theme.FieldLabel(caption);
            Caption.Dock = DockStyle.Top;
            input.Dock = DockStyle.Top;
            input.Margin = Padding.Empty;

            // Dock order: the control added last is placed first (at the top).
            Controls.Add(input);
            Controls.Add(Caption);
            Height = Caption.Height + InputHeight(input);

            // Inputs that grow (e.g. a group of chips wrapping onto more rows) make the field grow too.
            input.SizeChanged += delegate
            {
                int height = Caption.Height + InputHeight(input);
                if (Height != height) Height = height;
            };
        }

        private static int InputHeight(Control input)
        {
            if (input is DateTimePicker)
            {
                return Math.Max(input.Height, input.PreferredSize.Height);
            }
            return input.Height;
        }
    }

    /// <summary>
    /// Styled drop-down list (pick from the list only). Drawn by the app so items get comfortable spacing
    /// and the selected value isn't shown with a bright blue highlight.
    /// </summary>
    public class Dropdown : ComboBox
    {
        public Dropdown()
        {
            DropDownStyle = ComboBoxStyle.DropDownList;
            FlatStyle = FlatStyle.Flat;
            Font = Theme.Font(10.5f);
            BackColor = Theme.Surface;
            ForeColor = Theme.Text;
            DrawMode = DrawMode.OwnerDrawFixed;
            ItemHeight = Math.Max(Theme.S(30), Theme.LineHeight(Font) + Theme.S(10));
            IntegralHeight = false;
            MaxDropDownItems = 10;
            Cursor = Cursors.Hand;
        }

        protected override void OnDrawItem(DrawItemEventArgs e)
        {
            Rectangle bounds = e.Bounds;
            bool isEditPart = (e.State & DrawItemState.ComboBoxEdit) == DrawItemState.ComboBoxEdit;
            bool highlighted = !isEditPart && (e.State & DrawItemState.Selected) == DrawItemState.Selected;

            using (SolidBrush back = new SolidBrush(highlighted ? Theme.GoldSoft : Theme.Surface))
            {
                e.Graphics.FillRectangle(back, bounds);
            }
            if (e.Index < 0) return;

            string text = GetItemText(Items[e.Index]);
            Rectangle textRect = new Rectangle(bounds.X + Theme.S(8), bounds.Y, bounds.Width - Theme.S(10), bounds.Height);
            Color colour = isEditPart && e.Index == 0 && text.EndsWith("...") ? Theme.Muted : Theme.Text;
            TextRenderer.DrawText(e.Graphics, text, Font, textRect, colour,
                TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix);
        }
    }

    /// <summary>Navigation entry in the sidebar: icon + text, highlighted when selected.</summary>
    public class NavItem : Control
    {
        private bool _hover;
        private bool _selected;

        public string Glyph { get; set; }
        public string Key { get; set; }

        /// <summary>Icon-only tile for the slim navigation rail (the label shows as a tooltip).</summary>
        public bool Compact { get; set; }

        /// <summary>Small red dot on the icon (e.g. unread messages).</summary>
        public bool ShowDot { get; set; }

        public bool Selected
        {
            get { return _selected; }
            set { _selected = value; Invalidate(); }
        }

        public NavItem(string key, string glyph, string text)
        {
            Key = key;
            Glyph = glyph;
            Text = text;
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer |
                     ControlStyles.UserPaint | ControlStyles.ResizeRedraw, true);
            Font = Theme.Font(10.5f);
            Height = Math.Max(Theme.S(44), Theme.LineHeight(Font) + Theme.S(22));
            Cursor = Cursors.Hand;
            Margin = Padding.Empty;
            TabStop = true;
            AccessibleRole = AccessibleRole.MenuItem;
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

        protected override void OnSizeChanged(EventArgs e)
        {
            base.OnSizeChanged(e);
            if (Compact && Height != Theme.S(62)) Height = Theme.S(62);
        }

        private void PaintCompact(Graphics g)
        {
            g.Clear(Theme.Navy);
            int size = Theme.S(52);
            Rectangle tile = new Rectangle((Width - size) / 2, (Height - size) / 2, size, size);
            g.SmoothingMode = SmoothingMode.AntiAlias;
            if (_selected || _hover || (Focused && ShowFocusCues))
            {
                using (GraphicsPath path = Drawing.RoundedRect(tile, Theme.S(16)))
                using (SolidBrush brush = new SolidBrush(_selected ? Theme.Gold : Theme.NavyHover))
                {
                    g.FillPath(brush, path);
                }
            }
            using (Font icon = Theme.IconFont(15f))
            {
                TextRenderer.DrawText(g, Glyph, icon, tile, _selected ? Theme.Navy : Theme.NavyText,
                    TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding);
            }
            if (ShowDot)
            {
                using (SolidBrush red = new SolidBrush(Color.FromArgb(229, 72, 77)))
                {
                    g.FillEllipse(red, tile.Right - Theme.S(14), tile.Top + Theme.S(6), Theme.S(10), Theme.S(10));
                }
            }
            g.SmoothingMode = SmoothingMode.Default;
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            if (Compact)
            {
                PaintCompact(g);
                return;
            }
            Color back = _selected ? Theme.NavyActive : (_hover ? Theme.NavyHover : Theme.Navy);
            g.Clear(back);

            // Keyboard focus: a thin outline, only when the user is navigating with the keyboard.
            if (Focused && ShowFocusCues)
            {
                using (Pen pen = new Pen(Theme.NavyText))
                {
                    pen.DashStyle = DashStyle.Dot;
                    g.DrawRectangle(pen, Theme.S(6), Theme.S(4), Width - Theme.S(13), Height - Theme.S(9));
                }
            }

            if (_selected)
            {
                using (SolidBrush gold = new SolidBrush(Theme.Gold))
                {
                    g.FillRectangle(gold, 0, Theme.S(8), Theme.S(4), Height - Theme.S(16));
                }
            }

            Color fore = _selected ? Color.White : Theme.NavyText;
            Rectangle iconRect = new Rectangle(Theme.S(22), 0, Theme.S(24), Height);
            using (Font icon = Theme.IconFont(12f))
            {
                TextRenderer.DrawText(g, Glyph, icon, iconRect, _selected ? Theme.Gold : fore,
                    TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding);
            }

            Rectangle textRect = new Rectangle(Theme.S(58), 0, Width - Theme.S(64), Height);
            using (Font font = _selected ? Theme.SemiBold(10.5f) : Theme.Font(10.5f))
            {
                TextRenderer.DrawText(g, Text, font, textRect, fore,
                    TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix);
            }
        }
    }

    /// <summary>
    /// A button drawn with smooth rounded corners: filled background, a clean rounded border and centred text.
    /// Colours come from the usual Button properties (BackColor, ForeColor, FlatAppearance), set by Theme.StyleButton.
    /// </summary>
    public class RoundButton : Button
    {
        private bool _hover;
        private bool _down;

        public int Radius { get; set; }

        public RoundButton()
        {
            SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer |
                     ControlStyles.ResizeRedraw | ControlStyles.SupportsTransparentBackColor, true);
            Radius = Theme.S(12);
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
            _down = false;
            Invalidate();
        }

        protected override void OnMouseDown(MouseEventArgs mevent)
        {
            base.OnMouseDown(mevent);
            _down = true;
            Invalidate();
        }

        protected override void OnMouseUp(MouseEventArgs mevent)
        {
            base.OnMouseUp(mevent);
            _down = false;
            Invalidate();
        }

        protected override void OnEnabledChanged(EventArgs e)
        {
            base.OnEnabledChanged(e);
            Invalidate();
        }

        private static Color Fade(Color colour)
        {
            // Disabled look: the colour mixed half-way with white.
            return Color.FromArgb(colour.A, (colour.R + 255) / 2, (colour.G + 255) / 2, (colour.B + 255) / 2);
        }

        protected override void OnPaint(PaintEventArgs pevent)
        {
            Graphics g = pevent.Graphics;
            g.Clear(Card.OutsideColour(this));
            g.SmoothingMode = SmoothingMode.AntiAlias;

            Rectangle rect = new Rectangle(0, 0, Width - 1, Height - 1);
            Color fill = BackColor;
            if (Enabled && (_hover || _down) && FlatAppearance.MouseOverBackColor.A > 0) fill = FlatAppearance.MouseOverBackColor;
            if (!Enabled) fill = Fade(fill);

            using (GraphicsPath path = Drawing.RoundedRect(rect, Radius))
            {
                if (fill.A > 0)
                {
                    using (SolidBrush brush = new SolidBrush(fill))
                    {
                        g.FillPath(brush, path);
                    }
                }
                Color border = FlatAppearance.BorderColor;
                if (FlatAppearance.BorderSize > 0 && border.A > 0)
                {
                    using (Pen pen = new Pen(Enabled ? border : Fade(border)))
                    {
                        g.DrawPath(pen, path);
                    }
                }
            }
            if (Focused && ShowFocusCues)
            {
                Rectangle inner = Rectangle.Inflate(rect, -Theme.S(3), -Theme.S(3));
                using (GraphicsPath focus = Drawing.RoundedRect(inner, Math.Max(2, Radius - Theme.S(3))))
                using (Pen pen = new Pen(ForeColor) { DashStyle = DashStyle.Dot })
                {
                    g.DrawPath(pen, focus);
                }
            }
            g.SmoothingMode = SmoothingMode.Default;

            TextFormatFlags flags = TextFormatFlags.VerticalCenter | TextFormatFlags.NoPrefix |
                                    TextFormatFlags.EndEllipsis | TextFormatFlags.SingleLine;
            flags |= TextAlign == ContentAlignment.MiddleLeft ? TextFormatFlags.Left : TextFormatFlags.HorizontalCenter;
            Rectangle textRect = Rectangle.Inflate(rect, -Theme.S(10), 0);
            if (TextAlign == ContentAlignment.MiddleLeft) textRect = new Rectangle(0, 0, Width, Height);
            Color text = Enabled ? ForeColor : Fade(ForeColor);
            TextRenderer.DrawText(g, Text, Font, textRect, text, flags);
        }
    }

    /// <summary>The app's mark at the top of the navigation rail: a shield in a soft rounded square.</summary>
    public class RailBadge : Control
    {
        public RailBadge()
        {
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.UserPaint, true);
            BackColor = Theme.Navy;
            Size = Theme.S(52, 52);
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.Clear(BackColor);
            g.SmoothingMode = SmoothingMode.AntiAlias;
            using (GraphicsPath path = Drawing.RoundedRect(new Rectangle(0, 0, Width - 1, Height - 1), Theme.S(16)))
            using (SolidBrush brush = new SolidBrush(Theme.NavyHover))
            {
                g.FillPath(brush, path);
            }
            using (Font icon = Theme.IconFont(17f))
            {
                TextRenderer.DrawText(g, Theme.Icons.Shield, icon, ClientRectangle, Theme.Gold,
                    TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding);
            }
        }
    }

    /// <summary>A small coloured pill, e.g. a status or category.</summary>
    public class Pill : Control
    {
        public Color PillColour { get; set; }
        public Color PillBack { get; set; }

        public Pill(string text, Color fore, Color back)
        {
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer |
                     ControlStyles.UserPaint | ControlStyles.SupportsTransparentBackColor | ControlStyles.ResizeRedraw, true);
            BackColor = Color.Transparent;
            Font = Theme.SemiBold(8.5f);
            Margin = Padding.Empty;
            Tag = "nostretch";
            SetPill(text, fore, back);
        }

        public void SetPill(string text, Color fore, Color back)
        {
            Text = text;
            PillColour = fore;
            PillBack = back;
            Size size = TextRenderer.MeasureText(text, Font);
            Size = new Size(size.Width + Theme.S(18), Math.Max(Theme.S(24), size.Height + Theme.S(6)));
            Invalidate();
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Drawing.FillPill(e.Graphics, new Rectangle(0, 0, Width - 1, Height - 1), PillBack);
            TextRenderer.DrawText(e.Graphics, Text, Font, ClientRectangle, PillColour,
                TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPrefix);
        }
    }

    /// <summary>Dashboard tile showing a number and what it counts.</summary>
    public class StatCard : Card
    {
        private readonly Label _value;

        public StatCard(string caption, string glyph, Color accent)
        {
            AccentColour = accent;
            Size = Theme.S(220, 116);
            Padding = Theme.P(22, 16, 16, 14);
            Margin = Theme.P(0, 0, 16, 16);
            Tag = "nostretch";

            Label icon = new Label
            {
                Text = glyph,
                Font = Theme.IconFont(16f),
                ForeColor = accent,
                BackColor = Color.Transparent,
                TextAlign = ContentAlignment.MiddleRight,
                Size = Theme.S(40, 40),
                Anchor = AnchorStyles.Top | AnchorStyles.Right,
                Location = new Point(Width - Theme.S(54), Theme.S(14))
            };

            _value = Theme.Label("\u2013", Theme.DisplayFont, Theme.Text);
            _value.Location = new Point(Theme.S(22), Theme.S(14));
            _value.Width = Width - Theme.S(80);

            Label text = Theme.Label(caption, Theme.Font(9.5f), Theme.Muted);
            text.Location = new Point(Theme.S(24), _value.Bottom);
            text.Width = Width - Theme.S(30);
            text.Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right;
            Height = text.Bottom + Theme.S(14);

            Controls.Add(icon);
            Controls.Add(_value);
            Controls.Add(text);
        }

        public void SetValue(int value)
        {
            _value.Text = value.ToString();
        }

        public void SetValue(long value)
        {
            _value.Text = value.ToString();
        }

        /// <summary>Makes the whole card a button: hand cursor, gold border on hover, runs the action on click.</summary>
        public void MakeClickable(Action onClick)
        {
            Hook(this, onClick);
        }

        private void Hook(Control control, Action onClick)
        {
            control.Cursor = Cursors.Hand;
            control.Click += delegate { onClick(); };
            control.MouseEnter += delegate { BorderColour = Theme.Gold; BackColor = Theme.SurfaceAlt; Invalidate(); };
            control.MouseLeave += delegate
            {
                if (!ClientRectangle.Contains(PointToClient(Control.MousePosition)))
                {
                    BorderColour = Theme.Border;
                    BackColor = Theme.Surface;
                    Invalidate();
                }
            };
            foreach (Control child in control.Controls)
            {
                Hook(child, onClick);
            }
        }
    }

    /// <summary>Circle with the user's initials (shown in the sidebar).</summary>
    public class Avatar : Control
    {
        public Avatar(string initials)
        {
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer |
                     ControlStyles.UserPaint | ControlStyles.SupportsTransparentBackColor, true);
            BackColor = Color.Transparent;
            Text = initials;
            Font = Theme.SemiBold(11f);
            Size = Theme.S(40, 40);
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
            using (SolidBrush brush = new SolidBrush(Theme.Gold))
            {
                e.Graphics.FillEllipse(brush, 0, 0, Width - 1, Height - 1);
            }
            TextRenderer.DrawText(e.Graphics, Text, Font, ClientRectangle, Theme.Navy,
                TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPrefix);
        }
    }

    /// <summary>A coloured message bar, e.g. an emergency notice. Grows in height to fit its text.</summary>
    public class Banner : Panel
    {
        private readonly Color _accent;
        private readonly Label _message;
        private bool _sizing;

        public Banner(string glyph, string text, Color accent, Color back, int minHeight)
        {
            _accent = accent;
            DoubleBuffered = true;
            BackColor = back;
            Margin = Theme.P(0, 0, 0, 20);
            Padding = Theme.P(16, 10, 16, 10);
            MinimumSize = new Size(0, Theme.S(minHeight));

            _message = Theme.Label(text, Theme.Font(9.5f), Theme.Text);
            _message.Dock = DockStyle.Fill;
            _message.TextAlign = ContentAlignment.MiddleLeft;
            _message.AutoEllipsis = false;

            Label icon = new Label
            {
                Text = glyph,
                Font = Theme.IconFont(13f),
                ForeColor = accent,
                BackColor = Color.Transparent,
                Dock = DockStyle.Left,
                Width = Theme.S(34),
                TextAlign = ContentAlignment.MiddleLeft
            };

            Controls.Add(_message);
            Controls.Add(icon);
            Height = Theme.S(minHeight);
        }

        protected override void OnPaintBackground(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.Clear(Card.OutsideColour(this));
            g.SmoothingMode = SmoothingMode.AntiAlias;
            using (GraphicsPath path = Drawing.RoundedRect(new Rectangle(0, 0, Width - 1, Height - 1), Theme.S(14)))
            using (SolidBrush brush = new SolidBrush(BackColor))
            {
                g.FillPath(brush, path);
            }
        }

        protected override void OnSizeChanged(EventArgs e)
        {
            base.OnSizeChanged(e);
            if (_sizing || _message == null) return;
            _sizing = true;
            try
            {
                int textWidth = Width - Padding.Horizontal - Theme.S(34);
                int needed = WrapLabel.MeasureHeight(_message.Text, _message.Font, textWidth) + Padding.Vertical;
                int height = Math.Max(MinimumSize.Height, needed);
                if (Height != height) Height = height;
            }
            finally
            {
                _sizing = false;
            }
            Invalidate();
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            base.OnPaint(e);
            // Rounded banners: a coloured icon carries the accent, no side strip.
        }
    }

    /// <summary>Drawing helpers shared by the custom controls.</summary>
    public static class Drawing
    {
        public static GraphicsPath RoundedRect(Rectangle r, int radius)
        {
            int d = Math.Max(1, Math.Min(radius * 2, Math.Min(r.Width, r.Height)));
            GraphicsPath path = new GraphicsPath();
            path.AddArc(r.X, r.Y, d, d, 180, 90);
            path.AddArc(r.Right - d, r.Y, d, d, 270, 90);
            path.AddArc(r.Right - d, r.Bottom - d, d, d, 0, 90);
            path.AddArc(r.X, r.Bottom - d, d, d, 90, 90);
            path.CloseFigure();
            return path;
        }

        public static void FillPill(Graphics g, Rectangle r, Color colour)
        {
            SmoothingMode old = g.SmoothingMode;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            using (GraphicsPath path = RoundedRect(r, r.Height / 2))
            using (SolidBrush brush = new SolidBrush(colour))
            {
                g.FillPath(brush, path);
            }
            g.SmoothingMode = old;
        }
    }
}
