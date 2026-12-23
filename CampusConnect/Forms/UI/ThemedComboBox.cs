using System.Drawing;
using System.Windows.Forms;

namespace CampusConnect.Forms.UI;

/// <summary>
/// A flat, owner-drawn dropdown used for sort choices and department
/// selection. It keeps the shared colours and font of the design system while
/// remaining a normal <see cref="ComboBox"/> so forms can read its selection.
/// </summary>
public sealed class ThemedComboBox : ComboBox
{
    public ThemedComboBox()
    {
        DropDownStyle = ComboBoxStyle.DropDownList;
        FlatStyle = FlatStyle.Flat;
        DrawMode = DrawMode.OwnerDrawFixed;
        Font = Theme.FontBody;
        BackColor = Theme.Surface;
        ForeColor = Theme.TextPrimary;
        ItemHeight = 26;
        IntegralHeight = false;
        MaxDropDownItems = 8;
    }

    protected override void OnDrawItem(DrawItemEventArgs e)
    {
        base.OnDrawItem(e);

        if (e.Index < 0 || e.Index >= Items.Count)
        {
            return;
        }

        Graphics graphics = e.Graphics;
        bool selected = (e.State & DrawItemState.Selected) == DrawItemState.Selected;
        Color background = selected ? Theme.AccentSoft : Theme.Surface;
        Color foreground = selected ? Theme.Accent : Theme.TextPrimary;

        using (SolidBrush backgroundBrush = new SolidBrush(background))
        {
            graphics.FillRectangle(backgroundBrush, e.Bounds);
        }

        string text = GetItemText(Items[e.Index]) ?? string.Empty;
        Rectangle textBounds = new Rectangle(
            e.Bounds.X + 8,
            e.Bounds.Y,
            Math.Max(10, e.Bounds.Width - 12),
            e.Bounds.Height);

        TextRenderer.DrawText(
            graphics,
            text,
            Font,
            textBounds,
            foreground,
            TextFormatFlags.Left
                | TextFormatFlags.VerticalCenter
                | TextFormatFlags.EndEllipsis
                | TextFormatFlags.NoPrefix);
    }
}
