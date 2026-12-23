using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

namespace CampusConnect.Forms.UI;

/// <summary>
/// A small square icon-only button used for window controls, password reveal
/// and sign-out. It supports hover backgrounds, keyboard activation with
/// Space/Enter and a visible focus ring.
/// </summary>
public sealed class IconButton : Control
{
    private bool _hovered;
    private bool _pressed;
    private IconKind _icon = IconKind.Close;
    private Color _iconColor = Theme.TextSecondary;
    private Color _hoverColor = Theme.Canvas;
    private Color _pressedColor = Theme.Border;
    private int _iconSize = 18;
    private int _cornerRadius = 9;

    public IconButton()
    {
        SetStyle(
            ControlStyles.UserPaint
            | ControlStyles.AllPaintingInWmPaint
            | ControlStyles.OptimizedDoubleBuffer
            | ControlStyles.ResizeRedraw
            | ControlStyles.SupportsTransparentBackColor
            | ControlStyles.Selectable,
            true);

        BackColor = Color.Transparent;
        Cursor = Cursors.Hand;
        Size = new Size(36, 36);
        TabStop = true;
    }

    public IconKind Icon
    {
        get => _icon;
        set
        {
            _icon = value;
            Invalidate();
        }
    }

    public Color IconColor
    {
        get => _iconColor;
        set
        {
            _iconColor = value;
            Invalidate();
        }
    }

    public Color HoverColor
    {
        get => _hoverColor;
        set
        {
            _hoverColor = value;
            Invalidate();
        }
    }

    public Color PressedColor
    {
        get => _pressedColor;
        set
        {
            _pressedColor = value;
            Invalidate();
        }
    }

    public int IconSize
    {
        get => _iconSize;
        set
        {
            _iconSize = Math.Max(8, value);
            Invalidate();
        }
    }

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

    protected override void OnMouseDown(MouseEventArgs e)
    {
        base.OnMouseDown(e);

        if (e.Button == MouseButtons.Left)
        {
            _pressed = true;
            Invalidate();
        }
    }

    protected override void OnMouseUp(MouseEventArgs e)
    {
        base.OnMouseUp(e);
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

    protected override void OnKeyDown(KeyEventArgs e)
    {
        base.OnKeyDown(e);

        // A plain Control does not raise Click for Space/Enter by itself.
        if (e.KeyCode == Keys.Space || e.KeyCode == Keys.Enter)
        {
            OnClick(EventArgs.Empty);
            e.Handled = true;
        }
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        Graphics graphics = e.Graphics;
        graphics.SmoothingMode = SmoothingMode.AntiAlias;
        graphics.PixelOffsetMode = PixelOffsetMode.HighQuality;

        Rectangle bounds = new Rectangle(0, 0, Width - 1, Height - 1);

        if (Enabled && (_pressed || _hovered))
        {
            Color background = _pressed ? _pressedColor : _hoverColor;
            Theme.FillRoundedRectangle(graphics, bounds, _cornerRadius, background);
        }

        if (Focused && ShowFocusCues)
        {
            Theme.DrawRoundedRectangle(
                graphics,
                bounds,
                _cornerRadius,
                Theme.WithAlpha(Theme.Accent, 150),
                1.5F);
        }

        Color color = Enabled ? _iconColor : Theme.TextMuted;
        int offsetX = (Width - _iconSize) / 2;
        int offsetY = (Height - _iconSize) / 2;
        Rectangle iconBounds = new Rectangle(offsetX, offsetY, _iconSize, _iconSize);
        Icons.Draw(graphics, _icon, iconBounds, color, 1.8F);
    }
}
