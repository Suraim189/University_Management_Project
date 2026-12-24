using System.Drawing;
using System.Drawing.Drawing2D;
using System.Globalization;
using System.Windows.Forms;
using CampusConnect.Forms.UI;
using CampusConnect.Models;
using CampusConnect.Services;

namespace CampusConnect.Forms.Views;

/// <summary>
/// Dashboard home page: greeting banner, six live statistic cards, recent
/// activity and a storage snapshot. All numbers come from
/// <see cref="DashboardService"/>; the view never reads files or changes data.
/// </summary>
public sealed class DashboardHomeView : UserControl
{
    private const int SidePadding = Theme.PagePadding;
    private const int TopPadding = 14;
    private const int BottomPadding = 12;
    private const int Gap = 10;
    private const int BannerHeight = 112;
    private const int StatCardHeight = 92;
    private const int MinBottomCardsHeight = 280;
    private const int MaxBottomCardsHeight = 360;
    private const int ActivityRowHeight = 40;
    private const int SnapshotRowSpacing = 34;
    private const int SnapshotRowsTop = 64;
    private const int MaxActivityRows = 5;

    private readonly DashboardService _dashboardService;
    private readonly LoginSession _session;

    private readonly Panel _root;
    private readonly GradientPanel _welcomeBanner;
    private readonly Label _greetingLabel;
    private readonly Label _welcomeSubtitleLabel;
    private readonly Label _bannerDateLabel;
    private readonly StatCard[] _statCards;
    private readonly CardPanel _activityCard;
    private readonly Label _activityTitleLabel;
    private readonly Label _activitySubtitleLabel;
    private readonly Panel _activityRowsHost;
    private readonly Label _activityEmptyLabel;
    private readonly CardPanel _snapshotCard;
    private readonly Label _snapshotTitleLabel;
    private readonly Label _snapshotSubtitleLabel;
    private readonly PillLabel _snapshotPill;
    private readonly Label[] _snapshotNameLabels;
    private readonly Label[] _snapshotValueLabels;

    private bool _layingOut;
    private bool _isReady;

    public DashboardHomeView(DashboardService dashboardService, LoginSession session)
    {
        if (dashboardService is null)
        {
            throw new ArgumentNullException(nameof(dashboardService));
        }

        if (session is null)
        {
            throw new ArgumentNullException(nameof(session));
        }

        _dashboardService = dashboardService;
        _session = session;

        AutoScroll = true;
        BackColor = Theme.Canvas;
        DoubleBuffered = true;
        Size = new Size(1104, 748);

        _root = new Panel();
        _root.BackColor = Theme.Canvas;
        _root.Dock = DockStyle.Top;
        _root.Height = 720;
        _root.Resize += Root_Resize;

        // Welcome banner with greeting and today's date.
        _welcomeBanner = new GradientPanel();
        _welcomeBanner.StartColor = Color.FromArgb(17, 38, 74);
        _welcomeBanner.EndColor = Color.FromArgb(37, 78, 148);
        _welcomeBanner.GradientMode = LinearGradientMode.ForwardDiagonal;
        _welcomeBanner.Location = new Point(SidePadding, TopPadding);
        _welcomeBanner.Size = new Size(900, BannerHeight);
        _welcomeBanner.Paint += WelcomeBanner_Paint;
        _welcomeBanner.Resize += WelcomeBanner_Resize;
        _root.Controls.Add(_welcomeBanner);

        _greetingLabel = new Label();
        _greetingLabel.AutoSize = true;
        _greetingLabel.BackColor = Color.Transparent;
        _greetingLabel.Font = Theme.FontBannerTitle;
        _greetingLabel.ForeColor = Color.White;
        _greetingLabel.Location = new Point(28, 20);
        _greetingLabel.Name = "_greetingLabel";
        _welcomeBanner.Controls.Add(_greetingLabel);

        _welcomeSubtitleLabel = new Label();
        _welcomeSubtitleLabel.AutoSize = true;
        _welcomeSubtitleLabel.BackColor = Color.Transparent;
        _welcomeSubtitleLabel.Font = Theme.FontBody;
        _welcomeSubtitleLabel.ForeColor = Color.FromArgb(199, 212, 235);
        _welcomeSubtitleLabel.Location = new Point(30, 62);
        _welcomeSubtitleLabel.Name = "_welcomeSubtitleLabel";
        _welcomeSubtitleLabel.Text = "Here is what is happening across campus today.";
        _welcomeBanner.Controls.Add(_welcomeSubtitleLabel);

        _bannerDateLabel = new Label();
        _bannerDateLabel.AutoSize = false;
        _bannerDateLabel.BackColor = Color.Transparent;
        _bannerDateLabel.Font = Theme.FontSmallBold;
        _bannerDateLabel.ForeColor = Color.White;
        _bannerDateLabel.TextAlign = ContentAlignment.MiddleCenter;
        _bannerDateLabel.Location = new Point(650, 40);
        _bannerDateLabel.Name = "_bannerDateLabel";
        _bannerDateLabel.Size = new Size(230, 32);
        _bannerDateLabel.Text = "Live overview";
        _welcomeBanner.Controls.Add(_bannerDateLabel);

        // Six live statistic cards, arranged in three columns and two rows.
        _statCards = new StatCard[6];
        _statCards[0] = CreateStatCard(IconKind.Students, Theme.Accent);
        _statCards[1] = CreateStatCard(IconKind.Faculty, Color.FromArgb(124, 92, 252));
        _statCards[2] = CreateStatCard(IconKind.Facilities, Color.FromArgb(31, 157, 99));
        _statCards[3] = CreateStatCard(IconKind.Reservations, Color.FromArgb(217, 138, 30));
        _statCards[4] = CreateStatCard(IconKind.Complaints, Color.FromArgb(214, 69, 69));
        _statCards[5] = CreateStatCard(IconKind.Events, Color.FromArgb(14, 165, 183));

        // Recent activity card.
        _activityCard = new CardPanel();
        _activityCard.Location = new Point(SidePadding, 0);
        _activityCard.Size = new Size(540, 320);
        _root.Controls.Add(_activityCard);

        _activityTitleLabel = CreateCardTitle("Recent activity");
        _activityCard.Controls.Add(_activityTitleLabel);

        _activitySubtitleLabel = CreateCardSubtitle("Newest actions recorded across the system");
        _activityCard.Controls.Add(_activitySubtitleLabel);

        _activityRowsHost = new Panel();
        _activityRowsHost.BackColor = Theme.Surface;
        _activityRowsHost.Location = new Point(20, 66);
        _activityRowsHost.Size = new Size(500, 240);
        _activityCard.Controls.Add(_activityRowsHost);

        _activityEmptyLabel = new Label();
        _activityEmptyLabel.AutoSize = true;
        _activityEmptyLabel.BackColor = Theme.Surface;
        _activityEmptyLabel.Font = Theme.FontSmall;
        _activityEmptyLabel.ForeColor = Theme.TextSecondary;
        _activityEmptyLabel.Location = new Point(0, 12);
        _activityEmptyLabel.Text = "No activity has been recorded yet.";
        _activityEmptyLabel.Visible = false;
        _activityRowsHost.Controls.Add(_activityEmptyLabel);

        // System snapshot card.
        _snapshotCard = new CardPanel();
        _snapshotCard.Location = new Point(580, 0);
        _snapshotCard.Size = new Size(360, 320);
        _root.Controls.Add(_snapshotCard);

        _snapshotTitleLabel = CreateCardTitle("System snapshot");
        _snapshotCard.Controls.Add(_snapshotTitleLabel);

        _snapshotSubtitleLabel = CreateCardSubtitle("Storage and reference data");
        _snapshotCard.Controls.Add(_snapshotSubtitleLabel);

        _snapshotPill = new PillLabel();
        _snapshotPill.BackColor = Theme.Surface;
        _snapshotPill.FillColor = Theme.Accent;
        _snapshotPill.Height = 22;
        _snapshotPill.Text = "LOCAL TXT";
        _snapshotPill.Location = new Point(260, 18);
        _snapshotCard.Controls.Add(_snapshotPill);

        string[] snapshotNames =
        {
            "Total records",
            "Users",
            "Departments",
            "Campus locations",
            "Load warnings"
        };

        _snapshotNameLabels = new Label[snapshotNames.Length];
        _snapshotValueLabels = new Label[snapshotNames.Length];

        for (int i = 0; i < snapshotNames.Length; i++)
        {
            Label nameLabel = new Label();
            nameLabel.AutoSize = false;
            nameLabel.BackColor = Theme.Surface;
            nameLabel.Font = Theme.FontSmall;
            nameLabel.ForeColor = Theme.TextSecondary;
            nameLabel.Location = new Point(20, SnapshotRowsTop + (i * SnapshotRowSpacing));
            nameLabel.Size = new Size(180, 20);
            nameLabel.Text = snapshotNames[i];
            _snapshotCard.Controls.Add(nameLabel);
            _snapshotNameLabels[i] = nameLabel;

            Label valueLabel = new Label();
            valueLabel.AutoSize = false;
            valueLabel.BackColor = Theme.Surface;
            valueLabel.Font = Theme.FontSmallBold;
            valueLabel.ForeColor = Theme.TextPrimary;
            valueLabel.TextAlign = ContentAlignment.MiddleRight;
            valueLabel.Location = new Point(140, SnapshotRowsTop + (i * SnapshotRowSpacing));
            valueLabel.Size = new Size(120, 20);
            valueLabel.Text = "0";
            _snapshotCard.Controls.Add(valueLabel);
            _snapshotValueLabels[i] = valueLabel;
        }

        Controls.Add(_root);
        _isReady = true;
        LayoutContent();
        RefreshData();
    }

    /// <summary>The most recent summary returned by the dashboard service.</summary>
    public DashboardSummary Summary { get; private set; } = new DashboardSummary();

    /// <summary>Reloads counts and recent activity from the service.</summary>
    public void RefreshData()
    {
        DashboardSummary summary = _dashboardService.GetSummary(_session);
        Summary = summary;

        _greetingLabel.Text = GetGreeting() + ", " + _session.DisplayName;
        _bannerDateLabel.Text = "Updated " + DateTime.Now.ToString(
            "HH:mm",
            CultureInfo.InvariantCulture);

        _statCards[0].SetData(
            "Students",
            FormatCount(summary.TotalStudents),
            "Enrolled student profiles");
        _statCards[1].SetData(
            "Faculty",
            FormatCount(summary.TotalFaculty),
            "Active teaching staff");
        _statCards[2].SetData(
            "Active facilities",
            FormatCount(summary.ActiveFacilities),
            "of " + FormatCount(summary.TotalFacilities) + " in total");
        _statCards[3].SetData(
            "Reservations today",
            FormatCount(summary.TodayReservations),
            "Waitlisted: " + FormatCount(summary.WaitlistedReservations));
        _statCards[4].SetData(
            "Open complaints",
            FormatCount(summary.OpenComplaints),
            "Unresolved requests");
        _statCards[5].SetData(
            "Upcoming events",
            FormatCount(summary.UpcomingEvents),
            "of " + FormatCount(summary.TotalEvents) + " in total");

        _snapshotValueLabels[0].Text = FormatCount(summary.TotalRecords);
        _snapshotValueLabels[1].Text = FormatCount(summary.TotalUsers);
        _snapshotValueLabels[2].Text = FormatCount(summary.TotalDepartments);
        _snapshotValueLabels[3].Text = FormatCount(summary.CampusLocations);
        _snapshotValueLabels[4].Text = FormatCount(summary.WarningCount);
        _snapshotValueLabels[4].ForeColor = summary.WarningCount > 0
            ? Theme.Warning
            : Theme.TextPrimary;

        Activity[] activities = _dashboardService.GetRecentActivity(_session, MaxActivityRows);
        ShowRecentActivity(activities);
    }

    protected override void OnResize(EventArgs e)
    {
        base.OnResize(e);

        if (!_isReady)
        {
            return;
        }

        LayoutContent();
    }

    private StatCard CreateStatCard(IconKind icon, Color accentColor)
    {
        StatCard card = new StatCard();
        card.Icon = icon;
        card.AccentColor = accentColor;
        _root.Controls.Add(card);
        return card;
    }

    private static Label CreateCardTitle(string text)
    {
        Label label = new Label();
        label.AutoSize = true;
        label.BackColor = Theme.Surface;
        label.Font = Theme.FontHeading;
        label.ForeColor = Theme.TextPrimary;
        label.Location = new Point(20, 16);
        label.Text = text;
        return label;
    }

    private static Label CreateCardSubtitle(string text)
    {
        Label label = new Label();
        label.AutoSize = true;
        label.BackColor = Theme.Surface;
        label.Font = Theme.FontTiny;
        label.ForeColor = Theme.TextSecondary;
        label.Location = new Point(20, 42);
        label.Text = text;
        return label;
    }

    private void Root_Resize(object? sender, EventArgs e)
    {
        if (!_isReady)
        {
            return;
        }

        LayoutContent();
    }

    private void LayoutContent()
    {
        if (!_isReady || _layingOut)
        {
            return;
        }

        _layingOut = true;

        try
        {
            int contentWidth = Math.Max(30, _root.ClientSize.Width - (SidePadding * 2));
            _welcomeBanner.SetBounds(SidePadding, TopPadding, contentWidth, BannerHeight);

            int statsTop = TopPadding + BannerHeight + Gap;
            int cardWidth = Math.Max(120, (contentWidth - (Gap * 2)) / 3);

            for (int i = 0; i < _statCards.Length; i++)
            {
                int column = i % 3;
                int row = i / 3;
                int left = SidePadding + (column * (cardWidth + Gap));
                int top = statsTop + (row * (StatCardHeight + Gap));
                _statCards[i].SetBounds(left, top, cardWidth, StatCardHeight);
            }

            int statsBottom = statsTop + (StatCardHeight * 2) + Gap;
            int bottomTop = statsBottom + Gap;
            int activityWidth = (int)Math.Round((contentWidth - Gap) * 0.6);
            int snapshotWidth = Math.Max(120, contentWidth - Gap - activityWidth);

            // Bottom cards adapt to the available height so the default
            // window shows everything without a scrollbar, while very short
            // windows still keep a sensible minimum and scroll instead.
            int viewHeight = ClientSize.Height;

            if (viewHeight <= 0)
            {
                viewHeight = 748;
            }

            int bottomHeight = viewHeight - bottomTop - BottomPadding;

            if (bottomHeight < MinBottomCardsHeight)
            {
                bottomHeight = MinBottomCardsHeight;
            }

            if (bottomHeight > MaxBottomCardsHeight)
            {
                bottomHeight = MaxBottomCardsHeight;
            }

            _activityCard.SetBounds(SidePadding, bottomTop, activityWidth, bottomHeight);
            _snapshotCard.SetBounds(
                SidePadding + activityWidth + Gap,
                bottomTop,
                snapshotWidth,
                bottomHeight);

            _activityRowsHost.SetBounds(
                20,
                66,
                Math.Max(40, activityWidth - 40),
                Math.Max(40, bottomHeight - 80));

            int snapshotValueLeft = Math.Max(140, snapshotWidth - 20 - 120);

            for (int i = 0; i < _snapshotValueLabels.Length; i++)
            {
                _snapshotValueLabels[i].Location = new Point(
                    snapshotValueLeft,
                    SnapshotRowsTop + (i * SnapshotRowSpacing));
            }

            _snapshotPill.Location = new Point(
                Math.Max(120, snapshotWidth - 20 - _snapshotPill.Width),
                18);

            int newHeight = bottomTop + bottomHeight + BottomPadding;

            if (_root.Height != newHeight)
            {
                _root.Height = newHeight;
            }
        }
        finally
        {
            _layingOut = false;
        }
    }

    private void WelcomeBanner_Resize(object? sender, EventArgs e)
    {
        if (!_isReady)
        {
            return;
        }

        int dateWidth = 230;
        _bannerDateLabel.SetBounds(_welcomeBanner.Width - 28 - dateWidth, 40, dateWidth, 32);
    }

    private void WelcomeBanner_Paint(object? sender, PaintEventArgs e)
    {
        Graphics graphics = e.Graphics;
        graphics.SmoothingMode = SmoothingMode.AntiAlias;

        // Decorative circles keep the banner interesting without images.
        using (SolidBrush glow = new SolidBrush(Color.FromArgb(18, 255, 255, 255)))
        {
            graphics.FillEllipse(glow, _welcomeBanner.Width - 150, -120, 250, 250);
        }

        using (SolidBrush goldGlow = new SolidBrush(Color.FromArgb(24, Theme.Gold)))
        {
            graphics.FillEllipse(
                goldGlow,
                _welcomeBanner.Width - 80,
                40,
                160,
                160);
        }

        // Translucent pill behind the date label.
        Rectangle pillBounds = _bannerDateLabel.Bounds;
        Theme.FillRoundedRectangle(graphics, pillBounds, 16, Color.FromArgb(28, 255, 255, 255));
        Theme.DrawRoundedRectangle(graphics, pillBounds, 16, Color.FromArgb(46, 255, 255, 255), 1F);
    }

    private void ShowRecentActivity(Activity[] activities)
    {
        // Remove previous rows but keep the empty-state label.
        for (int i = _activityRowsHost.Controls.Count - 1; i >= 0; i--)
        {
            Control existing = _activityRowsHost.Controls[i];

            if (existing == _activityEmptyLabel)
            {
                continue;
            }

            _activityRowsHost.Controls.Remove(existing);
            existing.Dispose();
        }

        bool hasActivity = activities.Length > 0;
        _activityEmptyLabel.Visible = !hasActivity;

        if (!hasActivity)
        {
            return;
        }

        int rowWidth = Math.Max(40, _activityRowsHost.ClientSize.Width);

        for (int i = 0; i < activities.Length; i++)
        {
            Panel row = CreateActivityRow(activities[i], i, rowWidth);
            _activityRowsHost.Controls.Add(row);
        }
    }

    private static Panel CreateActivityRow(Activity activity, int index, int width)
    {
        Panel row = new Panel();
        row.BackColor = Theme.Surface;
        row.Location = new Point(0, index * ActivityRowHeight);
        row.Size = new Size(width, ActivityRowHeight);
        row.Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right;

        int textWidth = Math.Max(80, width - 150);

        Label description = new Label();
        description.AutoEllipsis = true;
        description.AutoSize = false;
        description.BackColor = Theme.Surface;
        description.Font = Theme.FontSmall;
        description.ForeColor = Theme.TextPrimary;
        description.Location = new Point(0, 0);
        description.Size = new Size(textWidth, 18);
        description.Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right;
        description.Text = activity.Description;
        row.Controls.Add(description);

        Label details = new Label();
        details.AutoEllipsis = true;
        details.AutoSize = false;
        details.BackColor = Theme.Surface;
        details.Font = Theme.FontTiny;
        details.ForeColor = Theme.TextMuted;
        details.Location = new Point(0, 18);
        details.Size = new Size(textWidth, 16);
        details.Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right;
        details.Text = activity.ActionType + "  •  "
            + activity.Timestamp.ToString("dd MMM yyyy, HH:mm", CultureInfo.InvariantCulture);
        row.Controls.Add(details);

        Label time = new Label();
        time.AutoSize = false;
        time.BackColor = Theme.Surface;
        time.Font = Theme.FontTiny;
        time.ForeColor = Theme.TextMuted;
        time.TextAlign = ContentAlignment.TopRight;
        time.Location = new Point(Math.Max(textWidth, width - 140), 1);
        time.Size = new Size(140, 18);
        time.Anchor = AnchorStyles.Top | AnchorStyles.Right;
        time.Text = FormatRelativeTime(activity.Timestamp);
        row.Controls.Add(time);

        Panel divider = new Panel();
        divider.BackColor = Theme.Border;
        divider.Location = new Point(0, ActivityRowHeight - 1);
        divider.Size = new Size(width, 1);
        divider.Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right;
        row.Controls.Add(divider);

        return row;
    }

    private static string GetGreeting()
    {
        int hour = DateTime.Now.Hour;

        if (hour < 12)
        {
            return "Good morning";
        }

        if (hour < 17)
        {
            return "Good afternoon";
        }

        return "Good evening";
    }

    private static string FormatCount(int value)
    {
        return value.ToString(CultureInfo.InvariantCulture);
    }

    private static string FormatRelativeTime(DateTime timestamp)
    {
        TimeSpan elapsed = DateTime.Now - timestamp;

        if (elapsed.TotalSeconds < 60)
        {
            return "Just now";
        }

        if (elapsed.TotalMinutes < 60)
        {
            return ((int)elapsed.TotalMinutes).ToString(CultureInfo.InvariantCulture) + " min ago";
        }

        if (elapsed.TotalHours < 24)
        {
            return ((int)elapsed.TotalHours).ToString(CultureInfo.InvariantCulture) + " h ago";
        }

        if (elapsed.TotalDays < 7)
        {
            return ((int)elapsed.TotalDays).ToString(CultureInfo.InvariantCulture) + " d ago";
        }

        return timestamp.ToString("dd MMM", CultureInfo.InvariantCulture);
    }
}
