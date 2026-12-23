using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

namespace CampusConnect.Forms.UI;

/// <summary>
/// A panel that paints a smooth two-colour gradient behind its children.
/// Set the colours before the panel is shown; it is used for the login brand
/// panel and the dashboard welcome banner.
/// </summary>
public sealed class GradientPanel : Panel
{
    /// <summary>Gradient start colour (top or left, depending on the mode).</summary>
    public Color StartColor { get; set; } = Theme.Navy;

    /// <summary>Gradient end colour (bottom or right, depending on the mode).</summary>
    public Color EndColor { get; set; } = Theme.NavyDark;

    /// <summary>Direction of the gradient.</summary>
    public LinearGradientMode GradientMode { get; set; } = LinearGradientMode.Vertical;

    public GradientPanel()
    {
        SetStyle(
            ControlStyles.UserPaint
            | ControlStyles.AllPaintingInWmPaint
            | ControlStyles.OptimizedDoubleBuffer
            | ControlStyles.ResizeRedraw,
            true);

        BackColor = Theme.NavyDark;
    }

    protected override void OnPaintBackground(PaintEventArgs e)
    {
        if (ClientRectangle.Width <= 0 || ClientRectangle.Height <= 0)
        {
            return;
        }

        // LinearGradientBrush throws on an empty rectangle, hence the guard above.
        using LinearGradientBrush brush = new LinearGradientBrush(
            ClientRectangle,
            StartColor,
            EndColor,
            GradientMode);

        e.Graphics.FillRectangle(brush, ClientRectangle);
    }
}
