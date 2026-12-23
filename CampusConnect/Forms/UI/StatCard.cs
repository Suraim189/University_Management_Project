using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

namespace CampusConnect.Forms.UI;

/// <summary>
/// A dashboard key-figure card: a tinted icon tile, a small title, a large
/// value and a short hint. Every property repaints immediately so live
/// counts can be updated without rebuilding the control.
/// </summary>
public sealed class StatCard : Control
{
    private string _title = "Title";
    private string _value = "0";
    private string _hint = string.Empty;
    private IconKind _icon = IconKind.Dashboard;
    private Color _accentColor = Theme.Accent;

    public StatCard()
    {
        SetStyle(
            ControlStyles.UserPaint
            | ControlStyles.AllPaintingInWmPaint
            | ControlStyles.OptimizedDoubleBuffer
            | ControlStyles.ResizeRedraw
            | ControlStyles.SupportsTransparentBackColor,
            true);

        BackColor = Color.Transparent;
        Size = new Size(320, 112);
        TabStop = false;
    }

    /// <summary>Short label shown above the value.</summary>
    public string Title
    {
        get => _title;
        set
        {
            _title = value ?? string.Empty;
            Invalidate();
        }
    }

    /// <summary>Large figure shown in the card.</summary>
    public string Value
    {
        get => _value;
        set
        {
            _value = value ?? string.Empty;
            Invalidate();
        }
    }

    /// <summary>Small helper line below the value.</summary>
    public string Hint
    {
        get => _hint;
        set
        {
            _hint = value ?? string.Empty;
            Invalidate();
        }
    }

    /// <summary>Icon drawn inside the tinted tile.</summary>
    public IconKind Icon
    {
        get => _icon;
        set
        {
            _icon = value;
            Invalidate();
        }
    }

    /// <summary>Accent colour for the icon tile and its icon.</summary>
    public Color AccentColor
    {
        get => _accentColor;
        set
        {
            _accentColor = value;
            Invalidate();
        }
    }

    /// <summary>Updates the title, value and hint in one repaint.</summary>
    public void SetData(string title, string value, string hint)
    {
        _title = title ?? string.Empty;
        _value = value ?? string.Empty;
        _hint = hint ?? string.Empty;
        Invalidate();
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        Graphics graphics = e.Graphics;
        graphics.SmoothingMode = SmoothingMode.AntiAlias;
        graphics.PixelOffsetMode = PixelOffsetMode.HighQuality;

        Rectangle cardBounds = new Rectangle(0, 0, Width - 1, Height - 1);
        Theme.FillRoundedRectangle(graphics, cardBounds, 14, Theme.Surface);
        Theme.DrawRoundedRectangle(graphics, cardBounds, 14, Theme.Border, 1F);

        // Tinted square that holds the icon.
        int tileSize = 42;
        Rectangle tileBounds = new Rectangle(18, 18, tileSize, tileSize);
        Theme.FillRoundedRectangle(graphics, tileBounds, 11, Theme.WithAlpha(_accentColor, 24));

        Rectangle iconBounds = new Rectangle(18 + 11, 18 + 11, 20, 20);
        Icons.Draw(graphics, _icon, iconBounds, _accentColor, 1.9F);

        int textLeft = 74;
        int textWidth = Math.Max(20, Width - textLeft - 14);

        TextRenderer.DrawText(
            graphics,
            _title,
            Theme.FontSmall,
            new Rectangle(textLeft, 16, textWidth, 18),
            Theme.TextSecondary,
            TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix);

        TextRenderer.DrawText(
            graphics,
            _value,
            Theme.FontStat,
            new Rectangle(textLeft, 34, textWidth, 36),
            Theme.TextPrimary,
            TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix);

        TextRenderer.DrawText(
            graphics,
            _hint,
            Theme.FontTiny,
            new Rectangle(textLeft, 74, textWidth, 18),
            Theme.TextMuted,
            TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix);
    }
}
