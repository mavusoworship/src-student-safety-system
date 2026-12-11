using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;
using SRC_Form.Helpers;
using SRC_Form.Models;
using SRC_Form.Services;

namespace SRC_Form.UI
{
    /// <summary>
    /// POPIA consent shown the first time a user logs in (and again if they withdrew it).
    /// Explains in four short points what is collected, why, who sees it and the user's rights,
    /// with the full legal statement one click away. Closes with DialogResult.OK when the user agrees.
    /// </summary>
    public class ConsentDialog : Form
    {
        private readonly ChoiceCard _agree;
        private readonly Button _accept;
        private readonly Card _statementCard;
        private readonly LinkLabel _statementLink;
        private readonly VStack _body;
        private bool _statementShown;

        public ConsentDialog()
        {
            Theme.ApplyWindow(this);
            Text = "Your privacy (POPIA)";
            FormBorderStyle = FormBorderStyle.FixedDialog;
            MaximizeBox = false;
            MinimizeBox = false;
            ShowInTaskbar = true;
            StartPosition = FormStartPosition.CenterScreen;
            BackColor = Theme.Surface;
            ClientSize = new Size(Theme.S(640), Theme.S(600));

            User user = Session.CurrentUser;

            // ---- Header: shield icon, title, personal greeting ----------------------------------
            Label title = Theme.Label("Your privacy matters", Theme.SemiBold(17f), Color.White);
            Label greeting = Theme.Label("Hi " + user.FirstName + ", here's how SRC Safety uses your information.",
                Theme.Font(10f), Theme.Gold);
            int headerHeight = Theme.S(28) + Math.Max(Theme.S(56), title.Height + greeting.Height) + Theme.S(24);
            Panel header = new Panel { Dock = DockStyle.Top, Height = headerHeight, BackColor = Theme.Navy };

            Control shield = new ShieldBadge { Location = new Point(Theme.S(32), Theme.S(28)) };
            int textLeft = Theme.S(32) + shield.Width + Theme.S(18);
            int textTop = Theme.S(28) + (shield.Height - title.Height - greeting.Height) / 2;
            title.Location = new Point(textLeft, textTop);
            title.Width = Theme.S(480);
            greeting.Location = new Point(textLeft, title.Bottom);
            greeting.Width = Theme.S(500);
            header.Controls.Add(shield);
            header.Controls.Add(title);
            header.Controls.Add(greeting);

            // ---- Body: the short version -----------------------------------------------------------
            _body = new VStack { Dock = DockStyle.Fill, BackColor = Theme.Surface, Padding = Theme.P(32, 24, 28, 8) };

            Label intro = Theme.Label("THE SHORT VERSION", Theme.SemiBold(8.5f), Theme.Muted);
            intro.Margin = Theme.P(0, 0, 0, 12);
            _body.Controls.Add(intro);

            _body.Controls.Add(new InfoPoint(Theme.Icons.Person, "What we collect",
                "Your name, student or staff number, email address and phone number, plus any reports you submit.",
                Theme.Navy, Theme.NeutralSoft));
            _body.Controls.Add(new InfoPoint(Theme.Icons.Shield, "Why we need it",
                "Only to handle safety incidents and to contact you about them. Never for marketing.",
                Theme.Success, Theme.SuccessSoft));
            _body.Controls.Add(new InfoPoint(Theme.Icons.People, "Who can see it",
                "Only SRC members and campus staff who handle incidents. Anonymous reports don't include your details at all.",
                Theme.Info, Theme.InfoSoft));
            _body.Controls.Add(new InfoPoint(Theme.Icons.Lock, "Your rights",
                "You can report anonymously, and you can withdraw this consent at any time under Profile & Privacy.",
                Theme.Warning, Theme.WarningSoft));

            _statementLink = new LinkLabel
            {
                Text = "Read the full consent statement",
                Font = Theme.SemiBold(9.5f),
                LinkColor = Theme.Info,
                ActiveLinkColor = Theme.Navy,
                LinkBehavior = LinkBehavior.HoverUnderline,
                Height = Theme.LineHeight(Theme.SemiBold(9.5f)) + Theme.S(6),
                Margin = Theme.P(0, 2, 0, 10)
            };
            _statementLink.LinkClicked += delegate { ToggleStatement(); };
            _body.Controls.Add(_statementLink);

            VStack statementInner;
            _statementCard = UiLayout.StackCard(out statementInner);
            _statementCard.BackColor = Theme.SurfaceAlt;
            statementInner.BackColor = Theme.SurfaceAlt;
            _statementCard.Padding = Theme.P(18, 14, 18, 14);
            _statementCard.Margin = Theme.P(0, 0, 0, 14);
            _statementCard.Visible = false;
            WrapLabel statement = new WrapLabel(ConsentService.BuildConsentText(user), Theme.Font(9.5f), Theme.Text)
            {
                Margin = Padding.Empty
            };
            statementInner.Controls.Add(statement);
            statement.SizeChanged += delegate { UiLayout.FitCard(_statementCard, statementInner); };
            _body.Controls.Add(_statementCard);

            _agree = new ChoiceCard("I agree",
                "I have read how my information will be used and I give the SRC permission to use it for SRC Safety.")
            {
                IsCheckbox = true,
                Margin = Theme.P(0, 4, 0, 8)
            };
            _body.Controls.Add(_agree);

            // ---- Footer -------------------------------------------------------------------------
            Panel footer = new Panel { Dock = DockStyle.Bottom, Height = Theme.S(80), BackColor = Theme.SurfaceAlt, Padding = Theme.P(32, 18, 28, 18) };
            footer.Paint += delegate (object s, PaintEventArgs e)
            {
                using (Pen pen = new Pen(Theme.Border))
                {
                    e.Graphics.DrawLine(pen, 0, 0, footer.Width, 0);
                }
            };
            _accept = Theme.Button("Agree and continue", Theme.ButtonKind.Gold);
            _accept.Dock = DockStyle.Right;
            _accept.Width = Theme.S(210);
            _accept.Enabled = false;
            _accept.Click += Accept_Click;

            Button cancel = Theme.Button("Not now, log out", Theme.ButtonKind.Link);
            cancel.Dock = DockStyle.Left;
            cancel.Width = Theme.S(150);
            cancel.ForeColor = Theme.Muted;
            cancel.TextAlign = ContentAlignment.MiddleLeft;
            cancel.DialogResult = DialogResult.Cancel;

            footer.Controls.Add(_accept);
            footer.Controls.Add(cancel);

            _agree.CheckedChanged += delegate
            {
                _accept.Enabled = _agree.Checked;
                if (_agree.Checked) _accept.Focus();
            };

            Controls.Add(_body);
            Controls.Add(header);
            Controls.Add(footer);

            AcceptButton = _accept;
            CancelButton = cancel;

            FitToContent(header.Height, footer.Height);
        }

        /// <summary>Makes the window tall enough for its content, but never taller than the screen (the body scrolls instead).</summary>
        private void FitToContent(int headerHeight, int footerHeight)
        {
            _body.StretchChildren();
            int content = _body.Padding.Vertical;
            foreach (Control child in _body.Controls)
            {
                // (Visible is false for everything until the window is shown, so skip only the hidden statement.)
                if (child == _statementCard && !_statementShown) continue;
                content += child.Height + child.Margin.Vertical;
            }
            int wanted = headerHeight + content + footerHeight + Theme.S(8);
            int max = Screen.PrimaryScreen.WorkingArea.Height - Theme.S(60);
            ClientSize = new Size(ClientSize.Width, Math.Min(wanted, max));
        }

        private void ToggleStatement()
        {
            _statementShown = !_statementShown;
            _statementCard.Visible = _statementShown;
            _statementLink.Text = _statementShown ? "Hide the full consent statement" : "Read the full consent statement";
            _body.StretchChildren();
            if (_statementShown) _body.ScrollControlIntoView(_agree);
        }

        private void Accept_Click(object sender, EventArgs e)
        {
            if (!_agree.Checked) return;
            try
            {
                ConsentService.Give(Session.CurrentUser);
            }
            catch (Exception ex)
            {
                Ui.Error(this, "save your consent", ex);
                return;
            }
            DialogResult = DialogResult.OK;
            Close();
        }

        /// <summary>Gold circle with a shield icon for the header.</summary>
        private class ShieldBadge : Control
        {
            public ShieldBadge()
            {
                SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.UserPaint, true);
                BackColor = Theme.Navy;
                Size = Theme.S(56, 56);
            }

            protected override void OnPaint(PaintEventArgs e)
            {
                e.Graphics.Clear(BackColor);
                e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
                using (SolidBrush gold = new SolidBrush(Theme.Gold))
                {
                    e.Graphics.FillEllipse(gold, 0, 0, Width - 1, Height - 1);
                }
                using (Font icon = Theme.IconFont(18f))
                {
                    TextRenderer.DrawText(e.Graphics, Theme.Icons.Shield, icon, ClientRectangle, Theme.Navy,
                        TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding);
                }
            }
        }
    }
}
