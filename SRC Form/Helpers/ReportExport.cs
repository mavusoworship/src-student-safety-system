using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Printing;
using System.IO;
using System.Text;
using System.Windows.Forms;
using SRC_Form.Models;
using SRC_Form.Services;
using SRC_Form.UI;

namespace SRC_Form.Helpers
{
    /// <summary>
    /// Exports for SRC meetings and university management:
    ///  - a CSV file that opens in Excel, and
    ///  - a printable summary that can be saved as a PDF with "Microsoft Print to PDF".
    /// Names, student numbers and contact details are NEVER included (POPIA).
    /// </summary>
    public static class ReportExport
    {
        // ---- Excel (CSV) -------------------------------------------------------------------------

        public static void SaveCsv(IWin32Window owner, IncidentStats stats)
        {
            using (SaveFileDialog dialog = new SaveFileDialog
            {
                Title = "Export incidents for Excel",
                Filter = "CSV file (opens in Excel)|*.csv",
                FileName = "SRC-incidents-" + DateTime.Today.ToString("yyyy-MM-dd") + ".csv",
                OverwritePrompt = true
            })
            {
                if (dialog.ShowDialog(owner) != DialogResult.OK) return;

                StringBuilder csv = new StringBuilder();
                csv.AppendLine("Reference,Type,Where,Date it happened,Reported,Status,Escalated,Anonymous,SOS,Assigned,Resolved,Hours to resolve");
                foreach (Incident i in stats.Incidents)
                {
                    double hours;
                    bool resolved = stats.HoursToResolve.TryGetValue(i.IncidentId, out hours);
                    csv.AppendLine(string.Join(",", new[]
                    {
                        Csv(i.IncidentId),
                        Csv(i.IncidentType),
                        Csv(i.Location ?? ""),
                        Csv(i.IncidentDate.ToString("yyyy-MM-dd")),
                        Csv(i.ReportedAt.ToString("yyyy-MM-dd HH:mm")),
                        Csv(i.Status),
                        i.IsEscalated ? "Yes" : "No",
                        i.IsAnonymous ? "Yes" : "No",
                        i.IsSos ? "Yes" : "No",
                        i.AssignedTo != null ? "Yes" : "No",
                        resolved ? "Yes" : "No",
                        resolved ? Math.Round(hours, 1).ToString(System.Globalization.CultureInfo.InvariantCulture) : ""
                    }));
                }

                try
                {
                    // UTF-8 with a BOM so Excel shows every character correctly.
                    File.WriteAllText(dialog.FileName, csv.ToString(), new UTF8Encoding(true));
                }
                catch (Exception ex)
                {
                    Ui.Error(owner, "save the file", ex);
                    return;
                }

                AuditService.Log(AuditActions.Exported, null, "CSV, " + stats.PeriodName + ", " + stats.Total + " incidents");
                Ui.Info(owner, "Saved " + stats.Total + " incidents to:\n" + dialog.FileName +
                               "\n\nNo names or contact details are included.");
            }
        }

        private static string Csv(string value)
        {
            if (value == null) return "";
            if (value.IndexOfAny(new[] { ',', '"', '\n', '\r' }) >= 0)
            {
                return "\"" + value.Replace("\"", "\"\"") + "\"";
            }
            return value;
        }

        // ---- Print / PDF -------------------------------------------------------------------------

        public static void Print(IWin32Window owner, IncidentStats stats)
        {
            SummaryPrinter printer = new SummaryPrinter(stats);
            using (PrintDocument document = new PrintDocument { DocumentName = "SRC incident summary" })
            {
                // Pre-select "Microsoft Print to PDF" when it's installed, so the summary is saved as a PDF.
                foreach (string name in PrinterSettings.InstalledPrinters)
                {
                    if (name.IndexOf("PDF", StringComparison.OrdinalIgnoreCase) >= 0)
                    {
                        document.PrinterSettings.PrinterName = name;
                        break;
                    }
                }
                document.PrintPage += printer.PrintPage;

                using (PrintDialog dialog = new PrintDialog { Document = document, UseEXDialog = true, AllowSomePages = false })
                {
                    if (dialog.ShowDialog(owner) != DialogResult.OK) return;
                }
                try
                {
                    document.Print();
                }
                catch (Exception ex)
                {
                    Ui.Error(owner, "print the summary", ex);
                    return;
                }
                AuditService.Log(AuditActions.Exported, null, "Printed/PDF summary, " + stats.PeriodName);
            }
        }

        /// <summary>Draws the summary page by page.</summary>
        private class SummaryPrinter
        {
            private readonly IncidentStats _stats;
            private int _nextRow;
            private bool _summaryDone;

            public SummaryPrinter(IncidentStats stats)
            {
                _stats = stats;
            }

            public void PrintPage(object sender, PrintPageEventArgs e)
            {
                Graphics g = e.Graphics;
                Rectangle area = e.MarginBounds;
                float y = area.Top;

                using (Font title = new Font("Segoe UI Semibold", 18f))
                using (Font heading = new Font("Segoe UI Semibold", 12f))
                using (Font body = new Font("Segoe UI", 10f))
                using (Font small = new Font("Segoe UI", 8.5f))
                using (Brush text = new SolidBrush(Color.Black))
                using (Brush muted = new SolidBrush(Color.FromArgb(90, 90, 90)))
                using (Brush navy = new SolidBrush(Theme.Navy))
                using (Pen line = new Pen(Color.FromArgb(200, 200, 200)))
                {
                    if (!_summaryDone)
                    {
                        g.DrawString("SRC Student Safety - Incident summary", title, navy, area.Left, y);
                        y += title.GetHeight(g) + 4;
                        g.DrawString("University of Fort Hare SRC  \u00B7  " + _stats.PeriodName + "  \u00B7  printed " +
                                     DateTime.Now.ToString("d MMMM yyyy HH:mm"), small, muted, area.Left, y);
                        y += small.GetHeight(g) + 2;
                        g.DrawString("Contains no names, student numbers or contact details (POPIA).", small, muted, area.Left, y);
                        y += small.GetHeight(g) + 16;

                        string[,] totals =
                        {
                            { "Reports", _stats.Total.ToString() },
                            { "Resolved", _stats.Resolved + " (" + _stats.ResolvedPercent + ")" },
                            { "Still open", _stats.Open.ToString() },
                            { "Escalated to security", _stats.Escalated.ToString() },
                            { "SOS requests", _stats.Sos.ToString() },
                            { "Anonymous reports", _stats.Anonymous.ToString() },
                            { "Average time to resolve", _stats.AverageResolveText }
                        };
                        for (int r = 0; r < totals.GetLength(0); r++)
                        {
                            g.DrawString(totals[r, 0], body, muted, area.Left, y);
                            g.DrawString(totals[r, 1], body, text, area.Left + 220, y);
                            y += body.GetHeight(g) + 2;
                        }
                        y += 12;

                        y = DrawList(g, "By type", _stats.ByType, heading, body, text, area, y);
                        y = DrawList(g, "By location", _stats.ByLocation, heading, body, text, area, y);
                        y = DrawList(g, "By status", _stats.ByStatus, heading, body, text, area, y);

                        g.DrawString("All incidents", heading, navy, area.Left, y);
                        y += heading.GetHeight(g) + 4;
                        _summaryDone = true;
                    }

                    // Incident table (continues on following pages).
                    float[] cols = { 0, 95, 245, 390, 500, 600 };
                    string[] headers = { "Reference", "Type", "Where", "Reported", "Status", "Resolved in" };
                    for (int c = 0; c < headers.Length; c++)
                    {
                        g.DrawString(headers[c], small, muted, area.Left + cols[c], y);
                    }
                    y += small.GetHeight(g) + 2;
                    g.DrawLine(line, area.Left, y, area.Right, y);
                    y += 3;

                    float rowHeight = body.GetHeight(g) + 3;
                    while (_nextRow < _stats.Incidents.Count && y + rowHeight < area.Bottom)
                    {
                        Incident i = _stats.Incidents[_nextRow];
                        double hours;
                        string resolved = _stats.HoursToResolve.TryGetValue(i.IncidentId, out hours)
                            ? IncidentStats.FormatHours(hours)
                            : "\u2013";
                        string[] values =
                        {
                            i.IncidentId, i.IsSos ? "SOS" : i.IncidentType, i.Location ?? "", i.ReportedAt.ToString("d MMM yyyy"),
                            i.Status, resolved
                        };
                        for (int c = 0; c < values.Length; c++)
                        {
                            float width = (c + 1 < cols.Length ? cols[c + 1] : area.Width) - cols[c] - 6;
                            g.DrawString(values[c], body, text, new RectangleF(area.Left + cols[c], y, width, rowHeight),
                                new StringFormat { Trimming = StringTrimming.EllipsisCharacter, FormatFlags = StringFormatFlags.NoWrap });
                        }
                        y += rowHeight;
                        _nextRow++;
                    }
                    if (_stats.Incidents.Count == 0)
                    {
                        g.DrawString("No incidents in this period.", body, muted, area.Left, y);
                    }
                }

                e.HasMorePages = _nextRow < _stats.Incidents.Count;
                if (!e.HasMorePages)
                {
                    // Reset so printing again (e.g. a second copy) starts from the beginning.
                    _nextRow = 0;
                    _summaryDone = false;
                }
            }

            private static float DrawList(Graphics g, string title, List<KeyValuePair<string, double>> data,
                Font heading, Font body, Brush text, Rectangle area, float y)
            {
                g.DrawString(title, heading, text, area.Left, y);
                y += heading.GetHeight(g) + 2;
                int shown = 0;
                foreach (KeyValuePair<string, double> p in data)
                {
                    if (shown++ >= 10) break;
                    g.DrawString(p.Key, body, text, area.Left + 12, y);
                    g.DrawString(p.Value.ToString("0"), body, text, area.Left + 220, y);
                    y += body.GetHeight(g) + 1;
                }
                if (data.Count == 0)
                {
                    g.DrawString("\u2013", body, text, area.Left + 12, y);
                    y += body.GetHeight(g) + 1;
                }
                return y + 10;
            }
        }
    }
}
