using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

namespace CampusConnect.Forms.UI;

/// <summary>
/// A rounded, single-line input field: a borderless <see cref="TextBox"/>
/// hosted inside a painted rounded panel. The border highlights on hover and
/// focus, and the inner text box supports a placeholder via .NET's
/// <see cref="TextBox.PlaceholderText"/>.
///
/// Forms may read <see cref="InputText"/> and use <see cref="InnerTextBox"/>
/// for focus/selection. They must never touch files or services from here.
/// </summary>
public sealed class RoundedTextBox : UserControl
{
    private readonly TextBox _textBox;
    private bool _hovered;
    private bool _focused;
    private int _cornerRadius = 10;
    private int _rightPadding = 14;

    public RoundedTextBox()
    {
        SetStyle(
            ControlStyles.UserPaint
            | ControlStyles.AllPaintingInWmPaint
            | ControlStyles.OptimizedDoubleBuffer
            | ControlStyles.ResizeRedraw
            | ControlStyles.SupportsTransparentBackColor,
            true);

        BackColor = Color.Transparent;

        _textBox = new TextBox();
        _textBox.BorderStyle = BorderStyle.None;
        _textBox.Font = Theme.FontBody;
        _textBox.ForeColor = Theme.TextPrimary;
        _textBox.BackColor = Theme.Surface;
        _textBox.GotFocus += TextBox_GotFocus;
        _textBox.LostFocus += TextBox_LostFocus;
        _textBox.MouseEnter += TextBox_MouseEnter;
        _textBox.MouseLeave += TextBox_MouseLeave;
        Controls.Add(_textBox);

        Size = new Size(320, 46);
    }

    /// <summary>The hosted text box. Use it for focus, selection and events.</summary>
    public TextBox InnerTextBox => _textBox;

    /// <summary>The text typed into the field.</summary>
    public string InputText
    {
        get => _textBox.Text;
        set => _textBox.Text = value ?? string.Empty;
    }

    /// <summary>Grey hint shown while the field is empty.</summary>
    public string PlaceholderText
    {
        get => _textBox.PlaceholderText;
        set => _textBox.PlaceholderText = value ?? string.Empty;
    }

    /// <summary>Hides typed characters for password fields.</summary>
    public bool UseSystemPasswordChar
    {
        get => _textBox.UseSystemPasswordChar;
        set => _textBox.UseSystemPasswordChar = value;
    }

    /// <summary>Maximum number of characters the user may type.</summary>
    public int MaxLength
    {
        get => _textBox.MaxLength;
        set => _textBox.MaxLength = value;
    }

    /// <summary>Space reserved on the right for an eye/clear icon button.</summary>
    public int RightPadding
    {
        get => _rightPadding;
        set
        {
            _rightPadding = Math.Max(14, value);
            LayoutTextBox();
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

    protected override void OnResize(EventArgs e)
    {
        base.OnResize(e);
        LayoutTextBox();
        Invalidate();
    }

    protected override void OnEnabledChanged(EventArgs e)
    {
        base.OnEnabledChanged(e);
        _textBox.Enabled = Enabled;
        _textBox.BackColor = Enabled ? Theme.Surface : Theme.SurfaceMuted;
        Invalidate();
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        Graphics graphics = e.Graphics;
        graphics.SmoothingMode = SmoothingMode.AntiAlias;
        graphics.PixelOffsetMode = PixelOffsetMode.HighQuality;

        Rectangle bounds = new Rectangle(1, 1, Width - 3, Height - 3);
        Color surface = Enabled ? Theme.Surface : Theme.SurfaceMuted;
        Theme.FillRoundedRectangle(graphics, bounds, _cornerRadius, surface);

        Color borderColor = Theme.Border;
        float borderWidth = 1F;

        if (!Enabled)
        {
            borderColor = Theme.Border;
        }
        else if (_focused)
        {
            borderColor = Theme.Accent;
            borderWidth = 1.8F;
        }
        else if (_hovered)
        {
            borderColor = Theme.BorderStrong;
        }

        Theme.DrawRoundedRectangle(graphics, bounds, _cornerRadius, borderColor, borderWidth);
    }

    private void LayoutTextBox()
    {
        const int LeftInset = 15;

        // The inner text box has a fixed height set by its font, so centre it
        // vertically inside the taller rounded field.
        int top = (Height - _textBox.Height) / 2;
        int width = Math.Max(10, Width - LeftInset - _rightPadding);
        _textBox.Location = new Point(LeftInset, Math.Max(0, top));
        _textBox.Width = width;
    }

    private void TextBox_GotFocus(object? sender, EventArgs e)
    {
        _focused = true;
        Invalidate();
    }

    private void TextBox_LostFocus(object? sender, EventArgs e)
    {
        _focused = false;
        Invalidate();
    }

    private void TextBox_MouseEnter(object? sender, EventArgs e)
    {
        _hovered = true;
        Invalidate();
    }

    private void TextBox_MouseLeave(object? sender, EventArgs e)
    {
        _hovered = false;
        Invalidate();
    }
}
