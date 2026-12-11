using System;
using System.Drawing;
using System.Threading.Tasks;
using System.Windows.Forms;
using SRC_Form.Data;
using SRC_Form.Helpers;
using SRC_Form.Models;
using SRC_Form.Services;

namespace SRC_Form.UI
{
    /// <summary>
    /// Login and registration in one window: a navy welcome panel on the left and the form on the right.
    /// Closes with DialogResult.OK once a user has logged in (see Session.CurrentUser).
    /// </summary>
    public class AuthForm : Form
    {
        private bool _databaseReady;
        private bool _checkingDatabase;

        // Login view
        private readonly VStack _loginView;
        private readonly InputBox _loginId = new InputBox();
        private readonly InputBox _loginPassword = new InputBox { Password = true };
        private readonly Label _loginError;
        private readonly Button _loginButton;

        // Register view
        private readonly VStack _registerView;
        private readonly InputBox _firstName = new InputBox();
        private readonly InputBox _lastName = new InputBox();
        private readonly InputBox _userId = new InputBox();
        private readonly InputBox _phone = new InputBox();
        private readonly InputBox _email = new InputBox();
        private readonly InputBox _password = new InputBox { Password = true };
        private readonly InputBox _confirm = new InputBox { Password = true };
        private readonly ChipGroup _role;
        private readonly WrapLabel _roleNote;
        private readonly Dropdown _unit = new Dropdown();
        private readonly Field _unitField;
        private readonly Label _registerStep;
        private readonly VStack _registerDetails;
        private readonly VStack _registerAccount;
        private readonly Label _registerError;
        private readonly Button _registerButton;
        private readonly Button _registerBack;
        private bool _onAccountStep;

        private const string RoleStudent = "Student";
        private const string RoleStaff = "Staff";
        private const string RoleSrc = "SRC member";

        private readonly Label _status;

        public AuthForm()
        {
            Theme.ApplyWindow(this);
            Text = "SRC Student Safety - Log in";
            FormBorderStyle = FormBorderStyle.FixedSingle;
            MaximizeBox = false;
            StartPosition = FormStartPosition.CenterScreen;
            Rectangle area = Screen.PrimaryScreen.WorkingArea;
            ClientSize = new Size(Math.Min(Theme.S(980), area.Width - Theme.S(40)),
                                  Math.Min(Theme.S(640), area.Height - Theme.S(60)));
            BackColor = Theme.Surface;

            // ---- Left: welcome panel ---------------------------------------------------------
            Panel welcome = BuildWelcomePanel();

            // ---- Right: forms ----------------------------------------------------------------
            Panel right = new Panel { Dock = DockStyle.Fill, BackColor = Theme.Surface, Padding = Theme.P(64, 36, 64, 8) };

            _status = Theme.Label("Connecting to the database...", Theme.Font(9f), Theme.Muted);
            _status.Dock = DockStyle.Bottom;
            _status.Height = Theme.S(30);

            // Login
            _loginView = new VStack { Dock = DockStyle.Fill, BackColor = Theme.Surface };
            _loginView.Controls.Add(Spacer(30));
            _loginView.Controls.Add(Big("Welcome back"));
            _loginView.Controls.Add(Sub("Log in with your student or staff number."));
            _loginView.Controls.Add(new Field("Student / staff number", _loginId));
            _loginView.Controls.Add(new Field("Password", _loginPassword));
            CheckBox show = new CheckBox
            {
                Text = "Show password",
                Font = Theme.Font(9.5f),
                ForeColor = Theme.Muted,
                Height = Theme.S(28),
                Margin = Theme.P(0, 0, 0, 10),
                Cursor = Cursors.Hand
            };
            show.CheckedChanged += delegate { _loginPassword.Password = !show.Checked; };
            Panel showRow = new Panel { Height = show.Height, Margin = show.Margin, BackColor = Color.Transparent };
            show.Dock = DockStyle.Left;
            show.Width = Theme.S(160);
            show.Margin = Padding.Empty;
            LinkLabel forgot = new LinkLabel
            {
                Text = "Forgot password?",
                Font = Theme.SemiBold(9.5f),
                LinkColor = Theme.Info,
                ActiveLinkColor = Theme.Navy,
                LinkBehavior = LinkBehavior.HoverUnderline,
                Dock = DockStyle.Right,
                Width = Theme.S(150),
                TextAlign = ContentAlignment.MiddleRight
            };
            forgot.LinkClicked += async delegate
            {
                if (!await EnsureDatabase()) return;
                using (Pages.ForgotPasswordDialog dialog = new Pages.ForgotPasswordDialog())
                {
                    dialog.ShowDialog(this);
                }
            };
            showRow.Controls.Add(show);
            showRow.Controls.Add(forgot);
            _loginView.Controls.Add(showRow);
            _loginError = ErrorLabel();
            _loginView.Controls.Add(_loginError);
            _loginButton = Theme.Button("Log in", Theme.ButtonKind.Primary);
            _loginButton.Height = Theme.S(46);
            _loginButton.Margin = Theme.P(0, 0, 0, 18);
            _loginButton.Click += delegate { LogIn(); };
            _loginView.Controls.Add(_loginButton);
            _loginView.Controls.Add(SwitchLink("Don't have an account?", "Create one", delegate { ShowRegister(); }));

            // Register (two short steps)
            _registerView = new VStack { Dock = DockStyle.Fill, BackColor = Theme.Surface, Visible = false };
            _registerView.Controls.Add(Big("Create your account"));
            _registerStep = Sub("");
            _registerView.Controls.Add(_registerStep);

            _registerDetails = StepStack();
            _registerDetails.Controls.Add(Row(new Field("First name", _firstName), new Field("Last name", _lastName)));
            _registerDetails.Controls.Add(Row(new Field("Student / staff number", _userId), new Field("Phone number", _phone)));
            _registerDetails.Controls.Add(new Field("Email address", _email));
            _registerView.Controls.Add(_registerDetails);

            _registerAccount = StepStack();
            _registerAccount.Controls.Add(Row(new Field("Password", _password), new Field("Confirm password", _confirm)));
            _role = new ChipGroup(new[] { RoleStudent, RoleStaff, RoleSrc }, 120);
            _role.SelectionChanged += delegate { UpdateRoleNote(); };
            Field roleField = new Field("I am a", _role);
            _registerAccount.Controls.Add(roleField);
            roleField.Margin = Theme.P(0, 0, 0, 6);
            _unit.Items.AddRange(Units.All);
            _unitField = new Field("Which university unit do you work in?", _unit);
            _roleNote = new WrapLabel("", Theme.Font(9.5f), Theme.Muted) { Margin = Theme.P(0, 0, 0, 12) };
            _registerAccount.Controls.Add(_roleNote);
            _registerView.Controls.Add(_registerAccount);

            _registerError = ErrorLabel();
            _registerView.Controls.Add(_registerError);

            Panel registerButtons = new Panel { Height = Theme.S(46), Margin = Theme.P(0, 0, 0, 14), BackColor = Color.Transparent };
            _registerButton = Theme.Button("Next", Theme.ButtonKind.Primary);
            _registerButton.Dock = DockStyle.Fill;
            _registerButton.Click += delegate { RegisterNext(); };
            _registerBack = Theme.Button("Back", Theme.ButtonKind.Secondary);
            _registerBack.Dock = DockStyle.Left;
            _registerBack.Width = Theme.S(110);
            _registerBack.Click += delegate { ShowRegisterStep(false); };
            Panel backGap = new Panel { Dock = DockStyle.Left, Width = Theme.S(12) };
            registerButtons.Controls.Add(_registerButton);
            registerButtons.Controls.Add(backGap);
            registerButtons.Controls.Add(_registerBack);
            _registerView.Controls.Add(registerButtons);
            _registerView.Controls.Add(SwitchLink("Already have an account?", "Log in", delegate { ShowLogin(); }));
            _role.Selected = RoleStudent;

            right.Controls.Add(_loginView);
            right.Controls.Add(_registerView);

            // ---- Bottom: office hours, contacts and the help assistant ----------------------
            FlowLayoutPanel helpRow = new FlowLayoutPanel
            {
                Dock = DockStyle.Bottom,
                FlowDirection = FlowDirection.LeftToRight,
                WrapContents = false,
                BackColor = Theme.Surface,
                Height = Theme.LineHeight(Theme.SemiBold(9.5f)) + Theme.S(20),
                Padding = Theme.P(0, 6, 0, 0)
            };
            helpRow.Controls.Add(HelpLink("Office hours", delegate
            {
                using (OfficeHoursDialog dialog = new OfficeHoursDialog()) dialog.ShowDialog(this);
            }));
            helpRow.Controls.Add(HelpLink("Contacts", delegate
            {
                using (ContactsDialog dialog = new ContactsDialog()) dialog.ShowDialog(this);
            }));
            helpRow.Controls.Add(HelpLink("Ask the help assistant", delegate
            {
                using (HelperWindow helper = new HelperWindow()) helper.ShowDialog(this);
            }));
            right.Controls.Add(helpRow);
            right.Controls.Add(_status);

            Controls.Add(right);
            Controls.Add(welcome);

            AcceptButton = _loginButton;
            Shown += AuthForm_Shown;
        }

        // ---- Layout helpers ----------------------------------------------------------------------

        private Panel BuildWelcomePanel()
        {
            Panel panel = new Panel { Dock = DockStyle.Left, Width = Theme.S(400), BackColor = Theme.Navy };
            int w = panel.Width;

            PictureBox logo = new PictureBox
            {
                Image = Theme.LogoWhite,
                SizeMode = PictureBoxSizeMode.Zoom,
                Size = Theme.S(170, 212),
                BackColor = Color.Transparent
            };
            logo.Location = new Point((w - logo.Width) / 2, Theme.S(56));

            Label title = Theme.Label("SRC Student Safety", Theme.SemiBold(20f), Color.White);
            title.TextAlign = ContentAlignment.MiddleCenter;
            title.Bounds = new Rectangle(0, Theme.S(290), w, Theme.S(44));

            Label tagline = Theme.Label("Report incidents. Stay informed. Stay safe.", Theme.Font(10.5f), Theme.Gold);
            tagline.TextAlign = ContentAlignment.MiddleCenter;
            tagline.Bounds = new Rectangle(0, Theme.S(334), w, Theme.S(28));

            panel.Controls.Add(logo);
            panel.Controls.Add(title);
            panel.Controls.Add(tagline);

            string[] points =
            {
                "Report an incident in under a minute",
                "Stay anonymous if you prefer",
                "Track what happens with your report",
                "Get alerts and notices from the SRC"
            };
            int y = Theme.S(400);
            foreach (string point in points)
            {
                Label tick = new Label
                {
                    Text = Theme.Icons.Check,
                    Font = Theme.IconFont(11f),
                    ForeColor = Theme.Gold,
                    BackColor = Color.Transparent,
                    Bounds = new Rectangle(Theme.S(70), y, Theme.S(28), Theme.S(30)),
                    TextAlign = ContentAlignment.MiddleLeft
                };
                Label text = Theme.Label(point, Theme.Font(10.5f), Theme.NavyText);
                text.Bounds = new Rectangle(Theme.S(100), y, w - Theme.S(120), Theme.S(30));
                panel.Controls.Add(tick);
                panel.Controls.Add(text);
                y += Theme.S(36);
            }

            Label footer = Theme.Label("University of Fort Hare  \u00B7  Student Representative Council", Theme.Font(8.5f),
                Color.FromArgb(120, 140, 170));
            footer.TextAlign = ContentAlignment.MiddleCenter;
            footer.Dock = DockStyle.Bottom;
            footer.Height = Theme.S(40);
            panel.Controls.Add(footer);
            return panel;
        }

        private static Control Spacer(int height)
        {
            return new Panel { Height = Theme.S(height), Margin = Padding.Empty, BackColor = Color.Transparent };
        }

        private static Label Big(string text)
        {
            Label label = Theme.Label(text, Theme.SemiBold(22f), Theme.Text);
            label.Height = Theme.S(48);
            return label;
        }

        private static Label Sub(string text)
        {
            Label label = Theme.MutedText(text);
            label.Height = Theme.S(28);
            label.Margin = Theme.P(0, 0, 0, 18);
            return label;
        }

        private static Label ErrorLabel()
        {
            Label label = Theme.Label("", Theme.Font(9.5f), Theme.Danger);
            label.Height = Theme.S(40);
            label.AutoEllipsis = false;
            label.Visible = false;
            label.Margin = Theme.P(0, 0, 0, 8);
            return label;
        }

        /// <summary>Two fields side by side.</summary>
        private static Control Row(Field left, Field right)
        {
            TableLayoutPanel row = new TableLayoutPanel
            {
                ColumnCount = 2,
                RowCount = 1,
                Height = Math.Max(left.Height, right.Height),
                Margin = Theme.P(0, 0, 0, 14),
                BackColor = Color.Transparent,
                Padding = Padding.Empty
            };
            row.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50f));
            row.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50f));
            left.Dock = DockStyle.Fill;
            right.Dock = DockStyle.Fill;
            left.Margin = Theme.P(0, 0, 10, 0);
            right.Margin = Theme.P(10, 0, 0, 0);
            row.Controls.Add(left, 0, 0);
            row.Controls.Add(right, 1, 0);
            return row;
        }

        private static VStack StepStack()
        {
            return new VStack { AutoScroll = false, BackColor = Theme.Surface, Margin = Padding.Empty, Height = Theme.S(10) };
        }

        /// <summary>Sizes the two register step panels to fit their (visible) fields.</summary>
        private void SizeRegisterSteps()
        {
            _registerView.StretchChildren();
            foreach (VStack stack in new[] { _registerDetails, _registerAccount })
            {
                stack.StretchChildren();
                int height = 0;
                foreach (Control child in stack.Controls)
                {
                    if (child.Visible) height += child.Height + child.Margin.Vertical;
                }
                stack.Height = height;
            }
        }

        private void ShowRegisterStep(bool accountStep)
        {
            _onAccountStep = accountStep;
            _registerDetails.Visible = !accountStep;
            _registerAccount.Visible = accountStep;
            _registerBack.Visible = accountStep;
            _registerStep.Text = accountStep
                ? "Step 2 of 2  \u00B7  Choose a password and tell us who you are."
                : "Step 1 of 2  \u00B7  Your details. All fields are required.";
            _registerButton.Text = accountStep ? "Create account" : "Next";
            ShowError(_registerError, null);
            SizeRegisterSteps();
            if (accountStep) _password.Focus();
            else _firstName.Focus();
        }

        /// <summary>A small link at the bottom of the login page (icon + text).</summary>
        private static Control HelpLink(string text, EventHandler onClick)
        {
            LinkLabel link = new LinkLabel
            {
                Text = text,
                Font = Theme.SemiBold(9.5f),
                AutoSize = true,
                LinkColor = Theme.Info,
                ActiveLinkColor = Theme.Navy,
                LinkBehavior = LinkBehavior.HoverUnderline,
                Margin = Theme.P(0, 0, 24, 0)
            };
            link.LinkClicked += delegate { onClick(link, EventArgs.Empty); };
            return link;
        }

        private static Control SwitchLink(string text, string linkText, EventHandler onClick)
        {
            HStack row = new HStack { Height = Theme.S(30), Margin = Theme.P(0, 0, 0, 10) };
            Label label = Theme.Label(text, Theme.Font(10f), Theme.Muted);
            label.AutoSize = true;
            label.Margin = Theme.P(0, 5, 2, 0);
            LinkLabel link = new LinkLabel
            {
                Text = linkText,
                Font = Theme.SemiBold(10f),
                AutoSize = true,
                LinkColor = Theme.Info,
                ActiveLinkColor = Theme.Navy,
                LinkBehavior = LinkBehavior.HoverUnderline,
                Margin = Theme.P(0, 5, 0, 0)
            };
            link.LinkClicked += delegate { onClick(link, EventArgs.Empty); };
            row.Controls.Add(label);
            row.Controls.Add(link);
            return row;
        }

        // ---- Switching views ---------------------------------------------------------------------

        private void ShowRegister()
        {
            _loginView.Visible = false;
            _registerView.Visible = true;
            AcceptButton = _registerButton;
            Text = "SRC Student Safety - Create account";
            ShowRegisterStep(false);
        }

        private void ShowLogin()
        {
            _registerView.Visible = false;
            _loginView.Visible = true;
            _loginView.StretchChildren();
            _loginError.Visible = false;
            AcceptButton = _loginButton;
            Text = "SRC Student Safety - Log in";
            if (_loginId.Value.Length == 0) _loginId.Focus();
            else _loginPassword.Focus();
        }

        private void UpdateRoleNote()
        {
            if (_roleNote == null) return;
            bool staff = _role != null && _role.Selected == RoleStaff;
            bool src = _role != null && _role.Selected == RoleSrc;
            bool privileged = staff || src;
            if (staff)
            {
                _roleNote.Text = "University staff work in a unit (Protection Services, GBV office, SCU...) and handle safety incidents. " +
                                 "The Safety & Support coordinator approves your account. Until then you can use the app as a student.";
            }
            else if (src)
            {
                _roleNote.Text = "SRC members handle student issues (academics, funding, residence...). " +
                                 "Another SRC member approves your account and gives you your position.";
            }
            else
            {
                _roleNote.Text = "Students can report incidents and issues, follow them and read SRC alerts.";
            }
            // Only Staff choose a unit.
            if (_unitField != null && _registerAccount != null)
            {
                _registerAccount.Controls.Remove(_unitField);
                if (staff)
                {
                    _registerAccount.Controls.Add(_unitField);
                    _registerAccount.Controls.SetChildIndex(_unitField, _registerAccount.Controls.IndexOf(_roleNote));
                }
            }
            _roleNote.ForeColor = privileged ? Theme.Warning : Theme.Muted;
            if (_registerAccount != null) SizeRegisterSteps();
        }

        private static void ShowError(Label label, string message)
        {
            label.Text = message;
            label.Visible = !string.IsNullOrEmpty(message);
        }

        // ---- Database check ----------------------------------------------------------------------

        private async void AuthForm_Shown(object sender, EventArgs e)
        {
            _loginId.Focus();
            await CheckDatabaseAsync();
        }

        private async Task<bool> CheckDatabaseAsync()
        {
            if (_checkingDatabase) return false;
            _checkingDatabase = true;
            SetStatus("Connecting to the database...", Theme.Muted);

            string error = null;
            _databaseReady = await Task.Run(() => Db.TryInitialise(out error));
            _checkingDatabase = false;

            if (IsDisposed) return _databaseReady;

            if (_databaseReady)
            {
                SetStatus("\u25CF  Connected to the database", Theme.Success);
            }
            else
            {
                SetStatus("\u25CF  Can't reach the database. Is MongoDB running?", Theme.Danger);
                Ui.Warn(this,
                    "Could not connect to MongoDB.\n\n" + error +
                    "\n\nMake sure MongoDB is installed and running (Windows Services > MongoDB Server), " +
                    "or update the connection string in App.config. Then try again.");
            }
            return _databaseReady;
        }

        private void SetStatus(string text, Color colour)
        {
            _status.Text = text;
            _status.ForeColor = colour;
        }

        private async Task<bool> EnsureDatabase()
        {
            if (_databaseReady) return true;
            return await CheckDatabaseAsync();
        }

        // ---- Log in ------------------------------------------------------------------------------

        private async void LogIn()
        {
            ShowError(_loginError, null);
            string userId = _loginId.Value.Trim();
            string password = _loginPassword.Value;

            if (userId.Length == 0)
            {
                ShowError(_loginError, "Please enter your student or staff number.");
                _loginId.Focus();
                return;
            }
            if (password.Length == 0)
            {
                ShowError(_loginError, "Please enter your password.");
                _loginPassword.Focus();
                return;
            }
            if (!await EnsureDatabase()) return;

            User user;
            Cursor = Cursors.WaitCursor;
            _loginButton.Enabled = false;
            try
            {
                user = await Task.Run(() => UserService.Login(userId, password));
            }
            catch (Exception ex)
            {
                Ui.Error(this, "log in", ex);
                return;
            }
            finally
            {
                Cursor = Cursors.Default;
                _loginButton.Enabled = true;
            }

            if (user == null)
            {
                ShowError(_loginError, "That student/staff number and password don't match. Please try again.");
                _loginPassword.Value = string.Empty;
                _loginPassword.Focus();
                return;
            }

            Session.Start(user);
            AuditService.Log(AuditActions.LoggedIn, user.UserId, null);
            DialogResult = DialogResult.OK;
            Close();
        }

        // ---- Register ----------------------------------------------------------------------------

        private string SelectedRole
        {
            get
            {
                if (_role.Selected == RoleStaff) return Roles.Staff;
                if (_role.Selected == RoleSrc) return Roles.Src;
                return Roles.Student;
            }
        }

        private string ValidateRegistration(out Control problemField)
        {
            problemField = null;
            string error;

            if ((error = Validation.Name(_firstName.Value, "First name")) != null) { problemField = _firstName; return error; }
            if ((error = Validation.Name(_lastName.Value, "Last name")) != null) { problemField = _lastName; return error; }
            if ((error = Validation.UserId(_userId.Value)) != null) { problemField = _userId; return error; }
            if ((error = Validation.Phone(_phone.Value)) != null) { problemField = _phone; return error; }
            if ((error = Validation.Email(_email.Value)) != null) { problemField = _email; return error; }
            if (!_onAccountStep) return null;

            if ((error = Validation.Password(_password.Value)) != null) { problemField = _password; return error; }
            if (_password.Value != _confirm.Value) { problemField = _confirm; return "The two passwords don't match."; }
            if (SelectedRole == Roles.Staff && _unit.SelectedIndex < 0) { problemField = _unit; return "Please choose the unit you work in."; }

            return null;
        }

        /// <summary>"Next" on step 1 checks the details; "Create account" on step 2 creates the account.</summary>
        private void RegisterNext()
        {
            ShowError(_registerError, null);

            Control problemField;
            string error = ValidateRegistration(out problemField);
            if (error != null)
            {
                ShowError(_registerError, error);
                InputBox box = problemField as InputBox;
                if (box != null) box.Focus();
                return;
            }

            if (!_onAccountStep)
            {
                ShowRegisterStep(true);
                return;
            }
            Register();
        }

        private async void Register()
        {
            if (!await EnsureDatabase()) return;

            User user = new User
            {
                UserId = _userId.Value.Trim(),
                FirstName = _firstName.Value.Trim(),
                LastName = _lastName.Value.Trim(),
                Email = _email.Value.Trim(),
                PhoneNumber = Validation.NormalisePhone(_phone.Value)
            };
            string password = _password.Value;

            string requestedRole = SelectedRole;
            string requestedUnit = requestedRole == Roles.Staff ? _unit.SelectedItem as string : null;
            bool pending = false;
            string problem;
            Cursor = Cursors.WaitCursor;
            _registerButton.Enabled = false;
            try
            {
                problem = await Task.Run(() => UserService.Register(user, password, requestedRole, requestedUnit, out pending));
            }
            catch (Exception ex)
            {
                Ui.Error(this, "create your account", ex);
                return;
            }
            finally
            {
                Cursor = Cursors.Default;
                _registerButton.Enabled = true;
            }

            if (problem != null)
            {
                ShowError(_registerError, problem);
                return;
            }

            foreach (InputBox box in new[] { _firstName, _lastName, _userId, _phone, _email, _password, _confirm })
            {
                box.Value = string.Empty;
            }
            _role.Selected = RoleStudent;

            _loginId.Value = user.UserId;
            _loginPassword.Value = string.Empty;
            ShowLogin();
            if (pending)
            {
                Ui.Info(this,
                    "Your account has been created.\n\n" +
                    (requestedRole == Roles.Staff
                        ? "Your request to join " + requestedUnit + " has been sent to the Safety & Support coordinator. "
                        : "Your request for SRC access has been sent to the SRC. ") +
                    "Until it is approved, you can log in and use the app as a student.");
            }
            else if (user.Role == Roles.Staff)
            {
                Ui.Info(this,
                    "Your account has been created as the Safety & Support coordinator, because there wasn't one yet.\n\n" +
                    "New staff will be approved by you under Our staff, and you assign every safety incident.");
            }
            else if (user.Role == Roles.Src)
            {
                Ui.Info(this,
                    "Your account has been created as the first SRC member.\n\n" +
                    "From now on, new SRC accounts must be approved by an SRC member under Manage Users.");
            }
            else
            {
                Toast.Success(this, "Account created! Log in with your new password.");
            }
        }
    }
}
