using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

namespace CampusConnect.Forms.UI;

/// <summary>Severity of a <see cref="MessageBanner"/>.</summary>
public enum BannerKind
{
    Info,
    Success,
    Warning,
    Error
}

/// <summary>
/// An inline message strip for validation and storage errors. It replaces
/// intrusive message boxes with a clear, colour-coded line next to the form.
/// Long messages are shortened with an ellipsis; the form should also show
/// the full text in a tooltip.
/// </summary>
public sealed class MessageBanner : Control
{
    private string _message = string.Empty;
    private BannerKind _kind = BannerKind.Info;

    public MessageBanner()
    {
        SetStyle(
            ControlStyles.UserPaint
            | ControlStyles.AllPaintingInWmPaint
            | ControlStyles.OptimizedDoubleBuffer
            | ControlStyles.ResizeRedraw
            | ControlStyles.SupportsTransparentBackColor,
            true);

        BackColor = Color.Transparent;
        Font = Theme.FontSmall;
        Height = 44;
        TabStop = false;
        Visible = false;
    }

    /// <summary>Message text. Empty text hides the banner automatically.</summary>
    public string Message
    {
        get => _message;
        set
        {
            _message = value ?? string.Empty;
            Visible = _message.Length > 0;
            Invalidate();
        }
    }

    /// <summary>Chooses the colour and icon of the banner.</summary>
    public BannerKind Kind
    {
        get => _kind;
        set
        {
            _kind = value;
            Invalidate();
        }
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        if (_message.Length == 0)
        {
            return;
        }

        Graphics graphics = e.Graphics;
        graphics.SmoothingMode = SmoothingMode.AntiAlias;
        graphics.PixelOffsetMode = PixelOffsetMode.HighQuality;

        Color background;
        Color border;
        Color foreground;
        IconKind icon;

        switch (_kind)
        {
            case BannerKind.Success:
                background = Color.FromArgb(234, 248, 241);
                border = Color.FromArgb(191, 230, 210);
                foreground = Color.FromArgb(22, 122, 76);
                icon = IconKind.Check;
                break;
            case BannerKind.Warning:
                background = Color.FromArgb(255, 246, 230);
                border = Color.FromArgb(245, 218, 176);
                foreground = Color.FromArgb(169, 106, 20);
                icon = IconKind.AlertTriangle;
                break;
            case BannerKind.Error:
                background = Color.FromArgb(253, 236, 236);
                border = Color.FromArgb(245, 194, 194);
                foreground = Color.FromArgb(184, 60, 60);
                icon = IconKind.AlertTriangle;
                break;
            default:
                background = Color.FromArgb(234, 241, 255);
                border = Color.FromArgb(201, 220, 255);
                foreground = Color.FromArgb(36, 84, 168);
                icon = IconKind.Info;
                break;
        }

        Rectangle bounds = new Rectangle(0, 0, Width - 1, Height - 1);
        Theme.FillRoundedRectangle(graphics, bounds, 10, background);
        Theme.DrawRoundedRectangle(graphics, bounds, 10, border, 1F);

        Rectangle iconBounds = new Rectangle(12, (Height - 18) / 2, 18, 18);
        Icons.Draw(graphics, icon, iconBounds, foreground, 1.8F);

        Rectangle textBounds = new Rectangle(40, 0, Math.Max(10, Width - 54), Height);
        TextRenderer.DrawText(
            graphics,
            _message,
            Font,
            textBounds,
            foreground,
            TextFormatFlags.Left
                | TextFormatFlags.VerticalCenter
                | TextFormatFlags.EndEllipsis
                | TextFormatFlags.NoPadding
                | TextFormatFlags.NoPrefix);
    }
}
