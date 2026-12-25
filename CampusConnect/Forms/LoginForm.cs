using System.Drawing;
using System.Drawing.Drawing2D;
using System.Runtime.InteropServices;
using System.Windows.Forms;
using CampusConnect.Forms.UI;
using CampusConnect.Services;
using CampusConnect.Utilities;

namespace CampusConnect.Forms;

/// <summary>
/// Sign-in window. It asks <see cref="AuthenticationService"/> to verify
/// credentials, shows inline errors with a <see cref="MessageBanner"/> and
/// opens the role-aware <see cref="MainDashboard"/> on success. The form
/// never reads or writes data files and never checks password hashes itself.
/// </summary>
public partial class LoginForm : Form
{
    // Demo accounts documented in docs/SEED_DATA.md. The buttons only fill the
    // fields; the user still presses "Sign in", so authentication is unchanged.
    private const string DemoAdminUsername = "admin";
    private const string DemoAdminPassword = "Admin@123";
    private const string DemoFacultyUsername = "faculty1";
    private const string DemoFacultyPassword = "Faculty@123";
    private const string DemoStudentUsername = "student1";
    private const string DemoStudentPassword = "Student@123";

    // Window dragging and DPI-layout constants for the borderless form.
    private const int WmNcLButtonDown = 0x00A1;
    private const int WmGetMinMaxInfo = 0x0024;
    private const int HtCaption = 0x0002;
    private const int DesignDpi = 96;
    private const int BrandPanelWidth = 430;
    private const int SplitLayoutMinimumWidth = 960;
    private const int SplitLayoutMinimumHeight = 620;

    private readonly AuthenticationService _authenticationService;
    private readonly DashboardService _dashboardService;
    private readonly StudentService _studentService;
    private readonly FacultyService _facultyService;
    private readonly DepartmentService _departmentService;
    private readonly FacilityService _facilityService;
    private readonly ReservationService _reservationService;
    private readonly ComplaintService _complaintService;
    private MainDashboard? _mainDashboard;
    private bool _isFittingWindow;

    [StructLayout(LayoutKind.Sequential)]
    private struct NativePoint
    {
        public int X;
        public int Y;
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct MinMaxInfo
    {
        public NativePoint Reserved;
        public NativePoint MaxSize;
        public NativePoint MaxPosition;
        public NativePoint MinTrackSize;
        public NativePoint MaxTrackSize;
    }

    public LoginForm(
        AuthenticationService authenticationService,
        DashboardService dashboardService,
        StudentService studentService,
        FacultyService facultyService,
        DepartmentService departmentService,
        FacilityService facilityService,
        ReservationService reservationService,
        ComplaintService complaintService)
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

        _authenticationService = authenticationService;
        _dashboardService = dashboardService;
        _studentService = studentService;
        _facultyService = facultyService;
        _departmentService = departmentService;
        _facilityService = facilityService;
        _reservationService = reservationService;
        _complaintService = complaintService;
        InitializeComponent();
        ConfigureWindowAccessibility();
        UpdatePasswordToggle();
        LayoutLoginScreen();
        UpdateWindowStateUi();
    }

    /// <summary>
    /// Shows startup data-loading messages. Program passes plain strings, so
    /// this form stays independent of the DataAccess layer.
    /// </summary>
    public void ShowStartupStatus(string? loadError, string[]? warnings)
    {
        if (loadError is not null)
        {
            _statusDotLabel!.ForeColor = Theme.Danger;
            _statusLabel!.Text = "Startup data could not be fully loaded. See the message above.";
            ShowBanner(BannerKind.Error, "Data could not be loaded: " + loadError);
            return;
        }

        if (warnings is not null && warnings.Length > 0)
        {
            _statusDotLabel!.ForeColor = Theme.Warning;
            _statusLabel!.Text = "Data loaded with " + warnings.Length
                + " warning(s). Hover the message for details.";
            ShowBanner(
                BannerKind.Warning,
                "Data loaded with " + warnings.Length + " warning(s). " + warnings[0]);
            return;
        }

        _statusDotLabel!.ForeColor = Theme.Success;
        _statusLabel!.Text = "Data loaded. Use a campus account to sign in.";
        HideBanner();
    }

    protected override void OnResize(EventArgs e)
    {
        base.OnResize(e);

        if (Visible && WindowState == FormWindowState.Normal)
        {
            FitNormalWindowToWorkingArea();
        }

        LayoutLoginScreen();
        UpdateWindowStateUi();
        ApplyWindowRegion();
    }

    protected override void OnDpiChanged(DpiChangedEventArgs e)
    {
        base.OnDpiChanged(e);
        FitNormalWindowToWorkingArea();
        LayoutLoginScreen();
        ApplyWindowRegion();
    }

    protected override void OnShown(EventArgs e)
    {
        base.OnShown(e);
        FitNormalWindowToWorkingArea();
        LayoutLoginScreen();
        ApplyWindowRegion();
        _usernameTextBox!.InnerTextBox.Focus();
    }

    protected override CreateParams CreateParams
    {
        get
        {
            // CS_DROPSHADOW asks Windows for a soft shadow around the window.
            const int CsDropShadow = 0x20000;
            CreateParams parameters = base.CreateParams;
            parameters.ClassStyle |= CsDropShadow;
            return parameters;
        }
    }

    protected override void WndProc(ref Message message)
    {
        base.WndProc(ref message);

        if (message.Msg != WmGetMinMaxInfo || message.LParam == IntPtr.Zero)
        {
            return;
        }

        // Windows requests these values whenever monitor/taskbar geometry can
        // affect maximization. Recomputing here avoids stale bounds after a
        // monitor move or a taskbar-position change.
        Screen screen = Screen.FromHandle(message.HWnd);
        Rectangle workingArea = screen.WorkingArea;
        Rectangle monitorArea = screen.Bounds;
        MinMaxInfo information = Marshal.PtrToStructure<MinMaxInfo>(
            message.LParam);
        information.MaxPosition.X = Math.Abs(
            workingArea.Left - monitorArea.Left);
        information.MaxPosition.Y = Math.Abs(
            workingArea.Top - monitorArea.Top);
        information.MaxSize.X = workingArea.Width;
        information.MaxSize.Y = workingArea.Height;
        Marshal.StructureToPtr(information, message.LParam, false);
    }

    [DllImport("user32.dll")]
    private static extern bool ReleaseCapture();

    [DllImport("user32.dll")]
    private static extern IntPtr SendMessage(IntPtr hWnd, int message, IntPtr wParam, IntPtr lParam);

    private void DragWindow_MouseDown(object? sender, MouseEventArgs e)
    {
        if (e.Button != MouseButtons.Left)
        {
            return;
        }

        // Hand the drag to Windows as if the user grabbed a normal title bar.
        ReleaseCapture();
        SendMessage(Handle, WmNcLButtonDown, (IntPtr)HtCaption, IntPtr.Zero);
    }

    private void MinimizeButton_Click(object? sender, EventArgs e)
    {
        WindowState = FormWindowState.Minimized;
    }

    private void MaximizeButton_Click(object? sender, EventArgs e)
    {
        ToggleMaximizeRestore();
    }

    private void TitleSurface_MouseDoubleClick(object? sender, MouseEventArgs e)
    {
        if (e.Button == MouseButtons.Left)
        {
            ToggleMaximizeRestore();
        }
    }

    private void CloseButton_Click(object? sender, EventArgs e)
    {
        Close();
    }

    private void ExitButton_Click(object? sender, EventArgs e)
    {
        Close();
    }

    private void ShowPasswordToggle_CheckedChanged(object? sender, EventArgs e)
    {
        UpdatePasswordToggle();
    }

    private void ShowPasswordLabel_Click(object? sender, EventArgs e)
    {
        // Clicking the label behaves like clicking the toggle itself.
        _showPasswordToggle!.Checked = !_showPasswordToggle.Checked;
    }

    private void EyeButton_Click(object? sender, EventArgs e)
    {
        // The toggle switch stays the single source of truth for visibility.
        _showPasswordToggle!.Checked = !_showPasswordToggle.Checked;
    }

    private void LoginButton_Click(object? sender, EventArgs e)
    {
        AttemptLogin();
    }

    private void DemoAdminButton_Click(object? sender, EventArgs e)
    {
        FillDemoAccount(DemoAdminUsername, DemoAdminPassword);
    }

    private void DemoFacultyButton_Click(object? sender, EventArgs e)
    {
        FillDemoAccount(DemoFacultyUsername, DemoFacultyPassword);
    }

    private void DemoStudentButton_Click(object? sender, EventArgs e)
    {
        FillDemoAccount(DemoStudentUsername, DemoStudentPassword);
    }

    private void UpdatePasswordToggle()
    {
        bool showPassword = _showPasswordToggle!.Checked;
        _passwordTextBox!.UseSystemPasswordChar = !showPassword;
        _eyeButton!.Icon = showPassword ? IconKind.EyeOff : IconKind.Eye;
    }

    private void FillDemoAccount(string username, string password)
    {
        _usernameTextBox!.InputText = username;
        _passwordTextBox!.InputText = password;
        HideBanner();
        _loginButton!.Focus();
    }

    private void AttemptLogin()
    {
        HideBanner();

        LoginResult result;

        try
        {
            result = _authenticationService.Login(
                _usernameTextBox!.InputText,
                _passwordTextBox!.InputText);
        }
        catch (StorageException exception)
        {
            // The activity file could not be written. Show the real storage
            // problem instead of pretending the credentials were wrong.
            ShowBanner(BannerKind.Error, "Login could not be saved: " + exception.Message);
            return;
        }

        if (!result.Succeeded)
        {
            ShowBanner(BannerKind.Error, result.ErrorMessage);
            FocusAfterLoginError();
            return;
        }

        OpenSession(result.Session!);
    }

    private void FocusAfterLoginError()
    {
        if (string.IsNullOrWhiteSpace(_usernameTextBox!.InputText))
        {
            _usernameTextBox.InnerTextBox.Focus();
            return;
        }

        _passwordTextBox!.InnerTextBox.SelectAll();
        _passwordTextBox.InnerTextBox.Focus();
    }

    private void OpenSession(LoginSession session)
    {
        if (_mainDashboard is not null)
        {
            // Only one dashboard window is allowed to be open at a time.
            _mainDashboard.Activate();
            return;
        }

        _passwordTextBox!.InputText = string.Empty;
        _showPasswordToggle!.Checked = false;
        UpdatePasswordToggle();

        _mainDashboard = new MainDashboard(
            _authenticationService,
            _dashboardService,
            _studentService,
            _facultyService,
            _departmentService,
            _facilityService,
            _reservationService,
            _complaintService,
            session);
        _mainDashboard.FormClosed += MainDashboard_FormClosed;
        _mainDashboard.Show();

        Hide();
    }

    private void MainDashboard_FormClosed(object? sender, FormClosedEventArgs e)
    {
        MainDashboard? closedForm = _mainDashboard;
        _mainDashboard = null;

        bool returnedFromLogout = closedForm is not null && closedForm.LoggedOut;

        if (closedForm is not null)
        {
            closedForm.FormClosed -= MainDashboard_FormClosed;
        }

        if (returnedFromLogout)
        {
            ResetForLogin();
            Show();
            Activate();
            return;
        }

        // The dashboard was closed with its X button, so exit the application.
        Close();
    }

    private void ResetForLogin()
    {
        _usernameTextBox!.InputText = string.Empty;
        _passwordTextBox!.InputText = string.Empty;
        _showPasswordToggle!.Checked = false;
        UpdatePasswordToggle();
        HideBanner();
        _usernameTextBox.InnerTextBox.Focus();
    }

    private void ShowBanner(BannerKind kind, string message)
    {
        _messageBanner!.Kind = kind;
        _messageBanner.Message = message;
        _messageBanner.AccessibleName = "Sign-in message: " + message;
        _messageToolTip!.SetToolTip(_messageBanner, message);
        LayoutLoginScreen();
    }

    private void HideBanner()
    {
        _messageBanner!.Message = string.Empty;
        _messageBanner.AccessibleName = "Sign-in message";
        _messageToolTip!.SetToolTip(_messageBanner, string.Empty);
        LayoutLoginScreen();
    }

    /// <summary>
    /// Configures names, tooltips and title-surface behavior that are easier to
    /// maintain in code than in the generated designer layout.
    /// </summary>
    private void ConfigureWindowAccessibility()
    {
        _minimizeButton!.AccessibleName = "Minimize";
        _maximizeButton!.AccessibleName = "Maximize";
        _closeButton!.AccessibleName = "Close";
        _eyeButton!.AccessibleName = "Show or hide password";
        _showPasswordToggle!.AccessibleName = "Show password";
        _usernameTextBox!.InnerTextBox.AccessibleName = "Username";
        _passwordTextBox!.InnerTextBox.AccessibleName = "Password";
        _messageBanner!.AccessibleName = "Sign-in message";
        _messageBanner.AccessibleRole = AccessibleRole.Alert;

        _messageToolTip!.SetToolTip(_minimizeButton, "Minimize");
        _messageToolTip.SetToolTip(_maximizeButton, "Maximize");
        _messageToolTip.SetToolTip(_closeButton, "Close");
        _messageToolTip.SetToolTip(_eyeButton, "Show or hide password");

        _brandPanel!.MouseDoubleClick += TitleSurface_MouseDoubleClick;
        _brandTitleLabel!.MouseDoubleClick += TitleSurface_MouseDoubleClick;
        _brandTaglineLabel!.MouseDoubleClick += TitleSurface_MouseDoubleClick;
        _heroLabel!.MouseDoubleClick += TitleSurface_MouseDoubleClick;
        _heroDescriptionLabel!.MouseDoubleClick += TitleSurface_MouseDoubleClick;
        _featureOneLabel!.MouseDoubleClick += TitleSurface_MouseDoubleClick;
        _featureTwoLabel!.MouseDoubleClick += TitleSurface_MouseDoubleClick;
        _featureThreeLabel!.MouseDoubleClick += TitleSurface_MouseDoubleClick;
        _brandFooterLabel!.MouseDoubleClick += TitleSurface_MouseDoubleClick;
        _formPanel!.MouseDoubleClick += TitleSurface_MouseDoubleClick;
        _welcomeLabel!.MouseDoubleClick += TitleSurface_MouseDoubleClick;
        _welcomeSubtitleLabel!.MouseDoubleClick += TitleSurface_MouseDoubleClick;
    }

    private void ToggleMaximizeRestore()
    {
        if (WindowState == FormWindowState.Maximized)
        {
            WindowState = FormWindowState.Normal;
            FitNormalWindowToWorkingArea();
            return;
        }

        // WndProc supplies the current monitor's working area through
        // WM_GETMINMAXINFO, so the taskbar remains visible on every monitor.
        WindowState = FormWindowState.Maximized;
    }

    private void FitNormalWindowToWorkingArea()
    {
        if (_isFittingWindow || WindowState != FormWindowState.Normal)
        {
            return;
        }

        Rectangle workingArea = Screen.FromControl(this).WorkingArea;
        int margin = ScaleLogical(4);
        int maximumWidth = Math.Max(1, workingArea.Width - (margin * 2));
        int maximumHeight = Math.Max(1, workingArea.Height - (margin * 2));
        int targetWidth = Math.Min(Width, maximumWidth);
        int targetHeight = Math.Min(Height, maximumHeight);
        int targetLeft = Left;
        int targetTop = Top;

        if (targetWidth != Width || targetHeight != Height)
        {
            targetLeft = workingArea.Left
                + ((workingArea.Width - targetWidth) / 2);
            targetTop = workingArea.Top
                + ((workingArea.Height - targetHeight) / 2);
        }
        else
        {
            int latestLeft = workingArea.Right - targetWidth;
            int latestTop = workingArea.Bottom - targetHeight;
            targetLeft = Math.Max(workingArea.Left, Math.Min(Left, latestLeft));
            targetTop = Math.Max(workingArea.Top, Math.Min(Top, latestTop));
        }

        if (targetLeft == Left
            && targetTop == Top
            && targetWidth == Width
            && targetHeight == Height)
        {
            return;
        }

        _isFittingWindow = true;

        try
        {
            SetBounds(
                targetLeft,
                targetTop,
                targetWidth,
                targetHeight);
        }
        finally
        {
            _isFittingWindow = false;
        }
    }

    private void UpdateWindowStateUi()
    {
        if (_maximizeButton is null || _messageToolTip is null)
        {
            return;
        }

        bool isMaximized = WindowState == FormWindowState.Maximized;
        string action = isMaximized ? "Restore down" : "Maximize";
        _maximizeButton.Icon = isMaximized
            ? IconKind.Restore
            : IconKind.Maximize;
        _maximizeButton.AccessibleName = action;
        _messageToolTip.SetToolTip(_maximizeButton, action);
    }

    private void ApplyWindowRegion()
    {
        if (WindowState == FormWindowState.Maximized)
        {
            Region? oldRegion = Region;
            Region = null;
            oldRegion?.Dispose();
            return;
        }

        if (WindowState == FormWindowState.Normal)
        {
            Theme.ApplyRoundedRegion(
                this,
                ScaleLogical(Theme.RadiusLarge));
        }
    }

    /// <summary>
    /// Lays out the borderless login screen from DPI-scaled logical values.
    /// This replaces the old raw y=412 button reset that caused controls to
    /// overlap after Windows scaled the form to 125% or higher.
    /// </summary>
    private void LayoutLoginScreen()
    {
        if (_brandPanel is null
            || _formPanel is null
            || _minimizeButton is null
            || _maximizeButton is null
            || _closeButton is null
            || ClientSize.Width <= 0
            || ClientSize.Height <= 0)
        {
            return;
        }

        int logicalWidth = ToLogical(ClientSize.Width);
        int logicalHeight = ToLogical(ClientSize.Height);
        bool showBrand = logicalWidth >= SplitLayoutMinimumWidth
            && logicalHeight >= SplitLayoutMinimumHeight;
        int brandWidth = showBrand ? ScaleLogical(BrandPanelWidth) : 0;

        SuspendLayout();
        _brandPanel.SuspendLayout();
        _formPanel.SuspendLayout();

        try
        {
            _brandPanel.Visible = showBrand;
            _brandPanel.SetBounds(0, 0, brandWidth, ClientSize.Height);
            _formPanel.SetBounds(
                brandWidth,
                0,
                Math.Max(1, ClientSize.Width - brandWidth),
                ClientSize.Height);

            if (showBrand)
            {
                LayoutBrandPanel();
            }

            LayoutWindowButtons();
            LayoutCredentialColumn(logicalHeight);
        }
        finally
        {
            _formPanel.ResumeLayout(false);
            _brandPanel.ResumeLayout(false);
            ResumeLayout(false);
        }
    }

    private void LayoutBrandPanel()
    {
        if (_brandPanel is null || _brandFooterLabel is null)
        {
            return;
        }

        _brandFooterLabel.Location = new Point(
            ScaleLogical(48),
            Math.Max(ScaleLogical(550), _brandPanel.Height - ScaleLogical(56)));
        _brandPanel.Invalidate();
    }

    private void LayoutWindowButtons()
    {
        int buttonSize = ScaleLogical(36);
        int gap = ScaleLogical(4);
        int right = ScaleLogical(16);
        int top = ScaleLogical(16);
        int closeX = _formPanel!.ClientSize.Width - right - buttonSize;
        int maximizeX = closeX - gap - buttonSize;
        int minimizeX = maximizeX - gap - buttonSize;

        _closeButton!.SetBounds(closeX, top, buttonSize, buttonSize);
        _maximizeButton!.SetBounds(maximizeX, top, buttonSize, buttonSize);
        _minimizeButton!.SetBounds(minimizeX, top, buttonSize, buttonSize);

        int iconSize = ScaleLogical(18);
        _closeButton.IconSize = iconSize;
        _maximizeButton.IconSize = iconSize;
        _minimizeButton.IconSize = iconSize;
    }

    private void LayoutCredentialColumn(int logicalHeight)
    {
        int panelLogicalWidth = ToLogical(_formPanel!.ClientSize.Width);
        int availableLogicalWidth = Math.Max(220, panelLogicalWidth - 48);
        int columnLogicalWidth = Math.Min(400, availableLogicalWidth);
        int columnWidth = ScaleLogical(columnLogicalWidth);
        int left = Math.Max(
            ScaleLogical(16),
            (_formPanel.ClientSize.Width - columnWidth) / 2);
        int labelLeft = left + ScaleLogical(2);

        int welcomeY;
        int subtitleY;
        int usernameLabelY;
        int usernameBoxY;
        int passwordLabelY;
        int passwordBoxY;
        int toggleY;
        int bannerY;
        int normalButtonY;
        int fieldHeight;
        int bannerHeight;
        int actionHeight;
        int bannerGap;

        if (logicalHeight >= 700)
        {
            welcomeY = 82;
            subtitleY = 130;
            usernameLabelY = 186;
            usernameBoxY = 208;
            passwordLabelY = 276;
            passwordBoxY = 298;
            toggleY = 364;
            bannerY = 408;
            normalButtonY = 412;
            fieldHeight = 48;
            bannerHeight = 44;
            actionHeight = 48;
            bannerGap = 14;
        }
        else if (logicalHeight >= 520)
        {
            welcomeY = 50;
            subtitleY = 94;
            usernameLabelY = 132;
            usernameBoxY = 152;
            passwordLabelY = 214;
            passwordBoxY = 234;
            toggleY = 294;
            bannerY = 330;
            normalButtonY = 332;
            fieldHeight = 44;
            bannerHeight = 42;
            actionHeight = 44;
            bannerGap = 10;
        }
        else
        {
            welcomeY = 8;
            subtitleY = 46;
            usernameLabelY = 74;
            usernameBoxY = 92;
            passwordLabelY = 140;
            passwordBoxY = 158;
            toggleY = 206;
            bannerY = 236;
            normalButtonY = 238;
            fieldHeight = 34;
            bannerHeight = 36;
            actionHeight = 36;
            bannerGap = 10;
        }

        _welcomeLabel!.Location = new Point(left, ScaleLogical(welcomeY));
        _welcomeSubtitleLabel!.Location = new Point(
            labelLeft,
            ScaleLogical(subtitleY));
        _usernameLabel!.Location = new Point(
            labelLeft,
            ScaleLogical(usernameLabelY));
        _usernameTextBox!.SetBounds(
            left,
            ScaleLogical(usernameBoxY),
            columnWidth,
            ScaleLogical(fieldHeight));
        _passwordLabel!.Location = new Point(
            labelLeft,
            ScaleLogical(passwordLabelY));
        _passwordTextBox!.SetBounds(
            left,
            ScaleLogical(passwordBoxY),
            columnWidth,
            ScaleLogical(fieldHeight));

        int toggleHeight = ScaleLogical(24);
        _showPasswordToggle!.SetBounds(
            left,
            ScaleLogical(toggleY),
            ScaleLogical(44),
            toggleHeight);
        _showPasswordLabel!.Location = new Point(
            left + ScaleLogical(52),
            ScaleLogical(toggleY + 3));

        _messageBanner!.SetBounds(
            left,
            ScaleLogical(bannerY),
            columnWidth,
            ScaleLogical(bannerHeight));

        bool hasBanner = _messageBanner.Message.Length > 0;
        int actionY = hasBanner
            ? bannerY + bannerHeight + bannerGap
            : normalButtonY;
        int actionGap = ScaleLogical(12);
        int exitLogicalWidth = columnLogicalWidth < 330 ? 104 : 120;
        int exitWidth = ScaleLogical(exitLogicalWidth);
        int loginWidth = Math.Max(
            ScaleLogical(120),
            columnWidth - actionGap - exitWidth);

        _loginButton!.SetBounds(
            left,
            ScaleLogical(actionY),
            loginWidth,
            ScaleLogical(actionHeight));
        _exitButton!.SetBounds(
            left + loginWidth + actionGap,
            ScaleLogical(actionY),
            exitWidth,
            ScaleLogical(actionHeight));

        LayoutPasswordEye(fieldHeight);
        LayoutDemoAndStatus(
            left,
            labelLeft,
            columnWidth,
            logicalHeight,
            actionY + actionHeight);
    }

    private void LayoutPasswordEye(int fieldLogicalHeight)
    {
        int eyeLogicalSize = fieldLogicalHeight < 44 ? 30 : 34;
        int eyeSize = ScaleLogical(eyeLogicalSize);
        int eyeRight = ScaleLogical(7);
        int eyeTop = Math.Max(
            0,
            (_passwordTextBox!.Height - eyeSize) / 2);

        _eyeButton!.SetBounds(
            _passwordTextBox.Width - eyeRight - eyeSize,
            eyeTop,
            eyeSize,
            eyeSize);
        _passwordTextBox.RightPadding = ScaleLogical(46);
    }

    private void LayoutDemoAndStatus(
        int left,
        int labelLeft,
        int columnWidth,
        int logicalHeight,
        int actionBottom)
    {
        bool showDemo = logicalHeight >= 580;
        int demoButtonsBottom = actionBottom;

        _demoCaptionLabel!.Visible = showDemo;
        _demoAdminButton!.Visible = showDemo;
        _demoFacultyButton!.Visible = showDemo;
        _demoStudentButton!.Visible = showDemo;

        if (showDemo)
        {
            int baseCaptionY = logicalHeight >= 700
                ? logicalHeight - 162
                : logicalHeight - 150;
            int captionGap = logicalHeight >= 700 ? 28 : 18;
            int captionY = Math.Max(baseCaptionY, actionBottom + captionGap);
            int buttonsY = captionY + 22;
            int buttonGap = ScaleLogical(14);
            int buttonWidth = Math.Max(
                ScaleLogical(72),
                (columnWidth - (buttonGap * 2)) / 3);

            _demoCaptionLabel.Location = new Point(
                labelLeft,
                ScaleLogical(captionY));
            _demoAdminButton.SetBounds(
                left,
                ScaleLogical(buttonsY),
                buttonWidth,
                ScaleLogical(36));
            _demoFacultyButton.SetBounds(
                left + buttonWidth + buttonGap,
                ScaleLogical(buttonsY),
                buttonWidth,
                ScaleLogical(36));
            _demoStudentButton.SetBounds(
                left + ((buttonWidth + buttonGap) * 2),
                ScaleLogical(buttonsY),
                buttonWidth,
                ScaleLogical(36));
            demoButtonsBottom = buttonsY + 36;
        }

        int statusY = logicalHeight >= 520
            ? logicalHeight - 60
            : logicalHeight - 28;
        int precedingBottom = Math.Max(actionBottom, demoButtonsBottom);
        bool showStatus = statusY >= precedingBottom + 10;
        _statusDotLabel!.Visible = showStatus;
        _statusLabel!.Visible = showStatus;

        if (!showStatus)
        {
            return;
        }

        _statusDotLabel.SetBounds(
            left,
            ScaleLogical(statusY + 6),
            ScaleLogical(8),
            ScaleLogical(8));
        _statusLabel.SetBounds(
            left + ScaleLogical(17),
            ScaleLogical(statusY),
            Math.Max(ScaleLogical(80), columnWidth - ScaleLogical(17)),
            ScaleLogical(20));
    }

    private int ScaleLogical(int logicalValue)
    {
        int dpi = DeviceDpi > 0 ? DeviceDpi : DesignDpi;
        return (int)Math.Round(logicalValue * (dpi / (double)DesignDpi));
    }

    private int ToLogical(int deviceValue)
    {
        int dpi = DeviceDpi > 0 ? DeviceDpi : DesignDpi;
        return (int)Math.Round(deviceValue * (DesignDpi / (double)dpi));
    }

    private void StatusDot_Paint(object? sender, PaintEventArgs e)
    {
        if (_statusDotLabel is null)
        {
            return;
        }

        // ForeColor carries the current status colour; a filled ellipse avoids
        // relying on a Unicode bullet glyph, which some fonts do not include.
        e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
        using SolidBrush brush = new SolidBrush(_statusDotLabel.ForeColor);
        e.Graphics.FillEllipse(
            brush,
            0,
            0,
            _statusDotLabel.Width - 1,
            _statusDotLabel.Height - 1);
    }

    private void BrandPanel_Paint(object? sender, PaintEventArgs e)
    {
        if (_brandPanel is null)
        {
            return;
        }

        Graphics graphics = e.Graphics;
        graphics.SmoothingMode = SmoothingMode.AntiAlias;

        // The form may be auto-scaled by Windows font settings, so painted
        // artwork is scaled by the ratio between the panel's real width and
        // its 430px designer width. This keeps the logo, circles and icons
        // aligned with the normally laid-out labels at any font scale.
        float scale = _brandPanel.Width / 430F;

        // Decorative translucent circles over the gradient.
        using (SolidBrush glow = new SolidBrush(Color.FromArgb(14, 255, 255, 255)))
        {
            graphics.FillEllipse(
                glow,
                _brandPanel.Width - ScaleValue(190, scale),
                -ScaleValue(150, scale),
                ScaleValue(360, scale),
                ScaleValue(360, scale));
        }

        using (SolidBrush accentGlow = new SolidBrush(Color.FromArgb(22, Theme.Accent)))
        {
            graphics.FillEllipse(
                accentGlow,
                -ScaleValue(130, scale),
                _brandPanel.Height - ScaleValue(240, scale),
                ScaleValue(320, scale),
                ScaleValue(320, scale));
        }

        using (SolidBrush goldGlow = new SolidBrush(Color.FromArgb(22, Theme.Gold)))
        {
            graphics.FillEllipse(
                goldGlow,
                _brandPanel.Width - ScaleValue(150, scale),
                _brandPanel.Height - ScaleValue(150, scale),
                ScaleValue(220, scale),
                ScaleValue(220, scale));
        }

        // Logo mark: a gold rounded square with a navy shield inside.
        int logoSize = ScaleValue(48, scale);
        int logoInset = ScaleValue(12, scale);
        Rectangle logoBounds = new Rectangle(
            ScaleValue(48, scale),
            ScaleValue(44, scale),
            logoSize,
            logoSize);
        Theme.FillRoundedRectangle(graphics, logoBounds, ScaleValue(13, scale), Theme.Gold);
        Icons.Draw(
            graphics,
            IconKind.Shield,
            new Rectangle(
                logoBounds.X + logoInset,
                logoBounds.Y + logoInset,
                logoBounds.Width - (logoInset * 2),
                logoBounds.Height - (logoInset * 2)),
            Theme.NavyDark,
            2F);

        // Feature icons sit in soft circles to the left of their labels.
        DrawFeatureIcon(graphics, IconKind.Shield, _featureOneLabel!, scale);
        DrawFeatureIcon(graphics, IconKind.Activity, _featureTwoLabel!, scale);
        DrawFeatureIcon(graphics, IconKind.Lab, _featureThreeLabel!, scale);
    }

    private static int ScaleValue(int value, float scale)
    {
        return (int)Math.Round(value * scale);
    }

    private static void DrawFeatureIcon(
        Graphics graphics,
        IconKind icon,
        Label featureLabel,
        float scale)
    {
        int circleSize = ScaleValue(36, scale);
        int circleLeft = ScaleValue(48, scale);
        int circleTop = featureLabel.Top + ((featureLabel.Height - circleSize) / 2);
        Rectangle circleBounds = new Rectangle(circleLeft, circleTop, circleSize, circleSize);

        using (SolidBrush circleBrush = new SolidBrush(Color.FromArgb(24, 255, 255, 255)))
        {
            graphics.FillEllipse(circleBrush, circleBounds);
        }

        int iconSize = ScaleValue(18, scale);
        Rectangle iconBounds = new Rectangle(
            circleBounds.X + ((circleBounds.Width - iconSize) / 2),
            circleBounds.Y + ((circleBounds.Height - iconSize) / 2),
            iconSize,
            iconSize);
        Icons.Draw(graphics, icon, iconBounds, Theme.Gold, 1.8F);
    }
}
