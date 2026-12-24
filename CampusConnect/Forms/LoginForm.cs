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

    // Window dragging constants for the borderless form.
    private const int WmNcLButtonDown = 0x00A1;
    private const int HtCaption = 0x0002;

    private readonly AuthenticationService _authenticationService;
    private readonly DashboardService _dashboardService;
    private readonly StudentService _studentService;
    private readonly FacultyService _facultyService;
    private readonly DepartmentService _departmentService;
    private readonly FacilityService _facilityService;
    private readonly ReservationService _reservationService;
    private MainDashboard? _mainDashboard;

    public LoginForm(
        AuthenticationService authenticationService,
        DashboardService dashboardService,
        StudentService studentService,
        FacultyService facultyService,
        DepartmentService departmentService,
        FacilityService facilityService,
        ReservationService reservationService)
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

        _authenticationService = authenticationService;
        _dashboardService = dashboardService;
        _studentService = studentService;
        _facultyService = facultyService;
        _departmentService = departmentService;
        _facilityService = facilityService;
        _reservationService = reservationService;
        InitializeComponent();
        UpdatePasswordToggle();
        UpdateLoginRowPosition();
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

        // The borderless form is clipped to rounded corners after every resize.
        Theme.ApplyRoundedRegion(this, Theme.RadiusLarge);
    }

    protected override void OnShown(EventArgs e)
    {
        base.OnShown(e);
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
        _messageToolTip!.SetToolTip(_messageBanner, message);
        UpdateLoginRowPosition();
    }

    private void HideBanner()
    {
        _messageBanner!.Message = string.Empty;
        _messageToolTip!.SetToolTip(_messageBanner, string.Empty);
        UpdateLoginRowPosition();
    }

    /// <summary>
    /// Moves the Sign in / Exit row down while the message banner is shown.
    /// Uses the message text instead of Visible because a child control's
    /// Visible property is false until the form itself is shown.
    /// </summary>
    private void UpdateLoginRowPosition()
    {
        int rowTop = 412;

        if (_messageBanner!.Message.Length > 0)
        {
            rowTop = _messageBanner.Bottom + 14;
        }

        _loginButton!.Location = new Point(_loginButton.Left, rowTop);
        _exitButton!.Location = new Point(_exitButton.Left, rowTop);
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
