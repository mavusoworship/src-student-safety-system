using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

namespace SRC_Form.UI
{
    /// <summary>
    /// Base for the app's small pop-up windows (post an alert, update an incident, change password):
    /// a title, a short explanation, the fields, and Cancel / main button at the bottom.
    /// Subclasses add fields to Body, then call FinishLayout(), and put their logic in Save().
    /// </summary>
    public class ModalDialog : Form
    {
        protected readonly VStack Body;
        protected readonly Button PrimaryButton;
        private readonly WrapLabel _error;
        private readonly Panel _header;
        private readonly Panel _footer;

        public ModalDialog(string title, string subtitle, string primaryText, int width)
        {
            Theme.ApplyWindow(this);
            Text = title;
            FormBorderStyle = FormBorderStyle.FixedDialog;
            MaximizeBox = false;
            MinimizeBox = false;
            ShowInTaskbar = false;
            StartPosition = FormStartPosition.CenterParent;
            BackColor = Theme.Surface;
            ClientSize = new Size(Theme.S(width), Theme.S(400));

            // Header
            _header = new Panel { Dock = DockStyle.Top, BackColor = Theme.Surface, Padding = Theme.P(28, 22, 28, 4) };
            Label titleLabel = Theme.Label(title, Theme.SemiBold(15f), Theme.Text);
            titleLabel.Dock = DockStyle.Top;
            WrapLabel subtitleLabel = new WrapLabel(subtitle, Theme.Font(9.5f), Theme.Muted) { Dock = DockStyle.Top };
            _header.Controls.Add(subtitleLabel);
            _header.Controls.Add(titleLabel);

            // Footer
            _footer = new Panel { Dock = DockStyle.Bottom, Height = Theme.S(76), BackColor = Theme.SurfaceAlt, Padding = Theme.P(28, 16, 28, 16) };
            _footer.Paint += delegate (object s, PaintEventArgs e)
            {
                using (Pen pen = new Pen(Theme.Border))
                {
                    e.Graphics.DrawLine(pen, 0, 0, _footer.Width, 0);
                }
            };
            PrimaryButton = Theme.Button(primaryText, Theme.ButtonKind.Primary);
            PrimaryButton.Dock = DockStyle.Right;
            PrimaryButton.Width = Theme.S(170);
            PrimaryButton.Click += delegate { OnPrimary(); };
            Button cancel = Theme.Button("Cancel", Theme.ButtonKind.Secondary);
            cancel.Dock = DockStyle.Right;
            cancel.Width = Theme.S(110);
            cancel.DialogResult = DialogResult.Cancel;
            Panel gap = new Panel { Dock = DockStyle.Right, Width = Theme.S(10) };
            _footer.Controls.Add(cancel);
            _footer.Controls.Add(gap);
            _footer.Controls.Add(PrimaryButton); // added last = docked first = right-most

            // Body
            Body = new VStack { Dock = DockStyle.Fill, BackColor = Theme.Surface, Padding = Theme.P(28, 16, 28, 4) };

            _error = new WrapLabel("", Theme.Font(9.5f), Theme.Danger) { Margin = Theme.P(0, 2, 0, 6) };

            Controls.Add(Body);
            Controls.Add(_header);
            Controls.Add(_footer);

            CancelButton = cancel;
            AcceptButton = PrimaryButton;
            subtitleLabel.FitHeight();
            _header.Height = _header.Padding.Vertical + titleLabel.Height + subtitleLabel.Height + Theme.S(6);
        }

        /// <summary>Call after adding all fields: adds the error line and sizes the window to fit.</summary>
        protected void FinishLayout()
        {
            Body.Controls.Add(_error);
            FitWindow();
        }

        /// <summary>Resizes the window to fit its content again (e.g. after showing a result or a longer error).</summary>
        protected void FitWindow()
        {
            Body.StretchChildren();

            int content = Body.Padding.Vertical;
            foreach (Control child in Body.Controls)
            {
                content += child.Height + child.Margin.Vertical;
            }
            int max = Screen.PrimaryScreen.WorkingArea.Height - Theme.S(80);
            ClientSize = new Size(ClientSize.Width, Math.Min(max, _header.Height + content + _footer.Height + Theme.S(8)));
        }

        /// <summary>Validate and save. Return true to close the window.</summary>
        protected virtual bool Save()
        {
            return true;
        }

        protected void ShowError(string message)
        {
            int before = _error.Height;
            _error.Text = message;
            _error.FitHeight();
            if (_error.Height != before && Body.Controls.Contains(_error)) FitWindow();
        }

        private void OnPrimary()
        {
            ShowError("");
            Cursor = Cursors.WaitCursor;
            bool ok;
            try
            {
                ok = Save();
            }
            finally
            {
                Cursor = Cursors.Default;
            }
            if (ok)
            {
                DialogResult = DialogResult.OK;
                Close();
            }
        }
    }

    /// <summary>"1 What happened \u2014 2 Details \u2014 3 Review" progress bar for multi-step forms.</summary>
    public class StepIndicator : Control
    {
        private static readonly Font NumberFont = Theme.SemiBold(9.5f);
        private static readonly Font LabelFont = Theme.Font(9.5f);
        private static readonly Font CurrentFont = Theme.SemiBold(9.5f);
        private readonly string[] _steps;
        private int _current;

        public StepIndicator(params string[] steps)
        {
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer |
                     ControlStyles.UserPaint | ControlStyles.ResizeRedraw | ControlStyles.SupportsTransparentBackColor, true);
            BackColor = Color.Transparent;
            _steps = steps;
            Height = Theme.S(34) + Theme.LineHeight(LabelFont) + Theme.S(10);
            Margin = Theme.P(0, 0, 0, 18);
        }

        public int Current
        {
            get { return _current; }
            set { _current = value; Invalidate(); }
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            int count = _steps.Length;
            if (count == 0) return;
            int slot = Width / count;
            int d = Theme.S(30);
            int cy = Theme.S(2) + d / 2;

            g.SmoothingMode = SmoothingMode.AntiAlias;
            // Connecting lines
            for (int i = 0; i < count - 1; i++)
            {
                int x1 = slot * i + slot / 2 + d / 2 + Theme.S(6);
                int x2 = slot * (i + 1) + slot / 2 - d / 2 - Theme.S(6);
                using (Pen pen = new Pen(i < _current ? Theme.Gold : Theme.Border, Theme.S(2)))
                {
                    g.DrawLine(pen, x1, cy, x2, cy);
                }
            }

            for (int i = 0; i < count; i++)
            {
                int cx = slot * i + slot / 2;
                Rectangle circle = new Rectangle(cx - d / 2, Theme.S(2), d, d);
                bool done = i < _current;
                bool current = i == _current;

                Color fill = done ? Theme.Gold : (current ? Theme.Navy : Theme.Surface);
                using (SolidBrush brush = new SolidBrush(fill))
                {
                    g.FillEllipse(brush, circle);
                }
                if (!done && !current)
                {
                    using (Pen pen = new Pen(Theme.Border, Theme.S(2)))
                    {
                        g.DrawEllipse(pen, circle);
                    }
                }

                string mark = done ? Theme.Icons.Check : (i + 1).ToString();
                using (Font iconFont = Theme.IconFont(9f))
                {
                    TextRenderer.DrawText(g, mark, done ? iconFont : NumberFont, circle,
                        done ? Theme.Navy : (current ? Color.White : Theme.Muted),
                        TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding);
                }

                Rectangle labelRect = new Rectangle(slot * i, circle.Bottom + Theme.S(6), slot, Theme.LineHeight(LabelFont) + Theme.S(2));
                TextRenderer.DrawText(g, _steps[i], current ? CurrentFont : LabelFont, labelRect,
                    current ? Theme.Text : Theme.Muted,
                    TextFormatFlags.HorizontalCenter | TextFormatFlags.Top | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix);
            }
        }
    }

    /// <summary>
    /// A set of large toggle buttons where exactly one can be chosen (e.g. incident type, or Student / Staff / SRC).
    /// Wraps onto several rows and grows in height as needed.
    /// </summary>
    public class ChipGroup : FlowLayoutPanel
    {
        private readonly List<RadioButton> _chips = new List<RadioButton>();
        private bool _sizing;

        public event EventHandler SelectionChanged;

        public ChipGroup(IEnumerable<string> options, int chipWidth)
        {
            FlowDirection = FlowDirection.LeftToRight;
            WrapContents = true;
            BackColor = Color.Transparent;
            Margin = Theme.P(0, 0, 0, 18);
            Padding = Padding.Empty;

            foreach (string option in options)
            {
                RadioButton chip = new RadioButton
                {
                    Text = option,
                    Appearance = Appearance.Button,
                    FlatStyle = FlatStyle.Flat,
                    TextAlign = ContentAlignment.MiddleCenter,
                    Font = Theme.SemiBold(9.5f),
                    Width = Theme.S(chipWidth),
                    Height = Math.Max(Theme.S(40), Theme.LineHeight(Theme.SemiBold(9.5f)) + Theme.S(18)),
                    Margin = Theme.P(0, 0, 10, 10),
                    Cursor = Cursors.Hand,
                    BackColor = Theme.Surface,
                    ForeColor = Theme.Text,
                    UseMnemonic = false,
                    AutoCheck = true
                };
                chip.FlatAppearance.BorderColor = Theme.Border;
                chip.FlatAppearance.CheckedBackColor = Theme.Navy;
                chip.FlatAppearance.MouseOverBackColor = Theme.GoldSoft;
                chip.CheckedChanged += Chip_CheckedChanged;
                _chips.Add(chip);
                Controls.Add(chip);
            }
            Height = _chips.Count > 0 ? _chips[0].Height + Theme.S(10) : 0;
        }

        private void Chip_CheckedChanged(object sender, EventArgs e)
        {
            RadioButton chip = (RadioButton)sender;
            chip.ForeColor = chip.Checked ? Color.White : Theme.Text;
            chip.FlatAppearance.BorderColor = chip.Checked ? Theme.Navy : Theme.Border;
            chip.FlatAppearance.MouseOverBackColor = chip.Checked ? Theme.Navy : Theme.GoldSoft;
            if (chip.Checked)
            {
                EventHandler handler = SelectionChanged;
                if (handler != null) handler(this, EventArgs.Empty);
            }
        }

        /// <summary>The chosen option's text, or null if nothing is chosen.</summary>
        public string Selected
        {
            get
            {
                foreach (RadioButton chip in _chips)
                {
                    if (chip.Checked) return chip.Text;
                }
                return null;
            }
            set
            {
                foreach (RadioButton chip in _chips)
                {
                    chip.Checked = value != null && chip.Text == value;
                }
            }
        }

        protected override void OnSizeChanged(EventArgs e)
        {
            base.OnSizeChanged(e);
            if (_sizing || Width <= 0 || _chips.Count == 0) return;
            _sizing = true;
            try
            {
                int chipWidth = _chips[0].Width + _chips[0].Margin.Horizontal;
                int perRow = Math.Max(1, Width / chipWidth);
                int rows = (_chips.Count + perRow - 1) / perRow;
                int height = rows * (_chips[0].Height + _chips[0].Margin.Vertical);
                if (Height != height) Height = height;
            }
            finally
            {
                _sizing = false;
            }
        }
    }
}
