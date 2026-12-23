using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;
using CampusConnect.Forms.UI;

namespace CampusConnect.Forms.Views;

/// <summary>
/// Honest placeholder page for a sidebar module whose full screen is
/// scheduled for a later phase. It explains what the module will do and
/// never shows fake data or buttons that do not work yet.
/// </summary>
public sealed class ModulePlaceholderView : UserControl
{
    private const int CardWidth = 760;
    private const int CardHeight = 470;
    private const int FeatureRowHeight = 58;

    private readonly IconKind _icon;
    private readonly string[] _capabilities;

    private readonly CardPanel _card;
    private readonly Panel _iconTile;
    private readonly PillLabel _phasePill;
    private readonly Label _subtitleLabel;
    private readonly Label _comingSoonLabel;
    private readonly Panel[] _featurePanels;
    private readonly Label[] _featureLabels;
    private readonly Label _footnoteLabel;
    private readonly Label _cardTitleLabel;

    public ModulePlaceholderView(
        string title,
        string subtitle,
        IconKind icon,
        string phase,
        string[] capabilities)
    {
        if (title is null)
        {
            throw new ArgumentNullException(nameof(title));
        }

        if (subtitle is null)
        {
            throw new ArgumentNullException(nameof(subtitle));
        }

        if (phase is null)
        {
            throw new ArgumentNullException(nameof(phase));
        }

        if (capabilities is null)
        {
            throw new ArgumentNullException(nameof(capabilities));
        }

        _icon = icon;
        _capabilities = capabilities;

        BackColor = Theme.Canvas;
        DoubleBuffered = true;

        _card = new CardPanel();
        _card.CornerRadius = 18;
        _card.ShadowSize = 0;

        // Icon tile on the left side of the card header.
        _iconTile = new Panel();
        _iconTile.BackColor = Color.Transparent;
        _iconTile.Paint += IconTile_Paint;
        _card.Controls.Add(_iconTile);

        _phasePill = new PillLabel();
        _phasePill.BackColor = Theme.Surface;
        _phasePill.FillColor = Theme.Accent;
        _phasePill.Font = Theme.FontTiny;
        _phasePill.Height = 24;
        _phasePill.Text = phase.ToUpperInvariant();
        _card.Controls.Add(_phasePill);

        _cardTitleLabel = new Label();
        _cardTitleLabel.AutoSize = false;
        _cardTitleLabel.BackColor = Theme.Surface;
        _cardTitleLabel.Font = Theme.FontHeading;
        _cardTitleLabel.ForeColor = Theme.TextPrimary;
        _cardTitleLabel.Text = title;
        _cardTitleLabel.AutoEllipsis = true;
        _card.Controls.Add(_cardTitleLabel);

        _subtitleLabel = new Label();
        _subtitleLabel.AutoSize = false;
        _subtitleLabel.BackColor = Theme.Surface;
        _subtitleLabel.Font = Theme.FontBody;
        _subtitleLabel.ForeColor = Theme.TextSecondary;
        _subtitleLabel.AutoEllipsis = true;
        _subtitleLabel.Text = subtitle;
        _card.Controls.Add(_subtitleLabel);

        _comingSoonLabel = new Label();
        _comingSoonLabel.AutoSize = false;
        _comingSoonLabel.BackColor = Theme.Surface;
        _comingSoonLabel.Font = Theme.FontSmall;
        _comingSoonLabel.ForeColor = Theme.TextSecondary;
        _comingSoonLabel.Text =
            "This screen is planned for " + phase
            + ". The entry in the sidebar is ready so the navigation shell can be reviewed now.";
        _card.Controls.Add(_comingSoonLabel);

        // One row for each capability the module will deliver.
        _featurePanels = new Panel[_capabilities.Length];
        _featureLabels = new Label[_capabilities.Length];

        for (int i = 0; i < _capabilities.Length; i++)
        {
            Panel row = new Panel();
            row.BackColor = Theme.Surface;
            row.Paint += FeatureRow_Paint;
            _card.Controls.Add(row);
            _featurePanels[i] = row;

            Label label = new Label();
            label.AutoSize = false;
            label.BackColor = Theme.Surface;
            label.Font = Theme.FontSmall;
            label.ForeColor = Theme.TextPrimary;
            label.AutoEllipsis = true;
            label.Text = _capabilities[i];
            row.Controls.Add(label);
            _featureLabels[i] = label;
        }

        _footnoteLabel = new Label();
        _footnoteLabel.AutoSize = false;
        _footnoteLabel.BackColor = Theme.Surface;
        _footnoteLabel.Font = Theme.FontTiny;
        _footnoteLabel.ForeColor = Theme.TextMuted;
        _footnoteLabel.Text =
            "No campus records are changed by this page. Dashboard figures remain live.";
        _card.Controls.Add(_footnoteLabel);

        Controls.Add(_card);
        LayoutCard();
    }

    protected override void OnResize(EventArgs e)
    {
        base.OnResize(e);
        LayoutCard();
    }

    private void LayoutCard()
    {
        int availableWidth = Math.Max(320, ClientSize.Width - 48);
        int availableHeight = Math.Max(320, ClientSize.Height - 48);
        int cardWidth = Math.Min(CardWidth, Math.Max(320, availableWidth));
        int cardHeight = Math.Min(CardHeight, Math.Max(320, availableHeight));
        int left = Math.Max(24, (ClientSize.Width - cardWidth) / 2);
        int top = Math.Max(24, (ClientSize.Height - cardHeight) / 2);

        _card.SetBounds(left, top, cardWidth, cardHeight);

        int innerLeft = 32;
        int innerWidth = Math.Max(100, cardWidth - (innerLeft * 2));

        _iconTile.Location = new Point(innerLeft, 28);
        _iconTile.Size = new Size(56, 56);

        _cardTitleLabel.Location = new Point(innerLeft + 72, 26);
        _cardTitleLabel.Size = new Size(Math.Max(80, innerWidth - 150), 32);

        _subtitleLabel.Location = new Point(innerLeft + 73, 58);
        _subtitleLabel.Size = new Size(Math.Max(80, innerWidth - 140), 22);

        _phasePill.Location = new Point(innerLeft + innerWidth - _phasePill.Width, 32);

        _comingSoonLabel.Location = new Point(innerLeft, 104);
        _comingSoonLabel.Size = new Size(innerWidth, 40);

        int featuresTop = 154;

        for (int i = 0; i < _featurePanels.Length; i++)
        {
            Panel row = _featurePanels[i];
            row.Location = new Point(innerLeft, featuresTop + (i * FeatureRowHeight));
            row.Size = new Size(innerWidth, FeatureRowHeight - 8);

            _featureLabels[i].Location = new Point(36, 6);
            _featureLabels[i].Size = new Size(Math.Max(60, row.Width - 48), 22);
        }

        int footnoteTop = Math.Max(
            featuresTop + (_featurePanels.Length * FeatureRowHeight) + 8,
            cardHeight - 44);

        _footnoteLabel.Location = new Point(innerLeft, footnoteTop);
        _footnoteLabel.Size = new Size(innerWidth, 20);

        _card.Invalidate();
    }

    private void IconTile_Paint(object? sender, PaintEventArgs e)
    {
        Graphics graphics = e.Graphics;
        graphics.SmoothingMode = SmoothingMode.AntiAlias;
        graphics.PixelOffsetMode = PixelOffsetMode.HighQuality;

        Rectangle tile = new Rectangle(0, 0, _iconTile.Width - 1, _iconTile.Height - 1);
        Theme.FillRoundedRectangle(graphics, tile, 15, Theme.WithAlpha(Theme.Accent, 28));
        Icons.Draw(graphics, _icon, new Rectangle(14, 14, 28, 28), Theme.Accent, 2F);
    }

    private void FeatureRow_Paint(object? sender, PaintEventArgs e)
    {
        Graphics graphics = e.Graphics;
        graphics.SmoothingMode = SmoothingMode.AntiAlias;
        graphics.PixelOffsetMode = PixelOffsetMode.HighQuality;

        Rectangle badge = new Rectangle(0, 8, 22, 22);
        Theme.FillRoundedRectangle(graphics, badge, 11, Theme.WithAlpha(Theme.Success, 30));
        Icons.Draw(graphics, IconKind.Check, new Rectangle(4, 12, 14, 14), Theme.Success, 2F);
    }
}
