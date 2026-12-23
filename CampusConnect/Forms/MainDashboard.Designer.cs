#nullable enable

using System.ComponentModel;
using System.Drawing;
using System.Windows.Forms;
using CampusConnect.Forms.UI;

namespace CampusConnect.Forms;

partial class MainDashboard
{
    private IContainer? components = null;
    private ToolTip? _toolTip;

    // Sidebar.
    private Panel? _sidebar;
    private Panel? _brandHeader;
    private Label? _brandNameLabel;
    private Label? _brandSubLabel;
    private Panel? _navHost;
    private Label? _navSectionLabel;
    private Panel? _userCard;
    private AvatarBadge? _userAvatar;
    private Label? _userNameLabel;
    private PillLabel? _rolePill;
    private IconButton? _logoutButton;

    // Header.
    private Panel? _header;
    private Label? _headerTitleLabel;
    private Label? _headerSubtitleLabel;
    private Label? _dateLabel;
    private RoundedButton? _refreshButton;

    // Content and footer.
    private Panel? _contentHost;
    private Panel? _footer;
    private Label? _footerDataLabel;
    private Label? _footerSessionLabel;

    protected override void Dispose(bool disposing)
    {
        if (disposing && components is not null)
        {
            components.Dispose();
        }

        base.Dispose(disposing);
    }

    private void InitializeComponent()
    {
        components = new Container();
        _toolTip = new ToolTip(components);

        _sidebar = new Panel();
        _brandHeader = new Panel();
        _brandNameLabel = new Label();
        _brandSubLabel = new Label();
        _navHost = new Panel();
        _navSectionLabel = new Label();
        _userCard = new Panel();
        _userAvatar = new AvatarBadge();
        _userNameLabel = new Label();
        _rolePill = new PillLabel();
        _logoutButton = new IconButton();
        _header = new Panel();
        _headerTitleLabel = new Label();
        _headerSubtitleLabel = new Label();
        _dateLabel = new Label();
        _refreshButton = new RoundedButton();
        _contentHost = new Panel();
        _footer = new Panel();
        _footerDataLabel = new Label();
        _footerSessionLabel = new Label();

        _sidebar.SuspendLayout();
        _brandHeader.SuspendLayout();
        _navHost.SuspendLayout();
        _userCard.SuspendLayout();
        _header.SuspendLayout();
        _footer.SuspendLayout();
        SuspendLayout();

        // -------------------------------------------------------------
        // Sidebar: solid navy with a brand header, a scrollable nav host
        // and a fixed user card with the sign-out button at the bottom.
        // Nav buttons are created in MainDashboard.BuildNavigation() so
        // only the modules allowed for the signed-in role are added.
        // -------------------------------------------------------------
        _sidebar.BackColor = Theme.Navy;
        _sidebar.Name = "_sidebar";
        _sidebar.Size = new Size(Theme.SidebarWidth, 860);

        _brandHeader.BackColor = Theme.Navy;
        _brandHeader.Location = new Point(0, 0);
        _brandHeader.Name = "_brandHeader";
        _brandHeader.Size = new Size(Theme.SidebarWidth, 92);
        _brandHeader.Paint += BrandHeader_Paint;

        _brandNameLabel.AutoSize = true;
        _brandNameLabel.BackColor = Color.Transparent;
        _brandNameLabel.Font = Theme.FontTitle;
        _brandNameLabel.ForeColor = Color.White;
        _brandNameLabel.Location = new Point(68, 24);
        _brandNameLabel.Name = "_brandNameLabel";
        _brandNameLabel.Text = "CampusConnect";

        _brandSubLabel.AutoSize = true;
        _brandSubLabel.BackColor = Color.Transparent;
        _brandSubLabel.Font = Theme.FontTiny;
        _brandSubLabel.ForeColor = Theme.SidebarMuted;
        _brandSubLabel.Location = new Point(70, 52);
        _brandSubLabel.Name = "_brandSubLabel";
        _brandSubLabel.Text = "CAMPUS SUITE";

        _brandHeader.Controls.Add(_brandNameLabel);
        _brandHeader.Controls.Add(_brandSubLabel);

        _navHost.AutoScroll = false;
        _navHost.BackColor = Theme.Navy;
        _navHost.Location = new Point(0, 92);
        _navHost.Name = "_navHost";
        _navHost.Size = new Size(Theme.SidebarWidth, 656);

        _navSectionLabel.AutoSize = true;
        _navSectionLabel.BackColor = Color.Transparent;
        _navSectionLabel.Font = Theme.FontTiny;
        _navSectionLabel.ForeColor = Theme.SidebarMuted;
        _navSectionLabel.Location = new Point(22, 8);
        _navSectionLabel.Name = "_navSectionLabel";
        _navSectionLabel.Text = "NAVIGATION";

        _navHost.Controls.Add(_navSectionLabel);

        _userCard.BackColor = Theme.Navy;
        _userCard.Location = new Point(0, 748);
        _userCard.Name = "_userCard";
        _userCard.Size = new Size(Theme.SidebarWidth, 112);
        _userCard.Paint += UserCard_Paint;

        _userAvatar.FillColor = Theme.Accent;
        _userAvatar.Initials = "CC";
        _userAvatar.Location = new Point(20, 36);
        _userAvatar.Name = "_userAvatar";
        _userAvatar.Size = new Size(40, 40);
        _userAvatar.TextColor = Color.White;

        // The name gets 140px and can still ellipsize on very long names;
        // the tooltip always carries the full value.
        _userNameLabel.AutoEllipsis = true;
        _userNameLabel.AutoSize = false;
        _userNameLabel.BackColor = Color.Transparent;
        _userNameLabel.Font = Theme.FontCompactBold;
        _userNameLabel.ForeColor = Color.White;
        _userNameLabel.Location = new Point(68, 30);
        _userNameLabel.Name = "_userNameLabel";
        _userNameLabel.Size = new Size(140, 20);
        _userNameLabel.Text = "User name";

        _rolePill.BackColor = Color.Transparent;
        _rolePill.Font = Theme.FontTiny;
        _rolePill.Height = 22;
        _rolePill.Location = new Point(68, 53);
        _rolePill.Name = "_rolePill";
        _rolePill.Solid = true;
        _rolePill.Text = "Role";

        _logoutButton.HoverColor = Color.FromArgb(28, 255, 255, 255);
        _logoutButton.PressedColor = Color.FromArgb(42, 255, 255, 255);
        _logoutButton.Icon = IconKind.Logout;
        _logoutButton.IconColor = Theme.SidebarText;
        _logoutButton.Location = new Point(212, 38);
        _logoutButton.Name = "_logoutButton";
        _logoutButton.Size = new Size(32, 32);
        _logoutButton.TabStop = true;
        _logoutButton.Click += LogoutButton_Click;

        _userCard.Controls.Add(_userAvatar);
        _userCard.Controls.Add(_userNameLabel);
        _userCard.Controls.Add(_rolePill);
        _userCard.Controls.Add(_logoutButton);

        _sidebar.Controls.Add(_brandHeader);
        _sidebar.Controls.Add(_navHost);
        _sidebar.Controls.Add(_userCard);

        // -------------------------------------------------------------
        // Header: page title on the left, date and Refresh on the right.
        // -------------------------------------------------------------
        _header.BackColor = Theme.Surface;
        _header.Location = new Point(256, 0);
        _header.Name = "_header";
        _header.Size = new Size(1100, Theme.HeaderHeight);
        _header.Paint += Header_Paint;

        _headerTitleLabel.AutoSize = true;
        _headerTitleLabel.BackColor = Color.Transparent;
        _headerTitleLabel.Font = Theme.FontTitle;
        _headerTitleLabel.ForeColor = Theme.TextPrimary;
        _headerTitleLabel.Location = new Point(32, 17);
        _headerTitleLabel.Name = "_headerTitleLabel";
        _headerTitleLabel.Text = "Dashboard";

        _headerSubtitleLabel.AutoSize = true;
        _headerSubtitleLabel.BackColor = Color.Transparent;
        _headerSubtitleLabel.Font = Theme.FontSmall;
        _headerSubtitleLabel.ForeColor = Theme.TextSecondary;
        _headerSubtitleLabel.Location = new Point(33, 45);
        _headerSubtitleLabel.Name = "_headerSubtitleLabel";
        _headerSubtitleLabel.Text = "Live campus overview and recent activity";

        _dateLabel.AutoSize = false;
        _dateLabel.BackColor = Color.Transparent;
        _dateLabel.Font = Theme.FontSmall;
        _dateLabel.ForeColor = Theme.TextSecondary;
        _dateLabel.Location = new Point(720, 20);
        _dateLabel.Name = "_dateLabel";
        _dateLabel.Size = new Size(230, 38);
        _dateLabel.TextAlign = ContentAlignment.MiddleRight;
        _dateLabel.Text = "Date";

        _refreshButton.ButtonStyle = ButtonStyle.Secondary;
        _refreshButton.Font = Theme.FontSmallBold;
        _refreshButton.Icon = IconKind.Refresh;
        _refreshButton.Location = new Point(966, 20);
        _refreshButton.Name = "_refreshButton";
        _refreshButton.Size = new Size(112, 38);
        _refreshButton.TabIndex = 1;
        _refreshButton.Text = "Refresh";
        _refreshButton.Click += RefreshButton_Click;

        _header.Controls.Add(_headerTitleLabel);
        _header.Controls.Add(_headerSubtitleLabel);
        _header.Controls.Add(_dateLabel);
        _header.Controls.Add(_refreshButton);

        // -------------------------------------------------------------
        // Content host and footer.
        // -------------------------------------------------------------
        _contentHost.BackColor = Theme.Canvas;
        _contentHost.Location = new Point(256, Theme.HeaderHeight);
        _contentHost.Name = "_contentHost";
        _contentHost.Size = new Size(1100, 744);

        _footer.BackColor = Theme.Surface;
        _footer.Location = new Point(256, 822);
        _footer.Name = "_footer";
        _footer.Size = new Size(1100, Theme.FooterHeight);
        _footer.Paint += Footer_Paint;

        _footerDataLabel.AutoSize = true;
        _footerDataLabel.BackColor = Color.Transparent;
        _footerDataLabel.Font = Theme.FontTiny;
        _footerDataLabel.ForeColor = Theme.TextSecondary;
        _footerDataLabel.Location = new Point(28, 8);
        _footerDataLabel.Name = "_footerDataLabel";
        _footerDataLabel.Text = "Data loaded";

        _footerSessionLabel.AutoSize = false;
        _footerSessionLabel.BackColor = Color.Transparent;
        _footerSessionLabel.Font = Theme.FontTiny;
        _footerSessionLabel.ForeColor = Theme.TextMuted;
        _footerSessionLabel.Location = new Point(752, 8);
        _footerSessionLabel.Name = "_footerSessionLabel";
        _footerSessionLabel.Size = new Size(320, 18);
        _footerSessionLabel.TextAlign = ContentAlignment.MiddleRight;
        _footerSessionLabel.Text = "Signed in";

        _footer.Controls.Add(_footerDataLabel);
        _footer.Controls.Add(_footerSessionLabel);

        AutoScaleDimensions = new SizeF(7F, 15F);
        AutoScaleMode = AutoScaleMode.Font;
        BackColor = Theme.Canvas;
        ClientSize = new Size(1360, 860);
        Controls.Add(_sidebar);
        Controls.Add(_header);
        Controls.Add(_contentHost);
        Controls.Add(_footer);
        MinimumSize = new Size(1180, 760);
        Name = "MainDashboard";
        StartPosition = FormStartPosition.CenterScreen;
        Text = "CampusConnect";
        FormClosed += MainDashboard_FormClosed;

        _sidebar.ResumeLayout(false);
        _brandHeader.ResumeLayout(false);
        _brandHeader.PerformLayout();
        _navHost.ResumeLayout(false);
        _navHost.PerformLayout();
        _userCard.ResumeLayout(false);
        _header.ResumeLayout(false);
        _header.PerformLayout();
        _footer.ResumeLayout(false);
        _footer.PerformLayout();
        ResumeLayout(false);
    }
}
