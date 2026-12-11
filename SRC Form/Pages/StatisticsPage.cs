using System;
using System.Drawing;
using System.Windows.Forms;
using SRC_Form.Helpers;
using SRC_Form.Models;
using SRC_Form.Services;
using SRC_Form.UI;

namespace SRC_Form.Pages
{
    /// <summary>
    /// Reports and statistics (Staff + SRC): key numbers and charts for a chosen period, with exports
    /// to Excel (CSV) and a printable / PDF summary. No names are ever shown or exported.
    /// </summary>
    public class StatisticsPage : Page
    {
        private readonly VStack _stack;
        private readonly Dropdown _period = new Dropdown();
        private IncidentStats _stats;

        public StatisticsPage()
        {
            Title = "Reports & Statistics";
            Subtitle = "Trends for SRC meetings and university management. Names are never included.";

            WrapRow tools = new WrapRow { Dock = DockStyle.Top, Padding = Theme.P(0, 0, 0, 4) };
            _period.Items.AddRange(StatisticsService.Periods);
            _period.SelectedIndex = 2; // last 12 months
            _period.Width = Theme.S(200);
            _period.Margin = Theme.P(0, 6, 12, 10);
            _period.SelectedIndexChanged += delegate { OnShown(); };
            Button csv = Theme.Button("Export to Excel (CSV)", Theme.ButtonKind.Secondary);
            csv.Width = Theme.S(200);
            csv.Margin = Theme.P(0, 0, 10, 10);
            csv.Click += delegate { if (_stats != null) ReportExport.SaveCsv(this, _stats); };
            Button pdf = Theme.Button("Print / Save as PDF", Theme.ButtonKind.Primary);
            pdf.Width = Theme.S(190);
            pdf.Margin = Theme.P(0, 0, 10, 10);
            pdf.Click += delegate { if (_stats != null) ReportExport.Print(this, _stats); };
            tools.Controls.Add(_period);
            tools.Controls.Add(csv);
            tools.Controls.Add(pdf);

            _stack = new VStack { Dock = DockStyle.Fill, MaxChildWidth = Theme.S(1200) };
            Controls.Add(_stack);
            Controls.Add(tools);
        }

        public override void OnShown()
        {
            try
            {
                _stats = StatisticsService.Calculate(_period.SelectedItem.ToString());
            }
            catch (Exception ex)
            {
                Ui.Error(this, "calculate the statistics", ex);
                return;
            }

            _stack.SuspendLayout();
            while (_stack.Controls.Count > 0)
            {
                Control old = _stack.Controls[0];
                _stack.Controls.RemoveAt(0);
                old.Dispose();
            }

            // Key numbers
            StatCard total = new StatCard("Reports", Theme.Icons.Document, Theme.Navy);
            total.SetValue(_stats.Total);
            StatCard resolved = new StatCard("Resolved (" + _stats.ResolvedPercent + ")", Theme.Icons.Check, Theme.Success);
            resolved.SetValue(_stats.Resolved);
            StatCard escalated = new StatCard("Escalated to security", Theme.Icons.Shield, Theme.Danger);
            escalated.SetValue(_stats.Escalated);
            StatCard overdue = new StatCard("Overdue right now", Theme.Icons.Info, Theme.Warning);
            overdue.SetValue(_stats.Overdue);
            overdue.MakeClickable(delegate { Navigate(ShellForm.IncidentsKey, IncidentsPage.ViewOverdueArgument); });
            _stack.Controls.Add(Row(total, resolved, escalated, overdue));

            Banner speed = new Banner(Theme.Icons.Info,
                "Average time to resolve: " + _stats.AverageResolveText + "   \u00B7   " + _stats.Sos + " SOS requests   \u00B7   " +
                _stats.Anonymous + " anonymous reports   \u00B7   " + _stats.Open + " still open",
                Theme.Info, Theme.InfoSoft, 46);
            _stack.Controls.Add(speed);

            // Charts
            BarChart perMonth = new BarChart { BarColour = Theme.Navy, Data = _stats.PerMonth };
            BarChart byType = new BarChart { Horizontal = true, BarColour = Theme.Gold, Data = _stats.ByType };
            BarChart byLocation = new BarChart { Horizontal = true, BarColour = Theme.Info, Data = _stats.ByLocation };
            BarChart byStatus = new BarChart
            {
                Horizontal = true,
                Data = _stats.ByStatus,
                ColourFor = delegate (string status)
                {
                    Color fore;
                    Color back;
                    Theme.StatusColours(status, out fore, out back);
                    return fore;
                }
            };

            int typeHeight = Math.Max(byType.PreferredHorizontalHeight(10), Theme.S(200));
            TableLayoutPanel row1 = UiLayout.Columns(55f,
                new ChartCard("Reports per month", "How many incidents were reported each month.", perMonth, Theme.S(230)),
                new ChartCard("By type", "What kind of incidents are being reported.", byType, typeHeight));
            row1.Height = Math.Max(row1.Controls[0].Height, row1.Controls[1].Height);
            row1.Margin = Theme.P(0, 0, 0, 20);
            _stack.Controls.Add(row1);

            int locationHeight = Math.Max(byLocation.PreferredHorizontalHeight(10), Theme.S(160));
            TableLayoutPanel row2 = UiLayout.Columns(55f,
                new ChartCard("Where incidents happen", "Campus areas with the most reports.", byLocation, locationHeight),
                new ChartCard("Current status", "Where the reports from this period stand now.", byStatus,
                    byStatus.PreferredHorizontalHeight(5)));
            row2.Height = Math.Max(row2.Controls[0].Height, row2.Controls[1].Height);
            row2.Margin = Theme.P(0, 0, 0, 20);
            _stack.Controls.Add(row2);

            _stack.ResumeLayout(true);
            _stack.StretchChildren();
        }

        private static Control Row(params StatCard[] cards)
        {
            TableLayoutPanel row = new TableLayoutPanel
            {
                ColumnCount = cards.Length,
                RowCount = 1,
                Height = cards[0].Height,
                Margin = Theme.P(0, 0, 0, 20),
                BackColor = Color.Transparent
            };
            for (int i = 0; i < cards.Length; i++)
            {
                row.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100f / cards.Length));
                cards[i].Dock = DockStyle.Fill;
                cards[i].Margin = new Padding(i == 0 ? 0 : Theme.S(10), 0, i == cards.Length - 1 ? 0 : Theme.S(10), 0);
                row.Controls.Add(cards[i], i, 0);
            }
            return row;
        }
    }
}
