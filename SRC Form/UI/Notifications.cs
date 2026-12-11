using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;
using SRC_Form.Models;

namespace SRC_Form.UI
{
    /// <summary>The bell in the header, with a red badge showing how many notifications are unread.</summary>
    public class BellButton : Control
    {
        private static readonly Font BadgeFont = Theme.SemiBold(8f);
        private long _count;
        private bool _hover;

        public BellButton()
        {
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer |
                     ControlStyles.UserPaint | ControlStyles.ResizeRedraw | ControlStyles.Selectable, true);
            BackColor = Theme.Surface;
            Size = Theme.S(48, 48);
            Cursor = Cursors.Hand;
            TabStop = true;
            AccessibleName = "Notifications";
            AccessibleRole = AccessibleRole.PushButton;
        }

        public long Count
        {
            get { return _count; }
            set
            {
                _count = value;
                AccessibleName = value > 0 ? "Notifications, " + value + " unread" : "Notifications";
                Invalidate();
            }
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
            g.Clear(_hover ? Theme.SurfaceAlt : BackColor);
            g.SmoothingMode = SmoothingMode.AntiAlias;
            if (_hover)
            {
                using (SolidBrush brush = new SolidBrush(Theme.NeutralSoft))
                {
                    g.FillEllipse(brush, Theme.S(2), Theme.S(2), Width - Theme.S(5), Height - Theme.S(5));
                }
            }

            using (Font icon = Theme.IconFont(15f))
            {
                TextRenderer.DrawText(g, Theme.Icons.Bell, icon, ClientRectangle, Theme.Navy,
                    TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding);
            }

            if (_count > 0)
            {
                string text = _count > 99 ? "99+" : _count.ToString();
                Size size = TextRenderer.MeasureText(text, BadgeFont, Size.Empty, TextFormatFlags.NoPadding);
                int h = Math.Max(Theme.S(18), size.Height + Theme.S(2));
                int w = Math.Max(h, size.Width + Theme.S(10));
                Rectangle badge = new Rectangle(Width - w - Theme.S(2), Theme.S(4), w, h);
                Drawing.FillPill(g, badge, Theme.Danger);
                TextRenderer.DrawText(g, text, BadgeFont, badge, Color.White,
                    TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding);
            }

            if (Focused && ShowFocusCues)
            {
                ControlPaint.DrawFocusRectangle(g, new Rectangle(Theme.S(2), Theme.S(2), Width - Theme.S(4), Height - Theme.S(4)));
            }
        }
    }

    /// <summary>
    /// Drop-down list of notifications that opens under the bell. Closes when the user clicks elsewhere.
    /// Clicking a notification calls onOpen with it (the main window then opens the right page).
    /// </summary>
    public class NotificationsPopup : Form
    {
        private readonly Action<Notification> _onOpen;

        public NotificationsPopup(List<Notification> items, DateTime seenBefore, Action<Notification> onOpen)
        {
            _onOpen = onOpen;
            FormBorderStyle = FormBorderStyle.None;
            ShowInTaskbar = false;
            StartPosition = FormStartPosition.Manual;
            AutoScaleMode = AutoScaleMode.None;
            BackColor = Theme.Surface;
            Font = Theme.BodyFont;
            KeyPreview = true;
            Padding = Theme.P(6);

            Panel header = new Panel { Dock = DockStyle.Top, BackColor = Theme.Surface, Padding = Theme.P(18, 14, 18, 8) };
            Label title = Theme.CardTitle("Notifications");
            title.Dock = DockStyle.Fill;
            header.Controls.Add(title);
            header.Height = title.Height + header.Padding.Vertical;

            VStack list = new VStack { Dock = DockStyle.Fill, BackColor = Theme.Surface, Padding = Theme.P(8, 0, 8, 8) };
            int contentHeight = 0;
            if (items.Count == 0)
            {
                Label empty = UiLayout.Empty("You're all caught up. Updates about your reports and new alerts will appear here.");
                empty.Height = Theme.S(110);
                list.Controls.Add(empty);
                contentHeight = empty.Height;
            }
            foreach (Notification item in items)
            {
                NotificationRow row = new NotificationRow(item, item.CreatedAt > seenBefore);
                Notification target = item;
                row.Click += delegate
                {
                    Close();
                    if (_onOpen != null) _onOpen(target);
                };
                list.Controls.Add(row);
                contentHeight += row.Height;
            }

            Controls.Add(list);
            Controls.Add(header);

            int height = header.Height + Math.Min(contentHeight + Theme.S(16), Theme.S(440));
            Size = new Size(Theme.S(420), Math.Max(height, Theme.S(160)));
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            base.OnPaint(e);
            using (Pen pen = new Pen(Theme.Border))
            {
                e.Graphics.DrawRectangle(pen, 0, 0, Width - 1, Height - 1);
            }
        }

        protected override void OnDeactivate(EventArgs e)
        {
            base.OnDeactivate(e);
            Close();
        }

        protected override void OnKeyDown(KeyEventArgs e)
        {
            base.OnKeyDown(e);
            if (e.KeyCode == Keys.Escape) Close();
        }

        /// <summary>Shows the popup with its top-right corner under the bell.</summary>
        public void ShowUnder(Control anchor)
        {
            Point corner = anchor.PointToScreen(new Point(anchor.Width, anchor.Height + Theme.S(4)));
            Rectangle area = Screen.FromControl(anchor).WorkingArea;
            int x = Math.Max(area.Left, Math.Min(corner.X - Width, area.Right - Width));
            int y = Math.Min(corner.Y, area.Bottom - Height);
            Location = new Point(x, y);
            Show(anchor.FindForm());
            Activate();
        }
    }

    /// <summary>One notification: coloured dot (gold = unread, red = urgent), its text and how long ago.</summary>
    public class NotificationRow : Control
    {
        private static readonly Font TextFont = Theme.Font(9.5f);
        private static readonly Font UnreadFont = Theme.SemiBold(9.5f);
        private readonly Notification _item;
        private readonly bool _unread;
        private bool _hover;
        private bool _sizing;

        public NotificationRow(Notification item, bool unread)
        {
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer |
                     ControlStyles.UserPaint | ControlStyles.ResizeRedraw, true);
            _item = item;
            _unread = unread;
            Text = item.Text;
            BackColor = Theme.Surface;
            Cursor = Cursors.Hand;
            Margin = Padding.Empty;
            Height = Theme.S(64);
        }

        private Font CurrentFont
        {
            get { return _unread ? UnreadFont : TextFont; }
        }

        protected override void OnSizeChanged(EventArgs e)
        {
            base.OnSizeChanged(e);
            if (_sizing || Width <= 0) return;
            _sizing = true;
            try
            {
                int textHeight = Math.Min(WrapLabel.MeasureHeight(Text, CurrentFont, Width - Theme.S(44)),
                    Theme.LineHeight(CurrentFont) * 3 + Theme.S(2));
                int height = Theme.S(12) + textHeight + Theme.LineHeight(Theme.SmallFont) + Theme.S(14);
                if (Height != height) Height = height;
            }
            finally
            {
                _sizing = false;
            }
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
            Color back = _hover ? Theme.SurfaceAlt : (_unread ? Theme.GoldSoft : Theme.Surface);
            if (_item.Urgent) back = _hover ? Theme.DangerSoft : Color.FromArgb(254, 242, 243);
            g.Clear(back);

            if (_unread || _item.Urgent)
            {
                g.SmoothingMode = SmoothingMode.AntiAlias;
                using (SolidBrush dot = new SolidBrush(_item.Urgent ? Theme.Danger : Theme.Gold))
                {
                    g.FillEllipse(dot, Theme.S(14), Theme.S(17), Theme.S(9), Theme.S(9));
                }
                g.SmoothingMode = SmoothingMode.Default;
            }

            int left = Theme.S(34);
            int width = Width - left - Theme.S(10);
            int textHeight = Height - Theme.S(12) - Theme.LineHeight(Theme.SmallFont) - Theme.S(14);
            TextRenderer.DrawText(g, Text, CurrentFont, new Rectangle(left, Theme.S(12), width, textHeight),
                _item.Urgent ? Theme.Danger : Theme.Text,
                TextFormatFlags.Left | TextFormatFlags.WordBreak | TextFormatFlags.NoPrefix | TextFormatFlags.EndEllipsis | TextFormatFlags.TextBoxControl);
            TextRenderer.DrawText(g, Pages.DashboardPage.Friendly(_item.CreatedAt), Theme.SmallFont,
                new Rectangle(left, Theme.S(12) + textHeight + Theme.S(2), width, Theme.LineHeight(Theme.SmallFont) + Theme.S(2)),
                Theme.Muted, TextFormatFlags.Left | TextFormatFlags.Top | TextFormatFlags.NoPrefix);

            using (Pen pen = new Pen(Theme.Border))
            {
                g.DrawLine(pen, Theme.S(10), Height - 1, Width - Theme.S(10), Height - 1);
            }
        }
    }
}
