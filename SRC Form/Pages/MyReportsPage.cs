using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows.Forms;
using SRC_Form.Helpers;
using SRC_Form.Models;
using SRC_Form.Services;
using SRC_Form.UI;

namespace SRC_Form.Pages
{
    /// <summary>Lets a user follow up on the reports they made (with their name attached).</summary>
    public class MyReportsPage : Page
    {
        private readonly DataGridView _grid;
        private readonly Label _empty;
        private readonly InputBox _search = new InputBox();
        private readonly IncidentDetailsView _details = new IncidentDetailsView();
        private List<Incident> _incidents = new List<Incident>();
        private bool _loading;

        public MyReportsPage()
        {
            Title = "My Reports";
            Subtitle = "Follow the progress of the incidents you reported.";

            Banner note = new Banner(Theme.Icons.Info,
                "Anonymous reports aren't linked to your account, so they don't appear here. To follow one up, click \"Track an anonymous report\" and enter its reference number and tracking code.",
                Theme.Info, Theme.InfoSoft, 50) { Dock = DockStyle.Top };

            // Toolbar
            Panel toolbar = new Panel { Dock = DockStyle.Top, Height = Theme.S(58), Padding = Theme.P(0, 8, 0, 8) };
            HStack tools = new HStack { Dock = DockStyle.Fill };
            _search.Width = Theme.S(340);
            _search.Margin = Theme.P(0, 0, 12, 0);
            _search.SetHint("Search by reference, type or status");
            _search.Box.TextChanged += delegate { FillGrid(); };
            Button refresh = Theme.Button("Refresh", Theme.ButtonKind.Secondary);
            refresh.Height = Theme.S(40);
            refresh.Click += delegate { OnShown(); };
            Button report = Theme.Button("Report an incident", Theme.ButtonKind.Gold);
            report.Height = Theme.S(40);
            report.Width = Theme.S(180);
            report.Margin = Theme.P(12, 0, 0, 0);
            report.Click += delegate { Navigate(ShellForm.ReportKey); };
            Button track = Theme.Button("Track an anonymous report", Theme.ButtonKind.Secondary);
            track.Height = Theme.S(40);
            track.Width = Theme.S(230);
            track.Margin = Theme.P(12, 0, 0, 0);
            track.Click += delegate
            {
                using (TrackReportDialog dialog = new TrackReportDialog())
                {
                    dialog.ShowDialog(this);
                }
            };
            tools.Controls.Add(_search);
            tools.Controls.Add(refresh);
            tools.Controls.Add(report);
            tools.Controls.Add(track);
            toolbar.Controls.Add(tools);

            // Table
            Card gridCard = new Card { Padding = Theme.P(8) };
            _grid = GridStyle.Create();
            _grid.Dock = DockStyle.Fill;
            GridStyle.AddColumn(_grid, "Reference", "Reference", 22);
            GridStyle.AddColumn(_grid, "Type", "Type", 28);
            GridStyle.AddColumn(_grid, "Date", "Happened on", 25);
            GridStyle.AddColumn(_grid, "Status", "Status", 25);
            GridStyle.UseStatusPills(_grid, "Status");
            _grid.SelectionChanged += delegate { ShowSelected(); };
            _empty = UiLayout.Empty("You haven't reported anything with your name yet.");
            _empty.Dock = DockStyle.Fill;
            _empty.Visible = false;
            gridCard.Controls.Add(_empty);
            gridCard.Controls.Add(_grid);

            TableLayoutPanel body = UiLayout.Columns(56f, gridCard, _details);
            body.Dock = DockStyle.Fill;
            body.Margin = Padding.Empty;

            Controls.Add(body);
            Controls.Add(toolbar);
            Controls.Add(note);
        }

        public override void OnShown()
        {
            try
            {
                _incidents = IncidentService.GetForReporter(Session.CurrentUser.UserId);
            }
            catch (Exception ex)
            {
                Ui.Error(this, "load your reports", ex);
                _incidents = new List<Incident>();
            }
            FillGrid();
        }

        private void FillGrid()
        {
            string query = _search.Value.Trim();
            IEnumerable<Incident> shown = _incidents;
            if (query.Length > 0)
            {
                shown = shown.Where(i =>
                    Matches(i.IncidentId, query) || Matches(i.IncidentType, query) || Matches(i.Location, query) ||
                    Matches(i.Status, query) || Matches(i.Description, query));
            }

            _loading = true;
            _grid.Rows.Clear();
            foreach (Incident incident in shown)
            {
                int index = _grid.Rows.Add(incident.IncidentId, incident.IncidentType,
                    incident.IncidentDate.ToString("d MMM yyyy"), incident.Status);
                _grid.Rows[index].Tag = incident;
            }
            _loading = false;

            _empty.Text = _incidents.Count == 0
                ? "You haven't reported anything with your name yet."
                : "No reports match your search.";
            _empty.Visible = _grid.Rows.Count == 0;
            _grid.Visible = _grid.Rows.Count > 0;

            if (_grid.Rows.Count > 0)
            {
                // Opened from the dashboard with a specific report: select it (only the first time).
                int index = 0;
                string target = Argument as string;
                if (target != null)
                {
                    for (int i = 0; i < _grid.Rows.Count; i++)
                    {
                        Incident row = _grid.Rows[i].Tag as Incident;
                        if (row != null && row.IncidentId == target) index = i;
                    }
                    Argument = null;
                }
                _loading = true;
                _grid.ClearSelection();
                _grid.CurrentCell = _grid.Rows[index].Cells[0];
                _grid.Rows[index].Selected = true;
                _loading = false;
            }
            ShowSelected();
        }

        private static bool Matches(string text, string query)
        {
            return text != null && text.IndexOf(query, StringComparison.OrdinalIgnoreCase) >= 0;
        }

        private void ShowSelected()
        {
            if (_loading) return;
            Incident incident = _grid.SelectedRows.Count > 0 ? _grid.SelectedRows[0].Tag as Incident : null;
            if (incident == null)
            {
                _details.ShowMessage(_incidents.Count == 0
                    ? "When you report an incident with your name, you can follow it here."
                    : "Select a report to see its details.");
                return;
            }

            List<IncidentReview> history;
            try
            {
                history = IncidentService.GetReviews(incident.IncidentId);
            }
            catch (Exception)
            {
                history = new List<IncidentReview>();
            }
            Button messages = Theme.Button("Messages with the SRC", Theme.ButtonKind.Primary);
            messages.Width = Theme.S(220);
            messages.Tag = "nostretch";
            messages.Margin = Theme.P(0, 4, 0, 16);
            try
            {
                int unread = MessageService.CountUnreadInThread(incident.IncidentId, true);
                if (unread > 0) messages.Text = "Messages with the SRC (" + unread + " new)";
            }
            catch (Exception)
            {
                // The count is a nice-to-have.
            }
            string threadId = incident.IncidentId;
            messages.Click += delegate { Navigate(ShellForm.MessagesKey, threadId); };
            _details.ShowIncident(incident, null, history, new List<Control> { messages });
        }
    }
}
