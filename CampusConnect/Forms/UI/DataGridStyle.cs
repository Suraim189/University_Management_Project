using System.Drawing;
using System.Windows.Forms;

namespace CampusConnect.Forms.UI;

/// <summary>
/// Creates read-only, display-only <see cref="DataGridView"/> tables that use
/// the shared palette and typography. Forms fill rows from service profile
/// copies; the grid never edits or persists data itself.
/// </summary>
public static class DataGridStyle
{
    /// <summary>Creates a configured grid with fixed-height rows and soft selection.</summary>
    public static DataGridView CreateGrid()
    {
        DataGridView grid = new DataGridView();
        grid.AllowUserToAddRows = false;
        grid.AllowUserToDeleteRows = false;
        grid.AllowUserToResizeRows = false;
        grid.AutoGenerateColumns = false;
        grid.AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill;
        grid.BackgroundColor = Theme.Surface;
        grid.BorderStyle = BorderStyle.None;
        grid.CellBorderStyle = DataGridViewCellBorderStyle.SingleHorizontal;
        grid.ColumnHeadersBorderStyle = DataGridViewHeaderBorderStyle.None;
        grid.ColumnHeadersHeight = 38;
        grid.ColumnHeadersHeightSizeMode = DataGridViewColumnHeadersHeightSizeMode.DisableResizing;
        grid.EnableHeadersVisualStyles = false;
        grid.GridColor = Theme.Border;
        grid.MultiSelect = false;
        grid.ReadOnly = true;
        grid.RowHeadersVisible = false;
        grid.RowTemplate.Height = 40;
        grid.SelectionMode = DataGridViewSelectionMode.FullRowSelect;
        grid.ShowCellToolTips = true;
        grid.ShowEditingIcon = false;
        grid.ShowRowErrors = false;

        grid.ColumnHeadersDefaultCellStyle.BackColor = Theme.SurfaceMuted;
        grid.ColumnHeadersDefaultCellStyle.ForeColor = Theme.TextSecondary;
        grid.ColumnHeadersDefaultCellStyle.Font = Theme.FontSmallBold;
        grid.ColumnHeadersDefaultCellStyle.Alignment = DataGridViewContentAlignment.MiddleLeft;
        grid.ColumnHeadersDefaultCellStyle.Padding = new Padding(8, 0, 8, 0);
        grid.ColumnHeadersDefaultCellStyle.SelectionBackColor = Theme.SurfaceMuted;
        grid.ColumnHeadersDefaultCellStyle.SelectionForeColor = Theme.TextSecondary;

        grid.DefaultCellStyle.BackColor = Theme.Surface;
        grid.DefaultCellStyle.ForeColor = Theme.TextPrimary;
        grid.DefaultCellStyle.Font = Theme.FontSmall;
        grid.DefaultCellStyle.SelectionBackColor = Theme.AccentSoft;
        grid.DefaultCellStyle.SelectionForeColor = Theme.TextPrimary;
        grid.DefaultCellStyle.Padding = new Padding(8, 0, 8, 0);
        grid.DefaultCellStyle.WrapMode = DataGridViewTriState.False;

        grid.AlternatingRowsDefaultCellStyle.BackColor = Color.FromArgb(250, 251, 253);
        grid.AlternatingRowsDefaultCellStyle.ForeColor = Theme.TextPrimary;
        grid.AlternatingRowsDefaultCellStyle.SelectionBackColor = Theme.AccentSoft;
        grid.AlternatingRowsDefaultCellStyle.SelectionForeColor = Theme.TextPrimary;

        return grid;
    }

    /// <summary>Adds one left-aligned text column that fills available width.</summary>
    public static DataGridViewTextBoxColumn AddTextColumn(
        DataGridView grid,
        string name,
        string headerText,
        float fillWeight,
        int minimumWidth = 70)
    {
        DataGridViewTextBoxColumn column = new DataGridViewTextBoxColumn();
        column.Name = name;
        column.HeaderText = headerText;
        column.FillWeight = fillWeight;
        column.MinimumWidth = minimumWidth;
        column.ReadOnly = true;
        column.SortMode = DataGridViewColumnSortMode.NotSortable;
        column.DefaultCellStyle.Alignment = DataGridViewContentAlignment.MiddleLeft;
        grid.Columns.Add(column);
        return column;
    }
}
