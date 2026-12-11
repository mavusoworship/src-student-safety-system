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
    /// <summary>
    /// Audit log (SRC only): who viewed, changed, escalated, assigned, exported or reset what, and when.
    /// Read-only; entries can't be edited or deleted in the app (POPIA accountability).
    /// </summary>
    public class AuditPage : Page
    {
        private const string AllActions = "All actions";
        private readonly DataGridView _grid;
        private readonly InputBox _search = new InputBox();
        private readonly Dropdown _action = new Dropdown();
        private readonly Label _count;
        private List<AuditEntry> _entries = new List<AuditEntry>();

        public AuditPage()
        {
            Title = "Audit Log";
            Subtitle = "A permanent record of who did what (latest 1,000 entries) for " +
                       (Session.CurrentUser.Role == Roles.Src ? "the SRC." : Routing.UnitOf(Session.CurrentUser) + ".");

            WrapRow tools = new WrapRow { Dock = DockStyle.Top, Padding = Theme.P(0, 0, 0, 4) };
            _action.Items.Add(AllActions);
            _action.Items.AddRange(AuditActions.All);
            _action.SelectedIndex = 0;
            _action.Width = Theme.S(200);
            _action.Margin = Theme.P(0, 6, 12, 10);
            _action.SelectedIndexChanged += delegate { Fill(); };
            _search.Width = Theme.S(300);
            _search.Margin = Theme.P(0, 0, 12, 10);
            _search.SetHint("Search name, number or reference");
            _search.Box.TextChanged += delegate { Fill(); };
            Button refresh = Theme.Button("Refresh", Theme.ButtonKind.Secondary);
            refresh.Height = Theme.S(40);
            refresh.Margin = Theme.P(0, 0, 0, 10);
            refresh.Click += delegate { OnShown(); };
            _count = Theme.Label("", Theme.Font(9.5f), Theme.Muted);
            _count.AutoSize = true;
            _count.Margin = Theme.P(14, 12, 0, 0);
            tools.Controls.Add(_action);
            tools.Controls.Add(_search);
            tools.Controls.Add(refresh);
            tools.Controls.Add(_count);

            Card card = new Card { Dock = DockStyle.Fill, Padding = Theme.P(8), Margin = Padding.Empty };
            _grid = GridStyle.Create();
            _grid.Dock = DockStyle.Fill;
            GridStyle.AddColumn(_grid, "When", "When", 16);
            GridStyle.AddColumn(_grid, "Who", "Who", 20);
            GridStyle.AddColumn(_grid, "Action", "Action", 16);
            GridStyle.AddColumn(_grid, "Target", "On", 14);
            GridStyle.AddColumn(_grid, "Details", "Details", 34);
            card.Controls.Add(_grid);

            Controls.Add(card);
            Controls.Add(tools);
        }

        public override void OnShown()
        {
            try
            {
                _entries = AuditService.GetRecentFor(Session.CurrentUser, 1000);
            }
            catch (Exception ex)
            {
                Ui.Error(this, "load the audit log", ex);
                _entries = new List<AuditEntry>();
            }
            Fill();
        }

        private void Fill()
        {
            string action = _action.SelectedIndex > 0 ? _action.SelectedItem.ToString() : null;
            string query = _search.Value.Trim();
            IEnumerable<AuditEntry> shown = _entries;
            if (action != null) shown = shown.Where(a => a.Action == action);
            if (query.Length > 0)
            {
                shown = shown.Where(a => Matches(a.UserName, query) || Matches(a.UserId, query) ||
                                         Matches(a.Target, query) || Matches(a.Details, query));
            }

            _grid.Rows.Clear();
            int count = 0;
            foreach (AuditEntry entry in shown)
            {
                _grid.Rows.Add(entry.At.ToString("d MMM yyyy HH:mm:ss"),
                    entry.UserName + (entry.UserId != null ? " (" + entry.UserId + ")" : ""),
                    entry.Action, entry.Target ?? "", entry.Details ?? "");
                count++;
            }
            _count.Text = count + " entries";
        }

        private static bool Matches(string text, string query)
        {
            return text != null && text.IndexOf(query, StringComparison.OrdinalIgnoreCase) >= 0;
        }
    }
}
