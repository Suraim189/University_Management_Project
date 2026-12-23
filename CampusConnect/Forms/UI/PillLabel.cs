using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

namespace CampusConnect.Forms.UI;

/// <summary>
/// A small rounded badge for roles and statuses. Soft style shows tinted
/// background with coloured text; solid style shows a solid pill with white
/// text (useful on dark surfaces).
/// </summary>
public sealed class PillLabel : Control
{
    private Color _fillColor = Theme.Accent;
    private Color _textColor = Color.White;
    private bool _solid;

    public PillLabel()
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
        Height = 24;
        Width = 80;
        TabStop = false;
    }

    /// <summary>Base colour of the badge.</summary>
    public Color FillColor
    {
        get => _fillColor;
        set
        {
            _fillColor = value;
            Invalidate();
        }
    }

    /// <summary>Text colour used when <see cref="Solid"/> is true.</summary>
    public Color TextColor
    {
        get => _textColor;
        set
        {
            _textColor = value;
            Invalidate();
        }
    }

    /// <summary>True draws a solid pill; false draws a soft tinted pill.</summary>
    public bool Solid
    {
        get => _solid;
        set
        {
            _solid = value;
            Invalidate();
        }
    }

    protected override void OnTextChanged(EventArgs e)
    {
        base.OnTextChanged(e);
        UpdateWidth();
        Invalidate();
    }

    protected override void OnFontChanged(EventArgs e)
    {
        base.OnFontChanged(e);
        UpdateWidth();
        Invalidate();
    }

    protected override void OnHandleCreated(EventArgs e)
    {
        base.OnHandleCreated(e);
        UpdateWidth();
    }

    private void UpdateWidth()
    {
        // MeasureText with NoPadding gives the exact text width, then the
        // padding on both sides is added.
        Size textSize = TextRenderer.MeasureText(
            Text ?? string.Empty,
            Font,
            new Size(400, 100),
            TextFormatFlags.NoPadding);

        Width = textSize.Width + 24;
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        Graphics graphics = e.Graphics;
        graphics.SmoothingMode = SmoothingMode.AntiAlias;
        graphics.PixelOffsetMode = PixelOffsetMode.HighQuality;

        Rectangle bounds = new Rectangle(0, 0, Width - 1, Height - 1);
        int radius = Math.Max(0, Height / 2);

        if (_solid)
        {
            Theme.FillRoundedRectangle(graphics, bounds, radius, _fillColor);
        }
        else
        {
            Theme.FillRoundedRectangle(graphics, bounds, radius, Theme.WithAlpha(_fillColor, 26));
        }

        Color textColor = _solid ? _textColor : _fillColor;
        TextRenderer.DrawText(
            graphics,
            Text ?? string.Empty,
            Font,
            bounds,
            textColor,
            TextFormatFlags.HorizontalCenter
                | TextFormatFlags.VerticalCenter
                | TextFormatFlags.NoPadding
                | TextFormatFlags.SingleLine
                | TextFormatFlags.NoPrefix);
    }
}
