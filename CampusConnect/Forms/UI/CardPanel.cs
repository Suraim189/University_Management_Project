using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

namespace CampusConnect.Forms.UI;

/// <summary>
/// A rounded surface used to group related content. It stays a normal
/// <see cref="Panel"/> so forms can dock or position child controls inside
/// it just like a regular panel.
/// </summary>
public sealed class CardPanel : Panel
{
    private int _cornerRadius = 14;
    private Color _surfaceColor = Theme.Surface;
    private Color _borderColor = Theme.Border;
    private int _shadowSize;
    private bool _showBorder = true;

    public CardPanel()
    {
        SetStyle(
            ControlStyles.UserPaint
            | ControlStyles.AllPaintingInWmPaint
            | ControlStyles.OptimizedDoubleBuffer
            | ControlStyles.ResizeRedraw
            | ControlStyles.SupportsTransparentBackColor,
            true);

        BackColor = Color.Transparent;
        Padding = new Padding(20, 18, 20, 18);
    }

    /// <summary>Corner radius in pixels.</summary>
    public int CornerRadius
    {
        get => _cornerRadius;
        set
        {
            _cornerRadius = Math.Max(0, value);
            Invalidate();
        }
    }

    /// <summary>Fill colour of the card surface.</summary>
    public Color SurfaceColor
    {
        get => _surfaceColor;
        set
        {
            _surfaceColor = value;
            Invalidate();
        }
    }

    /// <summary>Outline colour of the card.</summary>
    public Color BorderColor
    {
        get => _borderColor;
        set
        {
            _borderColor = value;
            Invalidate();
        }
    }

    /// <summary>Soft shadow spread in pixels; 0 disables the shadow.</summary>
    public int ShadowSize
    {
        get => _shadowSize;
        set
        {
            _shadowSize = Math.Max(0, value);
            Invalidate();
        }
    }

    /// <summary>Shows or hides the 1px outline.</summary>
    public bool ShowBorder
    {
        get => _showBorder;
        set
        {
            _showBorder = value;
            Invalidate();
        }
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        Graphics graphics = e.Graphics;
        graphics.SmoothingMode = SmoothingMode.AntiAlias;
        graphics.PixelOffsetMode = PixelOffsetMode.HighQuality;

        // When a shadow is enabled the card is inset slightly so the shadow
        // stays inside the control bounds and is not clipped.
        int inset = _shadowSize;
        Rectangle cardBounds = new Rectangle(
            inset,
            inset,
            Width - (inset * 2) - 1,
            Height - (inset * 2) - 1);

        if (cardBounds.Width > 0 && cardBounds.Height > 0)
        {
            if (_shadowSize > 0)
            {
                Theme.DrawShadow(graphics, cardBounds, _cornerRadius, _shadowSize);
            }

            Theme.FillRoundedRectangle(graphics, cardBounds, _cornerRadius, _surfaceColor);

            if (_showBorder)
            {
                Theme.DrawRoundedRectangle(graphics, cardBounds, _cornerRadius, _borderColor, 1F);
            }
        }

        // Raise any external Paint handlers after the surface is drawn.
        base.OnPaint(e);
    }
}
