using System;
using System.Collections.Generic;
using System.Diagnostics;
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
    /// Incident Management (SRC and staff): search and filter all reports, see full details and history,
    /// contact the reporter, escalate to campus security and record status updates. All in one place.
    /// </summary>
    public class IncidentsPage : Page
    {
        private const string AllStatuses = "All statuses";
        private const string AllTypes = "All types";

        private readonly DataGridView _grid;
        private readonly Label _empty;
        private readonly Label _count;
        private readonly InputBox _search = new InputBox();
        private readonly Dropdown _statusFilter = new Dropdown();
        private readonly Dropdown _typeFilter = new Dropdown();
        private readonly Dropdown _viewFilter = new Dropdown();
        private readonly HashSet<string> _viewedLogged = new HashSet<string>();

        private const string ViewAll = "All incidents";
        private const string ViewMine = "Assigned to me";
        private const string ViewUnassigned = "Waiting to be assigned";
        private const string ViewOverdue = "Overdue (no update in 24 h)";

        /// <summary>Arguments to open the page with a view, e.g. "view:mine".</summary>
        public const string ViewMineArgument = "view:mine";
        public const string ViewOverdueArgument = "view:overdue";
        public const string ViewUnassignedArgument = "view:unassigned";
        private readonly IncidentDetailsView _details = new IncidentDetailsView();
        private readonly Dictionary<string, User> _userCache = new Dictionary<string, User>();

        private List<Incident> _incidents = new List<Incident>();
        private bool _loading;

        public IncidentsPage()
        {
            User user = Session.CurrentUser;
            Title = "Cases";
            if (Routing.SeesEverything(user))
                Subtitle = "Every student issue comes to you. Assign each one to the right portfolio; the suggestion is under \"Handled by\".";
            else if (Routing.IsCoordinator(user))
                Subtitle = "Every safety incident comes to you. Assign each one to a staff member in the right unit.";
            else
                Subtitle = "The cases given to you. Update them as you work, or hand one back if it isn't yours.";

            // Toolbar
            WrapRow tools = new WrapRow { Dock = DockStyle.Top, Padding = Theme.P(0, 0, 0, 4) };
            _viewFilter.Items.AddRange(new object[] { ViewAll, ViewMine, ViewUnassigned, ViewOverdue });
            _viewFilter.SelectedIndex = 0;
            _viewFilter.Width = Theme.S(220);
            _viewFilter.Margin = Theme.P(0, 6, 12, 10);
            _viewFilter.SelectedIndexChanged += delegate { FillGrid(null); };
            _search.Width = Theme.S(260);
            _search.Margin = Theme.P(0, 0, 12, 10);
            _search.SetHint("Search reference, type, reporter or text");
            _search.Box.TextChanged += delegate { FillGrid(null); };

            _statusFilter.Items.Add(AllStatuses);
            _statusFilter.Items.AddRange(IncidentStatus.Choosable);
            _statusFilter.SelectedIndex = 0;
            _statusFilter.Width = Theme.S(160);
            _statusFilter.Margin = Theme.P(0, 6, 12, 10);
            _statusFilter.SelectedIndexChanged += delegate { FillGrid(null); };

            _typeFilter.Items.Add(AllTypes);
            _typeFilter.Items.AddRange(IncidentTypes.Everything);
            _typeFilter.SelectedIndex = 0;
            _typeFilter.Width = Theme.S(170);
            _typeFilter.Margin = Theme.P(0, 6, 12, 10);
            _typeFilter.SelectedIndexChanged += delegate { FillGrid(null); };

            Button refresh = Theme.Button("Refresh", Theme.ButtonKind.Secondary);
            refresh.Height = Theme.S(40);
            refresh.Margin = Theme.P(0, 0, 0, 10);
            refresh.Click += delegate { Reload(SelectedId()); };

            _count = Theme.Label("", Theme.Font(9.5f), Theme.Muted);
            _count.AutoSize = true;
            _count.Margin = Theme.P(14, 12, 0, 0);

            tools.Controls.Add(_viewFilter);
            tools.Controls.Add(_search);
            tools.Controls.Add(_statusFilter);
            tools.Controls.Add(_typeFilter);
            tools.Controls.Add(refresh);
            tools.Controls.Add(_count);

            // Table
            Card gridCard = new Card { Padding = Theme.P(8) };
            _grid = GridStyle.Create();
            _grid.Dock = DockStyle.Fill;
            GridStyle.AddColumn(_grid, "Reference", "Reference", 15);
            GridStyle.AddColumn(_grid, "Type", "Type", 18);
            GridStyle.AddColumn(_grid, "With", "Department", 20);
            GridStyle.AddColumn(_grid, "Assigned", "Assigned to", 15);
            GridStyle.AddColumn(_grid, "Waiting", "Last update", 13);
            GridStyle.AddColumn(_grid, "Status", "Status", 17);
            GridStyle.UseStatusPills(_grid, "Status");
            _grid.SelectionChanged += delegate { ShowSelected(); };
            _empty = UiLayout.Empty("No incidents have been reported yet.");
            _empty.Dock = DockStyle.Fill;
            _empty.Visible = false;
            gridCard.Controls.Add(_empty);
            gridCard.Controls.Add(_grid);

            TableLayoutPanel body = UiLayout.Columns(52f, gridCard, _details);
            body.Dock = DockStyle.Fill;

            Controls.Add(body);
            Controls.Add(tools);
        }

        /// <summary>Argument to open the page filtered to a status, e.g. "status:Escalated".</summary>
        public const string StatusPrefix = "status:";

        public override void OnShown()
        {
            // Opened from the dashboard: either a status filter or a specific incident ID.
            string target = Argument as string;
            if (target == ViewMineArgument || target == ViewOverdueArgument || target == ViewUnassignedArgument)
            {
                _viewFilter.SelectedItem = target == ViewMineArgument ? ViewMine
                    : (target == ViewOverdueArgument ? ViewOverdue : ViewUnassigned);
                target = null;
            }
            else if (target != null && target.StartsWith(StatusPrefix))
            {
                string status = target.Substring(StatusPrefix.Length);
                int index = _statusFilter.Items.IndexOf(status);
                if (index > 0)
                {
                    _loading = true;
                    _statusFilter.SelectedIndex = index;
                    _loading = false;
                }
                target = null;
            }
            Reload(target);
        }

        private string SelectedId()
        {
            Incident incident = SelectedIncident();
            return incident == null ? null : incident.IncidentId;
        }

        private Incident SelectedIncident()
        {
            return _grid.SelectedRows.Count > 0 ? _grid.SelectedRows[0].Tag as Incident : null;
        }

        private void Reload(string selectId)
        {
            try
            {
                _incidents = IncidentService.GetVisibleTo(Session.CurrentUser);
            }
            catch (Exception ex)
            {
                Ui.Error(this, "load the incidents", ex);
                _incidents = new List<Incident>();
            }
            _userCache.Clear();
            FillGrid(selectId);
        }

        private void FillGrid(string selectId)
        {
            if (selectId == null) selectId = SelectedId();

            string query = _search.Value.Trim();
            string status = _statusFilter.SelectedIndex > 0 ? _statusFilter.SelectedItem.ToString() : null;
            string type = _typeFilter.SelectedIndex > 0 ? _typeFilter.SelectedItem.ToString() : null;

            IEnumerable<Incident> shown = _incidents;
            string view = _viewFilter.SelectedItem as string;
            string me = Session.CurrentUser.UserId;
            if (view == ViewMine) shown = shown.Where(i => Routing.IsWorkingOn(Session.CurrentUser, i));
            else if (view == ViewUnassigned) shown = shown.Where(i => i.AssignedTo == null && !i.SentToDepartment && !i.IsFinished);
            else if (view == ViewOverdue) shown = shown.Where(i => i.IsOverdue);
            if (status != null) shown = shown.Where(i => i.Status == status);
            if (type != null) shown = shown.Where(i => i.IncidentType == type);
            if (query.Length > 0)
            {
                shown = shown.Where(i =>
                    Matches(i.IncidentId, query) || Matches(i.IncidentType, query) || Matches(i.Location, query) ||
                    Matches(i.ReporterUserId, query) || Matches(i.Description, query) || Matches(i.AssignedToName, query) || Matches(Routing.HandlerName(i), query) ||
                    (i.IsAnonymous && Matches("Anonymous", query)));
            }
            List<Incident> list = shown.ToList();

            _loading = true;
            _grid.Rows.Clear();
            int selectIndex = -1;
            foreach (Incident incident in list)
            {
                int index = _grid.Rows.Add(incident.IncidentId, incident.IsSos ? "SOS" : incident.IncidentType,
                    Routing.HandlerName(incident),
                    incident.AssignedToName ?? (incident.SentToDepartment ? "Whole department" : "Not yet"),
                    incident.IsFinished ? "\u2013" : (incident.IsOverdue ? "\u26A0 " : "") + incident.WaitingText,
                    incident.Status);
                _grid.Rows[index].Tag = incident;
                if (incident.IsOverdue)
                {
                    DataGridViewCell waiting = _grid.Rows[index].Cells["Waiting"];
                    waiting.Style.ForeColor = Theme.Warning;
                    waiting.Style.Font = Theme.SemiBold(10f);
                }
                if (incident.IsSos)
                {
                    // SOS requests stand out in red.
                    _grid.Rows[index].DefaultCellStyle.ForeColor = Theme.Danger;
                    _grid.Rows[index].DefaultCellStyle.Font = Theme.SemiBold(10f);
                }
                if (incident.IncidentId == selectId) selectIndex = index;
            }
            _loading = false;

            int open = _incidents.Count(i => !i.IsFinished);
            int overdue = _incidents.Count(i => i.IsOverdue);
            _count.Text = list.Count + " shown  \u00B7  " + open + " open  \u00B7  " + overdue + " overdue";

            _empty.Text = _incidents.Count == 0 ? "Nothing has been sent to you yet." : "No cases match these filters.";
            _empty.Visible = list.Count == 0;
            _grid.Visible = list.Count > 0;

            if (list.Count > 0)
            {
                if (selectIndex < 0) selectIndex = 0;
                _loading = true;
                _grid.ClearSelection();
                _grid.CurrentCell = _grid.Rows[selectIndex].Cells[0];
                _grid.Rows[selectIndex].Selected = true;
                _loading = false;
            }
            ShowSelected();
        }

        private static bool Matches(string text, string query)
        {
            return text != null && text.IndexOf(query, StringComparison.OrdinalIgnoreCase) >= 0;
        }

        private User Reporter(Incident incident)
        {
            if (incident.IsAnonymous || string.IsNullOrEmpty(incident.ReporterUserId)) return null;
            User user;
            if (!_userCache.TryGetValue(incident.ReporterUserId, out user))
            {
                try
                {
                    user = UserService.GetById(incident.ReporterUserId);
                }
                catch (Exception)
                {
                    user = null;
                }
                _userCache[incident.ReporterUserId] = user;
            }
            return user;
        }

        private void ShowSelected()
        {
            if (_loading) return;
            Incident incident = SelectedIncident();
            if (incident == null)
            {
                _details.ShowMessage(_incidents.Count == 0
                    ? "Reports will appear here as students submit them."
                    : "Select an incident to see its details.");
                return;
            }

            if (_viewedLogged.Add(incident.IncidentId))
            {
                AuditService.Log(AuditActions.ViewedIncident, incident.IncidentId, null);
            }

            User reporter = Reporter(incident);
            string reporterText = incident.IsAnonymous
                ? "Anonymous"
                : (reporter != null
                    ? reporter.FullName + " (" + reporter.UserId + ")" + (incident.IsSos ? "  \u00B7  " + reporter.PhoneNumber : "")
                    : incident.ReporterUserId);

            List<IncidentReview> history;
            try
            {
                history = IncidentService.GetReviews(incident.IncidentId);
            }
            catch (Exception)
            {
                history = new List<IncidentReview>();
            }

            _details.ShowIncident(incident, reporterText, history, BuildActions(incident, reporter));
        }

        // ---- Actions ------------------------------------------------------------------------------

        private List<Control> BuildActions(Incident incident, User reporter)
        {
            List<Control> controls = new List<Control>();
            bool finished = incident.Status == IncidentStatus.Solved || incident.Status == IncidentStatus.Closed;
            User me = Session.CurrentUser;

            WrapRow buttons = new WrapRow { Margin = Theme.P(0, 6, 0, 6) };

            Button update = ActionButton("Update status", Theme.ButtonKind.Primary);
            update.Click += delegate { UpdateStatus(incident); };
            buttons.Controls.Add(update);

            // Work is handed out by the head of the unit (or the SRC President), not taken by staff themselves.
            if (Routing.CanAssign(me, incident))
            {
                bool mine = incident.AssignedTo == me.UserId;
                bool assigned = incident.AssignedTo != null || incident.SentToDepartment;
                Button assign = ActionButton(!assigned ? "Assign" : (mine ? "Assigned to me" : "Reassign"),
                    Theme.ButtonKind.Secondary);
                assign.Click += delegate { AssignIncident(incident); };
                buttons.Controls.Add(assign);
            }

            Button messages = ActionButton("Messages", Theme.ButtonKind.Secondary);
            try
            {
                int unread = MessageService.CountUnreadInThread(incident.IncidentId, false);
                if (unread > 0) messages.Text = "Messages (" + unread + ")";
            }
            catch (Exception)
            {
                // The count is a nice-to-have.
            }
            string threadId = incident.IncidentId;
            messages.Click += delegate { Navigate(ShellForm.MessagesKey, threadId); };
            buttons.Controls.Add(messages);

            Button contact = ActionButton("Contact", Theme.ButtonKind.Secondary);
            contact.Enabled = reporter != null;
            contact.Click += delegate { ContactReporter(incident, reporter); };
            buttons.Controls.Add(contact);

            // The person working on it can hand it back if it belongs to another department.
            if (Routing.IsWorkingOn(me, incident) && !Routing.CanAssign(me, incident) && !finished)
            {
                Button handBack = ActionButton("Hand back", Theme.ButtonKind.Secondary);
                handBack.Click += delegate { HandBack(incident); };
                buttons.Controls.Add(handBack);
            }

            controls.Add(buttons);

            if (!Routing.CanAssign(me, incident) && incident.AssignedTo == null && !incident.SentToDepartment && !finished)
            {
                controls.Add(new WrapLabel(Routing.IsSrcCase(incident)
                        ? "Not assigned yet. The SRC President assigns it."
                        : "Not assigned yet. The Safety & Support coordinator assigns it.",
                    Theme.SmallFont, Theme.Muted) { Margin = Theme.P(0, 0, 0, 8) });
            }
            if (incident.IsAnonymous)
            {
                controls.Add(new WrapLabel("Anonymous report: use Messages. The reporter reads and replies with their tracking code, without revealing who they are.",
                    Theme.SmallFont, Theme.Muted) { Margin = Theme.P(0, 0, 0, 8) });
            }
            controls.Add(new Divider());
            return controls;
        }

        /// <summary>All action buttons are the same size so they line up neatly.</summary>
        private static Button ActionButton(string text, Theme.ButtonKind kind)
        {
            Button button = Theme.Button(text, kind);
            button.Width = Theme.S(140);
            button.Height = Theme.S(42);
            button.Margin = Theme.P(0, 0, 10, 10);
            return button;
        }

        private void HandBack(Incident incident)
        {
            using (HandBackDialog dialog = new HandBackDialog(incident))
            {
                if (dialog.ShowDialog(this) != DialogResult.OK) return;
            }
            Toast.Success(this, incident.IncidentId + " handed back");
            BeginInvoke((MethodInvoker)delegate { Reload(null); });
        }

        private void ForwardIncident(Incident incident)
        {
            using (ForwardDialog dialog = new ForwardDialog(incident))
            {
                if (dialog.ShowDialog(this) != DialogResult.OK) return;
                Toast.Success(this, incident.IncidentId + " passed on to " + dialog.Target.Name);
            }
            string id = incident.IncidentId;
            BeginInvoke((MethodInvoker)delegate { Reload(id); });
        }

        private void AssignIncident(Incident incident)
        {
            using (AssignDialog dialog = new AssignDialog(incident))
            {
                if (dialog.ShowDialog(this) != DialogResult.OK) return;
                Toast.Success(this, dialog.AssignedName == null
                    ? incident.IncidentId + " is now unassigned"
                    : incident.IncidentId + " assigned to " + dialog.AssignedName);
            }
            string id = incident.IncidentId;
            BeginInvoke((MethodInvoker)delegate { Reload(id); });
        }

        private void UpdateStatus(Incident incident)
        {
            using (UpdateIncidentDialog dialog = new UpdateIncidentDialog(incident))
            {
                if (dialog.ShowDialog(this) != DialogResult.OK) return;
                Toast.Success(this, incident.IncidentId + " updated: " + dialog.NewStatus);
            }
            string id = incident.IncidentId;
            BeginInvoke((MethodInvoker)delegate { Reload(id); });
        }

        private void ContactReporter(Incident incident, User reporter)
        {
            if (reporter == null) return;

            string details =
                reporter.FullName + " (" + reporter.UserId + ")\n" +
                "Email: " + reporter.Email + "\n" +
                "Phone: " + reporter.PhoneNumber + "\n\n" +
                "Open a new email to this student about " + incident.IncidentId + "?";

            if (!Ui.Confirm(this, details)) return;

            string subject = Uri.EscapeDataString("SRC follow-up on your report " + incident.IncidentId);
            try
            {
                Process.Start("mailto:" + reporter.Email + "?subject=" + subject);
            }
            catch (Exception)
            {
                Ui.Warn(this, "No email program is set up on this computer. Please email " + reporter.Email + " directly.");
            }
        }

        private void Escalate(Incident incident)
        {
            if (!Ui.Confirm(this, "Escalate " + incident.IncidentId + " (" + incident.IncidentType + ") to campus security?"))
            {
                return;
            }
            try
            {
                IncidentService.Escalate(incident.IncidentId, Session.CurrentUser.UserId);
            }
            catch (Exception ex)
            {
                Ui.Error(this, "escalate the incident", ex);
                return;
            }
            Toast.Success(this, incident.IncidentId + " escalated to campus security");
            // Reload after this click has finished: the button that was clicked is replaced by the reload.
            string id = incident.IncidentId;
            BeginInvoke((MethodInvoker)delegate { Reload(id); });
        }
    }
}
