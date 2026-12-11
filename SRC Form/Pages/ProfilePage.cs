using System;
using System.Drawing;
using System.Windows.Forms;
using SRC_Form.Helpers;
using SRC_Form.Models;
using SRC_Form.Services;
using SRC_Form.UI;

namespace SRC_Form.Pages
{
    /// <summary>The user's details, change password, and their POPIA consent (with the option to withdraw it).</summary>
    public class ProfilePage : Page
    {
        private readonly VStack _stack;

        public ProfilePage()
        {
            Title = "Profile & Privacy";
            Subtitle = "Your account details, password and POPIA consent.";
            _stack = new VStack { Dock = DockStyle.Fill, MaxChildWidth = Theme.S(820) };
            Controls.Add(_stack);
        }

        public override void OnShown()
        {
            User user = Session.CurrentUser;
            Consent consent = ConsentService.Get(user.UserId);

            _stack.SuspendLayout();
            _stack.Controls.Add(BuildProfileCard(user));
            _stack.Controls.Add(BuildSecurityCard());
            _stack.Controls.Add(BuildConsentCard(user, consent));
            _stack.ResumeLayout(true);
            _stack.StretchChildren();
        }

        private static Control BuildProfileCard(User user)
        {
            Card card = new Card { Padding = Theme.P(28, 24, 28, 20) };

            Avatar avatar = new Avatar(ShellForm.Initials(user))
            {
                Size = Theme.S(64, 64),
                Font = Theme.SemiBold(16f),
                Location = new Point(Theme.S(28), Theme.S(24))
            };
            Label name = Theme.Label(user.FullName, Theme.SemiBold(16f), Theme.Text);
            name.Location = new Point(Theme.S(108), Theme.S(22));
            name.Width = Theme.S(500);
            Pill role = new Pill(Routing.TitleOf(user), Theme.Navy, Theme.GoldSoft) { Location = new Point(Theme.S(110), name.Bottom + Theme.S(2)) };

            card.Controls.Add(avatar);
            card.Controls.Add(name);
            card.Controls.Add(role);

            string[,] rows =
            {
                { "Student / staff no.", user.UserId },
                { "Email", user.Email },
                { "Phone", user.PhoneNumber },
                { "Member since", user.CreatedAt == DateTime.MinValue ? "-" : user.CreatedAt.ToString("d MMMM yyyy") }
            };
            int y = Math.Max(avatar.Bottom, role.Bottom) + Theme.S(20);
            for (int i = 0; i < rows.GetLength(0); i++)
            {
                Control meta = UiLayout.Meta(rows[i, 0], rows[i, 1]);
                meta.Location = new Point(Theme.S(28), y);
                meta.Width = Theme.S(560);
                meta.Controls[1].Width = Theme.S(160); // label column
                card.Controls.Add(meta);
                y += meta.Height + Theme.S(2);
            }
            card.Height = y + Theme.S(18);
            return card;
        }

        private Control BuildSecurityCard()
        {
            Card card = new Card { Padding = Theme.P(28, 22, 28, 22) };
            Label title = Theme.CardTitle("Password");
            title.Location = new Point(Theme.S(28), Theme.S(20));
            title.Width = Theme.S(400);
            Label hint = Theme.Label("Change your password regularly, and never share it with anyone.", Theme.Font(9.5f), Theme.Muted);
            hint.Location = new Point(Theme.S(28), title.Bottom);
            hint.Width = Theme.S(480);

            Button change = Theme.Button("Change password", Theme.ButtonKind.Secondary);
            change.Width = Theme.S(180);
            change.Anchor = AnchorStyles.Top | AnchorStyles.Right;
            change.Click += delegate
            {
                using (ChangePasswordDialog dialog = new ChangePasswordDialog())
                {
                    if (dialog.ShowDialog(this) == DialogResult.OK)
                    {
                        Toast.Success(this, "Password updated");
                    }
                }
            };

            card.Controls.Add(title);
            card.Controls.Add(hint);
            card.Controls.Add(change);
            card.Height = hint.Bottom + Theme.S(22);
            card.Width = Theme.S(800);
            change.Location = new Point(card.Width - change.Width - Theme.S(28), (card.Height - change.Height) / 2);
            return card;
        }

        private Control BuildConsentCard(User user, Consent consent)
        {
            VStack inner;
            Card card = UiLayout.StackCard(out inner);
            card.Padding = Theme.P(28, 22, 28, 22);
            bool agreed = consent != null && consent.Agreed;
            card.AccentColour = agreed ? Theme.Success : Theme.Warning;

            inner.Controls.Add(Theme.CardTitle("POPIA consent"));

            HStack status = new HStack { Height = Theme.S(30), Margin = Theme.P(0, 2, 0, 10) };
            Pill pill = agreed
                ? new Pill("Consent given", Theme.Success, Theme.SuccessSoft)
                : new Pill("No consent", Theme.Warning, Theme.WarningSoft);
            pill.Margin = Theme.P(0, 2, 10, 0);
            Label when = Theme.Label(agreed
                    ? "on " + consent.ConsentDate.ToString("d MMMM yyyy 'at' HH:mm") + "  \u00B7  " + consent.ComplianceId
                    : "", Theme.SmallFont, Theme.Muted);
            when.AutoSize = true;
            when.Margin = Theme.P(0, 6, 0, 0);
            status.Controls.Add(pill);
            status.Controls.Add(when);
            inner.Controls.Add(status);

            string text = agreed ? consent.ConsentText : ConsentService.BuildConsentText(user);
            WrapLabel statement = new WrapLabel(text, Theme.Font(10f), Theme.Muted) { Margin = Theme.P(0, 0, 0, 14) };
            inner.Controls.Add(statement);

            Button withdraw = Theme.Button("Withdraw my consent", Theme.ButtonKind.Danger);
            withdraw.Width = Theme.S(210);
            withdraw.Tag = "nostretch";
            withdraw.Enabled = agreed;
            withdraw.Click += delegate { Withdraw(); };
            inner.Controls.Add(withdraw);

            Label note = Theme.Label("If you withdraw consent you'll be logged out and asked again next time you log in.",
                Theme.SmallFont, Theme.Muted);
            note.Height = Theme.S(28);
            note.Margin = Theme.P(0, 8, 0, 0);
            inner.Controls.Add(note);

            card.Height = Theme.S(360);
            statement.SizeChanged += delegate { UiLayout.FitCard(card, inner); };
            return card;
        }

        private void Withdraw()
        {
            if (!Ui.Confirm(this,
                    "Withdraw your POPIA consent?\n\nYou'll be logged out and won't be able to use SRC Safety until you consent again."))
            {
                return;
            }
            try
            {
                ConsentService.Withdraw(Session.CurrentUser.UserId);
            }
            catch (Exception ex)
            {
                Ui.Error(this, "withdraw your consent", ex);
                return;
            }
            Ui.Info(this, "Your consent has been withdrawn. You will now be logged out.");
            if (Shell != null)
            {
                ShellForm shell = Shell;
                BeginInvoke((MethodInvoker)delegate { shell.ForceLogOut(); });
            }
        }
    }
}
