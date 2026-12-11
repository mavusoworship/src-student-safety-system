using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;
using System.Windows.Forms;
using SRC_Form.Helpers;
using SRC_Form.Models;
using SRC_Form.Services;
using SRC_Form.UI;

namespace SRC_Form.Pages
{
    /// <summary>
    /// Manage Users (SRC members only): approve or decline requests for Staff / SRC access,
    /// and change anyone's role (e.g. when an SRC member's term ends).
    /// </summary>
    public class UsersPage : Page
    {
        private readonly Card _requestsCard;
        private readonly VStack _requests;
        private readonly Label _requestsTitle;
        private readonly DataGridView _grid;
        private readonly InputBox _search = new InputBox();
        private readonly Button _changeRole;
        private readonly Button _resetPassword;
        private List<User> _users = new List<User>();

        public UsersPage()
        {
            bool unitHead = Routing.IsCoordinator(Session.CurrentUser);
            Title = unitHead ? "Our staff" : "Manage Users";
            Subtitle = unitHead
                ? "Approve people asking to join a unit, choose their unit and look after staff accounts."
                : "Approve SRC requests, give SRC positions and help students with their accounts. University staff are managed by their unit.";

            // ---- Waiting for approval -----------------------------------------------------------
            _requestsCard = new Card { Dock = DockStyle.Top, Padding = Theme.P(24, 18, 12, 12) };
            _requestsTitle = Theme.CardTitle("Waiting for you");
            _requestsTitle.Dock = DockStyle.Top;
            _requests = new VStack { Dock = DockStyle.Fill, BackColor = Theme.Surface, Padding = Theme.P(0, 0, 12, 0) };
            _requestsCard.Controls.Add(_requests);
            _requestsCard.Controls.Add(_requestsTitle);

            Panel gap = new Panel { Dock = DockStyle.Top, Height = Theme.S(20) };

            // ---- All users ----------------------------------------------------------------------
            Panel toolbar = new Panel { Dock = DockStyle.Top, Height = Theme.S(56), Padding = Theme.P(0, 0, 0, 14) };
            HStack tools = new HStack { Dock = DockStyle.Fill };
            Label allTitle = Theme.CardTitle(unitHead ? "Our staff" : "Students and SRC");
            allTitle.AutoSize = true;
            allTitle.Margin = Theme.P(0, 4, 20, 0);
            _search.Width = Theme.S(300);
            _search.SetHint("Search name, number or email");
            _search.Box.TextChanged += delegate { FillGrid(); };
            tools.Controls.Add(allTitle);
            tools.Controls.Add(_search);
            toolbar.Controls.Add(tools);

            _changeRole = Theme.Button("Change role", Theme.ButtonKind.Primary);
            _changeRole.Dock = DockStyle.Right;
            _changeRole.Width = Theme.S(150);
            _changeRole.Click += delegate { ChangeRole(); };
            Panel toolGap = new Panel { Dock = DockStyle.Right, Width = Theme.S(10) };
            _resetPassword = Theme.Button("Reset password", Theme.ButtonKind.Secondary);
            _resetPassword.Dock = DockStyle.Right;
            _resetPassword.Width = Theme.S(160);
            _resetPassword.Click += delegate { ResetPassword(SelectedUser()); };
            toolbar.Controls.Add(_resetPassword);
            toolbar.Controls.Add(toolGap);
            toolbar.Controls.Add(_changeRole);

            Card gridCard = new Card { Dock = DockStyle.Fill, Padding = Theme.P(8), Margin = Padding.Empty };
            _grid = GridStyle.Create();
            _grid.Dock = DockStyle.Fill;
            GridStyle.AddColumn(_grid, "Name", "Name", 26);
            GridStyle.AddColumn(_grid, "Number", "Student / staff no.", 18);
            GridStyle.AddColumn(_grid, "Email", "Email", 30);
            GridStyle.AddColumn(_grid, "Role", "Role", 14);
            GridStyle.AddColumn(_grid, "Since", "Member since", 14);
            _grid.SelectionChanged += delegate { UpdateButtons(); };
            _grid.CellDoubleClick += delegate (object s, DataGridViewCellEventArgs e) { if (e.RowIndex >= 0) ChangeRole(); };
            gridCard.Controls.Add(_grid);

            // Docking order: the control added last is placed first (top).
            Controls.Add(gridCard);
            Controls.Add(toolbar);
            Controls.Add(gap);
            Controls.Add(_requestsCard);
        }

        public override void OnShown()
        {
            Reload();
        }

        private void Reload()
        {
            try
            {
                // The SRC manages students and SRC members; a unit head manages their own unit's staff.
                _users = UserService.GetAll().FindAll(u => Routing.ManagesUser(Session.CurrentUser, u));
            }
            catch (Exception ex)
            {
                Ui.Error(this, "load the users", ex);
                _users = new List<User>();
            }
            FillRequests();
            FillGrid();
        }

        // ---- Requests -------------------------------------------------------------------------

        private void FillRequests()
        {
            List<User> pending = _users.Where(u => u.HasPendingRequest)
                .OrderBy(u => u.RequestedAt ?? u.CreatedAt).ToList();
            List<User> resets = _users.Where(u => u.PasswordResetRequestedAt.HasValue)
                .OrderBy(u => u.PasswordResetRequestedAt).ToList();

            _requests.SuspendLayout();
            while (_requests.Controls.Count > 0)
            {
                Control old = _requests.Controls[0];
                _requests.Controls.RemoveAt(0);
                old.Dispose();
            }

            int waiting = pending.Count + resets.Count;
            _requestsTitle.Text = waiting == 0 ? "Waiting for you" : "Waiting for you (" + waiting + ")";

            int rowsHeight;
            int rowCount = waiting;
            if (waiting == 0)
            {
                Label empty = Theme.Label("Nothing right now. Staff/SRC sign-ups and password reset requests appear here.",
                    Theme.Font(10f), Theme.Muted);
                empty.Margin = Theme.P(0, 4, 0, 8);
                _requests.Controls.Add(empty);
                rowsHeight = empty.Height + empty.Margin.Vertical;
            }
            else
            {
                rowsHeight = 0;
                foreach (User user in pending)
                {
                    Control row = RequestRow(user);
                    _requests.Controls.Add(row);
                    rowsHeight += row.Height + row.Margin.Vertical;
                }
                foreach (User user in resets)
                {
                    Control row = ResetRow(user);
                    _requests.Controls.Add(row);
                    rowsHeight += row.Height + row.Margin.Vertical;
                }
            }
            _requests.ResumeLayout(true);
            _requests.StretchChildren();

            // Show up to three requests at once; the list scrolls if there are more.
            int oneRow = rowCount == 0 ? rowsHeight : rowsHeight / rowCount;
            int visible = Math.Min(rowsHeight, oneRow * 3);
            _requestsCard.Height = _requestsCard.Padding.Vertical + _requestsTitle.Height + visible + Theme.S(6);
        }

        private Control RequestRow(User user)
        {
            Panel row = new Panel { Height = Theme.S(64), Margin = Theme.P(0, 0, 0, 4), BackColor = Theme.SurfaceAlt, Padding = Theme.P(14, 8, 10, 8) };

            Button approve = Theme.Button("Approve", Theme.ButtonKind.Primary);
            approve.Dock = DockStyle.Right;
            approve.Width = Theme.S(110);
            approve.Click += delegate { Decide(user, true); };
            Button decline = Theme.Button("Decline", Theme.ButtonKind.Danger);
            decline.Dock = DockStyle.Right;
            decline.Width = Theme.S(100);
            decline.Click += delegate { Decide(user, false); };
            Panel gap = new Panel { Dock = DockStyle.Right, Width = Theme.S(10), BackColor = Color.Transparent };

            Label name = Theme.Label(user.FullName + "  \u00B7  " + user.UserId, Theme.SemiBold(10.5f), Theme.Text);
            name.Dock = DockStyle.Top;
            string when = user.RequestedAt.HasValue ? DashboardPage.Friendly(user.RequestedAt.Value) : "";
            Label detail = Theme.Label("Asked for " + Roles.DisplayName(user.RequestedRole) + " access " + when +
                                       "  \u00B7  " + user.Email + "  \u00B7  " + user.PhoneNumber,
                Theme.Font(9.5f), Theme.Muted);
            detail.Dock = DockStyle.Top;

            row.Controls.Add(detail);
            row.Controls.Add(name);
            row.Controls.Add(decline);
            row.Controls.Add(gap);
            row.Controls.Add(approve);
            row.Height = Math.Max(Theme.S(60), row.Padding.Vertical + name.Height + detail.Height);
            return row;
        }

        private Control ResetRow(User user)
        {
            Panel row = new Panel { Height = Theme.S(64), Margin = Theme.P(0, 0, 0, 4), BackColor = Theme.WarningSoft, Padding = Theme.P(14, 8, 10, 8) };
            Button reset = Theme.Button("Reset password", Theme.ButtonKind.Primary);
            reset.Dock = DockStyle.Right;
            reset.Width = Theme.S(150);
            reset.Click += delegate { ResetPassword(user); };
            Label name = Theme.Label(user.FullName + "  \u00B7  " + user.UserId, Theme.SemiBold(10.5f), Theme.Text);
            name.Dock = DockStyle.Top;
            Label detail = Theme.Label("Forgot their password, asked " + DashboardPage.Friendly(user.PasswordResetRequestedAt.Value) +
                                       ". Check their card before giving a temporary password.", Theme.Font(9.5f), Theme.Muted);
            detail.Dock = DockStyle.Top;
            row.Controls.Add(detail);
            row.Controls.Add(name);
            row.Controls.Add(reset);
            row.Height = Math.Max(Theme.S(60), row.Padding.Vertical + name.Height + detail.Height);
            return row;
        }

        private void ResetPassword(User user)
        {
            if (user == null) return;
            if (user.UserId == Session.CurrentUser.UserId)
            {
                Ui.Info(this, "To change your own password, use Profile & Privacy.");
                return;
            }
            if (!Ui.Confirm(this, "Give " + user.FullName + " (" + user.UserId + ") a temporary password?\n\n" +
                                  "Only do this after checking their student or staff card. Their old password stops working.")) return;

            string temporary;
            try
            {
                temporary = UserService.ResetPassword(user.UserId);
            }
            catch (Exception ex)
            {
                Ui.Error(this, "reset the password", ex);
                return;
            }
            using (TemporaryPasswordDialog dialog = new TemporaryPasswordDialog(user, temporary))
            {
                dialog.ShowDialog(this);
            }
            BeginInvoke((MethodInvoker)delegate { Reload(); });
        }

        private void Decide(User user, bool approve)
        {
            if (approve)
            {
                // Approving needs a position (SRC) or unit (Staff), so it goes through the role dialog.
                using (ChangeRoleDialog dialog = new ChangeRoleDialog(user, true))
                {
                    if (dialog.ShowDialog(this) != DialogResult.OK) return;
                    Toast.Success(this, user.FirstName + " is now " + dialog.NewTitle);
                }
                BeginInvoke((MethodInvoker)delegate { Reload(); });
                return;
            }

            string role = Roles.DisplayName(user.RequestedRole);
            if (!Ui.Confirm(this, "Decline " + user.FullName + "'s request for " + role + " access?\n\nThey will stay a student.")) return;

            string problem;
            try
            {
                problem = UserService.DeclineRequest(user.UserId, Session.CurrentUser.UserId);
            }
            catch (Exception ex)
            {
                Ui.Error(this, "decline the request", ex);
                return;
            }

            if (problem != null) Ui.Warn(this, problem);
            else Toast.Success(this, "Request declined");
            // Rebuild after the click finishes: the clicked button belongs to the row being removed.
            BeginInvoke((MethodInvoker)delegate { Reload(); });
        }

        // ---- All users ------------------------------------------------------------------------

        private void FillGrid()
        {
            string selectedId = SelectedUser() == null ? null : SelectedUser().UserId;
            string query = _search.Value.Trim();
            IEnumerable<User> shown = _users;
            if (query.Length > 0)
            {
                shown = shown.Where(u => Matches(u.FullName, query) || Matches(u.UserId, query) ||
                                         Matches(u.Email, query) || Matches(Routing.TitleOf(u), query));
            }

            _grid.Rows.Clear();
            int select = -1;
            foreach (User user in shown)
            {
                string role = Routing.TitleOf(user) + (user.HasPendingRequest ? "  (request pending)" : "");
                int index = _grid.Rows.Add(user.FullName, user.UserId, user.Email, role,
                    user.CreatedAt == DateTime.MinValue ? "" : user.CreatedAt.ToString("d MMM yyyy"));
                _grid.Rows[index].Tag = user;
                if (user.UserId == selectedId) select = index;
            }

            _grid.ClearSelection();
            if (select >= 0)
            {
                _grid.CurrentCell = _grid.Rows[select].Cells[0];
                _grid.Rows[select].Selected = true;
            }
            UpdateButtons();
        }

        private static bool Matches(string text, string query)
        {
            return text != null && text.IndexOf(query, StringComparison.OrdinalIgnoreCase) >= 0;
        }

        private User SelectedUser()
        {
            return _grid.SelectedRows.Count > 0 ? _grid.SelectedRows[0].Tag as User : null;
        }

        private void UpdateButtons()
        {
            User user = SelectedUser();
            _changeRole.Enabled = user != null && user.UserId != Session.CurrentUser.UserId;
            _resetPassword.Enabled = _changeRole.Enabled;
        }

        private void ChangeRole()
        {
            User user = SelectedUser();
            if (user == null) return;
            if (user.UserId == Session.CurrentUser.UserId)
            {
                Ui.Info(this, "You can't change your own role. Ask another SRC member.");
                return;
            }

            using (ChangeRoleDialog dialog = new ChangeRoleDialog(user, false))
            {
                if (dialog.ShowDialog(this) != DialogResult.OK) return;
                Toast.Success(this, user.FirstName + " is now " + dialog.NewTitle);
            }
            BeginInvoke((MethodInvoker)delegate { Reload(); });
        }
    }

    /// <summary>
    /// Change one user's role, or approve their access request. SRC members get a position and
    /// Staff get the unit they work in, which decides which cases they see.
    /// </summary>
    public class ChangeRoleDialog : ModalDialog
    {
        private const string StudentChip = "Student";
        private const string StaffChip = "Unit staff";
        private const string SrcChip = "SRC member";

        private readonly User _user;
        private readonly bool _approving;
        private readonly ChipGroup _roles;
        private readonly Dropdown _position = new Dropdown();
        private readonly Dropdown _unit = new Dropdown();
        private readonly Field _positionField;
        private readonly Field _unitField;
        private readonly WrapLabel _help;
        private readonly bool _unitManager;

        public string NewRole { get; private set; }

        /// <summary>"SRC Academic Affairs Officer", "staff at Protection Services" or "a student".</summary>
        public string NewTitle { get; private set; }

        public ChangeRoleDialog(User user, bool approving)
            : base(approving ? "Approve " + user.FirstName : "Change role",
                   approving
                       ? user.FullName + " (" + user.UserId + ") asked for " + Roles.DisplayName(user.RequestedRole) +
                         " access. Choose their " + (user.RequestedRole == Roles.Src ? "SRC position" : "unit") +
                         ": it decides which cases they see."
                       : "Choose what " + user.FullName + " (" + user.UserId + ") does in SRC Safety.",
                   approving ? "Approve" : "Save", 540)
        {
            _user = user;
            _approving = approving;

            // The SRC and the university units manage their own people only.
            _unitManager = Routing.IsCoordinator(Session.CurrentUser);
            _roles = new ChipGroup(_unitManager ? new[] { StudentChip, StaffChip } : new[] { StudentChip, SrcChip }, 140);
            string role = approving ? user.RequestedRole : user.Role;
            _roles.Selected = role == Roles.Src ? SrcChip : role == Roles.Staff ? StaffChip : StudentChip;
            _roles.SelectionChanged += delegate { RoleChanged(); };
            if (!approving) Body.Controls.Add(new Field("Role", _roles));

            _position.Items.AddRange(SrcPositions.All);
            if (!string.IsNullOrEmpty(user.Position)) _position.SelectedItem = user.Position;
            _positionField = new Field("SRC position", _position);

            _unit.Items.AddRange(Units.All);
            string currentUnit = approving ? user.RequestedUnit : user.Unit;
            if (!string.IsNullOrEmpty(currentUnit)) _unit.SelectedItem = currentUnit;
            _unitField = new Field("Unit", _unit);

            _help = new WrapLabel("", Theme.Font(9.5f), Theme.Muted) { Margin = Theme.P(0, 0, 0, 10) };
            Body.Controls.Add(_help);
            _position.SelectedIndexChanged += delegate { UpdateHelp(); };
            _unit.SelectedIndexChanged += delegate { UpdateHelp(); };

            if (!approving && user.HasPendingRequest)
            {
                Body.Controls.Add(new WrapLabel(
                    "This person has a pending request for " + Roles.DisplayName(user.RequestedRole) +
                    " access. Saving a role here also closes that request.",
                    Theme.Font(9.5f), Theme.Warning) { Margin = Theme.P(0, 0, 0, 10) });
            }
            RoleChanged();
            FinishLayout();
        }

        private string ChosenRole
        {
            get
            {
                string chip = _roles.Selected;
                if (chip == SrcChip) return Roles.Src;
                if (chip == StaffChip) return Roles.Staff;
                if (chip == StudentChip) return Roles.Student;
                return null;
            }
        }

        private void RoleChanged()
        {
            // Only the field that applies is in the dialog (so the window fits its content).
            Body.Controls.Remove(_positionField);
            Body.Controls.Remove(_unitField);
            Control field = ChosenRole == Roles.Src ? _positionField : ChosenRole == Roles.Staff ? (Control)_unitField : null;
            if (field != null)
            {
                Body.Controls.Add(field);
                Body.Controls.SetChildIndex(field, Body.Controls.IndexOf(_help));
            }
            UpdateHelp();
            if (IsHandleCreated) FitWindow();
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                // The field that isn't shown is not in Controls, so it isn't disposed with the dialog.
                _positionField.Dispose();
                _unitField.Dispose();
            }
            base.Dispose(disposing);
        }

        private void UpdateHelp()
        {
            string role = ChosenRole;
            if (role == Roles.Src)
            {
                string position = _position.SelectedItem as string;
                if (position == null) _help.Text = "Each SRC position handles its own student issues.";
                else if (SrcPositions.IsSenior(position)) _help.Text = "Sees every case, receives overdue cases and handles reports made by SRC members.";
                else _help.Text = "Sees the student issues sent to the " + position + ". Can also post alerts and manage SRC accounts.";
            }
            else if (role == Roles.Staff)
            {
                string unit = _unit.SelectedItem as string;
                _help.Text = unit == null ? "Unit staff only see their own unit's cases." : unit + " handles: " + Units.Describe(unit) + ".";
            }
            else
            {
                _help.Text = _unitManager
                    ? "Removes them from the units. They keep a student account."
                    : "Students report incidents and issues, follow them and read alerts.";
            }
            _help.FitHeight();
        }

        protected override bool Save()
        {
            string role = ChosenRole;
            if (role == null)
            {
                ShowError("Please choose a role.");
                return false;
            }
            string position = _position.SelectedItem as string;
            string unit = _unit.SelectedItem as string;

            string problem;
            try
            {
                problem = _approving
                    ? UserService.ApproveRequest(_user.UserId, Session.CurrentUser.UserId, position, unit)
                    : UserService.ChangeRole(_user.UserId, role, Session.CurrentUser.UserId, position, unit);
            }
            catch (Exception ex)
            {
                Ui.Error(this, _approving ? "approve the request" : "change the role", ex);
                return false;
            }
            if (problem != null)
            {
                ShowError(problem);
                return false;
            }
            NewRole = role;
            if (role == Roles.Src) NewTitle = "SRC " + position;
            else if (role == Roles.Staff) NewTitle = "staff at " + unit;
            else NewTitle = "a student";
            return true;
        }
    }
}
