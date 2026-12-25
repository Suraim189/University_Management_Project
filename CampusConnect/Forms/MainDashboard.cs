using System.Drawing;
using System.Drawing.Drawing2D;
using System.Globalization;
using System.Windows.Forms;
using CampusConnect.Forms.UI;
using CampusConnect.Forms.Views;
using CampusConnect.Models;
using CampusConnect.Services;

namespace CampusConnect.Forms;

/// <summary>
/// Role-aware application shell: sidebar navigation, header, content host
/// and footer. Modules are shown as child views inside the content host so
/// no second dashboard window is ever opened.
///
/// Phase 6 implements the shell, the Dashboard view and an honest placeholder
/// view for modules that are scheduled for later phases. Counts are read
/// through <see cref="DashboardService"/>; services still enforce every rule.
/// </summary>
public partial class MainDashboard : Form
{
    private const int UserCardHeight = 112;
    private const int NavButtonHeight = 40;
    private const int NavButtonSpacing = 44;
    private const int NavTopOffset = 34;

    private readonly AuthenticationService _authenticationService;
    private readonly DashboardService _dashboardService;
    private readonly StudentService _studentService;
    private readonly FacultyService _facultyService;
    private readonly DepartmentService _departmentService;
    private readonly FacilityService _facilityService;
    private readonly ReservationService _reservationService;
    private readonly ComplaintService _complaintService;
    private readonly LoginSession _session;
    private ModuleInfo[] _moduleInfos = Array.Empty<ModuleInfo>();
    private Control? _currentView;
    private ModuleKey _currentModule = ModuleKey.Dashboard;

    public MainDashboard(
        AuthenticationService authenticationService,
        DashboardService dashboardService,
        StudentService studentService,
        FacultyService facultyService,
        DepartmentService departmentService,
        FacilityService facilityService,
        ReservationService reservationService,
        ComplaintService complaintService,
        LoginSession session)
    {
        if (authenticationService is null)
        {
            throw new ArgumentNullException(nameof(authenticationService));
        }

        if (dashboardService is null)
        {
            throw new ArgumentNullException(nameof(dashboardService));
        }

        if (studentService is null)
        {
            throw new ArgumentNullException(nameof(studentService));
        }

        if (facultyService is null)
        {
            throw new ArgumentNullException(nameof(facultyService));
        }

        if (departmentService is null)
        {
            throw new ArgumentNullException(nameof(departmentService));
        }

        if (facilityService is null)
        {
            throw new ArgumentNullException(nameof(facilityService));
        }

        if (reservationService is null)
        {
            throw new ArgumentNullException(nameof(reservationService));
        }

        if (complaintService is null)
        {
            throw new ArgumentNullException(nameof(complaintService));
        }

        if (session is null)
        {
            throw new ArgumentNullException(nameof(session));
        }

        _authenticationService = authenticationService;
        _dashboardService = dashboardService;
        _studentService = studentService;
        _facultyService = facultyService;
        _departmentService = departmentService;
        _facilityService = facilityService;
        _reservationService = reservationService;
        _complaintService = complaintService;
        _session = session;

        InitializeComponent();
        ConfigureSessionDisplay();
        BuildNavigation();
        LayoutShell();
        ShowModule(ModuleKey.Dashboard);
    }

    /// <summary>True when the user clicked Sign out instead of closing with X.</summary>
    public bool LoggedOut { get; private set; }

    private enum ModuleKey
    {
        Dashboard,
        Students,
        Faculty,
        Departments,
        Facilities,
        Reservations,
        Complaints,
        Events,
        CampusMap,
        Reports,
        DsaLab
    }

    protected override void OnResize(EventArgs e)
    {
        base.OnResize(e);

        if (_sidebar is null || _header is null || _contentHost is null || _footer is null)
        {
            return;
        }

        LayoutShell();
    }

    private void ConfigureSessionDisplay()
    {
        _userAvatar!.Initials = Theme.GetInitials(_session.DisplayName);
        _userNameLabel!.Text = _session.DisplayName;

        // Solid role pill: light role colour with dark navy text on the navy card.
        _rolePill!.FillColor = GetRoleColor(_session.Role);
        _rolePill.TextColor = Theme.NavyDark;
        _rolePill.Solid = true;
        _rolePill.Text = _session.Role.ToString();

        _dateLabel!.Text = DateTime.Now.ToString("dddd, d MMMM yyyy", CultureInfo.InvariantCulture);
        _footerSessionLabel!.Text = "Signed in as " + _session.Username + "  •  "
            + _session.SignedInAt.ToString("HH:mm", CultureInfo.InvariantCulture);

        _logoutButton!.AccessibleName = "Sign out";
        _toolTip!.SetToolTip(_logoutButton, "Sign out and return to the login screen");
        _toolTip.SetToolTip(_userNameLabel, _session.DisplayName + " (" + _session.Role + ")");
        _toolTip.SetToolTip(_refreshButton!, "Reload the current view and dashboard counts");
    }

    private static Color GetRoleColor(Role role)
    {
        switch (role)
        {
            case Role.Admin:
                return Theme.Gold;
            case Role.Faculty:
                return Color.FromArgb(127, 176, 255);
            default:
                return Color.FromArgb(110, 214, 160);
        }
    }

    private void BuildNavigation()
    {
        _moduleInfos = CreateModuleInfos();

        int y = NavTopOffset;
        int buttonWidth = Theme.SidebarWidth - 28;

        for (int i = 0; i < _moduleInfos.Length; i++)
        {
            ModuleInfo info = _moduleInfos[i];

            // Unauthorized modules are not shown; services remain the real guard.
            if (!CanViewModule(_session.Role, info.Key))
            {
                continue;
            }

            NavButton button = new NavButton();
            button.Icon = info.Icon;
            button.Text = info.Title;
            button.AccessibleName = info.Title;
            button.Location = new Point(14, y);
            button.Size = new Size(buttonWidth, NavButtonHeight);
            button.Click += NavButton_Click;

            _navHost!.Controls.Add(button);
            info.NavButton = button;
            y += NavButtonSpacing;
        }
    }

    private static ModuleInfo[] CreateModuleInfos()
    {
        // Order follows the sidebar list in MODULES.md.
        ModuleInfo[] modules = new ModuleInfo[11];

        modules[0] = new ModuleInfo
        {
            Key = ModuleKey.Dashboard,
            Title = "Dashboard",
            Subtitle = "Live campus overview and recent activity",
            Icon = IconKind.Dashboard
        };

        modules[1] = new ModuleInfo
        {
            Key = ModuleKey.Students,
            Title = "Students",
            Subtitle = "Manage student profiles, search and deactivate",
            Icon = IconKind.Students,
            Phase = "Phase 7",
            Capabilities = new string[]
            {
                "Add, edit, search and deactivate student profiles",
                "Instant lookup by registration number with the custom hash table",
                "Alphabetical browsing through the binary search tree"
            }
        };

        modules[2] = new ModuleInfo
        {
            Key = ModuleKey.Faculty,
            Title = "Faculty",
            Subtitle = "Manage faculty profiles and department assignments",
            Icon = IconKind.Faculty,
            Phase = "Phase 7",
            Capabilities = new string[]
            {
                "Maintain faculty profiles, designations and contact details",
                "Assign faculty members to departments with validation",
                "Safe deactivate and delete rules that protect references"
            }
        };

        modules[3] = new ModuleInfo
        {
            Key = ModuleKey.Departments,
            Title = "Departments",
            Subtitle = "Academic departments and their members",
            Icon = IconKind.Departments,
            Phase = "Phase 7",
            Capabilities = new string[]
            {
                "Create and maintain academic departments",
                "View faculty and students belonging to each department",
                "Block deletion while students or faculty still reference it"
            }
        };

        modules[4] = new ModuleInfo
        {
            Key = ModuleKey.Facilities,
            Title = "Facilities",
            Subtitle = "Rooms, labs and halls available for booking",
            Icon = IconKind.Facilities,
            Phase = "Phase 8",
            Capabilities = new string[]
            {
                "Register labs, classrooms and seminar halls",
                "Set capacity, location and active booking status",
                "Deactivate instead of deleting facilities with reservations"
            }
        };

        modules[5] = new ModuleInfo
        {
            Key = ModuleKey.Reservations,
            Title = "Reservations",
            Subtitle = "Book facilities and manage the waiting list",
            Icon = IconKind.Reservations,
            Phase = "Phase 8",
            Capabilities = new string[]
            {
                "Reject overlapping bookings before they are confirmed",
                "First-come-first-served waiting list held in a custom queue",
                "Automatic promotion of the next eligible request on cancellation"
            }
        };

        modules[6] = new ModuleInfo
        {
            Key = ModuleKey.Complaints,
            Title = "Complaints",
            Subtitle = "Submit, prioritise and resolve maintenance requests",
            Icon = IconKind.Complaints,
            Phase = "Phase 9",
            Capabilities = new string[]
            {
                "Submit and track maintenance complaints by category",
                "Triage highest priority first through a custom max heap",
                "Assign, progress and resolve with an append-only history"
            }
        };

        modules[7] = new ModuleInfo
        {
            Key = ModuleKey.Events,
            Title = "Events",
            Subtitle = "Campus events, capacity and participant lists",
            Icon = IconKind.Events,
            Phase = "Phase 10",
            Capabilities = new string[]
            {
                "Create campus events with dates, capacity and status",
                "Prevent duplicate registrations and enforce seat limits",
                "Waitlist promotion and max-heap participant rankings"
            }
        };

        modules[8] = new ModuleInfo
        {
            Key = ModuleKey.CampusMap,
            Title = "Campus Navigation",
            Subtitle = "Shortest routes and reachability across campus",
            Icon = IconKind.CampusMap,
            Phase = "Phase 11",
            Capabilities = new string[]
            {
                "Manage campus locations and weighted walking paths",
                "Shortest route with Dijkstra's algorithm and a custom min heap",
                "Reachability with DFS and the minimum spanning tree with Prim"
            }
        };

        modules[9] = new ModuleInfo
        {
            Key = ModuleKey.Reports,
            Title = "Reports",
            Subtitle = "Campus statistics with custom sorting and searching",
            Icon = IconKind.Reports,
            Phase = "Phase 13",
            Capabilities = new string[]
            {
                "Student and faculty counts grouped by department",
                "Facility usage, complaints and event participation summaries",
                "Sortable tables powered by the project's own sorting algorithms"
            }
        };

        modules[10] = new ModuleInfo
        {
            Key = ModuleKey.DsaLab,
            Title = "DSA Lab",
            Subtitle = "Interactive demos of every custom data structure",
            Icon = IconKind.Lab,
            Phase = "Phase 13",
            Capabilities = new string[]
            {
                "Try linked lists, stacks, queues, BSTs, heaps, hash tables and graphs",
                "Run every sorting and searching algorithm on sample data",
                "Uses copied sample data only, never live campus records"
            }
        };

        return modules;
    }

    private static bool CanViewModule(Role role, ModuleKey module)
    {
        switch (module)
        {
            case ModuleKey.Dashboard:
            case ModuleKey.Reservations:
            case ModuleKey.Complaints:
            case ModuleKey.Events:
            case ModuleKey.CampusMap:
            case ModuleKey.DsaLab:
                return true;
            case ModuleKey.Students:
            case ModuleKey.Faculty:
            case ModuleKey.Departments:
            case ModuleKey.Reports:
                return role == Role.Admin || role == Role.Faculty;
            case ModuleKey.Facilities:
                return role == Role.Admin;
            default:
                return false;
        }
    }

    private void LayoutShell()
    {
        int width = ClientSize.Width;
        int height = ClientSize.Height;

        _sidebar!.SetBounds(0, 0, Theme.SidebarWidth, height);
        _brandHeader!.SetBounds(0, 0, Theme.SidebarWidth, 92);
        _userCard!.SetBounds(0, height - UserCardHeight, Theme.SidebarWidth, UserCardHeight);

        int navHeight = Math.Max(0, height - 92 - UserCardHeight);
        _navHost!.SetBounds(0, 92, Theme.SidebarWidth, navHeight);

        int contentWidth = Math.Max(0, width - Theme.SidebarWidth);
        _header!.SetBounds(Theme.SidebarWidth, 0, contentWidth, Theme.HeaderHeight);

        // Header right-hand controls are positioned from the header's width.
        _refreshButton!.Location = new Point(_header.Width - 28 - _refreshButton.Width, 20);
        _dateLabel!.Location = new Point(
            _refreshButton.Left - 16 - _dateLabel.Width,
            20);

        _footer!.SetBounds(
            Theme.SidebarWidth,
            height - Theme.FooterHeight,
            contentWidth,
            Theme.FooterHeight);
        _footerSessionLabel!.Location = new Point(
            _footer.Width - 28 - _footerSessionLabel.Width,
            8);

        int contentHeight = Math.Max(0, height - Theme.HeaderHeight - Theme.FooterHeight);
        _contentHost!.SetBounds(
            Theme.SidebarWidth,
            Theme.HeaderHeight,
            contentWidth,
            contentHeight);
    }

    private void NavButton_Click(object? sender, EventArgs e)
    {
        NavButton? clicked = sender as NavButton;

        if (clicked is null)
        {
            return;
        }

        for (int i = 0; i < _moduleInfos.Length; i++)
        {
            if (_moduleInfos[i].NavButton == clicked)
            {
                ShowModule(_moduleInfos[i].Key);
                return;
            }
        }
    }

    private void ShowModule(ModuleKey key)
    {
        ModuleInfo? selected = null;

        for (int i = 0; i < _moduleInfos.Length; i++)
        {
            ModuleInfo info = _moduleInfos[i];

            if (info.NavButton is not null)
            {
                info.NavButton.IsActive = info.Key == key;
            }

            if (info.Key == key)
            {
                selected = info;
            }
        }

        if (selected is null)
        {
            return;
        }

        _currentModule = key;
        _headerTitleLabel!.Text = selected.Title;
        _headerSubtitleLabel!.Text = selected.Subtitle;

        switch (key)
        {
            case ModuleKey.Dashboard:
                DashboardHomeView dashboardView = new DashboardHomeView(
                    _dashboardService,
                    _session);
                ShowView(dashboardView);
                UpdateFooter(dashboardView.Summary);
                return;
            case ModuleKey.Students:
                StudentForm studentForm = new StudentForm(
                    _studentService,
                    _departmentService,
                    _session);
                studentForm.DataChanged += ModuleView_DataChanged;
                ShowView(studentForm);
                return;
            case ModuleKey.Faculty:
                FacultyForm facultyForm = new FacultyForm(
                    _facultyService,
                    _departmentService,
                    _session);
                facultyForm.DataChanged += ModuleView_DataChanged;
                ShowView(facultyForm);
                return;
            case ModuleKey.Departments:
                DepartmentForm departmentForm = new DepartmentForm(
                    _departmentService,
                    _session);
                departmentForm.DataChanged += ModuleView_DataChanged;
                ShowView(departmentForm);
                return;
            case ModuleKey.Facilities:
                FacilityForm facilityForm = new FacilityForm(
                    _facilityService,
                    _session);
                facilityForm.DataChanged += ModuleView_DataChanged;
                ShowView(facilityForm);
                return;
            case ModuleKey.Reservations:
                ReservationForm reservationForm = new ReservationForm(
                    _reservationService,
                    _facilityService,
                    _session);
                reservationForm.DataChanged += ModuleView_DataChanged;
                ShowView(reservationForm);
                return;
            case ModuleKey.Complaints:
                ComplaintForm complaintForm = new ComplaintForm(
                    _complaintService,
                    _session);
                complaintForm.DataChanged += ModuleView_DataChanged;
                ShowView(complaintForm);
                return;
        }

        ModulePlaceholderView placeholder = new ModulePlaceholderView(
            selected.Title,
            selected.Subtitle,
            selected.Icon,
            selected.Phase,
            selected.Capabilities);
        ShowView(placeholder);
    }

    private void ModuleView_DataChanged(object? sender, EventArgs e)
    {
        // Keep the footer record count in step after a module saves a change.
        UpdateFooter(_dashboardService.GetSummary(_session));
    }

    private void ShowView(Control view)
    {
        _contentHost!.SuspendLayout();

        Control? oldView = _currentView;
        _contentHost.Controls.Clear();
        oldView?.Dispose();

        _currentView = view;
        view.Dock = DockStyle.Fill;
        _contentHost.Controls.Add(view);

        // Child forms keep TopLevel = false and start hidden, so a plain
        // Controls.Add would leave the page invisible until Show or Visible is set.
        view.Visible = true;
        _contentHost.ResumeLayout();
    }

    private void UpdateFooter(DashboardSummary summary)
    {
        if (summary.WarningCount > 0)
        {
            _footerDataLabel!.ForeColor = Theme.Warning;
            _footerDataLabel.Text = "Data loaded with " + summary.WarningCount + " warning(s)";
            return;
        }

        _footerDataLabel!.ForeColor = Theme.TextSecondary;
        _footerDataLabel.Text = "Data loaded  •  " + summary.TotalRecords
            + " records in text files  •  Custom DSA indexes ready";
    }

    private void RefreshButton_Click(object? sender, EventArgs e)
    {
        // Rebuild the current view so dashboard counts are read again.
        ShowModule(_currentModule);
    }

    private void LogoutButton_Click(object? sender, EventArgs e)
    {
        LoggedOut = true;
        _authenticationService.Logout();
        Close();
    }

    private void MainDashboard_FormClosed(object? sender, FormClosedEventArgs e)
    {
        // Always clear the in-memory session, even when closed with the X button.
        _authenticationService.Logout();
    }

    private void BrandHeader_Paint(object? sender, PaintEventArgs e)
    {
        Graphics graphics = e.Graphics;
        graphics.SmoothingMode = SmoothingMode.AntiAlias;

        // Gold logo square with the navy shield mark.
        Rectangle logoBounds = new Rectangle(20, 25, 38, 38);
        Theme.FillRoundedRectangle(graphics, logoBounds, 11, Theme.Gold);
        Icons.Draw(
            graphics,
            IconKind.Shield,
            new Rectangle(29, 34, 20, 20),
            Theme.NavyDark,
            1.9F);
    }

    private void UserCard_Paint(object? sender, PaintEventArgs e)
    {
        if (_userCard is null)
        {
            return;
        }

        Graphics graphics = e.Graphics;
        graphics.SmoothingMode = SmoothingMode.AntiAlias;

        // Thin divider above the card and a translucent rounded background.
        using (Pen divider = new Pen(Color.FromArgb(26, 255, 255, 255)))
        {
            graphics.DrawLine(divider, 18, 0, _userCard.Width - 18, 0);
        }

        Rectangle boxBounds = new Rectangle(12, 14, _userCard.Width - 25, 84);
        Theme.FillRoundedRectangle(graphics, boxBounds, 12, Color.FromArgb(16, 255, 255, 255));
    }

    private void Header_Paint(object? sender, PaintEventArgs e)
    {
        if (_header is null)
        {
            return;
        }

        using Pen border = new Pen(Theme.Border);
        e.Graphics.DrawLine(border, 0, _header.Height - 1, _header.Width, _header.Height - 1);
    }

    private void Footer_Paint(object? sender, PaintEventArgs e)
    {
        if (_footer is null)
        {
            return;
        }

        using Pen border = new Pen(Theme.Border);
        e.Graphics.DrawLine(border, 0, 0, _footer.Width, 0);
    }

    /// <summary>Metadata for one sidebar module and its placeholder page.</summary>
    private sealed class ModuleInfo
    {
        public ModuleKey Key { get; set; }

        public string Title { get; set; } = string.Empty;

        public string Subtitle { get; set; } = string.Empty;

        public IconKind Icon { get; set; } = IconKind.Dashboard;

        public string Phase { get; set; } = string.Empty;

        public string[] Capabilities { get; set; } = Array.Empty<string>();

        public NavButton? NavButton { get; set; }
    }
}
