using System.Drawing;
using System.Globalization;
using System.Windows.Forms;
using CampusConnect.Forms.UI;
using CampusConnect.Models;
using CampusConnect.Services;
using CampusConnect.Utilities;

namespace CampusConnect.Forms;

/// <summary>
/// Facility management screen hosted inside <see cref="MainDashboard"/>.
/// Admin users create, edit, activate, deactivate and safely delete
/// facilities; locations come from <see cref="FacilityService"/>. All
/// business rules remain in the service layer.
/// </summary>
public sealed class FacilityForm : Form
{
    private const int OuterPadding = 18;
    private const int CardGap = 12;
    private const int FieldRowHeight = 62;
    private const int InputHeight = 38;
    private const int EditorWidth = 390;

    private readonly FacilityService _facilityService;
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
    private readonly Label _facilityIdLabel;
    private readonly Label _nameLabel;
    private readonly Label _typeLabel;
    private readonly Label _locationLabel;
    private readonly Label _capacityLabel;
    private readonly RoundedTextBox _facilityIdInput;
    private readonly RoundedTextBox _nameInput;
    private readonly RoundedTextBox _typeInput;
    private readonly ThemedComboBox _locationCombo;
    private readonly RoundedTextBox _capacityInput;
    private readonly Label _statusLabel;
    private readonly RoundedButton _saveButton;
    private readonly RoundedButton _clearButton;
    private readonly RoundedButton _toggleActiveButton;
    private readonly RoundedButton _deleteButton;

    private FacilityProfile[] _facilities = Array.Empty<FacilityProfile>();
    private FacilityLocationOption[] _locations = Array.Empty<FacilityLocationOption>();
    private string? _selectedFacilityId;
    private bool _isNewMode;
    private bool _descending;
    private bool _suppressEvents;
    private bool _ready;

    public FacilityForm(FacilityService facilityService, LoginSession session)
    {
        if (facilityService is null)
        {
            throw new ArgumentNullException(nameof(facilityService));
        }

        if (session is null)
        {
            throw new ArgumentNullException(nameof(session));
        }

        _facilityService = facilityService;
        _session = session;
        _canManage = session.Role == Role.Admin;

        TopLevel = false;
        FormBorderStyle = FormBorderStyle.None;
        BackColor = Theme.Canvas;
        Font = Theme.FontBody;
        Size = new Size(1104, 748);
        MinimumSize = new Size(860, 560);

        _listCard = new CardPanel();
        _listTitleLabel = CreateLabel("Facilities", Theme.FontHeading, Theme.TextPrimary);
        _listSubtitleLabel = CreateLabel(string.Empty, Theme.FontSmall, Theme.TextSecondary);
        _searchBox = new RoundedTextBox();
        _sortCombo = new ThemedComboBox();
        _directionButton = new RoundedButton();
        _newButton = new RoundedButton();
        _grid = DataGridStyle.CreateGrid();

        _editorCard = new CardPanel();
        _editorTitleLabel = CreateLabel("Facility details", Theme.FontHeading, Theme.TextPrimary);
        _editorHintLabel = CreateLabel(string.Empty, Theme.FontSmall, Theme.TextSecondary);
        _banner = new MessageBanner();
        _facilityIdLabel = CreateFieldLabel("Facility ID");
        _nameLabel = CreateFieldLabel("Facility name");
        _typeLabel = CreateFieldLabel("Type");
        _locationLabel = CreateFieldLabel("Campus location");
        _capacityLabel = CreateFieldLabel("Capacity");
        _facilityIdInput = new RoundedTextBox();
        _nameInput = new RoundedTextBox();
        _typeInput = new RoundedTextBox();
        _locationCombo = new ThemedComboBox();
        _capacityInput = new RoundedTextBox();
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
        LoadLocations();
        ReloadFacilities(selectFirstWhenIdle: true);
        AttachEvents();
        _ready = true;
    }

    /// <summary>Raised after a facility add/edit/status/delete is saved.</summary>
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

        _sortCombo.Items.Add("Facility ID");
        _sortCombo.Items.Add("Name");
        _sortCombo.Items.Add("Type");
        _sortCombo.Items.Add("Location");
        _sortCombo.Items.Add("Capacity");
        _sortCombo.SelectedIndex = 1;

        _directionButton.ButtonStyle = ButtonStyle.Secondary;
        _directionButton.Font = Theme.FontSmallBold;
        _directionButton.Text = "Ascending";

        _newButton.ButtonStyle = ButtonStyle.Primary;
        _newButton.Font = Theme.FontSmallBold;
        _newButton.Text = "New facility";

        _searchBox.PlaceholderText = "Search name, ID, type or location...";
        _searchBox.MaxLength = 100;

        DataGridStyle.AddTextColumn(_grid, "FacilityId", "ID", 78F, 45);
        DataGridStyle.AddTextColumn(_grid, "Name", "Name", 108F, 85);
        DataGridStyle.AddTextColumn(_grid, "Type", "Type", 92F, 58);
        DataGridStyle.AddTextColumn(_grid, "LocationName", "Location", 98F, 70);
        DataGridStyle.AddTextColumn(_grid, "Capacity", "Seats", 58F, 44);
        DataGridStyle.AddTextColumn(_grid, "Status", "Status", 70F, 52);

        // Tighter cell padding keeps every compact column readable.
        _grid.DefaultCellStyle.Padding = new Padding(5, 0, 3, 0);
        _grid.ColumnHeadersDefaultCellStyle.Padding = new Padding(5, 0, 3, 0);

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
        _saveButton.Text = "Add facility";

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
        _editorCard.Controls.Add(_facilityIdLabel);
        _editorCard.Controls.Add(_nameLabel);
        _editorCard.Controls.Add(_typeLabel);
        _editorCard.Controls.Add(_locationLabel);
        _editorCard.Controls.Add(_capacityLabel);
        _editorCard.Controls.Add(_facilityIdInput);
        _editorCard.Controls.Add(_nameInput);
        _editorCard.Controls.Add(_typeInput);
        _editorCard.Controls.Add(_locationCombo);
        _editorCard.Controls.Add(_capacityInput);
        _editorCard.Controls.Add(_statusLabel);
        _editorCard.Controls.Add(_saveButton);
        _editorCard.Controls.Add(_clearButton);
        _editorCard.Controls.Add(_toggleActiveButton);
        _editorCard.Controls.Add(_deleteButton);
    }

    private void ConfigureFields()
    {
        _facilityIdInput.PlaceholderText = "Auto-generated when blank";
        _nameInput.PlaceholderText = "e.g. CS Lab 2";
        _typeInput.PlaceholderText = "e.g. Lab, Classroom, Seminar Hall";
        _capacityInput.PlaceholderText = "Maximum seats";

        _facilityIdInput.MaxLength = 40;
        _nameInput.MaxLength = 150;
        _typeInput.MaxLength = 100;
        _capacityInput.MaxLength = 9;

        _editorHintLabel.Text = _canManage
            ? "Unique names; capacity must be positive."
            : "Read-only: Admin accounts can edit.";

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
        // Constructor resize fires before the cards exist, so wait for them.
        if (_listCard is null || _editorCard is null)
        {
            return;
        }

        int width = Math.Max(680, ClientSize.Width);
        int height = Math.Max(460, ClientSize.Height);
        int editorWidth = Math.Min(EditorWidth, Math.Max(310, width / 3));
        int listWidth = Math.Max(300, width - (OuterPadding * 2) - CardGap - editorWidth);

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
        int innerWidth = Math.Max(220, _listCard.Width - 40);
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

        _facilityIdLabel.Location = new Point(leftX, rowY);
        _facilityIdInput.SetBounds(leftX, rowY + 18, columnWidth, InputHeight);
        _capacityLabel.Location = new Point(rightX, rowY);
        _capacityInput.SetBounds(rightX, rowY + 18, columnWidth, InputHeight);
        rowY += FieldRowHeight;

        _nameLabel.Location = new Point(leftX, rowY);
        _nameInput.SetBounds(leftX, rowY + 18, innerWidth, InputHeight);
        rowY += FieldRowHeight;

        _typeLabel.Location = new Point(leftX, rowY);
        _typeInput.SetBounds(leftX, rowY + 18, innerWidth, InputHeight);
        rowY += FieldRowHeight;

        _locationLabel.Location = new Point(leftX, rowY);
        _locationCombo.SetBounds(leftX, rowY + 18, innerWidth, 32);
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

    private void LoadLocations()
    {
        try
        {
            _locations = _facilityService.GetLocations(_session);
        }
        catch (Exception exception) when (IsExpectedServiceException(exception))
        {
            _locations = Array.Empty<FacilityLocationOption>();
            ShowBanner(BannerKind.Error, exception.Message);
        }

        _suppressEvents = true;
        _locationCombo.Items.Clear();

        for (int i = 0; i < _locations.Length; i++)
        {
            _locationCombo.Items.Add(_locations[i].Name);
        }

        if (_locationCombo.Items.Count == 0)
        {
            _locationCombo.Items.Add("(No campus locations available)");
        }

        _locationCombo.SelectedIndex = 0;
        _suppressEvents = false;
    }

    private void ReloadFacilities(bool selectFirstWhenIdle)
    {
        string? searchText = _searchBox.InputText;
        FacilitySortField sortBy = (FacilitySortField)Math.Max(0, _sortCombo.SelectedIndex);

        try
        {
            _facilities = _facilityService.GetFacilities(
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

        for (int i = 0; i < _facilities.Length; i++)
        {
            FacilityProfile facility = _facilities[i];

            if (facility.IsActive)
            {
                activeCount++;
            }

            string status = facility.IsActive ? "Active" : "Inactive";
            int rowIndex = _grid.Rows.Add(
                facility.FacilityId,
                facility.Name,
                facility.Type,
                facility.LocationName,
                facility.Capacity.ToString(CultureInfo.InvariantCulture),
                status);
            DataGridViewRow row = _grid.Rows[rowIndex];
            row.Tag = facility.FacilityId;
            row.Cells[2].ToolTipText = facility.Type;
            row.Cells[3].ToolTipText = facility.LocationName;
            row.Cells[5].ToolTipText = (facility.IsActive
                ? "Active: bookable"
                : "Inactive: cannot be booked")
                + " • " + facility.ReservationCount + " booking(s)";

            if (!facility.IsActive)
            {
                row.DefaultCellStyle.ForeColor = Theme.TextMuted;
                row.DefaultCellStyle.SelectionForeColor = Theme.TextSecondary;
            }
        }

        _listSubtitleLabel.Text = _facilities.Length + " facility/facilities shown  •  "
            + activeCount + " active  •  "
            + (_canManage ? "Admin editing" : "Read-only view");

        string? targetFacilityId = _selectedFacilityId;

        if (targetFacilityId is null && selectFirstWhenIdle && !_isNewMode
            && _facilities.Length > 0)
        {
            targetFacilityId = _facilities[0].FacilityId;
        }

        if (_isNewMode)
        {
            _grid.ClearSelection();
            _suppressEvents = false;
            return;
        }

        if (!SelectRowByFacilityId(targetFacilityId) && _facilities.Length > 0)
        {
            SelectRowByFacilityId(_facilities[0].FacilityId);
        }
        else if (_facilities.Length == 0)
        {
            ClearEditorForNewFacility();
        }

        _suppressEvents = false;
    }

    private bool SelectRowByFacilityId(string? facilityId)
    {
        _grid.ClearSelection();

        if (facilityId is null)
        {
            return false;
        }

        for (int i = 0; i < _grid.Rows.Count; i++)
        {
            DataGridViewRow row = _grid.Rows[i];

            if (row.Tag is string rowFacilityId && rowFacilityId == facilityId)
            {
                _grid.CurrentCell = row.Cells[0];
                row.Selected = true;
                _selectedFacilityId = facilityId;
                _isNewMode = false;
                FacilityProfile? profile = FindFacility(facilityId);

                if (profile is not null)
                {
                    PopulateEditor(profile);
                }

                return true;
            }
        }

        return false;
    }

    private FacilityProfile? FindFacility(string facilityId)
    {
        for (int i = 0; i < _facilities.Length; i++)
        {
            if (_facilities[i].FacilityId == facilityId)
            {
                return _facilities[i];
            }
        }

        return null;
    }

    private FacilityProfile? FindSelectedFacility()
    {
        if (_selectedFacilityId is null)
        {
            return null;
        }

        return FindFacility(_selectedFacilityId);
    }

    private void PopulateEditor(FacilityProfile facility)
    {
        _facilityIdInput.InputText = facility.FacilityId;
        _facilityIdInput.InnerTextBox.ReadOnly = true;
        _nameInput.InputText = facility.Name;
        _typeInput.InputText = facility.Type;
        _capacityInput.InputText = facility.Capacity.ToString(CultureInfo.InvariantCulture);
        SelectLocation(facility.LocationId);
        _isNewMode = false;
        _selectedFacilityId = facility.FacilityId;
        _editorTitleLabel.Text = "Facility details";
        _statusLabel.Text = "Status: " + (facility.IsActive ? "Active" : "Inactive")
            + "  •  " + facility.ReservationCount + " booking(s)";
        _statusLabel.ForeColor = facility.IsActive ? Theme.Success : Theme.Danger;
        _saveButton.Text = "Save changes";
        _toggleActiveButton.Text = facility.IsActive ? "Deactivate" : "Activate";
        _toggleActiveButton.Enabled = _canManage;
        _deleteButton.Enabled = _canManage;
        SetEditorEnabled(_canManage);

        if (_canManage)
        {
            _newButton.Visible = true;
        }
    }

    private void SelectLocation(string locationId)
    {
        for (int i = 0; i < _locations.Length; i++)
        {
            if (_locations[i].LocationId == locationId)
            {
                _locationCombo.SelectedIndex = i;
                return;
            }
        }

        if (_locationCombo.Items.Count > 0)
        {
            _locationCombo.SelectedIndex = 0;
        }
    }

    private void ClearEditorForNewFacility()
    {
        _selectedFacilityId = null;
        _isNewMode = true;
        _facilityIdInput.InputText = string.Empty;
        _facilityIdInput.InnerTextBox.ReadOnly = !_canManage;
        _facilityIdInput.PlaceholderText = "Auto-generated when blank";
        _nameInput.InputText = string.Empty;
        _typeInput.InputText = string.Empty;
        _capacityInput.InputText = string.Empty;
        _editorTitleLabel.Text = "New facility";
        _statusLabel.Text = "New facility  •  not saved yet";
        _statusLabel.ForeColor = Theme.TextSecondary;
        _saveButton.Text = "Add facility";
        _toggleActiveButton.Text = "Deactivate";
        _toggleActiveButton.Enabled = false;
        _deleteButton.Enabled = false;
        SetEditorEnabled(_canManage);

        if (_locationCombo.Items.Count > 0)
        {
            _locationCombo.SelectedIndex = 0;
        }
    }

    private void SetEditorEnabled(bool enabled)
    {
        _nameInput.Enabled = enabled;
        _typeInput.Enabled = enabled;
        _locationCombo.Enabled = enabled;
        _capacityInput.Enabled = enabled;
        _facilityIdInput.Enabled = enabled && _isNewMode;
    }

    private void SearchBox_InputChanged(object? sender, EventArgs e)
    {
        if (!_ready || _suppressEvents)
        {
            return;
        }

        ReloadFacilities(selectFirstWhenIdle: true);
    }

    private void SortCombo_SelectedIndexChanged(object? sender, EventArgs e)
    {
        if (!_ready || _suppressEvents)
        {
            return;
        }

        ReloadFacilities(selectFirstWhenIdle: true);
    }

    private void DirectionButton_Click(object? sender, EventArgs e)
    {
        _descending = !_descending;
        _directionButton.Text = _descending ? "Descending" : "Ascending";
        ReloadFacilities(selectFirstWhenIdle: true);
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
        ClearEditorForNewFacility();
        HideBanner();
        _nameInput.InnerTextBox.Focus();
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
        ClearEditorForNewFacility();
        HideBanner();
        _nameInput.InnerTextBox.Focus();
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

        if (row.Tag is not string facilityId)
        {
            return;
        }

        FacilityProfile? facility = FindFacility(facilityId);

        if (facility is null)
        {
            return;
        }

        PopulateEditor(facility);
        HideBanner();
    }

    private void SaveButton_Click(object? sender, EventArgs e)
    {
        if (!_canManage)
        {
            return;
        }

        HideBanner();

        if (!TryReadCapacity(out int capacity))
        {
            ShowBanner(BannerKind.Error, "Capacity must be a whole number.");
            FocusInput(_capacityInput);
            return;
        }

        try
        {
            string locationId = GetSelectedLocationId();

            if (_isNewMode)
            {
                FacilityCreateRequest request = new FacilityCreateRequest();
                request.FacilityId = _facilityIdInput.InputText;
                request.Name = _nameInput.InputText;
                request.Type = _typeInput.InputText;
                request.LocationId = locationId;
                request.Capacity = capacity;
                request.IsActive = true;

                FacilityProfile created = _facilityService.CreateFacility(_session, request);
                _selectedFacilityId = created.FacilityId;
                _isNewMode = false;
                _suppressEvents = true;
                ReloadFacilities(selectFirstWhenIdle: true);
                _suppressEvents = false;
                ShowBanner(BannerKind.Success, "Facility added: " + created.Name
                    + " (" + created.FacilityId + ")");
                RaiseDataChanged();
                return;
            }

            if (_selectedFacilityId is null)
            {
                ShowBanner(BannerKind.Error, "Select a facility first or click New facility.");
                return;
            }

            FacilityUpdateRequest updateRequest = new FacilityUpdateRequest();
            updateRequest.Name = _nameInput.InputText;
            updateRequest.Type = _typeInput.InputText;
            updateRequest.LocationId = locationId;
            updateRequest.Capacity = capacity;

            FacilityProfile updated = _facilityService.UpdateFacility(
                _session,
                _selectedFacilityId,
                updateRequest);
            _selectedFacilityId = updated.FacilityId;
            _suppressEvents = true;
            ReloadFacilities(selectFirstWhenIdle: true);
            _suppressEvents = false;
            ShowBanner(BannerKind.Success, "Saved changes for " + updated.Name + ".");
            RaiseDataChanged();
        }
        catch (Exception exception) when (IsExpectedServiceException(exception))
        {
            ShowBanner(BannerKind.Error, exception.Message);
            FocusField(GetExceptionFieldName(exception));
        }
    }

    private bool TryReadCapacity(out int capacity)
    {
        string text = _capacityInput.InputText.Trim();

        return int.TryParse(
            text,
            NumberStyles.Integer,
            CultureInfo.InvariantCulture,
            out capacity);
    }

    private void ToggleActiveButton_Click(object? sender, EventArgs e)
    {
        if (!_canManage || _selectedFacilityId is null)
        {
            return;
        }

        FacilityProfile? selected = FindSelectedFacility();

        if (selected is null)
        {
            ShowBanner(BannerKind.Error, "Select a facility first.");
            return;
        }

        HideBanner();

        try
        {
            FacilityProfile updated = _facilityService.SetFacilityActive(
                _session,
                selected.FacilityId,
                !selected.IsActive);
            _selectedFacilityId = updated.FacilityId;
            _suppressEvents = true;
            ReloadFacilities(selectFirstWhenIdle: true);
            _suppressEvents = false;
            string word = updated.IsActive ? "Activated" : "Deactivated";
            ShowBanner(BannerKind.Success, updated.Name + " is now " + word.ToLowerInvariant() + ".");
            RaiseDataChanged();
        }
        catch (Exception exception) when (IsExpectedServiceException(exception))
        {
            ShowBanner(BannerKind.Error, exception.Message);
        }
    }

    private void DeleteButton_Click(object? sender, EventArgs e)
    {
        if (!_canManage || _selectedFacilityId is null)
        {
            return;
        }

        FacilityProfile? selected = FindSelectedFacility();

        if (selected is null)
        {
            ShowBanner(BannerKind.Error, "Select a facility first.");
            return;
        }

        DialogResult confirmation = MessageBox.Show(
            this,
            "Delete facility " + selected.Name + " (" + selected.FacilityId
                + ")?\nThis is only allowed when no reservations reference it.",
            "Delete facility",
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
            _facilityService.DeleteFacility(_session, selected.FacilityId);
            _selectedFacilityId = null;
            _isNewMode = true;
            _suppressEvents = true;
            ReloadFacilities(selectFirstWhenIdle: false);
            _suppressEvents = false;
            ClearEditorForNewFacility();
            ShowBanner(BannerKind.Success, "Deleted facility " + selected.Name + ".");
            RaiseDataChanged();
        }
        catch (Exception exception) when (IsExpectedServiceException(exception))
        {
            ShowBanner(BannerKind.Error, exception.Message);
        }
    }

    private string GetSelectedLocationId()
    {
        int index = _locationCombo.SelectedIndex;

        if (index < 0 || index >= _locations.Length)
        {
            return string.Empty;
        }

        return _locations[index].LocationId;
    }

    private void FocusField(string? fieldName)
    {
        switch (fieldName)
        {
            case "FacilityId":
                FocusInput(_facilityIdInput);
                break;
            case "Name":
                FocusInput(_nameInput);
                break;
            case "Type":
                FocusInput(_typeInput);
                break;
            case "LocationId":
                _locationCombo.Focus();
                break;
            case "Capacity":
                FocusInput(_capacityInput);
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
