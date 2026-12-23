using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

namespace CampusConnect.Forms.UI;

/// <summary>
/// One sidebar navigation entry: an icon, a text label and an active
/// highlight. It is a plain <see cref="Control"/> so the dashboard can keep
/// a single list of entries and switch the active one in one place.
/// </summary>
public sealed class NavButton : Control
{
    private bool _hovered;
    private bool _pressed;
    private IconKind _icon = IconKind.Dashboard;
    private bool _isActive;

    public NavButton()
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
        Font = Theme.FontBody;
        Height = 44;
        Cursor = Cursors.Hand;
        TabStop = true;
    }

    /// <summary>Icon shown at the left of the entry.</summary>
    public IconKind Icon
    {
        get => _icon;
        set
        {
            _icon = value;
            Invalidate();
        }
    }

    /// <summary>True for the currently selected module.</summary>
    public bool IsActive
    {
        get => _isActive;
        set
        {
            _isActive = value;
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

        // Plain controls need explicit Space/Enter handling for keyboard use.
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

        Rectangle pill = new Rectangle(0, 2, Width - 1, Height - 5);

        if (_isActive)
        {
            // A translucent white wash keeps the entry readable on any navy.
            Theme.FillRoundedRectangle(graphics, pill, 10, Color.FromArgb(30, 255, 255, 255));
        }
        else if (_pressed)
        {
            Theme.FillRoundedRectangle(graphics, pill, 10, Color.FromArgb(22, 255, 255, 255));
        }
        else if (_hovered)
        {
            Theme.FillRoundedRectangle(graphics, pill, 10, Color.FromArgb(14, 255, 255, 255));
        }

        if (_isActive)
        {
            // Small gold marker marks the selected module.
            Rectangle marker = new Rectangle(0, (Height - 20) / 2, 3, 20);
            Theme.FillRoundedRectangle(graphics, marker, 2, Theme.Gold);
        }

        if (Focused && ShowFocusCues)
        {
            Theme.DrawRoundedRectangle(graphics, pill, 10, Color.FromArgb(105, 255, 255, 255), 1F);
        }

        Color iconColor;
        Color textColor;

        if (_isActive)
        {
            iconColor = Theme.Gold;
            textColor = Color.White;
        }
        else if (_hovered || _pressed)
        {
            iconColor = Color.FromArgb(214, 226, 243);
            textColor = Color.FromArgb(240, 245, 252);
        }
        else
        {
            iconColor = Theme.SidebarMuted;
            textColor = Theme.SidebarText;
        }

        int iconSize = 18;
        int iconX = 17;
        int iconY = (Height - iconSize) / 2;
        Icons.Draw(graphics, _icon, new Rectangle(iconX, iconY, iconSize, iconSize), iconColor, 1.8F);

        Rectangle textBounds = new Rectangle(46, 0, Math.Max(10, Width - 54), Height);
        TextRenderer.DrawText(
            graphics,
            Text ?? string.Empty,
            Font,
            textBounds,
            textColor,
            TextFormatFlags.Left
                | TextFormatFlags.VerticalCenter
                | TextFormatFlags.EndEllipsis
                | TextFormatFlags.NoPrefix);
    }
}
