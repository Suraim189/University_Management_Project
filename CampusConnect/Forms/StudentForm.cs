using System.Drawing;
using System.Globalization;
using System.Windows.Forms;
using CampusConnect.Forms.UI;
using CampusConnect.Models;
using CampusConnect.Services;
using CampusConnect.Utilities;

namespace CampusConnect.Forms;

/// <summary>
/// Student management screen hosted inside <see cref="MainDashboard"/>.
/// Admin users can add, edit, deactivate, activate and safely delete
/// students; Faculty users get a read-only directory with search and sort.
/// The form only reads input and calls <see cref="StudentService"/> and
/// <see cref="DepartmentService"/>; all rules live in the services.
/// </summary>
public sealed class StudentForm : Form
{
    private const int OuterPadding = 18;
    private const int CardGap = 14;
    private const int FieldRowHeight = 62;
    private const int InputHeight = 38;
    private const int EditorWidth = 390;

    private readonly StudentService _studentService;
    private readonly DepartmentService _departmentService;
    private readonly LoginSession _session;
    private readonly bool _canManage;

    private readonly CardPanel _listCard;
    private readonly CardPanel _editorCard;
    private readonly Label _listTitleLabel;
    private readonly Label _listSubtitleLabel;
    private readonly RoundedTextBox _searchBox;
    private readonly ThemedComboBox _sortCombo;
    private readonly RoundedButton _directionButton;
    private readonly RoundedButton _newButton;
    private readonly DataGridView _grid;

    private readonly Label _editorTitleLabel;
    private readonly Label _editorHintLabel;
    private readonly MessageBanner _banner;
    private readonly Label _usernameLabel;
    private readonly Label _registrationLabel;
    private readonly Label _fullNameLabel;
    private readonly Label _departmentLabel;
    private readonly Label _semesterLabel;
    private readonly Label _emailLabel;
    private readonly Label _phoneLabel;
    private readonly Label _passwordLabel;
    private readonly RoundedTextBox _usernameInput;
    private readonly RoundedTextBox _registrationInput;
    private readonly RoundedTextBox _fullNameInput;
    private readonly ThemedComboBox _departmentCombo;
    private readonly RoundedTextBox _semesterInput;
    private readonly RoundedTextBox _emailInput;
    private readonly RoundedTextBox _phoneInput;
    private readonly RoundedTextBox _passwordInput;
    private readonly Label _statusLabel;
    private readonly RoundedButton _saveButton;
    private readonly RoundedButton _clearButton;
    private readonly RoundedButton _toggleActiveButton;
    private readonly RoundedButton _deleteButton;

    private StudentProfile[] _profiles = Array.Empty<StudentProfile>();
    private DepartmentProfile[] _departments = Array.Empty<DepartmentProfile>();
    private string? _selectedRegistrationNo;
    private bool _isNewMode;
    private bool _descending;
    private bool _suppressEvents;
    private bool _ready;

    public StudentForm(
        StudentService studentService,
        DepartmentService departmentService,
        LoginSession session)
    {
        if (studentService is null)
        {
            throw new ArgumentNullException(nameof(studentService));
        }

        if (departmentService is null)
        {
            throw new ArgumentNullException(nameof(departmentService));
        }

        if (session is null)
        {
            throw new ArgumentNullException(nameof(session));
        }

        _studentService = studentService;
        _departmentService = departmentService;
        _session = session;
        _canManage = session.Role == Role.Admin;

        TopLevel = false;
        FormBorderStyle = FormBorderStyle.None;
        BackColor = Theme.Canvas;
        Font = Theme.FontBody;
        Size = new Size(1104, 748);
        MinimumSize = new Size(860, 560);

        _listCard = new CardPanel();
        _editorCard = new CardPanel();
        _listTitleLabel = CreateLabel("Student directory", Theme.FontHeading, Theme.TextPrimary);
        _listSubtitleLabel = CreateLabel(string.Empty, Theme.FontSmall, Theme.TextSecondary);
        _searchBox = new RoundedTextBox();
        _sortCombo = new ThemedComboBox();
        _directionButton = new RoundedButton();
        _newButton = new RoundedButton();
        _grid = DataGridStyle.CreateGrid();

        _editorTitleLabel = CreateLabel("Student details", Theme.FontHeading, Theme.TextPrimary);
        _editorHintLabel = CreateLabel(string.Empty, Theme.FontSmall, Theme.TextSecondary);
        _banner = new MessageBanner();
        _usernameLabel = CreateFieldLabel("Username");
        _registrationLabel = CreateFieldLabel("Registration No");
        _fullNameLabel = CreateFieldLabel("Full name");
        _departmentLabel = CreateFieldLabel("Department");
        _semesterLabel = CreateFieldLabel("Semester (1-12)");
        _emailLabel = CreateFieldLabel("Email");
        _phoneLabel = CreateFieldLabel("Phone (optional)");
        _passwordLabel = CreateFieldLabel("Password");
        _usernameInput = new RoundedTextBox();
        _registrationInput = new RoundedTextBox();
        _fullNameInput = new RoundedTextBox();
        _departmentCombo = new ThemedComboBox();
        _semesterInput = new RoundedTextBox();
        _emailInput = new RoundedTextBox();
        _phoneInput = new RoundedTextBox();
        _passwordInput = new RoundedTextBox();
        _statusLabel = CreateFieldLabel(string.Empty);
        _saveButton = new RoundedButton();
        _clearButton = new RoundedButton();
        _toggleActiveButton = new RoundedButton();
        _deleteButton = new RoundedButton();

        BuildListCard();
        BuildEditorCard();
        Controls.Add(_listCard);
        Controls.Add(_editorCard);

        ConfigureFields();
        LayoutContent();
        LoadDepartments();
        ReloadStudents(selectFirstWhenIdle: true);
        AttachEvents();
        _ready = true;
    }

    /// <summary>Raised after a student add/edit/delete/status change is saved.</summary>
    public event EventHandler? DataChanged;

    protected override void OnResize(EventArgs e)
    {
        base.OnResize(e);
        LayoutContent();
    }

    private static Label CreateLabel(string text, Font font, Color color)
    {
        Label label = new Label();
        label.AutoSize = false;
        label.BackColor = Color.Transparent;
        label.Font = font;
        label.ForeColor = color;
        label.Text = text;
        return label;
    }

    private static Label CreateFieldLabel(string text)
    {
        Label label = new Label();
        label.AutoSize = true;
        label.BackColor = Color.Transparent;
        label.Font = Theme.FontSmallBold;
        label.ForeColor = Theme.TextSecondary;
        label.Text = text;
        return label;
    }

    private void BuildListCard()
    {
        _listCard.SurfaceColor = Theme.Surface;
        _listCard.CornerRadius = 14;

        _sortCombo.Items.Add("Reg. no.");
        _sortCombo.Items.Add("Full name");
        _sortCombo.Items.Add("Semester");
        _sortCombo.Items.Add("Department");
        _sortCombo.Items.Add("Email");
        _sortCombo.SelectedIndex = 1;

        _directionButton.ButtonStyle = ButtonStyle.Secondary;
        _directionButton.Font = Theme.FontSmallBold;
        _directionButton.Text = "Ascending";

        _newButton.ButtonStyle = ButtonStyle.Primary;
        _newButton.Font = Theme.FontSmallBold;
        _newButton.Text = "New student";

        _searchBox.PlaceholderText = "Search name, reg. no., email...";
        _searchBox.MaxLength = 100;

        DataGridStyle.AddTextColumn(_grid, "RegistrationNo", "Reg. no.", 115F, 95);
        DataGridStyle.AddTextColumn(_grid, "FullName", "Full name", 165F, 120);
        DataGridStyle.AddTextColumn(_grid, "DepartmentName", "Department", 145F, 110);
        DataGridStyle.AddTextColumn(_grid, "Semester", "Semester", 70F, 70);
        DataGridStyle.AddTextColumn(_grid, "Email", "Email", 185F, 140);
        DataGridStyle.AddTextColumn(_grid, "Status", "Status", 80F, 70);

        _listCard.Controls.Add(_listTitleLabel);
        _listCard.Controls.Add(_listSubtitleLabel);
        _listCard.Controls.Add(_newButton);
        _listCard.Controls.Add(_searchBox);
        _listCard.Controls.Add(_sortCombo);
        _listCard.Controls.Add(_directionButton);
        _listCard.Controls.Add(_grid);
    }

    private void BuildEditorCard()
    {
        _editorCard.SurfaceColor = Theme.Surface;
        _editorCard.CornerRadius = 14;

        _passwordInput.UseSystemPasswordChar = true;
        _banner.Height = 44;

        _saveButton.ButtonStyle = ButtonStyle.Primary;
        _saveButton.Font = Theme.FontSmallBold;
        _saveButton.Text = "Add student";

        _clearButton.ButtonStyle = ButtonStyle.Secondary;
        _clearButton.Font = Theme.FontSmallBold;
        _clearButton.Text = "Clear";

        _toggleActiveButton.ButtonStyle = ButtonStyle.Secondary;
        _toggleActiveButton.Font = Theme.FontSmallBold;
        _toggleActiveButton.Text = "Deactivate";

        _deleteButton.ButtonStyle = ButtonStyle.Danger;
        _deleteButton.Font = Theme.FontSmallBold;
        _deleteButton.Text = "Delete";

        _editorCard.Controls.Add(_editorTitleLabel);
        _editorCard.Controls.Add(_editorHintLabel);
        _editorCard.Controls.Add(_banner);
        _editorCard.Controls.Add(_usernameLabel);
        _editorCard.Controls.Add(_registrationLabel);
        _editorCard.Controls.Add(_fullNameLabel);
        _editorCard.Controls.Add(_departmentLabel);
        _editorCard.Controls.Add(_semesterLabel);
        _editorCard.Controls.Add(_emailLabel);
        _editorCard.Controls.Add(_phoneLabel);
        _editorCard.Controls.Add(_passwordLabel);
        _editorCard.Controls.Add(_usernameInput);
        _editorCard.Controls.Add(_registrationInput);
        _editorCard.Controls.Add(_fullNameInput);
        _editorCard.Controls.Add(_departmentCombo);
        _editorCard.Controls.Add(_semesterInput);
        _editorCard.Controls.Add(_emailInput);
        _editorCard.Controls.Add(_phoneInput);
        _editorCard.Controls.Add(_passwordInput);
        _editorCard.Controls.Add(_statusLabel);
        _editorCard.Controls.Add(_saveButton);
        _editorCard.Controls.Add(_clearButton);
        _editorCard.Controls.Add(_toggleActiveButton);
        _editorCard.Controls.Add(_deleteButton);
    }

    private void ConfigureFields()
    {
        _usernameInput.PlaceholderText = "e.g. student2";
        _registrationInput.PlaceholderText = "Auto-generated when blank";
        _fullNameInput.PlaceholderText = "Student full name";
        _semesterInput.PlaceholderText = "1-12";
        _emailInput.PlaceholderText = "name@example.edu";
        _phoneInput.PlaceholderText = "Optional";
        _passwordInput.PlaceholderText = "At least 8 characters";

        _registrationInput.MaxLength = 40;
        _usernameInput.MaxLength = 30;
        _fullNameInput.MaxLength = 150;
        _semesterInput.MaxLength = 2;
        _emailInput.MaxLength = 254;
        _phoneInput.MaxLength = 20;
        _passwordInput.MaxLength = 128;

        _editorHintLabel.Text = _canManage
            ? "Fields marked by validation messages use the current data rules."
            : "Read-only access: faculty can browse and search students.";

        if (!_canManage)
        {
            _newButton.Visible = false;
            _saveButton.Visible = false;
            _clearButton.Visible = false;
            _toggleActiveButton.Visible = false;
            _deleteButton.Visible = false;
            SetEditorEnabled(false);
        }
    }

    private void LayoutContent()
    {
        // The constructor sets Size before the child controls exist; OnResize
        // fires immediately then, so wait until the cards are created.
        if (_listCard is null || _editorCard is null)
        {
            return;
        }

        int width = Math.Max(600, ClientSize.Width);
        int height = Math.Max(420, ClientSize.Height);
        int editorWidth = Math.Min(EditorWidth, Math.Max(300, width / 3));
        int listWidth = Math.Max(280, width - (OuterPadding * 2) - CardGap - editorWidth);

        _listCard.SetBounds(OuterPadding, OuterPadding, listWidth, height - (OuterPadding * 2));
        _editorCard.SetBounds(
            OuterPadding + listWidth + CardGap,
            OuterPadding,
            editorWidth,
            height - (OuterPadding * 2));

        LayoutListCard();
        LayoutEditorCard();
    }

    private void LayoutListCard()
    {
        int innerWidth = Math.Max(200, _listCard.Width - 40);
        int titleWidth = Math.Max(120, innerWidth - (_canManage ? 132 : 0));
        _listTitleLabel.SetBounds(20, 16, titleWidth, 24);
        _listSubtitleLabel.SetBounds(20, 42, innerWidth, 20);

        if (_canManage)
        {
            _newButton.SetBounds(innerWidth - 116, 18, 116, 34);
        }

        int toolbarY = 68;
        int directionWidth = 96;
        int sortWidth = Math.Min(132, Math.Max(96, innerWidth / 3));
        int searchWidth = Math.Max(100, innerWidth - sortWidth - directionWidth - 16);

        _searchBox.SetBounds(20, toolbarY, searchWidth, InputHeight);
        _sortCombo.SetBounds(
            20 + searchWidth + 8,
            toolbarY + 3,
            sortWidth,
            30);
        _directionButton.SetBounds(
            20 + searchWidth + 8 + sortWidth + 8,
            toolbarY,
            directionWidth,
            InputHeight);

        int gridTop = toolbarY + InputHeight + 12;
        int gridHeight = Math.Max(80, _listCard.Height - gridTop - 20);
        _grid.SetBounds(20, gridTop, innerWidth, gridHeight);
    }

    private void LayoutEditorCard()
    {
        int innerWidth = Math.Max(240, _editorCard.Width - 40);
        int gap = 10;
        int columnWidth = Math.Max(100, (innerWidth - gap) / 2);
        int rightX = 20 + columnWidth + gap;
        int leftX = 20;

        _editorTitleLabel.SetBounds(leftX, 16, innerWidth, 24);
        _editorHintLabel.SetBounds(leftX, 42, innerWidth, 18);
        _banner.SetBounds(leftX, 62, innerWidth, 44);

        int rowY = 112;

        // Row 1: username and registration number (ID is optional on create).
        _usernameLabel.Location = new Point(leftX, rowY);
        _usernameInput.SetBounds(leftX, rowY + 18, columnWidth, InputHeight);
        _registrationLabel.Location = new Point(rightX, rowY);
        _registrationInput.SetBounds(rightX, rowY + 18, columnWidth, InputHeight);
        rowY += FieldRowHeight;

        // Row 2: full name spans both columns.
        _fullNameLabel.Location = new Point(leftX, rowY);
        _fullNameInput.SetBounds(leftX, rowY + 18, innerWidth, InputHeight);
        rowY += FieldRowHeight;

        // Row 3: department and semester.
        _departmentLabel.Location = new Point(leftX, rowY);
        _departmentCombo.SetBounds(leftX, rowY + 21, columnWidth, 32);
        _semesterLabel.Location = new Point(rightX, rowY);
        _semesterInput.SetBounds(rightX, rowY + 18, columnWidth, InputHeight);
        rowY += FieldRowHeight;

        // Row 4: email spans both columns.
        _emailLabel.Location = new Point(leftX, rowY);
        _emailInput.SetBounds(leftX, rowY + 18, innerWidth, InputHeight);
        rowY += FieldRowHeight;

        // Row 5: phone and password.
        _phoneLabel.Location = new Point(leftX, rowY);
        _phoneInput.SetBounds(leftX, rowY + 18, columnWidth, InputHeight);
        _passwordLabel.Location = new Point(rightX, rowY);
        _passwordInput.SetBounds(rightX, rowY + 18, columnWidth, InputHeight);
        rowY += FieldRowHeight;

        _statusLabel.SetBounds(leftX, rowY + 2, innerWidth, 20);

        int buttonY = rowY + 28;
        int buttonWidth = Math.Max(100, (innerWidth - gap) / 2);
        _saveButton.SetBounds(leftX, buttonY, buttonWidth, InputHeight);
        _clearButton.SetBounds(rightX, buttonY, buttonWidth, InputHeight);

        int statusButtonY = buttonY + InputHeight + 8;
        _toggleActiveButton.SetBounds(leftX, statusButtonY, buttonWidth, 36);
        _deleteButton.SetBounds(rightX, statusButtonY, buttonWidth, 36);
    }

    private void AttachEvents()
    {
        _searchBox.InnerTextBox.TextChanged += SearchBox_InputChanged;
        _sortCombo.SelectedIndexChanged += SortCombo_SelectedIndexChanged;
        _directionButton.Click += DirectionButton_Click;
        _newButton.Click += NewButton_Click;
        _grid.SelectionChanged += Grid_SelectionChanged;
        _saveButton.Click += SaveButton_Click;
        _clearButton.Click += ClearButton_Click;
        _toggleActiveButton.Click += ToggleActiveButton_Click;
        _deleteButton.Click += DeleteButton_Click;
    }

    private void LoadDepartments()
    {
        try
        {
            _suppressEvents = true;
            _departments = _departmentService.GetDepartments(
                _session,
                null,
                DepartmentSortField.DepartmentName,
                false);
            _departmentCombo.Items.Clear();

            for (int i = 0; i < _departments.Length; i++)
            {
                _departmentCombo.Items.Add(_departments[i].DepartmentName);
            }

            if (_departmentCombo.Items.Count == 0)
            {
                _departmentCombo.Items.Add("(No departments available)");
            }

            _departmentCombo.SelectedIndex = 0;
            _suppressEvents = false;
        }
        catch (Exception exception) when (IsExpectedServiceException(exception))
        {
            _suppressEvents = false;
            ShowBanner(BannerKind.Error, exception.Message);
        }
    }

    private void ReloadStudents(bool selectFirstWhenIdle)
    {
        string? searchText = _searchBox.InputText;
        StudentSortField sortBy = (StudentSortField)Math.Max(0, _sortCombo.SelectedIndex);

        try
        {
            _profiles = _studentService.GetStudents(
                _session,
                searchText,
                sortBy,
                _descending);
        }
        catch (Exception exception) when (IsExpectedServiceException(exception))
        {
            ShowBanner(BannerKind.Error, exception.Message);
            return;
        }

        _suppressEvents = true;
        _grid.Rows.Clear();
        int activeCount = 0;

        for (int i = 0; i < _profiles.Length; i++)
        {
            StudentProfile profile = _profiles[i];

            if (profile.IsActive)
            {
                activeCount++;
            }

            string status = profile.IsActive ? "Active" : "Inactive";
            int rowIndex = _grid.Rows.Add(
                profile.RegistrationNo,
                profile.FullName,
                profile.DepartmentName,
                profile.Semester.ToString(CultureInfo.InvariantCulture),
                profile.Email,
                status);
            DataGridViewRow row = _grid.Rows[rowIndex];
            row.Tag = profile.RegistrationNo;

            if (!profile.IsActive)
            {
                row.DefaultCellStyle.ForeColor = Theme.TextMuted;
                row.DefaultCellStyle.SelectionForeColor = Theme.TextSecondary;
            }
        }

        _listSubtitleLabel.Text = _profiles.Length + " student(s) shown  •  "
            + activeCount + " active  •  "
            + (_canManage ? "Admin editing" : "Read-only faculty view");

        string? targetRegistrationNo = _selectedRegistrationNo;

        if (targetRegistrationNo is null && selectFirstWhenIdle && !_isNewMode
            && _profiles.Length > 0)
        {
            targetRegistrationNo = _profiles[0].RegistrationNo;
        }

        if (_isNewMode)
        {
            _grid.ClearSelection();
            _suppressEvents = false;
            return;
        }

        if (!SelectRowByRegistrationNo(targetRegistrationNo) && _profiles.Length > 0)
        {
            SelectRowByRegistrationNo(_profiles[0].RegistrationNo);
        }
        else if (_profiles.Length == 0)
        {
            ClearEditorForNewStudent();
        }

        _suppressEvents = false;
    }

    private bool SelectRowByRegistrationNo(string? registrationNo)
    {
        _grid.ClearSelection();

        if (registrationNo is null)
        {
            return false;
        }

        for (int i = 0; i < _grid.Rows.Count; i++)
        {
            DataGridViewRow row = _grid.Rows[i];

            if (row.Tag is string rowRegistrationNo
                && rowRegistrationNo == registrationNo)
            {
                _grid.CurrentCell = row.Cells[0];
                row.Selected = true;
                _selectedRegistrationNo = registrationNo;
                _isNewMode = false;
                StudentProfile? profile = FindProfile(registrationNo);

                if (profile is not null)
                {
                    PopulateEditor(profile);
                }

                return true;
            }
        }

        return false;
    }

    private StudentProfile? FindProfile(string registrationNo)
    {
        for (int i = 0; i < _profiles.Length; i++)
        {
            if (_profiles[i].RegistrationNo == registrationNo)
            {
                return _profiles[i];
            }
        }

        return null;
    }

    private StudentProfile? FindSelectedProfile()
    {
        if (_selectedRegistrationNo is null)
        {
            return null;
        }

        return FindProfile(_selectedRegistrationNo);
    }

    private void PopulateEditor(StudentProfile profile)
    {
        _usernameInput.InputText = profile.Username;
        _registrationInput.InputText = profile.RegistrationNo;
        _registrationInput.InnerTextBox.ReadOnly = true;
        _fullNameInput.InputText = profile.FullName;
        SelectDepartment(profile.DepartmentId);
        _semesterInput.InputText = profile.Semester.ToString(CultureInfo.InvariantCulture);
        _emailInput.InputText = profile.Email;
        _phoneInput.InputText = profile.Phone;
        _passwordInput.InputText = string.Empty;
        _passwordInput.PlaceholderText = "Leave blank to keep current";
        _passwordLabel.Text = "New password (optional)";
        _editorTitleLabel.Text = "Student details";
        _isNewMode = false;
        _selectedRegistrationNo = profile.RegistrationNo;
        _statusLabel.Text = "Status: " + (profile.IsActive ? "Active" : "Inactive")
            + "  •  User ID " + profile.UserId;
        _statusLabel.ForeColor = profile.IsActive ? Theme.Success : Theme.Danger;
        _saveButton.Text = "Save changes";
        _toggleActiveButton.Text = profile.IsActive ? "Deactivate" : "Activate";
        _toggleActiveButton.Enabled = _canManage;
        _deleteButton.Enabled = _canManage;
        SetEditorEnabled(_canManage);

        if (_canManage)
        {
            _newButton.Visible = true;
        }
    }

    private void SelectDepartment(string departmentId)
    {
        for (int i = 0; i < _departments.Length; i++)
        {
            if (_departments[i].DepartmentId == departmentId)
            {
                _departmentCombo.SelectedIndex = i;
                return;
            }
        }

        if (_departmentCombo.Items.Count > 0)
        {
            _departmentCombo.SelectedIndex = 0;
        }
    }

    private void ClearEditorForNewStudent()
    {
        _selectedRegistrationNo = null;
        _isNewMode = true;
        _usernameInput.InputText = string.Empty;
        _registrationInput.InputText = string.Empty;
        _registrationInput.InnerTextBox.ReadOnly = !_canManage;
        _registrationInput.PlaceholderText = "Auto-generated when blank";
        _fullNameInput.InputText = string.Empty;
        _semesterInput.InputText = "1";
        _emailInput.InputText = string.Empty;
        _phoneInput.InputText = string.Empty;
        _passwordInput.InputText = string.Empty;
        _passwordInput.PlaceholderText = "At least 8 characters";
        _passwordLabel.Text = "Password";
        _editorTitleLabel.Text = "New student";
        _statusLabel.Text = "New student  •  not saved yet";
        _statusLabel.ForeColor = Theme.TextSecondary;
        _saveButton.Text = "Add student";
        _toggleActiveButton.Text = "Deactivate";
        _toggleActiveButton.Enabled = false;
        _deleteButton.Enabled = false;
        SetEditorEnabled(_canManage);

        if (_departmentCombo.Items.Count > 0)
        {
            _departmentCombo.SelectedIndex = 0;
        }
    }

    private void SetEditorEnabled(bool enabled)
    {
        _usernameInput.Enabled = enabled;
        _registrationInput.Enabled = enabled;
        _fullNameInput.Enabled = enabled;
        _departmentCombo.Enabled = enabled;
        _semesterInput.Enabled = enabled;
        _emailInput.Enabled = enabled;
        _phoneInput.Enabled = enabled;
        _passwordInput.Enabled = enabled;
    }

    private void SearchBox_InputChanged(object? sender, EventArgs e)
    {
        if (!_ready || _suppressEvents)
        {
            return;
        }

        ReloadStudents(selectFirstWhenIdle: true);
    }

    private void SortCombo_SelectedIndexChanged(object? sender, EventArgs e)
    {
        if (!_ready || _suppressEvents)
        {
            return;
        }

        ReloadStudents(selectFirstWhenIdle: true);
    }

    private void DirectionButton_Click(object? sender, EventArgs e)
    {
        _descending = !_descending;
        _directionButton.Text = _descending ? "Descending" : "Ascending";
        ReloadStudents(selectFirstWhenIdle: true);
    }

    private void NewButton_Click(object? sender, EventArgs e)
    {
        if (!_canManage)
        {
            return;
        }

        _suppressEvents = true;
        _grid.ClearSelection();
        _suppressEvents = false;
        ClearEditorForNewStudent();
        HideBanner();
        _usernameInput.InnerTextBox.Focus();
    }

    private void ClearButton_Click(object? sender, EventArgs e)
    {
        if (!_canManage)
        {
            return;
        }

        _suppressEvents = true;
        _grid.ClearSelection();
        _suppressEvents = false;
        ClearEditorForNewStudent();
        HideBanner();
        _usernameInput.InnerTextBox.Focus();
    }

    private void Grid_SelectionChanged(object? sender, EventArgs e)
    {
        if (!_ready || _suppressEvents)
        {
            return;
        }

        if (_grid.SelectedRows.Count == 0)
        {
            return;
        }

        DataGridViewRow row = _grid.SelectedRows[0];

        if (row.Tag is not string registrationNo)
        {
            return;
        }

        StudentProfile? profile = FindProfile(registrationNo);

        if (profile is null)
        {
            return;
        }

        PopulateEditor(profile);
        HideBanner();
    }

    private void SaveButton_Click(object? sender, EventArgs e)
    {
        if (!_canManage)
        {
            return;
        }

        HideBanner();

        try
        {
            int semester = ParseSemester();
            string departmentId = GetSelectedDepartmentId();

            if (_isNewMode)
            {
                StudentCreateRequest request = new StudentCreateRequest();
                request.Username = _usernameInput.InputText;
                request.Password = _passwordInput.InputText;
                request.RegistrationNo = _registrationInput.InputText;
                request.FullName = _fullNameInput.InputText;
                request.DepartmentId = departmentId;
                request.Semester = semester;
                request.Email = _emailInput.InputText;
                request.Phone = _phoneInput.InputText;

                StudentProfile created = _studentService.CreateStudent(_session, request);
                _selectedRegistrationNo = created.RegistrationNo;
                _isNewMode = false;
                _suppressEvents = true;
                ReloadStudents(selectFirstWhenIdle: true);
                _suppressEvents = false;
                ShowBanner(BannerKind.Success, "Student added: " + created.FullName
                    + " (" + created.RegistrationNo + ")");
                RaiseDataChanged();
                return;
            }

            if (_selectedRegistrationNo is null)
            {
                ShowBanner(BannerKind.Error, "Select a student first or click New student.");
                return;
            }

            StudentUpdateRequest updateRequest = new StudentUpdateRequest();
            updateRequest.Username = _usernameInput.InputText;
            updateRequest.FullName = _fullNameInput.InputText;
            updateRequest.DepartmentId = departmentId;
            updateRequest.Semester = semester;
            updateRequest.Email = _emailInput.InputText;
            updateRequest.Phone = _phoneInput.InputText;
            updateRequest.NewPassword = _passwordInput.InputText;

            StudentProfile updated = _studentService.UpdateStudent(
                _session,
                _selectedRegistrationNo,
                updateRequest);
            _selectedRegistrationNo = updated.RegistrationNo;
            _suppressEvents = true;
            ReloadStudents(selectFirstWhenIdle: true);
            _suppressEvents = false;
            ShowBanner(BannerKind.Success, "Saved changes for " + updated.FullName + ".");
            RaiseDataChanged();
        }
        catch (Exception exception) when (IsExpectedServiceException(exception))
        {
            ShowBanner(BannerKind.Error, exception.Message);
            FocusField(GetExceptionFieldName(exception));
        }
    }

    private void ToggleActiveButton_Click(object? sender, EventArgs e)
    {
        if (!_canManage || _selectedRegistrationNo is null)
        {
            return;
        }

        StudentProfile? selected = FindSelectedProfile();

        if (selected is null)
        {
            ShowBanner(BannerKind.Error, "Select a student first.");
            return;
        }

        HideBanner();

        try
        {
            StudentProfile updated = _studentService.SetStudentActive(
                _session,
                selected.RegistrationNo,
                !selected.IsActive);
            _selectedRegistrationNo = updated.RegistrationNo;
            _suppressEvents = true;
            ReloadStudents(selectFirstWhenIdle: true);
            _suppressEvents = false;
            string word = updated.IsActive ? "Activated" : "Deactivated";
            ShowBanner(BannerKind.Success, updated.FullName + " is now " + word.ToLowerInvariant() + ".");
            RaiseDataChanged();
        }
        catch (Exception exception) when (IsExpectedServiceException(exception))
        {
            ShowBanner(BannerKind.Error, exception.Message);
        }
    }

    private void DeleteButton_Click(object? sender, EventArgs e)
    {
        if (!_canManage || _selectedRegistrationNo is null)
        {
            return;
        }

        StudentProfile? selected = FindSelectedProfile();

        if (selected is null)
        {
            ShowBanner(BannerKind.Error, "Select a student first.");
            return;
        }

        DialogResult confirmation = MessageBox.Show(
            this,
            "Delete student " + selected.FullName + " (" + selected.RegistrationNo
                + ")?\nThis is only allowed when no records reference the account.",
            "Delete student",
            MessageBoxButtons.YesNo,
            MessageBoxIcon.Warning,
            MessageBoxDefaultButton.Button2);

        if (confirmation != DialogResult.Yes)
        {
            return;
        }

        HideBanner();

        try
        {
            _studentService.DeleteStudent(_session, selected.RegistrationNo);
            _selectedRegistrationNo = null;
            _isNewMode = true;
            _suppressEvents = true;
            ReloadStudents(selectFirstWhenIdle: false);
            _suppressEvents = false;
            ClearEditorForNewStudent();
            ShowBanner(BannerKind.Success, "Deleted student " + selected.FullName + ".");
            RaiseDataChanged();
        }
        catch (Exception exception) when (IsExpectedServiceException(exception))
        {
            ShowBanner(BannerKind.Error, exception.Message);
        }
    }

    private int ParseSemester()
    {
        string text = _semesterInput.InputText.Trim();

        if (!int.TryParse(
                text,
                NumberStyles.Integer,
                CultureInfo.InvariantCulture,
                out int semester))
        {
            throw new ValidationException(
                "Semester",
                "Semester must be a whole number between 1 and 12.");
        }

        return semester;
    }

    private string GetSelectedDepartmentId()
    {
        int index = _departmentCombo.SelectedIndex;

        if (index < 0 || index >= _departments.Length)
        {
            return string.Empty;
        }

        return _departments[index].DepartmentId;
    }

    private void FocusField(string? fieldName)
    {
        switch (fieldName)
        {
            case "Username":
                FocusInput(_usernameInput);
                break;
            case "RegistrationNo":
                FocusInput(_registrationInput);
                break;
            case "FullName":
                FocusInput(_fullNameInput);
                break;
            case "DepartmentId":
                _departmentCombo.Focus();
                break;
            case "Semester":
                FocusInput(_semesterInput);
                break;
            case "Email":
                FocusInput(_emailInput);
                break;
            case "Phone":
                FocusInput(_phoneInput);
                break;
            case "Password":
            case "NewPassword":
                FocusInput(_passwordInput);
                break;
        }
    }

    private static void FocusInput(RoundedTextBox input)
    {
        input.InnerTextBox.Focus();
        input.InnerTextBox.SelectAll();
    }

    private static string? GetExceptionFieldName(Exception exception)
    {
        if (exception is ValidationException validationException)
        {
            return validationException.FieldName;
        }

        if (exception is DuplicateException duplicateException)
        {
            return duplicateException.FieldName;
        }

        return null;
    }

    private static bool IsExpectedServiceException(Exception exception)
    {
        return exception is ValidationException
            || exception is DuplicateException
            || exception is NotFoundException
            || exception is ConflictException
            || exception is AuthorizationException
            || exception is StorageException;
    }

    private void ShowBanner(BannerKind kind, string message)
    {
        _banner.Kind = kind;
        _banner.Message = message;
        _banner.Invalidate();
    }

    private void HideBanner()
    {
        _banner.Message = string.Empty;
    }

    private void RaiseDataChanged()
    {
        DataChanged?.Invoke(this, EventArgs.Empty);
    }
}
