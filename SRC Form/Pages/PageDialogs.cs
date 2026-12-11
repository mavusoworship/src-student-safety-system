using System;
using System.Collections.Generic;
using System.Drawing;
using System.Windows.Forms;
using SRC_Form.Helpers;
using SRC_Form.Models;
using SRC_Form.Services;
using SRC_Form.UI;

namespace SRC_Form.Pages
{
    /// <summary>Incident Management: record a status change with notes.</summary>
    public class UpdateIncidentDialog : ModalDialog
    {
        private readonly Incident _incident;
        private readonly Dropdown _status = new Dropdown();
        private readonly InputBox _notes = new InputBox(true);

        public string NewStatus { get; private set; }

        public UpdateIncidentDialog(Incident incident)
            : base("Update " + incident.IncidentId,
                   "Record what was done. The update and its status appear in the report's history, " +
                   "and the student can see it under My Reports.",
                   "Save update", 520)
        {
            _incident = incident;

            _status.Items.AddRange(IncidentStatus.Choosable);
            _status.SelectedItem = incident.Status;
            if (_status.SelectedIndex < 0) _status.SelectedItem = IncidentStatus.InProgress;
            Body.Controls.Add(new Field("Status", _status));

            _notes.Height = Theme.S(130);
            _notes.MaxLength = 1000;
            Body.Controls.Add(new Field("Notes", _notes));

            FinishLayout();
        }

        protected override void OnShown(EventArgs e)
        {
            base.OnShown(e);
            _notes.Focus();
        }

        protected override bool Save()
        {
            if (_status.SelectedIndex < 0)
            {
                ShowError("Please choose a status.");
                return false;
            }
            string notes = _notes.Value.Trim();
            if (notes.Length < 5)
            {
                ShowError("Please describe the update (at least 5 characters).");
                _notes.Focus();
                return false;
            }

            string status = _status.SelectedItem.ToString();
            try
            {
                IncidentService.AddReview(_incident.IncidentId, status, notes, Session.CurrentUser.UserId);
            }
            catch (Exception ex)
            {
                Ui.Error(this, "save the update", ex);
                return false;
            }
            NewStatus = status;
            return true;
        }
    }

    /// <summary>Alerts: SRC members post a new alert.</summary>
    public class NewAlertDialog : ModalDialog
    {
        private const int MaxLength = 500;
        private readonly ChipGroup _category;
        private readonly InputBox _message = new InputBox(true);
        private readonly Label _counter;
        private readonly DateTimePicker _date;
        private readonly ChoiceCard _urgent;

        public NewAlertDialog()
            : base("Post a new alert", "Everyone who uses SRC Safety will see it on their dashboard and in Alerts & Notices.",
                   "Post alert", 580)
        {
            _category = new ChipGroup(AlertCategories.All, 150);
            _category.Selected = AlertCategories.All[2]; // General Notices
            Body.Controls.Add(new Field("Category", _category));

            _message.Height = Theme.S(140);
            _message.MaxLength = MaxLength;
            Body.Controls.Add(new Field("Message", _message) { Margin = Theme.P(0, 0, 0, 2) });
            _counter = Theme.Label("0 / " + MaxLength, Theme.SmallFont, Theme.Muted);
            _counter.TextAlign = ContentAlignment.MiddleRight;
            _counter.Margin = Theme.P(0, 0, 0, 10);
            Body.Controls.Add(_counter);
            _message.Box.TextChanged += delegate { _counter.Text = _message.Value.Length + " / " + MaxLength; };

            _date = new DateTimePicker { Format = DateTimePickerFormat.Long, Font = Theme.Font(10.5f), Value = DateTime.Today, Width = Theme.S(280) };
            Body.Controls.Add(new Field("Date shown on the alert", _date) { Tag = "nostretch", Width = Theme.S(280) });

            _urgent = new ChoiceCard("Urgent: pin to the top of every dashboard",
                "Shown in red at the top of everyone's dashboard until an SRC member unpins it. Use for safety warnings only.")
            {
                IsCheckbox = true,
                Margin = Theme.P(0, 0, 0, 8)
            };
            Body.Controls.Add(_urgent);

            FinishLayout();
        }

        protected override void OnShown(EventArgs e)
        {
            base.OnShown(e);
            _message.Focus();
        }

        protected override bool Save()
        {
            string content = _message.Value.Trim();
            if (content.Length < 5)
            {
                ShowError("Please write the message (at least 5 characters).");
                _message.Focus();
                return false;
            }
            if (_category.Selected == null)
            {
                ShowError("Please choose a category.");
                return false;
            }

            // The chosen date with the current time, so alerts posted on the same day stay in order.
            DateTime posted = _date.Value.Date + DateTime.Now.TimeOfDay;
            try
            {
                AlertService.Post(_category.Selected, content, posted, Session.CurrentUser.UserId, _urgent.Checked);
            }
            catch (Exception ex)
            {
                Ui.Error(this, "post the alert", ex);
                return false;
            }
            return true;
        }
    }

    /// <summary>Profile: change the logged-in user's password.</summary>
    public class ChangePasswordDialog : ModalDialog
    {
        private readonly InputBox _current = new InputBox { Password = true };
        private readonly InputBox _new = new InputBox { Password = true };
        private readonly InputBox _confirm = new InputBox { Password = true };

        public ChangePasswordDialog() : this(false)
        {
        }

        /// <param name="afterReset">True at login after an SRC reset: the user must replace the temporary password.</param>
        public ChangePasswordDialog(bool afterReset)
            : base(afterReset ? "Choose a new password" : "Change password",
                   afterReset
                       ? "You logged in with a temporary password. Choose your own password to continue (at least 8 characters, with letters and numbers)."
                       : "Use at least 8 characters, with both letters and numbers.",
                   afterReset ? "Save and continue" : "Update password", 460)
        {
            Body.Controls.Add(new Field(afterReset ? "Temporary password" : "Current password", _current));
            Body.Controls.Add(new Field("New password", _new));
            Body.Controls.Add(new Field("Confirm new password", _confirm));
            FinishLayout();
        }

        protected override void OnShown(EventArgs e)
        {
            base.OnShown(e);
            _current.Focus();
        }

        protected override bool Save()
        {
            if (_current.Value.Length == 0)
            {
                ShowError("Please enter your current password.");
                _current.Focus();
                return false;
            }
            if (_new.Value != _confirm.Value)
            {
                ShowError("The new passwords don't match.");
                _confirm.Focus();
                return false;
            }

            string problem;
            try
            {
                problem = UserService.ChangePassword(Session.CurrentUser.UserId, _current.Value, _new.Value);
            }
            catch (Exception ex)
            {
                Ui.Error(this, "change your password", ex);
                return false;
            }
            if (problem != null)
            {
                ShowError(problem);
                return false;
            }
            return true;
        }
    }

    /// <summary>
    /// SOS: a student asks campus security for help right now. Sent straight to security as an escalated
    /// incident, and every Staff and SRC member gets an alert.
    /// </summary>
    public class SosDialog : ModalDialog
    {
        private readonly Dropdown _location = new Dropdown();
        private readonly InputBox _details = new InputBox(true);

        public Incident Sent { get; private set; }

        public SosDialog()
            : base("Send an SOS",
                   "Campus security and the SRC will be alerted straight away with your name and phone number. " +
                   "If you are in immediate danger, also call SAPS on 10111 (112 from a cellphone).",
                   "Send SOS now", 540)
        {
            Theme.StyleButton(PrimaryButton, Theme.ButtonKind.Danger);
            PrimaryButton.BackColor = Theme.Danger;
            PrimaryButton.ForeColor = Color.White;
            PrimaryButton.FlatAppearance.MouseOverBackColor = Color.FromArgb(170, 30, 40);

            _location.Items.Add("Where are you? Choose...");
            _location.Items.AddRange(IncidentLocations.All);
            _location.SelectedIndex = 0;
            Body.Controls.Add(new Field("Where are you?", _location));

            _details.Height = Theme.S(90);
            _details.MaxLength = 500;
            Body.Controls.Add(new Field("Anything else? (optional: building, room, what's happening)", _details));
            FinishLayout();
        }

        protected override bool Save()
        {
            string location = _location.SelectedIndex > 0 ? _location.SelectedItem.ToString() : IncidentLocations.NotSure;
            try
            {
                Sent = IncidentService.RaiseSos(Session.CurrentUser, location, _details.Value);
            }
            catch (Exception ex)
            {
                Ui.Error(this, "send the SOS. Please call campus security or SAPS (10111) directly", ex);
                return false;
            }
            return true;
        }
    }

    /// <summary>Follow up an anonymous report with its reference number and secret tracking code.</summary>
    public class TrackReportDialog : ModalDialog
    {
        private readonly InputBox _reference = new InputBox();
        private readonly InputBox _code = new InputBox();
        private readonly WrapLabel _result;
        private readonly Button _openChat;
        private Incident _found;

        public TrackReportDialog()
            : base("Track an anonymous report",
                   "Enter the reference number and tracking code you were given when you sent the report. " +
                   "Nobody else can look it up without the code.",
                   "Check status", 520)
        {
            _reference.SetHint("e.g. INC-00007");
            _code.SetHint("e.g. K7P-4QX");
            TableLayoutPanel row = UiLayout.Columns(50f, new Field("Reference number", _reference), new Field("Tracking code", _code));
            row.Height = Theme.LineHeight(Theme.LabelFont) + Theme.S(8) + _reference.Height;
            row.Margin = Theme.P(0, 0, 0, 14);
            Body.Controls.Add(row);

            _result = new WrapLabel("", Theme.Font(10f), Theme.Text) { Margin = Theme.P(0, 0, 0, 8) };
            Body.Controls.Add(_result);

            _openChat = Theme.Button("Messages with the SRC", Theme.ButtonKind.Gold);
            _openChat.Width = Theme.S(220);
            _openChat.Tag = "nostretch";
            _openChat.Margin = Theme.P(0, 4, 0, 10);
            _openChat.Visible = false;
            _openChat.Click += delegate { OpenChat(); };
            Body.Controls.Add(_openChat);
            FinishLayout();
        }

        protected override bool Save()
        {
            Incident incident;
            List<IncidentReview> history;
            try
            {
                incident = IncidentService.FindForTracking(_reference.Value, _code.Value);
                history = incident == null ? null : IncidentService.GetReviews(incident.IncidentId);
            }
            catch (Exception ex)
            {
                Ui.Error(this, "look up the report", ex);
                return false;
            }

            _found = incident;
            if (incident == null)
            {
                ShowError("No anonymous report matches that reference number and tracking code. Check both and try again.");
                _result.Text = "";
                _openChat.Visible = false;
                Relayout();
                return false;
            }

            int unread = 0;
            try
            {
                unread = MessageService.CountUnreadInThread(incident.IncidentId, true);
            }
            catch (Exception)
            {
                // The count is a nice-to-have.
            }
            _openChat.Text = unread > 0 ? "Messages with the SRC (" + unread + " new)" : "Messages with the SRC";
            _openChat.Visible = true;

            System.Text.StringBuilder sb = new System.Text.StringBuilder();
            sb.AppendLine(incident.IncidentId + "  \u00B7  " + incident.IncidentType);
            sb.AppendLine("Status: " + incident.Status);
            sb.AppendLine("Reported " + incident.ReportedAt.ToString("d MMMM yyyy 'at' HH:mm"));
            sb.AppendLine();
            if (history.Count == 0)
            {
                sb.AppendLine("No updates yet. The SRC will add updates as your report is handled.");
            }
            else
            {
                sb.AppendLine("Updates (newest first):");
                for (int i = history.Count - 1; i >= 0; i--)
                {
                    IncidentReview review = history[i];
                    sb.AppendLine("\u2022 " + review.ReviewedAt.ToString("d MMM, HH:mm") + "  " + review.Status + ": " + review.Notes);
                }
            }
            _result.Text = sb.ToString().TrimEnd();
            Relayout();
            return false; // keep the window open so the result can be read
        }

        /// <summary>Anonymous chat: the reporter writes as "Anonymous reporter"; their account is never linked.</summary>
        private void OpenChat()
        {
            if (_found == null) return;
            MessageThread thread = MessageService.ThreadForIncident(_found, false);
            thread.Title = "Your anonymous report " + _found.IncidentId;
            thread.Subtitle = "The SRC can't see who you are.";
            using (ChatWindow window = new ChatWindow(thread, true, null))
            {
                window.ShowDialog(this);
            }
        }

        private void Relayout()
        {
            _result.FitHeight();
            FitWindow();
        }
    }

    /// <summary>
    /// The SRC President / coordinator assigns a case in two steps: first the department (every SRC portfolio,
    /// or every unit, even ones with nobody in them yet), then a person in it, with how many open cases each
    /// person already has. "Whole department" gives it to everyone there.
    /// </summary>
    public class AssignDialog : ModalDialog
    {
        private readonly Incident _incident;
        private readonly bool _srcCase;
        private readonly Dropdown _department = new Dropdown();
        private readonly Dropdown _person = new Dropdown();
        private readonly WrapLabel _hint;
        private readonly string[] _departments;
        private readonly List<User> _everyone = new List<User>();
        private readonly List<User> _people = new List<User>();
        private Dictionary<string, int> _open = new Dictionary<string, int>();

        public string AssignedName { get; private set; }

        public AssignDialog(Incident incident)
            : base("Assign " + incident.IncidentId,
                   "1. Choose the department that should deal with it (the suggested one is chosen for you).  " +
                   "2. Choose a person in that department, or give it to the whole department.",
                   "Assign", 560)
        {
            _incident = incident;
            _srcCase = Routing.IsSrcCase(incident);
            _departments = Routing.DepartmentsFor(incident);
            try
            {
                _open = IncidentService.OpenCaseCounts();
                _everyone.AddRange(UserService.GetAll().FindAll(u => u.UserId != incident.ReporterUserId));
            }
            catch (Exception)
            {
                // Shown as empty departments; the case can still go to a whole department.
            }

            string current = _srcCase ? incident.HandlerPosition : incident.HandlerUnit;
            int select = 0;
            for (int i = 0; i < _departments.Length; i++)
            {
                string department = _departments[i];
                int count = _everyone.FindAll(u => Routing.InDepartment(u, department, _srcCase)).Count;
                string label = (_srcCase ? "SRC " : "") + department + "  \u00B7  " +
                               (count == 0 ? "nobody yet" : count == 1 ? "1 person" : count + " people");
                if (department == current) label += "  (suggested)";
                _department.Items.Add(label);
                if (department == current) select = i;
            }
            _department.SelectedIndex = select;
            _department.SelectedIndexChanged += delegate { FillPeople(); };
            Body.Controls.Add(new Field("1.  Department", _department));
            Body.Controls.Add(new Field("2.  Person", _person));

            _hint = new WrapLabel("", Theme.Font(9.5f), Theme.Muted) { Margin = Theme.P(0, 0, 0, 10) };
            Body.Controls.Add(_hint);
            FillPeople();
            FinishLayout();
        }

        private string Department
        {
            get { return _departments[Math.Max(0, _department.SelectedIndex)]; }
        }

        private void FillPeople()
        {
            string department = Department;
            _people.Clear();
            _people.AddRange(_everyone.FindAll(u => Routing.InDepartment(u, department, _srcCase)));
            // Fewest open cases first, so work is shared fairly.
            _people.Sort((a, b) => OpenCount(a).CompareTo(OpenCount(b)));

            _person.Items.Clear();
            int select = 0;
            foreach (User user in _people)
            {
                int count = OpenCount(user);
                _person.Items.Add(user.FullName + "  \u00B7  " + (count == 1 ? "1 open case" : count + " open cases"));
                if (user.UserId == _incident.AssignedTo) select = _person.Items.Count - 1;
            }
            _person.Items.Add(_people.Count == 0
                ? "Whole department (nobody works there yet; they'll see it when added)"
                : "Whole department (everyone in it sees it)");
            if (_people.Count == 0 || (_incident.SentToDepartment && _incident.AssignedTo == null)) select = _person.Items.Count - 1;
            _person.SelectedIndex = select;

            _hint.Text = _srcCase
                ? "SRC " + department + " handles: " + PortfolioHelp(department)
                : department + " handles: " + Units.Describe(department) + ".";
            _hint.FitHeight();
        }

        private int OpenCount(User user)
        {
            int count;
            _open.TryGetValue(user.UserId, out count);
            return count;
        }

        private static string PortfolioHelp(string position)
        {
            foreach (string category in IssueCategories.All)
            {
                if (Routing.For(category).Position == position) return IssueCategories.Describe(category) + ".";
            }
            return "general SRC matters.";
        }

        protected override bool Save()
        {
            User assignee = _person.SelectedIndex >= 0 && _person.SelectedIndex < _people.Count ? _people[_person.SelectedIndex] : null;
            try
            {
                IncidentService.Assign(_incident.IncidentId, Department, assignee, Session.CurrentUser.UserId);
            }
            catch (Exception ex)
            {
                Ui.Error(this, "assign the case", ex);
                return false;
            }
            AssignedName = assignee != null ? assignee.FullName : (_srcCase ? "the SRC " : "") + Department;
            return true;
        }
    }

    /// <summary>Who has how many cases: for the SRC President (SRC members) or the coordinator (unit staff).</summary>
    public class TeamDialog : ModalDialog
    {
        public TeamDialog()
            : base("Team workload",
                   "Open and overdue cases for each person, grouped by department. Use it to share work fairly when assigning.",
                   "Close", 560)
        {
            User me = Session.CurrentUser;
            bool src = me.Role == Roles.Src;
            Dictionary<string, int> open = new Dictionary<string, int>();
            Dictionary<string, int> overdue = new Dictionary<string, int>();
            List<User> team = new List<User>();
            try
            {
                open = IncidentService.OpenCaseCounts();
                overdue = IncidentService.OverdueCaseCounts();
                team = UserService.GetAll().FindAll(u => src ? u.Role == Roles.Src : u.Role == Roles.Staff);
            }
            catch (Exception ex)
            {
                Ui.Error(this, "load the team", ex);
            }

            // Group by department: SRC position or unit.
            SortedDictionary<string, List<User>> groups = new SortedDictionary<string, List<User>>();
            foreach (User user in team)
            {
                string group = src ? (string.IsNullOrEmpty(user.Position) ? "SRC" : user.Position) : Routing.UnitOf(user);
                List<User> list;
                if (!groups.TryGetValue(group, out list))
                {
                    list = new List<User>();
                    groups[group] = list;
                }
                list.Add(user);
            }

            if (groups.Count == 0)
            {
                Body.Controls.Add(UiLayout.Empty("Nobody here yet."));
            }
            foreach (KeyValuePair<string, List<User>> group in groups)
            {
                Body.Controls.Add(UiLayout.Section(group.Key));
                foreach (User user in group.Value)
                {
                    int openCount;
                    int overdueCount;
                    open.TryGetValue(user.UserId, out openCount);
                    overdue.TryGetValue(user.UserId, out overdueCount);
                    string text = (openCount == 1 ? "1 open case" : openCount + " open cases") +
                                  (overdueCount > 0 ? "  \u00B7  " + overdueCount + " overdue" : "");
                    Body.Controls.Add(UiLayout.Meta(user.FullName + (user.UserId == me.UserId ? " (you)" : ""), text));
                }
            }
            FinishLayout();
        }
    }

    /// <summary>The person working on a case gives it back to the President / coordinator, with a reason.</summary>
    public class HandBackDialog : ModalDialog
    {
        private readonly Incident _incident;
        private readonly InputBox _reason = new InputBox(true);

        public HandBackDialog(Incident incident)
            : base("Hand back " + incident.IncidentId,
                   "It goes back to the " + (Routing.IsSrcCase(incident) ? "SRC President" : "Safety & Support coordinator") +
                   ", who gives it to someone else. Say why, so they know where it should go.",
                   "Hand back", 520)
        {
            _incident = incident;
            _reason.Height = Theme.S(110);
            _reason.MaxLength = 400;
            _reason.SetHint("e.g. This is a residence matter, not academic.");
            Body.Controls.Add(new Field("Reason", _reason));
            FinishLayout();
        }

        protected override bool Save()
        {
            if (_reason.Value.Trim().Length < 5)
            {
                ShowError("Please say why you're handing it back.");
                _reason.Focus();
                return false;
            }
            try
            {
                IncidentService.HandBack(_incident.IncidentId, _reason.Value, Session.CurrentUser);
            }
            catch (Exception ex)
            {
                Ui.Error(this, "hand back the case", ex);
                return false;
            }
            return true;
        }
    }

    /// <summary>
    /// Forgot password (from the login window). The app can't send emails, so the user confirms their
    /// number, email and phone; the SRC office is notified and gives them a temporary password in person.
    /// </summary>
    public class ForgotPasswordDialog : ModalDialog
    {
        private readonly InputBox _number = new InputBox();
        private readonly InputBox _email = new InputBox();
        private readonly InputBox _phone = new InputBox();

        public ForgotPasswordDialog()
            : base("Forgot your password?",
                   "Confirm your details below. The SRC office will be notified and can give you a temporary password " +
                   "in person (bring your student or staff card). You'll choose a new password when you log in with it.",
                   "Send request", 520)
        {
            Body.Controls.Add(new Field("Student / staff number", _number));
            Body.Controls.Add(new Field("Email address on your account", _email));
            Body.Controls.Add(new Field("Phone number on your account", _phone));
            FinishLayout();
        }

        protected override void OnShown(EventArgs e)
        {
            base.OnShown(e);
            _number.Focus();
        }

        protected override bool Save()
        {
            if (_number.Value.Trim().Length == 0 || _email.Value.Trim().Length == 0 || _phone.Value.Trim().Length == 0)
            {
                ShowError("Please fill in all three fields.");
                return false;
            }
            bool matched;
            try
            {
                matched = UserService.RequestPasswordReset(_number.Value, _email.Value, _phone.Value);
            }
            catch (Exception ex)
            {
                Ui.Error(this, "send the request", ex);
                return false;
            }
            if (!matched)
            {
                ShowError("Those details don't match an account. Check them, or visit the SRC office for help.");
                return false;
            }
            Ui.Info(this, "Your request has been sent to the SRC office.\n\n" +
                          "Visit the SRC office with your student or staff card to get a temporary password.");
            return true;
        }
    }

    /// <summary>Shows a newly generated temporary password to the SRC member, once, with a Copy button.</summary>
    public class TemporaryPasswordDialog : ModalDialog
    {
        private readonly string _password;

        public TemporaryPasswordDialog(User user, string password)
            : base("Temporary password for " + user.FirstName,
                   "Give this password to " + user.FullName + " (" + user.UserId + ") in person, after checking their card. " +
                   "They must choose a new password when they log in. It won't be shown again.",
                   "Done", 500)
        {
            _password = password;
            Label code = Theme.Label(password, new Font("Consolas", 20f, FontStyle.Bold), Theme.Navy);
            code.TextAlign = ContentAlignment.MiddleCenter;
            code.BackColor = Theme.GoldSoft;
            code.Height = Theme.LineHeight(code.Font) + Theme.S(24);
            code.Margin = Theme.P(0, 4, 0, 12);
            Body.Controls.Add(code);

            Button copy = Theme.Button("Copy password", Theme.ButtonKind.Secondary);
            copy.Width = Theme.S(160);
            copy.Tag = "nostretch";
            copy.Margin = Theme.P(0, 0, 0, 8);
            copy.Click += delegate
            {
                try
                {
                    Clipboard.SetText(_password);
                    copy.Text = "Copied";
                }
                catch (Exception)
                {
                    copy.Text = "Copy failed";
                }
            };
            Body.Controls.Add(copy);
            FinishLayout();
        }
    }

    /// <summary>Passes a case on to another unit or SRC officer (with a reason, recorded in the history).</summary>
    public class ForwardDialog : ModalDialog
    {
        private readonly Incident _incident;
        private readonly Dropdown _target = new Dropdown();
        private readonly List<Route> _routes = new List<Route>();
        private readonly InputBox _reason = new InputBox(true);
        private readonly WrapLabel _hint;

        public Route Target { get; private set; }

        public ForwardDialog(Incident incident)
            : base("Pass on " + incident.IncidentId,
                   "It is with " + Routing.HandlerName(incident) + ". Choose who should handle it instead. " +
                   "They are notified, and the move is recorded in the case history and the audit log.",
                   "Pass on", 540)
        {
            _incident = incident;
            // Units and the SRC handle different things: unit cases go to other units, student issues to other SRC positions.
            if (Routing.IsSrcCase(incident))
            {
                foreach (string position in SrcPositions.All)
                {
                    _routes.Add(new Route { Position = position });
                    _target.Items.Add("SRC " + position);
                }
            }
            else
            {
                foreach (string unit in Units.All)
                {
                    _routes.Add(new Route { Unit = unit });
                    _target.Items.Add(unit);
                }
            }
            Route suggested = Routing.For(incident.IncidentType);
            int select = _routes.FindIndex(r => r.Unit == suggested.Unit && r.Position == suggested.Position &&
                                                !(r.Unit == incident.HandlerUnit && r.Position == incident.HandlerPosition));
            if (select < 0) select = _routes.FindIndex(r => !(r.Unit == incident.HandlerUnit && r.Position == incident.HandlerPosition));
            _target.SelectedIndex = select < 0 ? 0 : select;
            Body.Controls.Add(new Field("Send to", _target));

            _hint = new WrapLabel("", Theme.SmallFont, Theme.Muted) { Margin = Theme.P(0, 0, 0, 12) };
            Body.Controls.Add(_hint);
            _target.SelectedIndexChanged += delegate { UpdateHint(); };
            UpdateHint();

            _reason.Height = Theme.S(100);
            _reason.MaxLength = 400;
            _reason.SetHint("Why it belongs there (optional)");
            Body.Controls.Add(new Field("Reason", _reason));
            FinishLayout();
        }

        private void UpdateHint()
        {
            Route route = _target.SelectedIndex >= 0 ? _routes[_target.SelectedIndex] : null;
            if (route == null)
            {
                _hint.Text = "";
                return;
            }
            _hint.Text = route.Unit != null ? Units.Describe(route.Unit) : "SRC portfolio: " + route.Position;
        }

        protected override bool Save()
        {
            if (_target.SelectedIndex < 0)
            {
                ShowError("Choose who should handle it.");
                return false;
            }
            Route route = _routes[_target.SelectedIndex];
            string problem;
            try
            {
                problem = IncidentService.Forward(_incident.IncidentId, route, _reason.Value, Session.CurrentUser);
            }
            catch (Exception ex)
            {
                Ui.Error(this, "pass on the case", ex);
                return false;
            }
            if (problem != null)
            {
                ShowError(problem);
                return false;
            }
            Target = route;
            return true;
        }
    }
}
