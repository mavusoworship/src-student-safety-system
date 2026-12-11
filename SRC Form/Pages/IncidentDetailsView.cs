using System;
using System.Collections.Generic;
using System.Drawing;
using System.Windows.Forms;
using SRC_Form.Models;
using SRC_Form.UI;

namespace SRC_Form.Pages
{
    /// <summary>
    /// Right-hand panel that shows one incident: status, key facts, description, optional actions
    /// and the full history of updates. Used by My Reports and Incident Management.
    /// </summary>
    public class IncidentDetailsView : Card
    {
        private readonly VStack _body;

        public IncidentDetailsView()
        {
            Padding = Theme.P(24, 20, 12, 12);
            _body = new VStack { Dock = DockStyle.Fill, BackColor = Theme.Surface, Padding = Theme.P(0, 0, 12, 0) };
            Controls.Add(_body);
        }

        public void ShowMessage(string message)
        {
            _body.SuspendLayout();
            ClearBody();
            Label label = UiLayout.Empty(message);
            label.Height = Theme.S(160);
            _body.Controls.Add(label);
            _body.ResumeLayout(true);
            _body.StretchChildren();
        }

        /// <param name="reporterText">Who reported it (e.g. "Anonymous" or a name), shown to SRC/staff only; null to hide.</param>
        /// <param name="actions">Extra controls (buttons, update form) placed after the description; may be null.</param>
        public void ShowIncident(Incident incident, string reporterText, List<IncidentReview> history, IEnumerable<Control> actions)
        {
            _body.SuspendLayout();
            ClearBody();

            // Title row: reference + status pill
            Panel top = new Panel { Height = Theme.LineHeight(Theme.SemiBold(15f)) + Theme.S(10), Margin = Theme.P(0, 0, 0, 8), BackColor = Color.Transparent };
            Label reference = Theme.Label(incident.IncidentId, Theme.SemiBold(15f), Theme.Text);
            reference.Dock = DockStyle.Fill;
            Color fore;
            Color back;
            Theme.StatusColours(incident.Status, out fore, out back);
            Pill pill = new Pill(incident.Status, fore, back) { Anchor = AnchorStyles.Top | AnchorStyles.Right };
            Panel pillHolder = new Panel { Dock = DockStyle.Right, Width = pill.Width + Theme.S(4), BackColor = Color.Transparent };
            pill.Location = new Point(0, Math.Max(0, (top.Height - pill.Height) / 2));
            pillHolder.Controls.Add(pill);
            top.Controls.Add(reference);
            top.Controls.Add(pillHolder);
            _body.Controls.Add(top);

            if (incident.IsSos && incident.Status != IncidentStatus.Solved && incident.Status != IncidentStatus.Closed)
            {
                _body.Controls.Add(new Banner(Theme.Icons.Report,
                    "SOS: this person asked for help with the emergency button. Contact them and send help straight away.",
                    Theme.Danger, Theme.DangerSoft, 44));
            }
            _body.Controls.Add(UiLayout.Meta(incident.IsStudentIssue ? "Issue" : "Type", incident.IncidentType));
            if (!string.IsNullOrEmpty(incident.Location))
            {
                _body.Controls.Add(UiLayout.Meta("Where", incident.Location));
            }
            _body.Controls.Add(UiLayout.Meta("Happened on", incident.IncidentDate.ToString("dddd, d MMMM yyyy")));
            _body.Controls.Add(UiLayout.Meta("Reported", incident.ReportedAt.ToString("d MMM yyyy 'at' HH:mm")));
            _body.Controls.Add(UiLayout.Meta("Handled by", Routing.HandlerName(incident)));
            if (reporterText != null)
            {
                _body.Controls.Add(UiLayout.Meta("Reported by", reporterText));
                _body.Controls.Add(UiLayout.Meta("Assigned to", incident.AssignedToName ?? "Nobody yet"));
                _body.Controls.Add(UiLayout.Meta("Last update", incident.LastActivity.ToString("d MMM yyyy 'at' HH:mm") +
                                                               " (" + incident.WaitingText + " ago)"));
                if (incident.IsOverdue)
                {
                    _body.Controls.Add(new Banner(Theme.Icons.Info,
                        "Overdue: no update for " + incident.WaitingText + ". Cases should be updated at least every " +
                        Incident.OverdueHours + " hours.",
                        Theme.Warning, Theme.WarningSoft, 44));
                }
            }
            if (incident.IsEscalated)
            {
                string when = incident.EscalatedAt.HasValue ? incident.EscalatedAt.Value.ToString("d MMM yyyy 'at' HH:mm") : "";
                _body.Controls.Add(UiLayout.Meta("Escalated", (when + "  by " + incident.EscalatedBy).Trim()));
            }

            _body.Controls.Add(UiLayout.Section("Description"));
            _body.Controls.Add(new WrapLabel(incident.Description, Theme.Font(10.5f), Theme.Text) { Margin = Theme.P(0, 0, 0, 14) });

            if (actions != null)
            {
                foreach (Control control in actions)
                {
                    _body.Controls.Add(control);
                }
            }

            _body.Controls.Add(UiLayout.Section("History"));
            if (history == null || history.Count == 0)
            {
                _body.Controls.Add(new WrapLabel("No updates yet. The SRC will add updates here as the report is handled.",
                    Theme.Font(9.5f), Theme.Muted));
            }
            else
            {
                // Newest first
                for (int i = history.Count - 1; i >= 0; i--)
                {
                    AddHistoryEntry(history[i]);
                }
            }

            _body.ResumeLayout(true);
            _body.StretchChildren();
            _body.AutoScrollPosition = new Point(0, 0);
        }

        private void AddHistoryEntry(IncidentReview review)
        {
            Color fore;
            Color back;
            Theme.StatusColours(review.Status, out fore, out back);

            HStack row = new HStack { Height = Theme.S(28), Margin = Theme.P(0, 4, 0, 2) };
            Pill pill = new Pill(review.Status, fore, back) { Margin = Theme.P(0, 2, 10, 0) };
            Label when = Theme.Label(review.ReviewedAt.ToString("d MMM yyyy, HH:mm") + "  \u00B7  " + review.ReviewerUserId,
                Theme.SmallFont, Theme.Muted);
            when.AutoSize = true;
            when.Margin = Theme.P(0, 5, 0, 0);
            row.Controls.Add(pill);
            row.Controls.Add(when);
            _body.Controls.Add(row);

            WrapLabel notes = new WrapLabel(review.Notes, Theme.Font(10f), Theme.Text) { Margin = Theme.P(0, 2, 0, 12) };
            _body.Controls.Add(notes);
        }

        private void ClearBody()
        {
            while (_body.Controls.Count > 0)
            {
                Control control = _body.Controls[0];
                _body.Controls.RemoveAt(0);
                // Action controls belong to the page and are reused, so only dispose our own.
                if (!(control.Tag is string && (string)control.Tag == "keep")) control.Dispose();
            }
        }
    }
}
