using System.Drawing;
using System.Windows.Forms;
using CampusConnect.Forms.UI;
using CampusConnect.Models;
using CampusConnect.Services;
using CampusConnect.Utilities;

namespace CampusConnect.Forms;

/// <summary>
/// Faculty management screen hosted inside <see cref="MainDashboard"/>.
/// Admin users can add, edit, deactivate, activate and safely delete faculty
/// profiles; Faculty users get a read-only directory with search and sort.
/// All rules live in <see cref="FacultyService"/> and
/// <see cref="DepartmentService"/>.
/// </summary>
public sealed class FacultyForm : Form
{
    private const int OuterPadding = 18;
    private const int CardGap = 14;
    private const int FieldRowHeight = 62;
    private const int InputHeight = 38;
    private const int EditorWidth = 390;

    private readonly FacultyService _facultyService;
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
    private readonly Label _facultyIdLabel;
    private readonly Label _fullNameLabel;
    private readonly Label _departmentLabel;
    private readonly Label _designationLabel;
    private readonly Label _emailLabel;
    private readonly Label _phoneLabel;
    private readonly Label _passwordLabel;
    private readonly RoundedTextBox _usernameInput;
    private readonly RoundedTextBox _facultyIdInput;
    private readonly RoundedTextBox _fullNameInput;
    private readonly ThemedComboBox _departmentCombo;
    private readonly RoundedTextBox _designationInput;
    private readonly RoundedTextBox _emailInput;
    private readonly RoundedTextBox _phoneInput;
    private readonly RoundedTextBox _passwordInput;
    private readonly Label _statusLabel;
    private readonly RoundedButton _saveButton;
    private readonly RoundedButton _clearButton;
    private readonly RoundedButton _toggleActiveButton;
    private readonly RoundedButton _deleteButton;

    private FacultyProfile[] _profiles = Array.Empty<FacultyProfile>();
    private DepartmentProfile[] _departments = Array.Empty<DepartmentProfile>();
    private string? _selectedFacultyId;
    private bool _isNewMode;
    private bool _descending;
    private bool _suppressEvents;
    private bool _ready;

    public FacultyForm(
        FacultyService facultyService,
        DepartmentService departmentService,
        LoginSession session)
    {
        if (facultyService is null)
        {
            throw new ArgumentNullException(nameof(facultyService));
        }

        if (departmentService is null)
        {
            throw new ArgumentNullException(nameof(departmentService));
        }

        if (session is null)
        {
            throw new ArgumentNullException(nameof(session));
        }

        _facultyService = facultyService;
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
        _listTitleLabel = CreateLabel("Faculty directory", Theme.FontHeading, Theme.TextPrimary);
        _listSubtitleLabel = CreateLabel(string.Empty, Theme.FontSmall, Theme.TextSecondary);
        _searchBox = new RoundedTextBox();
        _sortCombo = new ThemedComboBox();
        _directionButton = new RoundedButton();
        _newButton = new RoundedButton();
        _grid = DataGridStyle.CreateGrid();

        _editorTitleLabel = CreateLabel("Faculty details", Theme.FontHeading, Theme.TextPrimary);
        _editorHintLabel = CreateLabel(string.Empty, Theme.FontSmall, Theme.TextSecondary);
        _banner = new MessageBanner();
        _usernameLabel = CreateFieldLabel("Username");
        _facultyIdLabel = CreateFieldLabel("Faculty ID");
        _fullNameLabel = CreateFieldLabel("Full name");
        _departmentLabel = CreateFieldLabel("Department");
        _designationLabel = CreateFieldLabel("Designation");
        _emailLabel = CreateFieldLabel("Email");
        _phoneLabel = CreateFieldLabel("Phone (optional)");
        _passwordLabel = CreateFieldLabel("Password");
        _usernameInput = new RoundedTextBox();
        _facultyIdInput = new RoundedTextBox();
        _fullNameInput = new RoundedTextBox();
        _departmentCombo = new ThemedComboBox();
        _designationInput = new RoundedTextBox();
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
        ReloadFaculty(selectFirstWhenIdle: true);
        AttachEvents();
        _ready = true;
    }

    /// <summary>Raised after a faculty add/edit/delete/status change is saved.</summary>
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

        _sortCombo.Items.Add("Faculty ID");
        _sortCombo.Items.Add("Full name");
        _sortCombo.Items.Add("Designation");
        _sortCombo.Items.Add("Department");
        _sortCombo.Items.Add("Email");
        _sortCombo.SelectedIndex = 1;

        _directionButton.ButtonStyle = ButtonStyle.Secondary;
        _directionButton.Font = Theme.FontSmallBold;
        _directionButton.Text = "Ascending";

        _newButton.ButtonStyle = ButtonStyle.Primary;
        _newButton.Font = Theme.FontSmallBold;
        _newButton.Text = "New faculty";

        _searchBox.PlaceholderText = "Search name, faculty ID, email...";
        _searchBox.MaxLength = 100;

        DataGridStyle.AddTextColumn(_grid, "FacultyId", "Faculty ID", 95F, 85);
        DataGridStyle.AddTextColumn(_grid, "FullName", "Full name", 155F, 115);
        DataGridStyle.AddTextColumn(_grid, "Designation", "Designation", 135F, 100);
        DataGridStyle.AddTextColumn(_grid, "DepartmentName", "Department", 130F, 100);
        DataGridStyle.AddTextColumn(_grid, "Email", "Email", 175F, 130);
        DataGridStyle.AddTextColumn(_grid, "Status", "Status", 78F, 65);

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
        _saveButton.Text = "Add faculty";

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
        _editorCard.Controls.Add(_facultyIdLabel);
        _editorCard.Controls.Add(_fullNameLabel);
        _editorCard.Controls.Add(_departmentLabel);
        _editorCard.Controls.Add(_designationLabel);
        _editorCard.Controls.Add(_emailLabel);
        _editorCard.Controls.Add(_phoneLabel);
        _editorCard.Controls.Add(_passwordLabel);
        _editorCard.Controls.Add(_usernameInput);
        _editorCard.Controls.Add(_facultyIdInput);
        _editorCard.Controls.Add(_fullNameInput);
        _editorCard.Controls.Add(_departmentCombo);
        _editorCard.Controls.Add(_designationInput);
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
        _usernameInput.PlaceholderText = "e.g. faculty2";
        _facultyIdInput.PlaceholderText = "Auto-generated when blank";
        _fullNameInput.PlaceholderText = "Faculty full name";
        _designationInput.PlaceholderText = "e.g. Assistant Professor";
        _emailInput.PlaceholderText = "name@example.edu";
        _phoneInput.PlaceholderText = "Optional";
        _passwordInput.PlaceholderText = "At least 8 characters";

        _facultyIdInput.MaxLength = 40;
        _usernameInput.MaxLength = 30;
        _fullNameInput.MaxLength = 150;
        _designationInput.MaxLength = 100;
        _emailInput.MaxLength = 254;
        _phoneInput.MaxLength = 20;
        _passwordInput.MaxLength = 128;

        _editorHintLabel.Text = _canManage
            ? "Fields marked by validation messages use the current data rules."
            : "Read-only access: faculty can browse and search the directory.";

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

        _usernameLabel.Location = new Point(leftX, rowY);
        _usernameInput.SetBounds(leftX, rowY + 18, columnWidth, InputHeight);
        _facultyIdLabel.Location = new Point(rightX, rowY);
        _facultyIdInput.SetBounds(rightX, rowY + 18, columnWidth, InputHeight);
        rowY += FieldRowHeight;

        _fullNameLabel.Location = new Point(leftX, rowY);
        _fullNameInput.SetBounds(leftX, rowY + 18, innerWidth, InputHeight);
        rowY += FieldRowHeight;

        _departmentLabel.Location = new Point(leftX, rowY);
        _departmentCombo.SetBounds(leftX, rowY + 21, columnWidth, 32);
        _designationLabel.Location = new Point(rightX, rowY);
        _designationInput.SetBounds(rightX, rowY + 18, columnWidth, InputHeight);
        rowY += FieldRowHeight;

        _emailLabel.Location = new Point(leftX, rowY);
        _emailInput.SetBounds(leftX, rowY + 18, innerWidth, InputHeight);
        rowY += FieldRowHeight;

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

    private void ReloadFaculty(bool selectFirstWhenIdle)
    {
        string? searchText = _searchBox.InputText;
        FacultySortField sortBy = (FacultySortField)Math.Max(0, _sortCombo.SelectedIndex);

        try
        {
            _profiles = _facultyService.GetFaculty(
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
            FacultyProfile profile = _profiles[i];

            if (profile.IsActive)
            {
                activeCount++;
            }

            string status = profile.IsActive ? "Active" : "Inactive";
            int rowIndex = _grid.Rows.Add(
                profile.FacultyId,
                profile.FullName,
                profile.Designation,
                profile.DepartmentName,
                profile.Email,
                status);
            DataGridViewRow row = _grid.Rows[rowIndex];
            row.Tag = profile.FacultyId;

            if (!profile.IsActive)
            {
                row.DefaultCellStyle.ForeColor = Theme.TextMuted;
                row.DefaultCellStyle.SelectionForeColor = Theme.TextSecondary;
            }
        }

        _listSubtitleLabel.Text = _profiles.Length + " faculty member(s) shown  •  "
            + activeCount + " active  •  "
            + (_canManage ? "Admin editing" : "Read-only faculty view");

        string? targetFacultyId = _selectedFacultyId;

        if (targetFacultyId is null && selectFirstWhenIdle && !_isNewMode
            && _profiles.Length > 0)
        {
            targetFacultyId = _profiles[0].FacultyId;
        }

        if (_isNewMode)
        {
            _grid.ClearSelection();
            _suppressEvents = false;
            return;
        }

        if (!SelectRowByFacultyId(targetFacultyId) && _profiles.Length > 0)
        {
            SelectRowByFacultyId(_profiles[0].FacultyId);
        }
        else if (_profiles.Length == 0)
        {
            ClearEditorForNewFaculty();
        }

        _suppressEvents = false;
    }

    private bool SelectRowByFacultyId(string? facultyId)
    {
        _grid.ClearSelection();

        if (facultyId is null)
        {
            return false;
        }

        for (int i = 0; i < _grid.Rows.Count; i++)
        {
            DataGridViewRow row = _grid.Rows[i];

            if (row.Tag is string rowFacultyId && rowFacultyId == facultyId)
            {
                _grid.CurrentCell = row.Cells[0];
                row.Selected = true;
                _selectedFacultyId = facultyId;
                _isNewMode = false;
                FacultyProfile? profile = FindProfile(facultyId);

                if (profile is not null)
                {
                    PopulateEditor(profile);
                }

                return true;
            }
        }

        return false;
    }

    private FacultyProfile? FindProfile(string facultyId)
    {
        for (int i = 0; i < _profiles.Length; i++)
        {
            if (_profiles[i].FacultyId == facultyId)
            {
                return _profiles[i];
            }
        }

        return null;
    }

    private FacultyProfile? FindSelectedProfile()
    {
        if (_selectedFacultyId is null)
        {
            return null;
        }

        return FindProfile(_selectedFacultyId);
    }

    private void PopulateEditor(FacultyProfile profile)
    {
        _usernameInput.InputText = profile.Username;
        _facultyIdInput.InputText = profile.FacultyId;
        _facultyIdInput.InnerTextBox.ReadOnly = true;
        _fullNameInput.InputText = profile.FullName;
        SelectDepartment(profile.DepartmentId);
        _designationInput.InputText = profile.Designation;
        _emailInput.InputText = profile.Email;
        _phoneInput.InputText = profile.Phone;
        _passwordInput.InputText = string.Empty;
        _passwordInput.PlaceholderText = "Leave blank to keep current";
        _passwordLabel.Text = "New password (optional)";
        _editorTitleLabel.Text = "Faculty details";
        _isNewMode = false;
        _selectedFacultyId = profile.FacultyId;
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

    private void ClearEditorForNewFaculty()
    {
        _selectedFacultyId = null;
        _isNewMode = true;
        _usernameInput.InputText = string.Empty;
        _facultyIdInput.InputText = string.Empty;
        _facultyIdInput.InnerTextBox.ReadOnly = !_canManage;
        _facultyIdInput.PlaceholderText = "Auto-generated when blank";
        _fullNameInput.InputText = string.Empty;
        _designationInput.InputText = string.Empty;
        _emailInput.InputText = string.Empty;
        _phoneInput.InputText = string.Empty;
        _passwordInput.InputText = string.Empty;
        _passwordInput.PlaceholderText = "At least 8 characters";
        _passwordLabel.Text = "Password";
        _editorTitleLabel.Text = "New faculty member";
        _statusLabel.Text = "New faculty  •  not saved yet";
        _statusLabel.ForeColor = Theme.TextSecondary;
        _saveButton.Text = "Add faculty";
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
        _facultyIdInput.Enabled = enabled;
        _fullNameInput.Enabled = enabled;
        _departmentCombo.Enabled = enabled;
        _designationInput.Enabled = enabled;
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

        ReloadFaculty(selectFirstWhenIdle: true);
    }

    private void SortCombo_SelectedIndexChanged(object? sender, EventArgs e)
    {
        if (!_ready || _suppressEvents)
        {
            return;
        }

        ReloadFaculty(selectFirstWhenIdle: true);
    }

    private void DirectionButton_Click(object? sender, EventArgs e)
    {
        _descending = !_descending;
        _directionButton.Text = _descending ? "Descending" : "Ascending";
        ReloadFaculty(selectFirstWhenIdle: true);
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
        ClearEditorForNewFaculty();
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
        ClearEditorForNewFaculty();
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

        if (row.Tag is not string facultyId)
        {
            return;
        }

        FacultyProfile? profile = FindProfile(facultyId);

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
            string departmentId = GetSelectedDepartmentId();

            if (_isNewMode)
            {
                FacultyCreateRequest request = new FacultyCreateRequest();
                request.Username = _usernameInput.InputText;
                request.Password = _passwordInput.InputText;
                request.FacultyId = _facultyIdInput.InputText;
                request.FullName = _fullNameInput.InputText;
                request.DepartmentId = departmentId;
                request.Designation = _designationInput.InputText;
                request.Email = _emailInput.InputText;
                request.Phone = _phoneInput.InputText;

                FacultyProfile created = _facultyService.CreateFaculty(_session, request);
                _selectedFacultyId = created.FacultyId;
                _isNewMode = false;
                _suppressEvents = true;
                ReloadFaculty(selectFirstWhenIdle: true);
                _suppressEvents = false;
                ShowBanner(BannerKind.Success, "Faculty added: " + created.FullName
                    + " (" + created.FacultyId + ")");
                RaiseDataChanged();
                return;
            }

            if (_selectedFacultyId is null)
            {
                ShowBanner(BannerKind.Error, "Select a faculty member first or click New faculty.");
                return;
            }

            FacultyUpdateRequest updateRequest = new FacultyUpdateRequest();
            updateRequest.Username = _usernameInput.InputText;
            updateRequest.FullName = _fullNameInput.InputText;
            updateRequest.DepartmentId = departmentId;
            updateRequest.Designation = _designationInput.InputText;
            updateRequest.Email = _emailInput.InputText;
            updateRequest.Phone = _phoneInput.InputText;
            updateRequest.NewPassword = _passwordInput.InputText;

            FacultyProfile updated = _facultyService.UpdateFaculty(
                _session,
                _selectedFacultyId,
                updateRequest);
            _selectedFacultyId = updated.FacultyId;
            _suppressEvents = true;
            ReloadFaculty(selectFirstWhenIdle: true);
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
        if (!_canManage || _selectedFacultyId is null)
        {
            return;
        }

        FacultyProfile? selected = FindSelectedProfile();

        if (selected is null)
        {
            ShowBanner(BannerKind.Error, "Select a faculty member first.");
            return;
        }

        HideBanner();

        try
        {
            FacultyProfile updated = _facultyService.SetFacultyActive(
                _session,
                selected.FacultyId,
                !selected.IsActive);
            _selectedFacultyId = updated.FacultyId;
            _suppressEvents = true;
            ReloadFaculty(selectFirstWhenIdle: true);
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
        if (!_canManage || _selectedFacultyId is null)
        {
            return;
        }

        FacultyProfile? selected = FindSelectedProfile();

        if (selected is null)
        {
            ShowBanner(BannerKind.Error, "Select a faculty member first.");
            return;
        }

        DialogResult confirmation = MessageBox.Show(
            this,
            "Delete faculty " + selected.FullName + " (" + selected.FacultyId
                + ")?\nThis is only allowed when no records reference the account.",
            "Delete faculty",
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
            _facultyService.DeleteFaculty(_session, selected.FacultyId);
            _selectedFacultyId = null;
            _isNewMode = true;
            _suppressEvents = true;
            ReloadFaculty(selectFirstWhenIdle: false);
            _suppressEvents = false;
            ClearEditorForNewFaculty();
            ShowBanner(BannerKind.Success, "Deleted faculty " + selected.FullName + ".");
            RaiseDataChanged();
        }
        catch (Exception exception) when (IsExpectedServiceException(exception))
        {
            ShowBanner(BannerKind.Error, exception.Message);
        }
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
            case "FacultyId":
                FocusInput(_facultyIdInput);
                break;
            case "FullName":
                FocusInput(_fullNameInput);
                break;
            case "DepartmentId":
                _departmentCombo.Focus();
                break;
            case "Designation":
                FocusInput(_designationInput);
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
