using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

namespace CampusConnect.Forms.UI;

/// <summary>Named colour presets for <see cref="RoundedButton"/>.</summary>
public enum ButtonStyle
{
    Primary,
    Secondary,
    Ghost,
    Danger
}

/// <summary>
/// A flat, rounded button with hover, pressed, disabled and keyboard focus
/// states. It derives from <see cref="Button"/> so form AcceptButton and
/// CancelButton keep working, but all painting is done here.
/// </summary>
public sealed class RoundedButton : Button
{
    private bool _hovered;
    private bool _pressed;
    private ButtonStyle _buttonStyle = ButtonStyle.Primary;
    private IconKind? _icon;
    private int _cornerRadius = 10;

    public RoundedButton()
    {
        SetStyle(
            ControlStyles.UserPaint
            | ControlStyles.AllPaintingInWmPaint
            | ControlStyles.OptimizedDoubleBuffer
            | ControlStyles.ResizeRedraw
            | ControlStyles.SupportsTransparentBackColor,
            true);

        FlatStyle = FlatStyle.Flat;
        FlatAppearance.BorderSize = 0;
        BackColor = Color.Transparent;
        Font = Theme.FontBodyBold;
        ForeColor = Theme.Surface;
        Cursor = Cursors.Hand;
        Size = new Size(160, 46);
        UseVisualStyleBackColor = false;
    }

    /// <summary>Colour preset. The preset decides fill, border and text colours.</summary>
    public ButtonStyle ButtonStyle
    {
        get => _buttonStyle;
        set
        {
            _buttonStyle = value;
            Invalidate();
        }
    }

    /// <summary>Optional vector icon drawn to the left of the text.</summary>
    public IconKind? Icon
    {
        get => _icon;
        set
        {
            _icon = value;
            Invalidate();
        }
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

    protected override void OnMouseEnter(EventArgs e)
    {
        base.OnMouseEnter(e);
        _hovered = true;
        Invalidate();
    }

    protected override void OnMouseLeave(EventArgs e)
    {
        base.OnMouseLeave(e);
        _hovered = false;
        _pressed = false;
        Invalidate();
    }

    protected override void OnMouseDown(MouseEventArgs mevent)
    {
        base.OnMouseDown(mevent);

        if (mevent.Button == MouseButtons.Left)
        {
            _pressed = true;
            Invalidate();
        }
    }

    protected override void OnMouseUp(MouseEventArgs mevent)
    {
        base.OnMouseUp(mevent);
        _pressed = false;
        Invalidate();
    }

    protected override void OnEnabledChanged(EventArgs e)
    {
        base.OnEnabledChanged(e);
        Invalidate();
    }

    protected override void OnGotFocus(EventArgs e)
    {
        base.OnGotFocus(e);
        Invalidate();
    }

    protected override void OnLostFocus(EventArgs e)
    {
        base.OnLostFocus(e);
        Invalidate();
    }

    protected override void OnPaintBackground(PaintEventArgs pevent)
    {
        // A transparent button normally asks its parent to paint the
        // background. The double buffer can keep old pixels in the one-pixel
        // margin around the rounded shape (seen as blue slivers on Wine), so
        // clear the whole control with the nearest solid parent colour first.
        Color background = ResolveParentBackgroundColor();

        using SolidBrush brush = new SolidBrush(background);
        pevent.Graphics.FillRectangle(brush, ClientRectangle);
    }

    /// <summary>
    /// Finds the first ancestor with a solid background colour. Transparent
    /// parents like panels inherit the colour of the form behind them.
    /// </summary>
    private Color ResolveParentBackgroundColor()
    {
        Control? parent = Parent;

        while (parent is not null)
        {
            if (parent.BackColor.A == 255)
            {
                return parent.BackColor;
            }

            parent = parent.Parent;
        }

        return Theme.Surface;
    }

    protected override void OnPaint(PaintEventArgs pevent)
    {
        Graphics graphics = pevent.Graphics;
        graphics.SmoothingMode = SmoothingMode.AntiAlias;
        graphics.PixelOffsetMode = PixelOffsetMode.HighQuality;

        // ButtonBase marks the control opaque, which can skip
        // OnPaintBackground. The shared double buffer then keeps pixels from
        // whatever was painted before (seen as blue corners under Wine), so
        // clear the whole control here before drawing the rounded shape.
        Color background = ResolveParentBackgroundColor();

        using (SolidBrush backgroundBrush = new SolidBrush(background))
        {
            graphics.FillRectangle(backgroundBrush, ClientRectangle);
        }

        // One pixel margin leaves room for the focus ring.
        Rectangle bounds = new Rectangle(1, 1, Width - 2, Height - 2);
        Color fillColor = ResolveFillColor();
        Color borderColor = ResolveBorderColor();

        if (fillColor.A > 0)
        {
            Theme.FillRoundedRectangle(graphics, bounds, _cornerRadius, fillColor);
        }

        if (borderColor.A > 0)
        {
            Theme.DrawRoundedRectangle(graphics, bounds, _cornerRadius, borderColor, 1F);
        }

        if (Focused && ShowFocusCues)
        {
            Rectangle focusBounds = Rectangle.Inflate(bounds, -3, -3);
            Theme.DrawRoundedRectangle(
                graphics,
                focusBounds,
                Math.Max(0, _cornerRadius - 3),
                Theme.WithAlpha(Theme.Accent, 140),
                1.5F);
        }

        DrawContent(graphics, bounds);
    }

    private void DrawContent(Graphics graphics, Rectangle bounds)
    {
        Color textColor = ResolveTextColor();
        string label = Text ?? string.Empty;

        Size textSize = TextRenderer.MeasureText(
            label,
            Font,
            new Size(Math.Max(1, Width), Math.Max(1, Height)),
            TextFormatFlags.NoPadding);

        int iconSize = _icon.HasValue ? 18 : 0;
        int gap = _icon.HasValue && label.Length > 0 ? 8 : 0;
        int contentWidth = iconSize + gap + textSize.Width;
        int startX = bounds.X + ((bounds.Width - contentWidth) / 2);
        int centerY = bounds.Y + (bounds.Height / 2);

        if (_icon.HasValue)
        {
            Rectangle iconBounds = new Rectangle(startX, centerY - (iconSize / 2), iconSize, iconSize);
            Icons.Draw(graphics, _icon.Value, iconBounds, textColor, 1.9F);
            startX += iconSize + gap;
        }

        if (label.Length > 0)
        {
            Rectangle textBounds = new Rectangle(startX, bounds.Y, textSize.Width + 2, bounds.Height);
            TextRenderer.DrawText(
                graphics,
                label,
                Font,
                textBounds,
                textColor,
                TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding);
        }
    }

    private Color ResolveFillColor()
    {
        if (!Enabled)
        {
            if (_buttonStyle == ButtonStyle.Ghost)
            {
                return Color.Transparent;
            }

            return Theme.Blend(ResolveBaseFillColor(), Theme.Surface, 0.55);
        }

        if (_pressed)
        {
            return ResolvePressedFillColor();
        }

        if (_hovered)
        {
            return ResolveHoverFillColor();
        }

        return ResolveBaseFillColor();
    }

    private Color ResolveBaseFillColor()
    {
        switch (_buttonStyle)
        {
            case ButtonStyle.Primary:
                return Theme.Accent;
            case ButtonStyle.Danger:
                return Theme.Danger;
            case ButtonStyle.Secondary:
                return Theme.Surface;
            default:
                return Color.Transparent;
        }
    }

    private Color ResolveHoverFillColor()
    {
        switch (_buttonStyle)
        {
            case ButtonStyle.Primary:
                return Theme.AccentHover;
            case ButtonStyle.Danger:
                return Theme.Blend(Theme.Danger, Color.Black, 0.12);
            case ButtonStyle.Secondary:
                return Theme.Canvas;
            default:
                return Theme.WithAlpha(Theme.TextPrimary, 14);
        }
    }

    private Color ResolvePressedFillColor()
    {
        switch (_buttonStyle)
        {
            case ButtonStyle.Primary:
                return Theme.AccentPressed;
            case ButtonStyle.Danger:
                return Theme.Blend(Theme.Danger, Color.Black, 0.22);
            case ButtonStyle.Secondary:
                return Theme.Blend(Theme.Canvas, Theme.Border, 0.6);
            default:
                return Theme.WithAlpha(Theme.TextPrimary, 24);
        }
    }

    private Color ResolveBorderColor()
    {
        if (_buttonStyle != ButtonStyle.Secondary)
        {
            return Color.Transparent;
        }

        if (!Enabled)
        {
            return Theme.Border;
        }

        return _hovered || _pressed ? Theme.BorderStrong : Theme.Border;
    }

    private Color ResolveTextColor()
    {
        if (!Enabled)
        {
            return Theme.TextMuted;
        }

        if (_buttonStyle == ButtonStyle.Secondary)
        {
            return Theme.TextPrimary;
        }

        if (_buttonStyle == ButtonStyle.Ghost)
        {
            return _hovered || _pressed ? Theme.TextPrimary : Theme.TextSecondary;
        }

        return Color.White;
    }
}
