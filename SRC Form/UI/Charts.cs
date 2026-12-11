using System;
using System.Collections.Generic;
using System.Drawing;
using System.Windows.Forms;

namespace SRC_Form.UI
{
    /// <summary>
    /// A simple bar chart drawn by the app (no extra libraries): vertical bars for values over time,
    /// horizontal bars for categories. Each bar shows its number.
    /// </summary>
    public class BarChart : Control
    {
        private static readonly Font LabelFont = Theme.Font(9f);
        private static readonly Font ValueFont = Theme.SemiBold(9f);
        private List<KeyValuePair<string, double>> _data = new List<KeyValuePair<string, double>>();

        public bool Horizontal { get; set; }
        public Color BarColour { get; set; }

        /// <summary>Optional colour per label (e.g. status colours); falls back to BarColour.</summary>
        public Func<string, Color> ColourFor { get; set; }

        public string EmptyText { get; set; }

        public BarChart()
        {
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer |
                     ControlStyles.UserPaint | ControlStyles.ResizeRedraw, true);
            BackColor = Theme.Surface;
            BarColour = Theme.Navy;
            EmptyText = "No data for this period.";
            Height = Theme.S(220);
        }

        public List<KeyValuePair<string, double>> Data
        {
            get { return _data; }
            set
            {
                _data = value ?? new List<KeyValuePair<string, double>>();
                AccessibleName = string.Join(", ", _data.ConvertAll(p => p.Key + ": " + p.Value));
                Invalidate();
            }
        }

        /// <summary>For horizontal charts: a height that fits every bar.</summary>
        public int PreferredHorizontalHeight(int maxBars)
        {
            int bars = Math.Max(1, Math.Min(maxBars, _data.Count));
            return bars * (Theme.LineHeight(LabelFont) + Theme.S(14)) + Theme.S(8);
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.Clear(BackColor);
            double max = 0;
            foreach (KeyValuePair<string, double> p in _data) max = Math.Max(max, p.Value);
            if (_data.Count == 0 || max <= 0)
            {
                TextRenderer.DrawText(g, EmptyText, Theme.Font(10f), ClientRectangle, Theme.Muted,
                    TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.WordBreak);
                return;
            }
            if (Horizontal) PaintHorizontal(g, max);
            else PaintVertical(g, max);
        }

        private Color Colour(string label)
        {
            return ColourFor != null ? ColourFor(label) : BarColour;
        }

        private void PaintHorizontal(Graphics g, double max)
        {
            int rowHeight = Theme.LineHeight(LabelFont) + Theme.S(14);
            int labelWidth = Math.Min(Theme.S(170), Width * 2 / 5);
            int valueWidth = Theme.S(40);
            int barArea = Math.Max(10, Width - labelWidth - valueWidth - Theme.S(12));
            int y = Theme.S(4);
            foreach (KeyValuePair<string, double> p in _data)
            {
                if (y + rowHeight > Height) break;
                TextRenderer.DrawText(g, p.Key, LabelFont, new Rectangle(0, y, labelWidth - Theme.S(8), rowHeight),
                    Theme.Text, TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix);
                int width = (int)Math.Round(barArea * p.Value / max);
                Rectangle bar = new Rectangle(labelWidth, y + Theme.S(5), Math.Max(p.Value > 0 ? Theme.S(3) : 0, width), rowHeight - Theme.S(10));
                using (SolidBrush brush = new SolidBrush(Theme.NeutralSoft))
                {
                    g.FillRectangle(brush, labelWidth, bar.Y, barArea, bar.Height);
                }
                using (SolidBrush brush = new SolidBrush(Colour(p.Key)))
                {
                    g.FillRectangle(brush, bar);
                }
                TextRenderer.DrawText(g, p.Value.ToString("0"), ValueFont,
                    new Rectangle(labelWidth + barArea + Theme.S(8), y, valueWidth, rowHeight),
                    Theme.Text, TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPrefix);
                y += rowHeight;
            }
        }

        private void PaintVertical(Graphics g, double max)
        {
            int labelHeight = Theme.LineHeight(LabelFont) + Theme.S(6);
            int valueHeight = Theme.LineHeight(ValueFont) + Theme.S(2);
            int chartTop = valueHeight;
            int chartBottom = Height - labelHeight;
            int chartHeight = Math.Max(10, chartBottom - chartTop);
            int count = _data.Count;
            float slot = (float)Width / count;
            int barWidth = Math.Max(Theme.S(6), (int)(slot * 0.6f));

            using (Pen axis = new Pen(Theme.Border))
            {
                g.DrawLine(axis, 0, chartBottom, Width, chartBottom);
            }
            for (int i = 0; i < count; i++)
            {
                KeyValuePair<string, double> p = _data[i];
                int x = (int)(slot * i + (slot - barWidth) / 2);
                int h = (int)Math.Round(chartHeight * p.Value / max);
                Rectangle bar = new Rectangle(x, chartBottom - h, barWidth, h);
                using (SolidBrush brush = new SolidBrush(Colour(p.Key)))
                {
                    g.FillRectangle(brush, bar);
                }
                if (p.Value > 0)
                {
                    TextRenderer.DrawText(g, p.Value.ToString("0"), ValueFont,
                        new Rectangle((int)(slot * i), bar.Y - valueHeight, (int)slot, valueHeight),
                        Theme.Text, TextFormatFlags.HorizontalCenter | TextFormatFlags.Bottom | TextFormatFlags.NoPrefix);
                }
                TextRenderer.DrawText(g, p.Key, LabelFont, new Rectangle((int)(slot * i), chartBottom + Theme.S(4), (int)slot, labelHeight),
                    Theme.Muted, TextFormatFlags.HorizontalCenter | TextFormatFlags.Top | TextFormatFlags.NoPrefix);
            }
        }
    }

    /// <summary>A card with a title and a chart in it.</summary>
    public class ChartCard : Card
    {
        public BarChart Chart { get; private set; }

        public ChartCard(string title, string hint, BarChart chart, int chartHeight)
        {
            Chart = chart;
            Padding = Theme.P(22, 18, 22, 16);
            Label titleLabel = Theme.CardTitle(title);
            titleLabel.Dock = DockStyle.Top;
            Label hintLabel = Theme.Label(hint, Theme.SmallFont, Theme.Muted);
            hintLabel.Dock = DockStyle.Top;
            Panel gap = new Panel { Dock = DockStyle.Top, Height = Theme.S(10) };
            chart.Dock = DockStyle.Fill;
            Controls.Add(chart);
            Controls.Add(gap);
            Controls.Add(hintLabel);
            Controls.Add(titleLabel);
            Height = Padding.Vertical + titleLabel.Height + hintLabel.Height + gap.Height + chartHeight;
        }
    }
}
