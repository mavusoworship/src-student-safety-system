using System.Drawing;
using System.Windows.Forms;

namespace SRC_Form.UI
{
    /// <summary>Gives every table (DataGridView) the same clean look, and draws status columns as coloured pills.</summary>
    public static class GridStyle
    {
        public static DataGridView Create()
        {
            DataGridView grid = new DataGridView();
            Apply(grid);
            return grid;
        }

        public static void Apply(DataGridView grid)
        {
            grid.BackgroundColor = Theme.Surface;
            grid.BorderStyle = BorderStyle.None;
            grid.CellBorderStyle = DataGridViewCellBorderStyle.SingleHorizontal;
            grid.GridColor = Theme.Border;
            grid.RowHeadersVisible = false;
            grid.AllowUserToAddRows = false;
            grid.AllowUserToDeleteRows = false;
            grid.AllowUserToResizeRows = false;
            grid.AllowUserToOrderColumns = false;
            grid.ReadOnly = true;
            grid.MultiSelect = false;
            grid.SelectionMode = DataGridViewSelectionMode.FullRowSelect;
            grid.AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill;
            grid.EnableHeadersVisualStyles = false;
            grid.ColumnHeadersBorderStyle = DataGridViewHeaderBorderStyle.None;
            grid.ColumnHeadersHeightSizeMode = DataGridViewColumnHeadersHeightSizeMode.DisableResizing;
            grid.ColumnHeadersHeight = Theme.S(40);
            grid.RowTemplate.Height = Theme.S(42);
            grid.Font = Theme.Font(10f);
            grid.StandardTab = true;

            DataGridViewCellStyle header = grid.ColumnHeadersDefaultCellStyle;
            header.BackColor = Theme.SurfaceAlt;
            header.ForeColor = Theme.Muted;
            header.SelectionBackColor = Theme.SurfaceAlt;
            header.SelectionForeColor = Theme.Muted;
            header.Font = Theme.SemiBold(9f);
            header.Padding = new Padding(Theme.S(10), 0, 0, 0);
            header.Alignment = DataGridViewContentAlignment.MiddleLeft;

            DataGridViewCellStyle cells = grid.DefaultCellStyle;
            cells.BackColor = Theme.Surface;
            cells.ForeColor = Theme.Text;
            cells.SelectionBackColor = Theme.GoldSoft;
            cells.SelectionForeColor = Theme.Text;
            cells.Padding = new Padding(Theme.S(10), 0, Theme.S(6), 0);
            cells.WrapMode = DataGridViewTriState.False;

            // Smooth scrolling and less flicker (DoubleBuffered is protected, so set it via reflection).
            typeof(DataGridView).GetProperty("DoubleBuffered",
                    System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic)
                .SetValue(grid, true, null);
        }

        public static DataGridViewTextBoxColumn AddColumn(DataGridView grid, string name, string header, float weight)
        {
            DataGridViewTextBoxColumn column = new DataGridViewTextBoxColumn
            {
                Name = name,
                HeaderText = header,
                FillWeight = weight,
                SortMode = DataGridViewColumnSortMode.NotSortable
            };
            grid.Columns.Add(column);
            return column;
        }

        /// <summary>Draws the cells of the given column as coloured status pills (Open, Escalated, Solved\u2026).</summary>
        public static void UseStatusPills(DataGridView grid, string columnName)
        {
            grid.CellPainting += delegate (object sender, DataGridViewCellPaintingEventArgs e)
            {
                if (e.RowIndex < 0 || e.ColumnIndex < 0) return;
                if (grid.Columns[e.ColumnIndex].Name != columnName) return;

                e.PaintBackground(e.CellBounds, true);
                string status = e.Value as string;
                if (string.IsNullOrEmpty(status))
                {
                    e.Handled = true;
                    return;
                }

                Color fore;
                Color back;
                Theme.StatusColours(status, out fore, out back);

                using (Font font = Theme.SemiBold(8.5f))
                {
                    Size text = TextRenderer.MeasureText(status, font);
                    int height = Theme.S(24);
                    Rectangle pill = new Rectangle(
                        e.CellBounds.X + Theme.S(10),
                        e.CellBounds.Y + (e.CellBounds.Height - height) / 2,
                        text.Width + Theme.S(16),
                        height);
                    Drawing.FillPill(e.Graphics, pill, back);
                    TextRenderer.DrawText(e.Graphics, status, font, pill, fore,
                        TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPrefix);
                }
                e.Handled = true;
            };
        }
    }
}
