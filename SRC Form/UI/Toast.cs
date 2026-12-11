using System;
using System.Drawing;
using System.Windows.Forms;

namespace SRC_Form.UI
{
    /// <summary>
    /// A small notification that appears in the bottom-right corner of the window for a few seconds,
    /// e.g. "Report submitted". Used for success messages instead of a message box the user has to close.
    /// </summary>
    public sealed class Toast : Form
    {
        private readonly Timer _timer;

        public enum Kind
        {
            Success,
            Info,
            Error
        }

        private Toast(string message, Kind kind)
        {
            FormBorderStyle = FormBorderStyle.None;
            ShowInTaskbar = false;
            StartPosition = FormStartPosition.Manual;
            AutoScaleMode = AutoScaleMode.None;
            BackColor = Theme.Navy;
            Padding = Theme.P(14, 12, 18, 12);

            Color accent = kind == Kind.Success ? Theme.Gold : (kind == Kind.Error ? Color.FromArgb(255, 120, 120) : Color.White);
            string glyph = kind == Kind.Success ? Theme.Icons.Check : Theme.Icons.Info;

            Label icon = new Label
            {
                Text = glyph,
                Font = Theme.IconFont(13f),
                ForeColor = accent,
                Dock = DockStyle.Left,
                Width = Theme.S(34),
                TextAlign = ContentAlignment.MiddleLeft
            };
            Label text = new Label
            {
                Text = message,
                Font = Theme.Font(10f),
                ForeColor = Color.White,
                Dock = DockStyle.Fill,
                TextAlign = ContentAlignment.MiddleLeft,
                UseMnemonic = false
            };

            Size measured = TextRenderer.MeasureText(message, text.Font, new Size(Theme.S(340), 0), TextFormatFlags.WordBreak);
            Size = new Size(Theme.S(70) + Math.Min(Theme.S(340), measured.Width + Theme.S(10)),
                            Math.Max(Theme.S(54), measured.Height + Theme.S(30)));

            Controls.Add(text);
            Controls.Add(icon);

            _timer = new Timer { Interval = 3500 };
            _timer.Tick += delegate { _timer.Stop(); Close(); };
            Click += delegate { Close(); };
            text.Click += delegate { Close(); };
        }

        // Don't steal focus from what the user is typing in.
        protected override bool ShowWithoutActivation
        {
            get { return true; }
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            base.OnPaint(e);
            using (SolidBrush gold = new SolidBrush(Theme.Gold))
            {
                e.Graphics.FillRectangle(gold, 0, 0, Theme.S(4), Height);
            }
        }

        protected override void OnFormClosed(FormClosedEventArgs e)
        {
            _timer.Dispose();
            base.OnFormClosed(e);
        }

        public static void Pop(Control anyControl, string message, Kind kind)
        {
            Form owner = anyControl == null ? null : anyControl.FindForm();
            Toast toast = new Toast(message, kind);

            Rectangle area = owner != null && owner.Visible
                ? owner.RectangleToScreen(owner.ClientRectangle)
                : Screen.PrimaryScreen.WorkingArea;
            toast.Location = new Point(area.Right - toast.Width - Theme.S(24), area.Bottom - toast.Height - Theme.S(24));

            if (owner != null && owner.Visible) toast.Show(owner);
            else toast.Show();
            toast._timer.Start();
        }

        public static void Success(Control anyControl, string message)
        {
            Pop(anyControl, message, Kind.Success);
        }
    }
}
