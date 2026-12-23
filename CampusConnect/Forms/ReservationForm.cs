using System.Drawing;
using System.Globalization;
using System.Windows.Forms;
using CampusConnect.Forms.UI;
using CampusConnect.Models;
using CampusConnect.Services;
using CampusConnect.Utilities;

namespace CampusConnect.Forms;

/// <summary>
/// Reservation desk hosted inside <see cref="MainDashboard"/>. Every signed-in
/// role can request a facility booking and view the first-come, first-served
/// waiting list for the selected facility. Students and faculty see only their
/// own reservations; Admin accounts see all rows, may override a conflict with
/// a reason, and can undo the latest safe reservation change. All rules stay in
/// <see cref="ReservationService"/>.
/// </summary>
public sealed class ReservationForm : Form
{
    private const int OuterPadding = 18;
    private const int CardGap = 12;
    private const int InputHeight = 38;
    private const int EditorWidth = 390;
    private const string TimeFormat = "yyyy-MM-dd HH:mm";
    private const string GridTimeFormat = "MMM d HH:mm";

    private readonly ReservationService _reservationService;
    private readonly FacilityService _facilityService;
    private readonly LoginSession _session;
    private readonly bool _isAdmin;

    private readonly CardPanel _listCard;
    private readonly Label _listTitleLabel;
    private readonly Label _listSubtitleLabel;
    private readonly RoundedTextBox _searchBox;
    private readonly ThemedComboBox _sortCombo;
    private readonly RoundedButton _directionButton;
    private readonly DataGridView _grid;

    private readonly CardPanel _requestCard;
    private readonly Label _requestTitleLabel;
    private readonly Label _requestHintLabel;
    private readonly MessageBanner _banner;
    private readonly Label _facilityLabel;
    private readonly ThemedComboBox _facilityCombo;
    private readonly Label _startLabel;
    private readonly Label _endLabel;
    private readonly RoundedTextBox _startInput;
    private readonly RoundedTextBox _endInput;
    private readonly ToggleSwitch _waitlistToggle;
    private readonly Label _waitlistToggleLabel;
    private readonly ToggleSwitch _overrideToggle;
    private readonly Label _overrideToggleLabel;
    private readonly RoundedTextBox _overrideReasonInput;
    private readonly RoundedButton _bookButton;
    private readonly RoundedButton _clearButton;
    private readonly RoundedButton _cancelButton;
    private readonly RoundedButton _deleteWaitlistedButton;
    private readonly RoundedButton _undoButton;

    private readonly CardPanel _waitlistCard;
    private readonly Label _waitlistTitleLabel;
    private readonly Label _waitlistSubtitleLabel;
    private readonly DataGridView _waitlistGrid;

    private FacilityProfile[] _facilities = Array.Empty<FacilityProfile>();
    private ReservationProfile[] _reservations = Array.Empty<ReservationProfile>();
    private string? _selectedReservationId;
    private bool _descending;
    private bool _suppressEvents;
    private bool _ready;

    public ReservationForm(
        ReservationService reservationService,
        FacilityService facilityService,
        LoginSession session)
    {
        if (reservationService is null)
        {
            throw new ArgumentNullException(nameof(reservationService));
        }

        if (facilityService is null)
        {
            throw new ArgumentNullException(nameof(facilityService));
        }

        if (session is null)
        {
            throw new ArgumentNullException(nameof(session));
        }

        _reservationService = reservationService;
        _facilityService = facilityService;
        _session = session;
        _isAdmin = session.Role == Role.Admin;

        TopLevel = false;
        FormBorderStyle = FormBorderStyle.None;
        BackColor = Theme.Canvas;
        Font = Theme.FontBody;
        Size = new Size(1104, 748);
        MinimumSize = new Size(860, 560);

        _listCard = new CardPanel();
        _listTitleLabel = CreateLabel("Reservations", Theme.FontHeading, Theme.TextPrimary);
        _listSubtitleLabel = CreateLabel(string.Empty, Theme.FontSmall, Theme.TextSecondary);
        _searchBox = new RoundedTextBox();
        _sortCombo = new ThemedComboBox();
        _directionButton = new RoundedButton();
        _grid = DataGridStyle.CreateGrid();

        _requestCard = new CardPanel();
        _requestTitleLabel = CreateLabel("New reservation", Theme.FontHeading, Theme.TextPrimary);
        _requestHintLabel = CreateLabel(
            _isAdmin
                ? "All visible • overrides need a reason."
                : "Format yyyy-MM-dd HH:mm • future only",
            Theme.FontSmall,
            Theme.TextSecondary);
        _banner = new MessageBanner();
        _facilityLabel = CreateFieldLabel("Facility");
        _facilityCombo = new ThemedComboBox();
        _startLabel = CreateFieldLabel("Start time");
        _endLabel = CreateFieldLabel("End time");
        _startInput = new RoundedTextBox();
        _endInput = new RoundedTextBox();
        _waitlistToggle = new ToggleSwitch();
        _waitlistToggleLabel = CreateLabel(
            "Join waiting list if the slot is busy",
            Theme.FontSmall,
            Theme.TextPrimary);
        _overrideToggle = new ToggleSwitch();
        _overrideToggleLabel = CreateLabel(
            "Admin conflict override (logged)",
            Theme.FontSmall,
            Theme.TextPrimary);
        _overrideReasonInput = new RoundedTextBox();
        _bookButton = new RoundedButton();
        _clearButton = new RoundedButton();
        _cancelButton = new RoundedButton();
        _deleteWaitlistedButton = new RoundedButton();
        _undoButton = new RoundedButton();

        _waitlistCard = new CardPanel();
        _waitlistTitleLabel = CreateLabel("Waiting list", Theme.FontHeading, Theme.TextPrimary);
        _waitlistSubtitleLabel = CreateLabel(string.Empty, Theme.FontSmall, Theme.TextSecondary);
        _waitlistGrid = DataGridStyle.CreateGrid();

        BuildListCard();
        BuildRequestCard();
        BuildWaitlistCard();
        Controls.Add(_listCard);
        Controls.Add(_requestCard);
        Controls.Add(_waitlistCard);

        ConfigureInputs();
        LayoutContent();
        LoadFacilities();
        ReloadReservations(selectFirstWhenIdle: true);
        ReloadWaitingList();
        RefreshActionButtons();
        AttachEvents();
        _ready = true;
    }

    /// <summary>Raised after a booking, cancellation, deletion or undo is saved.</summary>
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

        _sortCombo.Items.Add("Start time");
        _sortCombo.Items.Add("Reservation ID");
        _sortCombo.Items.Add("Facility");
        _sortCombo.Items.Add("End time");
        _sortCombo.Items.Add("Status");
        _sortCombo.Items.Add("Created at");
        _sortCombo.SelectedIndex = 0;

        _directionButton.ButtonStyle = ButtonStyle.Secondary;
        _directionButton.Font = Theme.FontSmallBold;
        _directionButton.Text = "Ascending";

        _searchBox.PlaceholderText = "Search ID, facility, user or status...";
        _searchBox.MaxLength = 100;

        DataGridStyle.AddTextColumn(_grid, "ReservationId", "Booking", 72F, 58);
        DataGridStyle.AddTextColumn(_grid, "Username", "User", 68F, 50);
        DataGridStyle.AddTextColumn(_grid, "FacilityName", "Facility", 84F, 60);
        DataGridStyle.AddTextColumn(_grid, "StartTime", "Start", 100F, 82);
        DataGridStyle.AddTextColumn(_grid, "EndTime", "End", 100F, 82);
        DataGridStyle.AddTextColumn(_grid, "Status", "Status", 74F, 58);

        // Tighter cell padding keeps every compact column readable.
        _grid.DefaultCellStyle.Padding = new Padding(5, 0, 3, 0);
        _grid.ColumnHeadersDefaultCellStyle.Padding = new Padding(5, 0, 3, 0);

        _listCard.Controls.Add(_listTitleLabel);
        _listCard.Controls.Add(_listSubtitleLabel);
        _listCard.Controls.Add(_searchBox);
        _listCard.Controls.Add(_sortCombo);
        _listCard.Controls.Add(_directionButton);
        _listCard.Controls.Add(_grid);
    }

    private void BuildRequestCard()
    {
        _requestCard.SurfaceColor = Theme.Surface;
        _requestCard.CornerRadius = 14;
        _banner.Height = 44;

        _bookButton.ButtonStyle = ButtonStyle.Primary;
        _bookButton.Font = Theme.FontSmallBold;
        _bookButton.Text = "Request booking";

        _clearButton.ButtonStyle = ButtonStyle.Secondary;
        _clearButton.Font = Theme.FontSmallBold;
        _clearButton.Text = "Clear";

        _cancelButton.ButtonStyle = ButtonStyle.Danger;
        _cancelButton.Font = Theme.FontSmallBold;
        _cancelButton.Text = "Cancel booking";

        _deleteWaitlistedButton.ButtonStyle = ButtonStyle.Secondary;
        _deleteWaitlistedButton.Font = Theme.FontSmallBold;
        _deleteWaitlistedButton.Text = "Delete waiting";

        _undoButton.ButtonStyle = ButtonStyle.Secondary;
        _undoButton.Font = Theme.FontSmallBold;
        _undoButton.Text = "Undo last";

        _requestCard.Controls.Add(_requestTitleLabel);
        _requestCard.Controls.Add(_requestHintLabel);
        _requestCard.Controls.Add(_banner);
        _requestCard.Controls.Add(_facilityLabel);
        _requestCard.Controls.Add(_facilityCombo);
        _requestCard.Controls.Add(_startLabel);
        _requestCard.Controls.Add(_endLabel);
        _requestCard.Controls.Add(_startInput);
        _requestCard.Controls.Add(_endInput);
        _requestCard.Controls.Add(_waitlistToggle);
        _requestCard.Controls.Add(_waitlistToggleLabel);
        _requestCard.Controls.Add(_overrideToggle);
        _requestCard.Controls.Add(_overrideToggleLabel);
        _requestCard.Controls.Add(_overrideReasonInput);
        _requestCard.Controls.Add(_bookButton);
        _requestCard.Controls.Add(_clearButton);
        _requestCard.Controls.Add(_cancelButton);
        _requestCard.Controls.Add(_deleteWaitlistedButton);
        _requestCard.Controls.Add(_undoButton);
    }

    private void BuildWaitlistCard()
    {
        _waitlistCard.SurfaceColor = Theme.Surface;
        _waitlistCard.CornerRadius = 14;

        DataGridStyle.AddTextColumn(_waitlistGrid, "Position", "#", 28F, 24);
        DataGridStyle.AddTextColumn(_waitlistGrid, "ReservationId", "Request", 64F, 50);
        DataGridStyle.AddTextColumn(_waitlistGrid, "Username", "User", 68F, 50);
        DataGridStyle.AddTextColumn(_waitlistGrid, "Slot", "Slot", 118F, 80);

        // The waiting-list card is narrower than the main table, so use the
        // compact font and tighter cell padding to fit every column.
        _waitlistGrid.DefaultCellStyle.Font = Theme.FontTiny;
        _waitlistGrid.ColumnHeadersDefaultCellStyle.Font = Theme.FontTiny;
        _waitlistGrid.DefaultCellStyle.Padding = new Padding(5, 0, 3, 0);
        _waitlistGrid.ColumnHeadersDefaultCellStyle.Padding = new Padding(5, 0, 3, 0);

        _waitlistCard.Controls.Add(_waitlistTitleLabel);
        _waitlistCard.Controls.Add(_waitlistSubtitleLabel);
        _waitlistCard.Controls.Add(_waitlistGrid);
    }

    private void ConfigureInputs()
    {
        _facilityCombo.Font = Theme.FontSmall;
        _facilityCombo.DropDownWidth = 280;
        _startInput.PlaceholderText = "yyyy-MM-dd HH:mm, e.g. 2026-12-30 09:00";
        _endInput.PlaceholderText = "yyyy-MM-dd HH:mm, e.g. 2026-12-30 11:00";
        _startInput.MaxLength = 16;
        _endInput.MaxLength = 16;
        _overrideReasonInput.PlaceholderText = "Reason required for an Admin override";
        _overrideReasonInput.MaxLength = 300;

        DateTime defaultStart = DateTime.Now.Date.AddDays(1).AddHours(9);
        _startInput.InputText = defaultStart.ToString(TimeFormat, CultureInfo.InvariantCulture);
        _endInput.InputText = defaultStart.AddHours(2).ToString(TimeFormat, CultureInfo.InvariantCulture);

        // Students and faculty never get the override controls; the service
        // still rejects override flags from non-Admin sessions.
        _overrideToggle.Visible = _isAdmin;
        _overrideToggleLabel.Visible = _isAdmin;
        _overrideReasonInput.Visible = _isAdmin;
    }

    private void LayoutContent()
    {
        if (_listCard is null || _requestCard is null || _waitlistCard is null)
        {
            return;
        }

        int width = Math.Max(680, ClientSize.Width);
        int height = Math.Max(460, ClientSize.Height);
        int editorWidth = Math.Min(EditorWidth, Math.Max(320, width / 3));
        int listWidth = Math.Max(300, width - (OuterPadding * 2) - CardGap - editorWidth);
        int contentHeight = height - (OuterPadding * 2);

        _listCard.SetBounds(OuterPadding, OuterPadding, listWidth, contentHeight);

        // Admin sessions show two extra override controls, so their request
        // card needs more height; the waiting-list card takes the rest.
        int desiredRequestHeight = _isAdmin ? 410 : 340;
        int availableRequestHeight = Math.Max(300, contentHeight - CardGap - 150);
        int requestHeight = Math.Min(desiredRequestHeight, availableRequestHeight);
        int rightX = OuterPadding + listWidth + CardGap;
        _requestCard.SetBounds(rightX, OuterPadding, editorWidth, requestHeight);

        int waitlistTop = OuterPadding + requestHeight + CardGap;
        int waitlistHeight = Math.Max(130, contentHeight - requestHeight - CardGap);
        _waitlistCard.SetBounds(rightX, waitlistTop, editorWidth, waitlistHeight);

        LayoutListCard();
        LayoutRequestCard();
        LayoutWaitlistCard();
    }

    private void LayoutListCard()
    {
        int innerWidth = Math.Max(220, _listCard.Width - 40);
        int toolbarY = 68;
        int directionWidth = 96;
        int sortWidth = Math.Min(132, Math.Max(96, innerWidth / 3));
        int searchWidth = Math.Max(100, innerWidth - sortWidth - directionWidth - 16);

        _listTitleLabel.SetBounds(20, 16, innerWidth, 24);
        _listSubtitleLabel.SetBounds(20, 42, innerWidth, 20);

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

    private void LayoutRequestCard()
    {
        int innerWidth = Math.Max(240, _requestCard.Width - 40);
        int gap = 10;
        int columnWidth = Math.Max(90, (innerWidth - gap) / 2);
        int leftX = 20;
        int rightX = leftX + columnWidth + gap;

        _requestTitleLabel.SetBounds(leftX, 14, innerWidth, 24);
        _requestHintLabel.SetBounds(leftX, 40, innerWidth, 18);
        _banner.SetBounds(leftX, 58, innerWidth, 40);

        int rowY = 100;

        _facilityLabel.Location = new Point(leftX, rowY);
        _facilityCombo.SetBounds(leftX, rowY + 16, innerWidth, 30);
        rowY += 56;

        _startLabel.Location = new Point(leftX, rowY);
        _endLabel.Location = new Point(rightX, rowY);
        _startInput.SetBounds(leftX, rowY + 16, columnWidth, InputHeight);
        _endInput.SetBounds(rightX, rowY + 16, columnWidth, InputHeight);
        rowY += 58;

        _waitlistToggle.SetBounds(leftX, rowY, 44, 24);
        _waitlistToggleLabel.SetBounds(leftX + 52, rowY + 2, innerWidth - 52, 20);
        rowY += 26;

        if (_isAdmin)
        {
            _overrideToggle.SetBounds(leftX, rowY, 44, 24);
            _overrideToggleLabel.SetBounds(leftX + 52, rowY + 2, innerWidth - 52, 20);
            rowY += 26;
            _overrideReasonInput.SetBounds(leftX, rowY, innerWidth, InputHeight);
            rowY += 42;
        }

        int buttonWidth = Math.Max(90, columnWidth);
        _bookButton.SetBounds(leftX, rowY, buttonWidth, 36);
        _clearButton.SetBounds(rightX, rowY, buttonWidth, 36);
        rowY += 42;

        int actionGap = 6;
        int actionWidth = Math.Max(70, (innerWidth - (actionGap * 2)) / 3);
        _cancelButton.SetBounds(leftX, rowY, actionWidth, 32);
        _deleteWaitlistedButton.SetBounds(leftX + actionWidth + actionGap, rowY, actionWidth, 32);
        _undoButton.SetBounds(
            leftX + (actionWidth + actionGap) * 2,
            rowY,
            actionWidth,
            32);
    }

    private void LayoutWaitlistCard()
    {
        int innerWidth = Math.Max(220, _waitlistCard.Width - 40);
        _waitlistTitleLabel.SetBounds(20, 16, innerWidth, 24);
        _waitlistSubtitleLabel.SetBounds(20, 40, innerWidth, 18);

        int gridTop = 62;
        int gridHeight = Math.Max(60, _waitlistCard.Height - gridTop - 18);
        _waitlistGrid.SetBounds(20, gridTop, innerWidth, gridHeight);
    }

    private void AttachEvents()
    {
        _searchBox.InnerTextBox.TextChanged += SearchBox_InputChanged;
        _sortCombo.SelectedIndexChanged += SortCombo_SelectedIndexChanged;
        _directionButton.Click += DirectionButton_Click;
        _grid.SelectionChanged += Grid_SelectionChanged;
        _facilityCombo.SelectedIndexChanged += FacilityCombo_SelectedIndexChanged;
        _bookButton.Click += BookButton_Click;
        _clearButton.Click += ClearButton_Click;
        _cancelButton.Click += CancelButton_Click;
        _deleteWaitlistedButton.Click += DeleteWaitlistedButton_Click;
        _undoButton.Click += UndoButton_Click;
    }

    private void LoadFacilities()
    {
        try
        {
            _facilities = _facilityService.GetFacilities(
                _session,
                null,
                FacilitySortField.Name,
                false);
        }
        catch (Exception exception) when (IsExpectedServiceException(exception))
        {
            _facilities = Array.Empty<FacilityProfile>();
            ShowBanner(BannerKind.Error, exception.Message);
        }

        _suppressEvents = true;
        _facilityCombo.Items.Clear();

        for (int i = 0; i < _facilities.Length; i++)
        {
            FacilityProfile facility = _facilities[i];
            string suffix = facility.IsActive ? string.Empty : " (Inactive)";
            _facilityCombo.Items.Add(facility.Name + suffix + " — " + facility.LocationName);
        }

        if (_facilityCombo.Items.Count == 0)
        {
            _facilityCombo.Items.Add("(No facilities available)");
        }

        int defaultIndex = 0;

        for (int i = 0; i < _facilities.Length; i++)
        {
            if (_facilities[i].IsActive)
            {
                defaultIndex = i;
                break;
            }
        }

        _facilityCombo.SelectedIndex = defaultIndex;
        _suppressEvents = false;
    }

    private void ReloadReservations(bool selectFirstWhenIdle)
    {
        string? searchText = _searchBox.InputText;
        ReservationSortField sortBy = (ReservationSortField)Math.Max(0, _sortCombo.SelectedIndex);

        try
        {
            _reservations = _reservationService.GetReservations(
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
        int confirmedCount = 0;
        int waitlistedCount = 0;

        for (int i = 0; i < _reservations.Length; i++)
        {
            ReservationProfile reservation = _reservations[i];

            if (reservation.Status == ReservationStatus.Confirmed)
            {
                confirmedCount++;
            }

            if (reservation.Status == ReservationStatus.Waitlisted)
            {
                waitlistedCount++;
            }

            int rowIndex = _grid.Rows.Add(
                reservation.ReservationId,
                reservation.Username,
                reservation.FacilityName,
                FormatGridTime(reservation.StartTime),
                FormatGridTime(reservation.EndTime),
                reservation.Status.ToString());
            DataGridViewRow row = _grid.Rows[rowIndex];
            row.Tag = reservation.ReservationId;
            row.Cells[0].ToolTipText = "Created " + FormatTime(reservation.CreatedAt);
            row.Cells[3].ToolTipText = FormatTime(reservation.StartTime);
            row.Cells[4].ToolTipText = FormatTime(reservation.EndTime);

            if (reservation.Status == ReservationStatus.Cancelled
                || reservation.Status == ReservationStatus.Completed)
            {
                row.DefaultCellStyle.ForeColor = Theme.TextMuted;
            }
        }

        string roleScope = _isAdmin ? "all users" : "your bookings";
        _listSubtitleLabel.Text = _reservations.Length + " reservation(s) shown  •  "
            + confirmedCount + " confirmed  •  " + waitlistedCount + " waitlisted  •  "
            + roleScope;

        string? targetId = _selectedReservationId;

        if (targetId is null && selectFirstWhenIdle && _reservations.Length > 0)
        {
            targetId = _reservations[0].ReservationId;
        }

        if (!SelectRowByReservationId(targetId) && _reservations.Length > 0)
        {
            SelectRowByReservationId(_reservations[0].ReservationId);
        }
        else if (_reservations.Length == 0)
        {
            _selectedReservationId = null;
        }

        _suppressEvents = false;
        RefreshActionButtons();
    }

    private bool SelectRowByReservationId(string? reservationId)
    {
        _grid.ClearSelection();

        if (reservationId is null)
        {
            return false;
        }

        for (int i = 0; i < _grid.Rows.Count; i++)
        {
            DataGridViewRow row = _grid.Rows[i];

            if (row.Tag is string rowId && rowId == reservationId)
            {
                _grid.CurrentCell = row.Cells[0];
                row.Selected = true;
                _selectedReservationId = reservationId;
                return true;
            }
        }

        return false;
    }

    private void ReloadWaitingList()
    {
        string facilityId = GetSelectedFacilityId();
        _waitlistGrid.Rows.Clear();

        if (facilityId.Length == 0)
        {
            _waitlistSubtitleLabel.Text = "Select a facility to view its waiting list.";
            return;
        }

        string facilityName = GetSelectedFacilityName();
        ReservationProfile[] waiting;

        try
        {
            waiting = _reservationService.GetWaitingList(_session, facilityId);
        }
        catch (Exception exception) when (IsExpectedServiceException(exception))
        {
            _waitlistSubtitleLabel.Text = exception.Message;
            return;
        }

        for (int i = 0; i < waiting.Length; i++)
        {
            ReservationProfile request = waiting[i];
            int rowIndex = _waitlistGrid.Rows.Add(
                (i + 1).ToString(CultureInfo.InvariantCulture),
                request.ReservationId,
                request.Username,
                FormatGridSlot(request.StartTime, request.EndTime));
            DataGridViewRow row = _waitlistGrid.Rows[rowIndex];
            row.Tag = request.ReservationId;
            row.Cells[0].ToolTipText = "FCFS position " + (i + 1)
                + " • requested " + FormatTime(request.CreatedAt);
            row.Cells[3].ToolTipText = FormatTime(request.StartTime) + " - "
                + FormatTime(request.EndTime);
        }

        if (waiting.Length == 0)
        {
            _waitlistSubtitleLabel.Text = "No one is waiting for " + facilityName + ".";
            return;
        }

        _waitlistSubtitleLabel.Text = waiting.Length + " waiting  •  " + facilityName
            + "  •  FCFS order";
    }

    private void RefreshActionButtons()
    {
        ReservationProfile? selected = FindSelectedReservation();
        bool hasSelection = selected is not null;
        bool canCancel = hasSelection
            && selected!.Status != ReservationStatus.Cancelled
            && selected.Status != ReservationStatus.Completed;
        bool canDeleteWaitlisted = hasSelection
            && selected!.Status == ReservationStatus.Waitlisted;
        bool canUndo = false;

        try
        {
            canUndo = _reservationService.CanUndo(_session);
        }
        catch (AuthorizationException)
        {
            canUndo = false;
        }

        _cancelButton.Enabled = canCancel;
        _deleteWaitlistedButton.Enabled = canDeleteWaitlisted;
        _undoButton.Enabled = canUndo;
    }

    private ReservationProfile? FindSelectedReservation()
    {
        if (_selectedReservationId is null)
        {
            return null;
        }

        for (int i = 0; i < _reservations.Length; i++)
        {
            if (_reservations[i].ReservationId == _selectedReservationId)
            {
                return _reservations[i];
            }
        }

        return null;
    }

    private string GetSelectedFacilityId()
    {
        int index = _facilityCombo.SelectedIndex;

        if (index < 0 || index >= _facilities.Length)
        {
            return string.Empty;
        }

        return _facilities[index].FacilityId;
    }

    private string GetSelectedFacilityName()
    {
        int index = _facilityCombo.SelectedIndex;

        if (index < 0 || index >= _facilities.Length)
        {
            return string.Empty;
        }

        return _facilities[index].Name;
    }

    private void SearchBox_InputChanged(object? sender, EventArgs e)
    {
        if (!_ready || _suppressEvents)
        {
            return;
        }

        ReloadReservations(selectFirstWhenIdle: true);
    }

    private void SortCombo_SelectedIndexChanged(object? sender, EventArgs e)
    {
        if (!_ready || _suppressEvents)
        {
            return;
        }

        ReloadReservations(selectFirstWhenIdle: true);
    }

    private void DirectionButton_Click(object? sender, EventArgs e)
    {
        _descending = !_descending;
        _directionButton.Text = _descending ? "Descending" : "Ascending";
        ReloadReservations(selectFirstWhenIdle: true);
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

        if (_grid.SelectedRows[0].Tag is string reservationId)
        {
            _selectedReservationId = reservationId;
        }

        RefreshActionButtons();
    }

    private void FacilityCombo_SelectedIndexChanged(object? sender, EventArgs e)
    {
        if (!_ready || _suppressEvents)
        {
            return;
        }

        ReloadWaitingList();
    }

    private void BookButton_Click(object? sender, EventArgs e)
    {
        HideBanner();

        if (!TryReadDateTime(_startInput.InputText, out DateTime startTime))
        {
            ShowBanner(BannerKind.Error, "Start must use yyyy-MM-dd HH:mm, e.g. 2026-12-30 09:00.");
            FocusInput(_startInput);
            return;
        }

        if (!TryReadDateTime(_endInput.InputText, out DateTime endTime))
        {
            ShowBanner(BannerKind.Error, "End must use yyyy-MM-dd HH:mm, e.g. 2026-12-30 11:00.");
            FocusInput(_endInput);
            return;
        }

        string facilityId = GetSelectedFacilityId();

        if (facilityId.Length == 0)
        {
            ShowBanner(BannerKind.Error, "Select a facility first.");
            return;
        }

        ReservationCreateRequest request = new ReservationCreateRequest();
        request.FacilityId = facilityId;
        request.StartTime = startTime;
        request.EndTime = endTime;
        request.JoinWaitlist = _waitlistToggle.Checked;
        request.AllowAdminOverride = _isAdmin && _overrideToggle.Checked;
        request.OverrideReason = _overrideReasonInput.InputText;

        try
        {
            ReservationProfile created = _reservationService.CreateReservation(_session, request);
            _selectedReservationId = created.ReservationId;
            _suppressEvents = true;
            ReloadReservations(selectFirstWhenIdle: true);
            _suppressEvents = false;
            ReloadWaitingList();
            RefreshActionButtons();

            if (created.Status == ReservationStatus.Waitlisted)
            {
                ShowBanner(
                    BannerKind.Warning,
                    "That slot is busy. Added " + created.ReservationId + " to the waiting list.");
            }
            else if (request.AllowAdminOverride)
            {
                ShowBanner(
                    BannerKind.Success,
                    "Admin override saved as " + created.ReservationId + " with a logged reason.");
            }
            else
            {
                ShowBanner(
                    BannerKind.Success,
                    "Reservation " + created.ReservationId + " confirmed for "
                        + created.FacilityName + ".");
            }

            RaiseDataChanged();
        }
        catch (Exception exception) when (IsExpectedServiceException(exception))
        {
            ShowBanner(BannerKind.Error, exception.Message);
            FocusField(GetExceptionFieldName(exception));
        }
    }

    private void ClearButton_Click(object? sender, EventArgs e)
    {
        _waitlistToggle.Checked = false;
        _overrideToggle.Checked = false;
        _overrideReasonInput.InputText = string.Empty;
        _startInput.InputText = string.Empty;
        _endInput.InputText = string.Empty;
        HideBanner();
        FocusInput(_startInput);
    }

    private void CancelButton_Click(object? sender, EventArgs e)
    {
        ReservationProfile? selected = FindSelectedReservation();

        if (selected is null)
        {
            ShowBanner(BannerKind.Error, "Select a reservation in the table first.");
            return;
        }

        DialogResult confirmation = MessageBox.Show(
            this,
            "Cancel reservation " + selected.ReservationId + " for "
                + selected.FacilityName + "?\n"
                + "If a waitlisted request is eligible, it will be promoted automatically.",
            "Cancel reservation",
            MessageBoxButtons.YesNo,
            MessageBoxIcon.Question,
            MessageBoxDefaultButton.Button2);

        if (confirmation != DialogResult.Yes)
        {
            return;
        }

        HideBanner();

        try
        {
            ReservationCancelResult result = _reservationService.CancelReservation(
                _session,
                selected.ReservationId);
            _selectedReservationId = result.Cancelled.ReservationId;
            _suppressEvents = true;
            ReloadReservations(selectFirstWhenIdle: true);
            _suppressEvents = false;
            ReloadWaitingList();
            RefreshActionButtons();

            if (result.Promoted is not null)
            {
                ShowBanner(
                    BannerKind.Success,
                    "Cancelled " + result.Cancelled.ReservationId
                        + ". Promoted waitlisted " + result.Promoted.ReservationId
                        + " to Confirmed.");
            }
            else if (result.CanUndo)
            {
                ShowBanner(
                    BannerKind.Success,
                    "Cancelled " + result.Cancelled.ReservationId
                        + ". No one was promoted, so Undo last can restore it.");
            }
            else
            {
                ShowBanner(
                    BannerKind.Success,
                    "Cancelled " + result.Cancelled.ReservationId + ".");
            }

            RaiseDataChanged();
        }
        catch (Exception exception) when (IsExpectedServiceException(exception))
        {
            ShowBanner(BannerKind.Error, exception.Message);
        }
    }

    private void DeleteWaitlistedButton_Click(object? sender, EventArgs e)
    {
        ReservationProfile? selected = FindSelectedReservation();

        if (selected is null)
        {
            ShowBanner(BannerKind.Error, "Select a reservation in the table first.");
            return;
        }

        DialogResult confirmation = MessageBox.Show(
            this,
            "Delete waitlisted request " + selected.ReservationId + "?\n"
                + "Only Waitlisted requests can be deleted, and this can be undone.",
            "Delete waitlisted request",
            MessageBoxButtons.YesNo,
            MessageBoxIcon.Question,
            MessageBoxDefaultButton.Button2);

        if (confirmation != DialogResult.Yes)
        {
            return;
        }

        HideBanner();

        try
        {
            string deletedId = selected.ReservationId;
            _reservationService.DeleteWaitlistedReservation(_session, deletedId);
            _selectedReservationId = null;
            _suppressEvents = true;
            ReloadReservations(selectFirstWhenIdle: true);
            _suppressEvents = false;
            ReloadWaitingList();
            RefreshActionButtons();
            ShowBanner(
                BannerKind.Success,
                "Deleted waitlisted request " + deletedId + ". Undo last can restore it.");
            RaiseDataChanged();
        }
        catch (Exception exception) when (IsExpectedServiceException(exception))
        {
            ShowBanner(BannerKind.Error, exception.Message);
        }
    }

    private void UndoButton_Click(object? sender, EventArgs e)
    {
        HideBanner();

        try
        {
            ReservationUndoResult result = _reservationService.UndoLastAction(_session);
            _selectedReservationId = result.Reservation.ReservationId;
            _suppressEvents = true;
            ReloadReservations(selectFirstWhenIdle: true);
            _suppressEvents = false;
            ReloadWaitingList();
            RefreshActionButtons();
            ShowBanner(
                BannerKind.Success,
                "Undid the last safe change: " + result.Reservation.ReservationId
                    + " is " + result.Reservation.Status + " again.");
            RaiseDataChanged();
        }
        catch (Exception exception) when (IsExpectedServiceException(exception)
            || exception is InvalidOperationException)
        {
            ShowBanner(BannerKind.Error, exception.Message);
            RefreshActionButtons();
        }
    }

    private void FocusField(string? fieldName)
    {
        switch (fieldName)
        {
            case "StartTime":
                FocusInput(_startInput);
                break;
            case "EndTime":
                FocusInput(_endInput);
                break;
            case "FacilityId":
                _facilityCombo.Focus();
                break;
            case "OverrideReason":
                FocusInput(_overrideReasonInput);
                break;
        }
    }

    private static void FocusInput(RoundedTextBox input)
    {
        input.InnerTextBox.Focus();
        input.InnerTextBox.SelectAll();
    }

    private static bool TryReadDateTime(string text, out DateTime value)
    {
        return DateTime.TryParseExact(
            text.Trim(),
            TimeFormat,
            CultureInfo.InvariantCulture,
            DateTimeStyles.None,
            out value);
    }

    private static string FormatTime(DateTime value)
    {
        return value.ToString(TimeFormat, CultureInfo.InvariantCulture);
    }

    private static string FormatGridTime(DateTime value)
    {
        return value.ToString(GridTimeFormat, CultureInfo.InvariantCulture);
    }

    private static string FormatGridSlot(DateTime start, DateTime end)
    {
        return start.ToString("MMM d HH:mm", CultureInfo.InvariantCulture)
            + "-" + end.ToString("HH:mm", CultureInfo.InvariantCulture);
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
