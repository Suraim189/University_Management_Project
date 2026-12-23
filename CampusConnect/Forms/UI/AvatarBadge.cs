using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

namespace CampusConnect.Forms.UI;

/// <summary>
/// A circular avatar showing the user's initials. It replaces a photo so the
/// application needs no image assets.
/// </summary>
public sealed class AvatarBadge : Control
{
    private string _initials = "CC";
    private Color _fillColor = Theme.Accent;
    private Color _textColor = Color.White;
    private Color _ringColor = Theme.Surface;
    private int _ringWidth;

    public AvatarBadge()
    {
        SetStyle(
            ControlStyles.UserPaint
            | ControlStyles.AllPaintingInWmPaint
            | ControlStyles.OptimizedDoubleBuffer
            | ControlStyles.ResizeRedraw
            | ControlStyles.SupportsTransparentBackColor,
            true);

        BackColor = Color.Transparent;
        Font = Theme.FontSmallBold;
        Size = new Size(40, 40);
        TabStop = false;
    }

    /// <summary>One or two letters shown in the circle.</summary>
    public string Initials
    {
        get => _initials;
        set
        {
            _initials = value ?? string.Empty;
            Invalidate();
        }
    }

    /// <summary>Circle fill colour.</summary>
    public Color FillColor
    {
        get => _fillColor;
        set
        {
            _fillColor = value;
            Invalidate();
        }
    }

    /// <summary>Initials colour.</summary>
    public Color TextColor
    {
        get => _textColor;
        set
        {
            _textColor = value;
            Invalidate();
        }
    }

    /// <summary>Optional outer ring colour (for example white on a navy bar).</summary>
    public Color RingColor
    {
        get => _ringColor;
        set
        {
            _ringColor = value;
            Invalidate();
        }
    }

    /// <summary>Outer ring thickness in pixels; 0 hides the ring.</summary>
    public int RingWidth
    {
        get => _ringWidth;
        set
        {
            _ringWidth = Math.Max(0, value);
            Invalidate();
        }
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        Graphics graphics = e.Graphics;
        graphics.SmoothingMode = SmoothingMode.AntiAlias;
        graphics.PixelOffsetMode = PixelOffsetMode.HighQuality;

        int ring = _ringWidth;
        Rectangle outer = new Rectangle(0, 0, Width - 1, Height - 1);

        if (ring > 0)
        {
            using SolidBrush ringBrush = new SolidBrush(_ringColor);
            graphics.FillEllipse(ringBrush, outer);
        }

        Rectangle inner = new Rectangle(ring, ring, Width - (ring * 2) - 1, Height - (ring * 2) - 1);
        using SolidBrush fillBrush = new SolidBrush(_fillColor);
        graphics.FillEllipse(fillBrush, inner);

        TextRenderer.DrawText(
            graphics,
            _initials,
            Font,
            inner,
            _textColor,
            TextFormatFlags.HorizontalCenter
                | TextFormatFlags.VerticalCenter
                | TextFormatFlags.NoPadding
                | TextFormatFlags.SingleLine);
    }
}
