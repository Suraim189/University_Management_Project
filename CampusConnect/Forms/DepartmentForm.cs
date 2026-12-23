using System.Drawing;
using System.Globalization;
using System.Windows.Forms;
using CampusConnect.Forms.UI;
using CampusConnect.Models;
using CampusConnect.Services;
using CampusConnect.Utilities;

namespace CampusConnect.Forms;

/// <summary>
/// Department management screen hosted inside <see cref="MainDashboard"/>.
/// Admin users create, edit and safely delete departments and can inspect
/// student/faculty membership; Faculty users get a read-only directory and
/// membership view. All rules live in <see cref="DepartmentService"/>.
/// </summary>
public sealed class DepartmentForm : Form
{
    private const int OuterPadding = 18;
    private const int CardGap = 12;
    private const int InputHeight = 38;
    private const int EditorCardHeight = 316;

    private readonly DepartmentService _departmentService;
    private readonly LoginSession _session;
    private readonly bool _canManage;

    private readonly CardPanel _listCard;
    private readonly Label _listTitleLabel;
    private readonly Label _listSubtitleLabel;
    private readonly RoundedTextBox _searchBox;
    private readonly ThemedComboBox _sortCombo;
    private readonly RoundedButton _directionButton;
    private readonly RoundedButton _newButton;
    private readonly DataGridView _grid;

    private readonly CardPanel _editorCard;
    private readonly Label _editorTitleLabel;
    private readonly Label _editorHintLabel;
    private readonly MessageBanner _banner;
    private readonly Label _departmentIdLabel;
    private readonly Label _departmentNameLabel;
    private readonly Label _descriptionLabel;
    private readonly RoundedTextBox _departmentIdInput;
    private readonly RoundedTextBox _departmentNameInput;
    private readonly RoundedTextBox _descriptionInput;
    private readonly RoundedButton _saveButton;
    private readonly RoundedButton _clearButton;
    private readonly RoundedButton _deleteButton;

    private readonly CardPanel _membersCard;
    private readonly Label _membersTitleLabel;
    private readonly Label _membersSubtitleLabel;
    private readonly ThemedComboBox _memberTypeCombo;
    private readonly DataGridView _membersGrid;
    private readonly Label _membersEmptyLabel;

    private DepartmentProfile[] _departments = Array.Empty<DepartmentProfile>();
    private DepartmentMembers? _selectedMembers;
    private string? _selectedDepartmentId;
    private bool _isNewMode;
    private bool _descending;
    private bool _suppressEvents;
    private bool _ready;

    public DepartmentForm(DepartmentService departmentService, LoginSession session)
    {
        if (departmentService is null)
        {
            throw new ArgumentNullException(nameof(departmentService));
        }

        if (session is null)
        {
            throw new ArgumentNullException(nameof(session));
        }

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
        _listTitleLabel = CreateLabel("Departments", Theme.FontHeading, Theme.TextPrimary);
        _listSubtitleLabel = CreateLabel(string.Empty, Theme.FontSmall, Theme.TextSecondary);
        _searchBox = new RoundedTextBox();
        _sortCombo = new ThemedComboBox();
        _directionButton = new RoundedButton();
        _newButton = new RoundedButton();
        _grid = DataGridStyle.CreateGrid();

        _editorCard = new CardPanel();
        _editorTitleLabel = CreateLabel("Department details", Theme.FontHeading, Theme.TextPrimary);
        _editorHintLabel = CreateLabel(string.Empty, Theme.FontSmall, Theme.TextSecondary);
        _banner = new MessageBanner();
        _departmentIdLabel = CreateFieldLabel("Department ID");
        _departmentNameLabel = CreateFieldLabel("Department name");
        _descriptionLabel = CreateFieldLabel("Description (optional)");
        _departmentIdInput = new RoundedTextBox();
        _departmentNameInput = new RoundedTextBox();
        _descriptionInput = new RoundedTextBox();
        _saveButton = new RoundedButton();
        _clearButton = new RoundedButton();
        _deleteButton = new RoundedButton();

        _membersCard = new CardPanel();
        _membersTitleLabel = CreateLabel("Department members", Theme.FontHeading, Theme.TextPrimary);
        _membersSubtitleLabel = CreateLabel(string.Empty, Theme.FontSmall, Theme.TextSecondary);
        _memberTypeCombo = new ThemedComboBox();
        _membersGrid = DataGridStyle.CreateGrid();
        _membersEmptyLabel = CreateLabel(
            "Select a department to view its members.",
            Theme.FontSmall,
            Theme.TextSecondary);

        BuildListCard();
        BuildEditorCard();
        BuildMembersCard();
        Controls.Add(_listCard);
        Controls.Add(_editorCard);
        Controls.Add(_membersCard);

        ConfigureFields();
        LayoutContent();
        ReloadDepartments(selectFirstWhenIdle: true);
        AttachEvents();
        _ready = true;
    }

    /// <summary>Raised after a department add/edit/delete is saved.</summary>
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

        _sortCombo.Items.Add("Department ID");
        _sortCombo.Items.Add("Department name");
        _sortCombo.Items.Add("Student count");
        _sortCombo.Items.Add("Faculty count");
        _sortCombo.SelectedIndex = 1;

        _directionButton.ButtonStyle = ButtonStyle.Secondary;
        _directionButton.Font = Theme.FontSmallBold;
        _directionButton.Text = "Ascending";

        _newButton.ButtonStyle = ButtonStyle.Primary;
        _newButton.Font = Theme.FontSmallBold;
        _newButton.Text = "New department";

        _searchBox.PlaceholderText = "Search name, ID or description...";
        _searchBox.MaxLength = 100;

        DataGridStyle.AddTextColumn(_grid, "DepartmentId", "Dept. ID", 110F, 90);
        DataGridStyle.AddTextColumn(_grid, "DepartmentName", "Department", 200F, 130);
        DataGridStyle.AddTextColumn(_grid, "StudentCount", "Students", 80F, 70);
        DataGridStyle.AddTextColumn(_grid, "FacultyCount", "Faculty", 80F, 70);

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

        _banner.Height = 44;

        _saveButton.ButtonStyle = ButtonStyle.Primary;
        _saveButton.Font = Theme.FontSmallBold;
        _saveButton.Text = "Add department";

        _clearButton.ButtonStyle = ButtonStyle.Secondary;
        _clearButton.Font = Theme.FontSmallBold;
        _clearButton.Text = "Clear";

        _deleteButton.ButtonStyle = ButtonStyle.Danger;
        _deleteButton.Font = Theme.FontSmallBold;
        _deleteButton.Text = "Delete";

        _editorCard.Controls.Add(_editorTitleLabel);
        _editorCard.Controls.Add(_editorHintLabel);
        _editorCard.Controls.Add(_banner);
        _editorCard.Controls.Add(_departmentIdLabel);
        _editorCard.Controls.Add(_departmentNameLabel);
        _editorCard.Controls.Add(_descriptionLabel);
        _editorCard.Controls.Add(_departmentIdInput);
        _editorCard.Controls.Add(_departmentNameInput);
        _editorCard.Controls.Add(_descriptionInput);
        _editorCard.Controls.Add(_saveButton);
        _editorCard.Controls.Add(_clearButton);
        _editorCard.Controls.Add(_deleteButton);
    }

    private void BuildMembersCard()
    {
        _membersCard.SurfaceColor = Theme.Surface;
        _membersCard.CornerRadius = 14;

        _memberTypeCombo.Items.Add("Students");
        _memberTypeCombo.Items.Add("Faculty");
        _memberTypeCombo.SelectedIndex = 0;

        DataGridStyle.AddTextColumn(_membersGrid, "MemberId", "ID", 85F, 75);
        DataGridStyle.AddTextColumn(_membersGrid, "FullName", "Full name", 155F, 110);
        DataGridStyle.AddTextColumn(_membersGrid, "Username", "Username", 95F, 75);
        DataGridStyle.AddTextColumn(_membersGrid, "Detail", "Detail", 115F, 85);
        DataGridStyle.AddTextColumn(_membersGrid, "Email", "Email", 155F, 110);
        DataGridStyle.AddTextColumn(_membersGrid, "Status", "Status", 70F, 60);

        _membersCard.Controls.Add(_membersTitleLabel);
        _membersCard.Controls.Add(_membersSubtitleLabel);
        _membersCard.Controls.Add(_memberTypeCombo);
        _membersCard.Controls.Add(_membersGrid);
        _membersCard.Controls.Add(_membersEmptyLabel);
    }

    private void ConfigureFields()
    {
        _departmentIdInput.PlaceholderText = "Auto-generated when blank";
        _departmentNameInput.PlaceholderText = "e.g. Computer Science";
        _descriptionInput.PlaceholderText = "Optional short description";

        _departmentIdInput.MaxLength = 40;
        _departmentNameInput.MaxLength = 150;
        _descriptionInput.MaxLength = 500;

        _editorHintLabel.Text = _canManage
            ? "Departments with members cannot be deleted; move them first."
            : "Read-only access: department details and membership are view-only.";

        if (!_canManage)
        {
            _newButton.Visible = false;
            _saveButton.Visible = false;
            _clearButton.Visible = false;
            _deleteButton.Visible = false;
            _departmentIdInput.Enabled = false;
            _departmentNameInput.Enabled = false;
            _descriptionInput.Enabled = false;
        }
    }

    private void LayoutContent()
    {
        // The constructor sets Size before the child controls exist; OnResize
        // fires immediately then, so wait until the cards are created.
        if (_listCard is null || _editorCard is null || _membersCard is null)
        {
            return;
        }

        int width = Math.Max(600, ClientSize.Width);
        int height = Math.Max(420, ClientSize.Height);
        int rightWidth = Math.Min(430, Math.Max(320, width / 2));
        int leftWidth = Math.Max(280, width - (OuterPadding * 2) - CardGap - rightWidth);
        int rightX = OuterPadding + leftWidth + CardGap;
        int contentHeight = height - (OuterPadding * 2);

        _listCard.SetBounds(OuterPadding, OuterPadding, leftWidth, contentHeight);

        int editorHeight = Math.Min(EditorCardHeight, Math.Max(220, contentHeight / 2));
        _editorCard.SetBounds(rightX, OuterPadding, rightWidth, editorHeight);

        int membersTop = OuterPadding + editorHeight + CardGap;
        int membersHeight = Math.Max(140, height - OuterPadding - membersTop);
        _membersCard.SetBounds(rightX, membersTop, rightWidth, membersHeight);

        LayoutListCard();
        LayoutEditorCard();
        LayoutMembersCard();
    }

    private void LayoutListCard()
    {
        int innerWidth = Math.Max(200, _listCard.Width - 40);
        int titleWidth = Math.Max(120, innerWidth - (_canManage ? 140 : 0));
        _listTitleLabel.SetBounds(20, 16, titleWidth, 24);
        _listSubtitleLabel.SetBounds(20, 42, innerWidth, 20);

        if (_canManage)
        {
            _newButton.SetBounds(innerWidth - 124, 18, 124, 34);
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
        _departmentIdLabel.Location = new Point(leftX, rowY);
        _departmentIdInput.SetBounds(leftX, rowY + 18, columnWidth, InputHeight);
        _departmentNameLabel.Location = new Point(rightX, rowY);
        _departmentNameInput.SetBounds(rightX, rowY + 18, columnWidth, InputHeight);
        rowY += 62;

        _descriptionLabel.Location = new Point(leftX, rowY);
        _descriptionInput.SetBounds(leftX, rowY + 18, innerWidth, InputHeight);
        rowY += 62;

        int buttonY = rowY + 8;
        int buttonWidth = Math.Max(80, (innerWidth - gap * 2) / 3);
        _saveButton.SetBounds(leftX, buttonY, buttonWidth, InputHeight);
        _clearButton.SetBounds(leftX + buttonWidth + gap, buttonY, buttonWidth, InputHeight);
        _deleteButton.SetBounds(
            leftX + (buttonWidth + gap) * 2,
            buttonY,
            buttonWidth,
            InputHeight);
    }

    private void LayoutMembersCard()
    {
        int innerWidth = Math.Max(220, _membersCard.Width - 40);
        int comboWidth = 118;
        int titleWidth = Math.Max(100, innerWidth - comboWidth - 8);
        _membersTitleLabel.SetBounds(20, 16, titleWidth, 24);
        _membersSubtitleLabel.SetBounds(20, 42, innerWidth, 20);
        _memberTypeCombo.SetBounds(20 + innerWidth - comboWidth, 14, comboWidth, 30);

        int gridTop = 70;
        int gridHeight = Math.Max(80, _membersCard.Height - gridTop - 20);
        _membersGrid.SetBounds(20, gridTop, innerWidth, gridHeight);
        _membersEmptyLabel.SetBounds(20, gridTop + 18, innerWidth, 22);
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
        _deleteButton.Click += DeleteButton_Click;
        _memberTypeCombo.SelectedIndexChanged += MemberTypeCombo_SelectedIndexChanged;
    }

    private void ReloadDepartments(bool selectFirstWhenIdle)
    {
        string? searchText = _searchBox.InputText;
        DepartmentSortField sortBy = (DepartmentSortField)Math.Max(0, _sortCombo.SelectedIndex);

        try
        {
            _departments = _departmentService.GetDepartments(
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
        int totalStudents = 0;
        int totalFaculty = 0;

        for (int i = 0; i < _departments.Length; i++)
        {
            DepartmentProfile department = _departments[i];
            totalStudents += department.StudentCount;
            totalFaculty += department.FacultyCount;

            int rowIndex = _grid.Rows.Add(
                department.DepartmentId,
                department.DepartmentName,
                department.StudentCount.ToString(CultureInfo.InvariantCulture),
                department.FacultyCount.ToString(CultureInfo.InvariantCulture));
            _grid.Rows[rowIndex].Tag = department.DepartmentId;
        }

        _listSubtitleLabel.Text = _departments.Length + " department(s) shown  •  "
            + totalStudents + " student(s)  •  " + totalFaculty + " faculty  •  "
            + (_canManage ? "Admin editing" : "Read-only faculty view");

        string? targetDepartmentId = _selectedDepartmentId;

        if (targetDepartmentId is null && selectFirstWhenIdle && !_isNewMode
            && _departments.Length > 0)
        {
            targetDepartmentId = _departments[0].DepartmentId;
        }

        if (_isNewMode)
        {
            _grid.ClearSelection();
            _suppressEvents = false;
            return;
        }

        if (!SelectRowByDepartmentId(targetDepartmentId) && _departments.Length > 0)
        {
            SelectRowByDepartmentId(_departments[0].DepartmentId);
        }
        else if (_departments.Length == 0)
        {
            _selectedDepartmentId = null;
            _selectedMembers = null;
            ClearEditorForNewDepartment();
            LoadMembers();
        }

        _suppressEvents = false;
    }

    private bool SelectRowByDepartmentId(string? departmentId)
    {
        _grid.ClearSelection();

        if (departmentId is null)
        {
            return false;
        }

        for (int i = 0; i < _grid.Rows.Count; i++)
        {
            DataGridViewRow row = _grid.Rows[i];

            if (row.Tag is string rowDepartmentId && rowDepartmentId == departmentId)
            {
                _grid.CurrentCell = row.Cells[0];
                row.Selected = true;
                _selectedDepartmentId = departmentId;
                _isNewMode = false;
                DepartmentProfile? department = FindDepartment(departmentId);

                if (department is not null)
                {
                    PopulateEditor(department);
                }

                LoadMembers();
                return true;
            }
        }

        return false;
    }

    private DepartmentProfile? FindDepartment(string departmentId)
    {
        for (int i = 0; i < _departments.Length; i++)
        {
            if (_departments[i].DepartmentId == departmentId)
            {
                return _departments[i];
            }
        }

        return null;
    }

    private DepartmentProfile? FindSelectedDepartment()
    {
        if (_selectedDepartmentId is null)
        {
            return null;
        }

        return FindDepartment(_selectedDepartmentId);
    }

    private void PopulateEditor(DepartmentProfile department)
    {
        _departmentIdInput.InputText = department.DepartmentId;
        _departmentIdInput.InnerTextBox.ReadOnly = true;
        _departmentNameInput.InputText = department.DepartmentName;
        _descriptionInput.InputText = department.Description;
        _isNewMode = false;
        _selectedDepartmentId = department.DepartmentId;
        _editorTitleLabel.Text = "Department details";
        _saveButton.Text = "Save changes";
        _deleteButton.Enabled = _canManage;
        SetEditorEnabled(_canManage);

        if (_canManage)
        {
            _newButton.Visible = true;
        }
    }

    private void ClearEditorForNewDepartment()
    {
        _selectedDepartmentId = null;
        _isNewMode = true;
        _departmentIdInput.InputText = string.Empty;
        _departmentIdInput.InnerTextBox.ReadOnly = !_canManage;
        _departmentIdInput.PlaceholderText = "Auto-generated when blank";
        _departmentNameInput.InputText = string.Empty;
        _descriptionInput.InputText = string.Empty;
        _editorTitleLabel.Text = "New department";
        _saveButton.Text = "Add department";
        _deleteButton.Enabled = false;
        SetEditorEnabled(_canManage);
    }

    private void SetEditorEnabled(bool enabled)
    {
        _departmentNameInput.Enabled = enabled;
        _descriptionInput.Enabled = enabled;

        // The ID is generated and never edited after creation, even for admin.
        _departmentIdInput.Enabled = enabled && _isNewMode;
    }

    private void LoadMembers()
    {
        _membersGrid.Rows.Clear();

        if (_selectedDepartmentId is null)
        {
            _selectedMembers = null;
            _membersSubtitleLabel.Text = "No department selected";
            _membersEmptyLabel.Text = "Select a department to view its members.";
            _membersEmptyLabel.Visible = true;
            _membersGrid.Visible = false;
            return;
        }

        try
        {
            _selectedMembers = _departmentService.GetMembers(_session, _selectedDepartmentId);
        }
        catch (Exception exception) when (IsExpectedServiceException(exception))
        {
            _selectedMembers = null;
            _membersSubtitleLabel.Text = "Membership unavailable";
            _membersEmptyLabel.Text = exception.Message;
            _membersEmptyLabel.Visible = true;
            _membersGrid.Visible = false;
            return;
        }

        DepartmentMembers members = _selectedMembers;
        DepartmentMember[] rows = GetDisplayedMembers(members);
        bool showStudents = _memberTypeCombo.SelectedIndex <= 0;

        _membersSubtitleLabel.Text = members.Department.DepartmentName + "  •  "
            + members.Students.Length + " student(s)  •  "
            + members.Faculty.Length + " faculty  •  "
            + (showStudents ? "Showing students" : "Showing faculty");

        if (rows.Length == 0)
        {
            _membersEmptyLabel.Text = showStudents
                ? "No students belong to this department."
                : "No faculty members belong to this department.";
            _membersEmptyLabel.Visible = true;
            _membersGrid.Visible = false;
            return;
        }

        _membersEmptyLabel.Visible = false;
        _membersGrid.Visible = true;

        for (int i = 0; i < rows.Length; i++)
        {
            DepartmentMember member = rows[i];
            string status = member.IsActive ? "Active" : "Inactive";
            int rowIndex = _membersGrid.Rows.Add(
                member.MemberId,
                member.FullName,
                member.Username,
                member.Detail,
                member.Email,
                status);

            if (!member.IsActive)
            {
                DataGridViewRow row = _membersGrid.Rows[rowIndex];
                row.DefaultCellStyle.ForeColor = Theme.TextMuted;
                row.DefaultCellStyle.SelectionForeColor = Theme.TextSecondary;
            }
        }
    }

    private DepartmentMember[] GetDisplayedMembers(DepartmentMembers members)
    {
        if (_memberTypeCombo.SelectedIndex <= 0)
        {
            return members.Students;
        }

        return members.Faculty;
    }

    private void SearchBox_InputChanged(object? sender, EventArgs e)
    {
        if (!_ready || _suppressEvents)
        {
            return;
        }

        ReloadDepartments(selectFirstWhenIdle: true);
    }

    private void SortCombo_SelectedIndexChanged(object? sender, EventArgs e)
    {
        if (!_ready || _suppressEvents)
        {
            return;
        }

        ReloadDepartments(selectFirstWhenIdle: true);
    }

    private void DirectionButton_Click(object? sender, EventArgs e)
    {
        _descending = !_descending;
        _directionButton.Text = _descending ? "Descending" : "Ascending";
        ReloadDepartments(selectFirstWhenIdle: true);
    }

    private void MemberTypeCombo_SelectedIndexChanged(object? sender, EventArgs e)
    {
        if (!_ready || _suppressEvents)
        {
            return;
        }

        LoadMembers();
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
        ClearEditorForNewDepartment();
        LoadMembers();
        HideBanner();
        _departmentNameInput.InnerTextBox.Focus();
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
        ClearEditorForNewDepartment();
        LoadMembers();
        HideBanner();
        _departmentNameInput.InnerTextBox.Focus();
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

        if (row.Tag is not string departmentId)
        {
            return;
        }

        DepartmentProfile? department = FindDepartment(departmentId);

        if (department is null)
        {
            return;
        }

        PopulateEditor(department);
        LoadMembers();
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
            if (_isNewMode)
            {
                DepartmentCreateRequest request = new DepartmentCreateRequest();
                request.DepartmentId = _departmentIdInput.InputText;
                request.DepartmentName = _departmentNameInput.InputText;
                request.Description = _descriptionInput.InputText;

                DepartmentProfile created = _departmentService.CreateDepartment(_session, request);
                _selectedDepartmentId = created.DepartmentId;
                _isNewMode = false;
                LoadMembers();
                ReloadDepartments(selectFirstWhenIdle: true);
                ShowBanner(BannerKind.Success, "Department added: " + created.DepartmentName
                    + " (" + created.DepartmentId + ")");
                RaiseDataChanged();
                return;
            }

            if (_selectedDepartmentId is null)
            {
                ShowBanner(BannerKind.Error, "Select a department first or click New department.");
                return;
            }

            DepartmentUpdateRequest updateRequest = new DepartmentUpdateRequest();
            updateRequest.DepartmentName = _departmentNameInput.InputText;
            updateRequest.Description = _descriptionInput.InputText;

            DepartmentProfile updated = _departmentService.UpdateDepartment(
                _session,
                _selectedDepartmentId,
                updateRequest);
            _selectedDepartmentId = updated.DepartmentId;
            ReloadDepartments(selectFirstWhenIdle: true);
            ShowBanner(BannerKind.Success, "Saved changes for " + updated.DepartmentName + ".");
            RaiseDataChanged();
        }
        catch (Exception exception) when (IsExpectedServiceException(exception))
        {
            ShowBanner(BannerKind.Error, exception.Message);
            FocusField(GetExceptionFieldName(exception));
        }
    }

    private void DeleteButton_Click(object? sender, EventArgs e)
    {
        if (!_canManage || _selectedDepartmentId is null)
        {
            return;
        }

        DepartmentProfile? selected = FindSelectedDepartment();

        if (selected is null)
        {
            ShowBanner(BannerKind.Error, "Select a department first.");
            return;
        }

        DialogResult confirmation = MessageBox.Show(
            this,
            "Delete department " + selected.DepartmentName + " ("
                + selected.DepartmentId + ")?\nThis is only allowed when no "
                + "student or faculty member belongs to it.",
            "Delete department",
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
            _departmentService.DeleteDepartment(_session, selected.DepartmentId);
            _selectedDepartmentId = null;
            _isNewMode = false;
            ReloadDepartments(selectFirstWhenIdle: true);
            ShowBanner(BannerKind.Success, "Deleted department " + selected.DepartmentName + ".");
            RaiseDataChanged();
        }
        catch (Exception exception) when (IsExpectedServiceException(exception))
        {
            ShowBanner(BannerKind.Error, exception.Message);
        }
    }

    private void FocusField(string? fieldName)
    {
        switch (fieldName)
        {
            case "DepartmentId":
                FocusInput(_departmentIdInput);
                break;
            case "DepartmentName":
                FocusInput(_departmentNameInput);
                break;
            case "Description":
                FocusInput(_descriptionInput);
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
