#nullable enable

using System.ComponentModel;
using System.Drawing;
using System.Windows.Forms;
using CampusConnect.Forms.UI;

namespace CampusConnect.Forms;

partial class LoginForm
{
    private IContainer? components = null;

    // Shows the full text of a shortened banner message.
    private ToolTip? _messageToolTip;

    // Left brand panel.
    private GradientPanel? _brandPanel;
    private Label? _brandTitleLabel;
    private Label? _brandTaglineLabel;
    private Label? _heroLabel;
    private Label? _heroDescriptionLabel;
    private Label? _featureOneLabel;
    private Label? _featureTwoLabel;
    private Label? _featureThreeLabel;
    private Label? _brandFooterLabel;

    // Right sign-in panel.
    private Panel? _formPanel;
    private IconButton? _minimizeButton;
    private IconButton? _maximizeButton;
    private IconButton? _closeButton;
    private Label? _welcomeLabel;
    private Label? _welcomeSubtitleLabel;
    private Label? _usernameLabel;
    private RoundedTextBox? _usernameTextBox;
    private Label? _passwordLabel;
    private RoundedTextBox? _passwordTextBox;
    private IconButton? _eyeButton;
    private ToggleSwitch? _showPasswordToggle;
    private Label? _showPasswordLabel;
    private MessageBanner? _messageBanner;
    private RoundedButton? _loginButton;
    private RoundedButton? _exitButton;
    private Label? _demoCaptionLabel;
    private RoundedButton? _demoAdminButton;
    private RoundedButton? _demoFacultyButton;
    private RoundedButton? _demoStudentButton;
    private Label? _statusDotLabel;
    private Label? _statusLabel;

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
        _messageToolTip = new ToolTip(components);

        _brandPanel = new GradientPanel();
        _brandTitleLabel = new Label();
        _brandTaglineLabel = new Label();
        _heroLabel = new Label();
        _heroDescriptionLabel = new Label();
        _featureOneLabel = new Label();
        _featureTwoLabel = new Label();
        _featureThreeLabel = new Label();
        _brandFooterLabel = new Label();
        _formPanel = new Panel();
        _minimizeButton = new IconButton();
        _maximizeButton = new IconButton();
        _closeButton = new IconButton();
        _welcomeLabel = new Label();
        _welcomeSubtitleLabel = new Label();
        _usernameLabel = new Label();
        _usernameTextBox = new RoundedTextBox();
        _passwordLabel = new Label();
        _passwordTextBox = new RoundedTextBox();
        _eyeButton = new IconButton();
        _showPasswordToggle = new ToggleSwitch();
        _showPasswordLabel = new Label();
        _messageBanner = new MessageBanner();
        _loginButton = new RoundedButton();
        _exitButton = new RoundedButton();
        _demoCaptionLabel = new Label();
        _demoAdminButton = new RoundedButton();
        _demoFacultyButton = new RoundedButton();
        _demoStudentButton = new RoundedButton();
        _statusDotLabel = new Label();
        _statusLabel = new Label();

        _brandPanel.SuspendLayout();
        _formPanel.SuspendLayout();
        _passwordTextBox.SuspendLayout();
        SuspendLayout();

        // -------------------------------------------------------------
        // Left brand panel: dark gradient with a logo mark and taglines.
        // Its decorations (circles, logo, feature icons) are painted in
        // LoginForm.BrandPanel_Paint so no image files are needed.
        // -------------------------------------------------------------
        _brandPanel.Dock = DockStyle.None;
        _brandPanel.Location = new Point(0, 0);
        _brandPanel.Name = "_brandPanel";
        _brandPanel.Size = new Size(430, 720);
        _brandPanel.StartColor = Color.FromArgb(19, 40, 74);
        _brandPanel.EndColor = Color.FromArgb(9, 21, 42);
        _brandPanel.GradientMode = System.Drawing.Drawing2D.LinearGradientMode.Vertical;
        _brandPanel.Paint += BrandPanel_Paint;
        _brandPanel.MouseDown += DragWindow_MouseDown;

        _brandTitleLabel.AutoSize = true;
        _brandTitleLabel.BackColor = Color.Transparent;
        _brandTitleLabel.Font = Theme.FontBrand;
        _brandTitleLabel.ForeColor = Color.White;
        _brandTitleLabel.Location = new Point(106, 46);
        _brandTitleLabel.Name = "_brandTitleLabel";
        _brandTitleLabel.Text = "CampusConnect";
        _brandTitleLabel.MouseDown += DragWindow_MouseDown;

        _brandTaglineLabel.AutoSize = true;
        _brandTaglineLabel.BackColor = Color.Transparent;
        _brandTaglineLabel.Font = Theme.FontTiny;
        _brandTaglineLabel.ForeColor = Color.FromArgb(147, 167, 199);
        _brandTaglineLabel.Location = new Point(109, 82);
        _brandTaglineLabel.Name = "_brandTaglineLabel";
        _brandTaglineLabel.Text = "UNIVERSITY MANAGEMENT SUITE";
        _brandTaglineLabel.MouseDown += DragWindow_MouseDown;

        _heroLabel.AutoSize = false;
        _heroLabel.BackColor = Color.Transparent;
        _heroLabel.Font = Theme.FontDisplay;
        _heroLabel.ForeColor = Color.White;
        _heroLabel.Location = new Point(48, 190);
        _heroLabel.Name = "_heroLabel";
        _heroLabel.Size = new Size(350, 94);
        _heroLabel.Text = "A smarter campus,\r\nall in one place.";
        _heroLabel.MouseDown += DragWindow_MouseDown;

        _heroDescriptionLabel.AutoSize = false;
        _heroDescriptionLabel.BackColor = Color.Transparent;
        _heroDescriptionLabel.Font = Theme.FontBody;
        _heroDescriptionLabel.ForeColor = Color.FromArgb(182, 197, 220);
        _heroDescriptionLabel.Location = new Point(50, 296);
        _heroDescriptionLabel.Name = "_heroDescriptionLabel";
        _heroDescriptionLabel.Size = new Size(340, 96);
        _heroDescriptionLabel.Text =
            "Manage students, faculty, facilities, complaints and events in one "
            + "secure workspace, with hand-built data structures underneath.";
        _heroDescriptionLabel.MouseDown += DragWindow_MouseDown;

        _featureOneLabel.AutoSize = false;
        _featureOneLabel.BackColor = Color.Transparent;
        _featureOneLabel.Font = Theme.FontSmall;
        _featureOneLabel.ForeColor = Color.FromArgb(211, 222, 237);
        _featureOneLabel.Location = new Point(98, 419);
        _featureOneLabel.Name = "_featureOneLabel";
        _featureOneLabel.Size = new Size(320, 20);
        _featureOneLabel.Text = "Role-based access for every campus user";
        _featureOneLabel.MouseDown += DragWindow_MouseDown;

        _featureTwoLabel.AutoSize = false;
        _featureTwoLabel.BackColor = Color.Transparent;
        _featureTwoLabel.Font = Theme.FontSmall;
        _featureTwoLabel.ForeColor = Color.FromArgb(211, 222, 237);
        _featureTwoLabel.Location = new Point(98, 469);
        _featureTwoLabel.Name = "_featureTwoLabel";
        _featureTwoLabel.Size = new Size(320, 20);
        _featureTwoLabel.Text = "Live dashboard counts and activity history";
        _featureTwoLabel.MouseDown += DragWindow_MouseDown;

        _featureThreeLabel.AutoSize = false;
        _featureThreeLabel.BackColor = Color.Transparent;
        _featureThreeLabel.Font = Theme.FontSmall;
        _featureThreeLabel.ForeColor = Color.FromArgb(211, 222, 237);
        _featureThreeLabel.Location = new Point(98, 519);
        _featureThreeLabel.Name = "_featureThreeLabel";
        _featureThreeLabel.Size = new Size(320, 20);
        _featureThreeLabel.Text = "Custom data structures behind every module";
        _featureThreeLabel.MouseDown += DragWindow_MouseDown;

        _brandFooterLabel.AutoSize = true;
        _brandFooterLabel.BackColor = Color.Transparent;
        _brandFooterLabel.Font = Theme.FontTiny;
        _brandFooterLabel.ForeColor = Color.FromArgb(116, 134, 165);
        _brandFooterLabel.Location = new Point(48, 664);
        _brandFooterLabel.Name = "_brandFooterLabel";
        _brandFooterLabel.Text = "© 2026 CampusConnect  ·  University Management System";
        _brandFooterLabel.MouseDown += DragWindow_MouseDown;

        _brandPanel.Controls.Add(_brandTitleLabel);
        _brandPanel.Controls.Add(_brandTaglineLabel);
        _brandPanel.Controls.Add(_heroLabel);
        _brandPanel.Controls.Add(_heroDescriptionLabel);
        _brandPanel.Controls.Add(_featureOneLabel);
        _brandPanel.Controls.Add(_featureTwoLabel);
        _brandPanel.Controls.Add(_featureThreeLabel);
        _brandPanel.Controls.Add(_brandFooterLabel);

        // -------------------------------------------------------------
        // Right sign-in panel. The content column is 400px wide and starts
        // at x = 125 so it stays centred inside the 650px panel.
        // -------------------------------------------------------------
        _formPanel.BackColor = Color.White;
        _formPanel.Location = new Point(430, 0);
        _formPanel.Name = "_formPanel";
        _formPanel.Size = new Size(650, 720);
        _formPanel.MouseDown += DragWindow_MouseDown;

        _minimizeButton.HoverColor = Theme.Canvas;
        _minimizeButton.Icon = IconKind.Minimize;
        _minimizeButton.IconColor = Theme.TextSecondary;
        _minimizeButton.Location = new Point(518, 16);
        _minimizeButton.Name = "_minimizeButton";
        _minimizeButton.Size = new Size(36, 36);
        _minimizeButton.TabIndex = 20;
        _minimizeButton.TabStop = true;
        _minimizeButton.Click += MinimizeButton_Click;

        _maximizeButton.HoverColor = Theme.Canvas;
        _maximizeButton.Icon = IconKind.Maximize;
        _maximizeButton.IconColor = Theme.TextSecondary;
        _maximizeButton.Location = new Point(558, 16);
        _maximizeButton.Name = "_maximizeButton";
        _maximizeButton.Size = new Size(36, 36);
        _maximizeButton.TabIndex = 21;
        _maximizeButton.TabStop = true;
        _maximizeButton.Click += MaximizeButton_Click;

        _closeButton.HoverColor = Color.FromArgb(253, 232, 232);
        _closeButton.PressedColor = Color.FromArgb(248, 214, 214);
        _closeButton.Icon = IconKind.Close;
        _closeButton.IconColor = Theme.TextSecondary;
        _closeButton.Location = new Point(598, 16);
        _closeButton.Name = "_closeButton";
        _closeButton.Size = new Size(36, 36);
        _closeButton.TabIndex = 22;
        _closeButton.TabStop = true;
        _closeButton.Click += CloseButton_Click;

        _welcomeLabel.AutoSize = true;
        _welcomeLabel.BackColor = Color.Transparent;
        _welcomeLabel.Font = Theme.FontDisplay;
        _welcomeLabel.ForeColor = Theme.TextPrimary;
        _welcomeLabel.Location = new Point(125, 82);
        _welcomeLabel.Name = "_welcomeLabel";
        _welcomeLabel.Text = "Welcome back";
        _welcomeLabel.MouseDown += DragWindow_MouseDown;

        _welcomeSubtitleLabel.AutoSize = true;
        _welcomeSubtitleLabel.BackColor = Color.Transparent;
        _welcomeSubtitleLabel.Font = Theme.FontBody;
        _welcomeSubtitleLabel.ForeColor = Theme.TextSecondary;
        _welcomeSubtitleLabel.Location = new Point(127, 130);
        _welcomeSubtitleLabel.Name = "_welcomeSubtitleLabel";
        _welcomeSubtitleLabel.Text = "Sign in to your CampusConnect workspace.";
        _welcomeSubtitleLabel.MouseDown += DragWindow_MouseDown;

        _usernameLabel.AutoSize = true;
        _usernameLabel.BackColor = Color.Transparent;
        _usernameLabel.Font = Theme.FontSmallBold;
        _usernameLabel.ForeColor = Theme.TextSecondary;
        _usernameLabel.Location = new Point(127, 186);
        _usernameLabel.Name = "_usernameLabel";
        _usernameLabel.Text = "Username";

        _usernameTextBox.Location = new Point(125, 208);
        _usernameTextBox.Name = "_usernameTextBox";
        _usernameTextBox.Size = new Size(400, 48);
        _usernameTextBox.MaxLength = 30;
        _usernameTextBox.PlaceholderText = "Enter your username";
        _usernameTextBox.TabIndex = 1;

        _passwordLabel.AutoSize = true;
        _passwordLabel.BackColor = Color.Transparent;
        _passwordLabel.Font = Theme.FontSmallBold;
        _passwordLabel.ForeColor = Theme.TextSecondary;
        _passwordLabel.Location = new Point(127, 276);
        _passwordLabel.Name = "_passwordLabel";
        _passwordLabel.Text = "Password";

        _passwordTextBox.Location = new Point(125, 298);
        _passwordTextBox.Name = "_passwordTextBox";
        _passwordTextBox.Size = new Size(400, 48);
        _passwordTextBox.MaxLength = 200;
        _passwordTextBox.PlaceholderText = "Enter your password";
        _passwordTextBox.UseSystemPasswordChar = true;
        _passwordTextBox.RightPadding = 46;
        _passwordTextBox.TabIndex = 2;

        _eyeButton.Anchor = AnchorStyles.Top | AnchorStyles.Right;
        _eyeButton.HoverColor = Theme.Canvas;
        _eyeButton.PressedColor = Theme.Border;
        _eyeButton.Icon = IconKind.Eye;
        _eyeButton.IconColor = Theme.TextSecondary;
        _eyeButton.IconSize = 18;
        _eyeButton.Location = new Point(359, 7);
        _eyeButton.Name = "_eyeButton";
        _eyeButton.Size = new Size(34, 34);
        _eyeButton.TabStop = false;
        _eyeButton.Click += EyeButton_Click;

        _passwordTextBox.Controls.Add(_eyeButton);

        _showPasswordToggle.Location = new Point(125, 364);
        _showPasswordToggle.Name = "_showPasswordToggle";
        _showPasswordToggle.Size = new Size(44, 24);
        _showPasswordToggle.TabIndex = 3;
        _showPasswordToggle.CheckedChanged += ShowPasswordToggle_CheckedChanged;

        _showPasswordLabel.AutoSize = true;
        _showPasswordLabel.BackColor = Color.Transparent;
        _showPasswordLabel.Font = Theme.FontSmall;
        _showPasswordLabel.ForeColor = Theme.TextSecondary;
        _showPasswordLabel.Location = new Point(177, 367);
        _showPasswordLabel.Name = "_showPasswordLabel";
        _showPasswordLabel.Text = "Show password";
        _showPasswordLabel.Click += ShowPasswordLabel_Click;

        _messageBanner.Location = new Point(125, 408);
        _messageBanner.Name = "_messageBanner";
        _messageBanner.Size = new Size(400, 44);
        _messageBanner.TabStop = false;

        _loginButton.ButtonStyle = ButtonStyle.Primary;
        _loginButton.Icon = IconKind.ArrowRight;
        _loginButton.Location = new Point(125, 412);
        _loginButton.Name = "_loginButton";
        _loginButton.Size = new Size(268, 48);
        _loginButton.TabIndex = 4;
        _loginButton.Text = "Sign in";
        _loginButton.Click += LoginButton_Click;

        _exitButton.ButtonStyle = ButtonStyle.Secondary;
        _exitButton.Location = new Point(405, 412);
        _exitButton.Name = "_exitButton";
        _exitButton.Size = new Size(120, 48);
        _exitButton.TabIndex = 5;
        _exitButton.Text = "Exit";
        _exitButton.Click += ExitButton_Click;

        _demoCaptionLabel.AutoSize = true;
        _demoCaptionLabel.BackColor = Color.Transparent;
        _demoCaptionLabel.Font = Theme.FontTiny;
        _demoCaptionLabel.ForeColor = Theme.TextMuted;
        _demoCaptionLabel.Location = new Point(127, 558);
        _demoCaptionLabel.Name = "_demoCaptionLabel";
        _demoCaptionLabel.Text = "DEMO ACCOUNTS  ·  CLICK TO FILL CREDENTIALS";

        _demoAdminButton.ButtonStyle = ButtonStyle.Secondary;
        _demoAdminButton.Font = Theme.FontSmall;
        _demoAdminButton.Location = new Point(125, 580);
        _demoAdminButton.Name = "_demoAdminButton";
        _demoAdminButton.Size = new Size(124, 36);
        _demoAdminButton.TabIndex = 6;
        _demoAdminButton.Text = "Admin";
        _demoAdminButton.Click += DemoAdminButton_Click;

        _demoFacultyButton.ButtonStyle = ButtonStyle.Secondary;
        _demoFacultyButton.Font = Theme.FontSmall;
        _demoFacultyButton.Location = new Point(263, 580);
        _demoFacultyButton.Name = "_demoFacultyButton";
        _demoFacultyButton.Size = new Size(124, 36);
        _demoFacultyButton.TabIndex = 7;
        _demoFacultyButton.Text = "Faculty";
        _demoFacultyButton.Click += DemoFacultyButton_Click;

        _demoStudentButton.ButtonStyle = ButtonStyle.Secondary;
        _demoStudentButton.Font = Theme.FontSmall;
        _demoStudentButton.Location = new Point(401, 580);
        _demoStudentButton.Name = "_demoStudentButton";
        _demoStudentButton.Size = new Size(124, 36);
        _demoStudentButton.TabIndex = 8;
        _demoStudentButton.Text = "Student";
        _demoStudentButton.Click += DemoStudentButton_Click;

        // The dot is painted by LoginForm.StatusDot_Paint using ForeColor as
        // its colour, so the control needs no text or image glyph.
        _statusDotLabel.AutoSize = false;
        _statusDotLabel.BackColor = Color.Transparent;
        _statusDotLabel.Font = Theme.FontTiny;
        _statusDotLabel.ForeColor = Theme.Success;
        _statusDotLabel.Location = new Point(125, 666);
        _statusDotLabel.Name = "_statusDotLabel";
        _statusDotLabel.Size = new Size(8, 8);
        _statusDotLabel.Text = string.Empty;
        _statusDotLabel.Paint += StatusDot_Paint;

        _statusLabel.AutoSize = false;
        _statusLabel.BackColor = Color.Transparent;
        _statusLabel.Font = Theme.FontTiny;
        _statusLabel.ForeColor = Theme.TextSecondary;
        _statusLabel.Location = new Point(142, 660);
        _statusLabel.Name = "_statusLabel";
        _statusLabel.Size = new Size(383, 20);
        _statusLabel.TextAlign = ContentAlignment.MiddleLeft;
        _statusLabel.Text = "Data loaded. Use a campus account to sign in.";

        _formPanel.Controls.Add(_minimizeButton);
        _formPanel.Controls.Add(_maximizeButton);
        _formPanel.Controls.Add(_closeButton);
        _formPanel.Controls.Add(_welcomeLabel);
        _formPanel.Controls.Add(_welcomeSubtitleLabel);
        _formPanel.Controls.Add(_usernameLabel);
        _formPanel.Controls.Add(_usernameTextBox);
        _formPanel.Controls.Add(_passwordLabel);
        _formPanel.Controls.Add(_passwordTextBox);
        _formPanel.Controls.Add(_showPasswordToggle);
        _formPanel.Controls.Add(_showPasswordLabel);
        _formPanel.Controls.Add(_messageBanner);
        _formPanel.Controls.Add(_loginButton);
        _formPanel.Controls.Add(_exitButton);
        _formPanel.Controls.Add(_demoCaptionLabel);
        _formPanel.Controls.Add(_demoAdminButton);
        _formPanel.Controls.Add(_demoFacultyButton);
        _formPanel.Controls.Add(_demoStudentButton);
        _formPanel.Controls.Add(_statusDotLabel);
        _formPanel.Controls.Add(_statusLabel);

        AcceptButton = _loginButton;
        AutoScaleDimensions = new SizeF(7F, 15F);
        AutoScaleMode = AutoScaleMode.Font;
        BackColor = Color.White;
        CancelButton = _exitButton;
        ClientSize = new Size(1080, 720);
        Controls.Add(_formPanel);
        Controls.Add(_brandPanel);
        FormBorderStyle = FormBorderStyle.None;
        MaximizeBox = true;
        MinimizeBox = true;
        Name = "LoginForm";
        StartPosition = FormStartPosition.CenterScreen;
        Text = "CampusConnect — Sign in";

        _passwordTextBox.ResumeLayout(false);
        _formPanel.ResumeLayout(false);
        _formPanel.PerformLayout();
        _brandPanel.ResumeLayout(false);
        _brandPanel.PerformLayout();
        ResumeLayout(false);
    }
}
