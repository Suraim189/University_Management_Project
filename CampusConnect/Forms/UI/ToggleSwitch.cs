using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

namespace CampusConnect.Forms.UI;

/// <summary>
/// A small on/off switch used instead of a standard checkbox for options
/// such as "Show password". Clicking the switch or pressing Space toggles
/// it and raises <see cref="CheckedChanged"/>.
/// </summary>
public sealed class ToggleSwitch : Control
{
    private bool _checked;
    private bool _hovered;

    public ToggleSwitch()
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
        Size = new Size(44, 24);
        TabStop = true;
        AccessibleRole = AccessibleRole.CheckButton;
    }

    /// <summary>Raised after <see cref="Checked"/> changes.</summary>
    public event EventHandler? CheckedChanged;

    /// <summary>True when the switch is on.</summary>
    public bool Checked
    {
        get => _checked;
        set
        {
            if (_checked == value)
            {
                return;
            }

            _checked = value;
            Invalidate();
            CheckedChanged?.Invoke(this, EventArgs.Empty);
        }
    }

    protected override void OnClick(EventArgs e)
    {
        base.OnClick(e);
        Checked = !Checked;
    }

    protected override void OnKeyDown(KeyEventArgs e)
    {
        base.OnKeyDown(e);

        if (e.KeyCode == Keys.Space)
        {
            Checked = !Checked;
            e.Handled = true;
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

    protected override void OnPaint(PaintEventArgs e)
    {
        Graphics graphics = e.Graphics;
        graphics.SmoothingMode = SmoothingMode.AntiAlias;
        graphics.PixelOffsetMode = PixelOffsetMode.HighQuality;

        int trackHeight = Math.Min(22, Height);
        Rectangle track = new Rectangle(0, (Height - trackHeight) / 2, Width - 1, trackHeight - 1);
        int radius = trackHeight / 2;

        Color trackColor;

        if (_checked)
        {
            trackColor = _hovered ? Theme.AccentHover : Theme.Accent;
        }
        else
        {
            trackColor = _hovered ? Color.FromArgb(180, 192, 210) : Color.FromArgb(198, 208, 222);
        }

        Theme.FillRoundedRectangle(graphics, track, radius, trackColor);

        if (Focused && ShowFocusCues)
        {
            Theme.DrawRoundedRectangle(
                graphics,
                Rectangle.Inflate(track, 2, 2),
                radius + 2,
                Theme.WithAlpha(Theme.Accent, 150),
                1.5F);
        }

        int knobSize = Math.Max(8, trackHeight - 6);
        int knobX = _checked ? track.Right - knobSize - 3 : track.Left + 3;
        int knobY = (Height - knobSize) / 2;

        using SolidBrush knobBrush = new SolidBrush(Color.White);
        graphics.FillEllipse(knobBrush, knobX, knobY, knobSize, knobSize);
        using Pen knobBorder = new Pen(Color.FromArgb(28, 15, 33, 62));
        graphics.DrawEllipse(knobBorder, knobX, knobY, knobSize, knobSize);
    }
}
