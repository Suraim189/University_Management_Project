using System.Drawing;
using System.Globalization;
using System.Windows.Forms;
using CampusConnect.Forms.UI;
using CampusConnect.Models;
using CampusConnect.Services;
using CampusConnect.Utilities;

namespace CampusConnect.Forms;

/// <summary>
/// Role-aware complaint desk hosted inside <see cref="MainDashboard"/>.
/// Students submit and track their own complaints, Faculty process only their
/// assignments, and Admin accounts search all complaints and work through the
/// custom max-heap triage queue. All rules remain in <see cref="ComplaintService"/>.
/// </summary>
public sealed class ComplaintForm : Form
{
    private const int OuterPadding = 18;
    private const int CardGap = 12;
    private const int InputHeight = 38;
    private const int ActionWidth = 430;
    private const string GridDateFormat = "MMM d, yyyy HH:mm";

    private readonly ComplaintService _complaintService;
    private readonly LoginSession _session;
    private readonly bool _isStudent;
    private readonly bool _isFaculty;
    private readonly bool _isAdmin;

    private readonly CardPanel _listCard;
    private readonly Label _listTitleLabel;
    private readonly Label _listSubtitleLabel;
    private readonly RoundedTextBox _searchBox;
    private readonly ThemedComboBox _sortCombo;
    private readonly RoundedButton _directionButton;
    private readonly DataGridView _grid;

    private readonly CardPanel _actionCard;
    private readonly Label _actionTitleLabel;
    private readonly Label _actionHintLabel;
    private readonly MessageBanner _banner;
    private readonly ToolTip _messageToolTip;

    private readonly Label _categoryLabel;
    private readonly RoundedTextBox _categoryInput;
    private readonly Label _submissionDescriptionLabel;
    private readonly RoundedTextBox _submissionDescriptionInput;
    private readonly RoundedButton _submitButton;
    private readonly RoundedButton _clearSubmissionButton;

    private readonly Label _selectedSummaryLabel;
    private readonly Label _selectedDescriptionLabel;
    private readonly RoundedTextBox _selectedDescriptionInput;
    private readonly Label _priorityLabel;
    private readonly ThemedComboBox _priorityCombo;
    private readonly RoundedButton _setPriorityButton;
    private readonly Label _assigneeLabel;
    private readonly ThemedComboBox _assigneeCombo;
    private readonly RoundedButton _assignButton;
    private readonly Label _resolutionLabel;
    private readonly RoundedTextBox _resolutionInput;
    private readonly RoundedButton _startButton;
    private readonly RoundedButton _resolveButton;
    private readonly RoundedButton _closeButton;

    private readonly CardPanel _triageCard;
    private readonly Label _triageTitleLabel;
    private readonly Label _triageSubtitleLabel;
    private readonly DataGridView _triageGrid;

    private ComplaintProfile[] _complaints = Array.Empty<ComplaintProfile>();
    private ComplaintAssigneeOption[] _assignees =
        Array.Empty<ComplaintAssigneeOption>();
    private ComplaintProfile? _selectedComplaint;
    private string? _selectedComplaintId;
    private bool _descending = true;
    private bool _suppressEvents;
    private bool _ready;

    public ComplaintForm(
        ComplaintService complaintService,
        LoginSession session)
    {
        if (complaintService is null)
        {
            throw new ArgumentNullException(nameof(complaintService));
        }

        if (session is null)
        {
            throw new ArgumentNullException(nameof(session));
        }

        _complaintService = complaintService;
        _session = session;
        _isStudent = session.Role == Role.Student;
        _isFaculty = session.Role == Role.Faculty;
        _isAdmin = session.Role == Role.Admin;

        TopLevel = false;
        FormBorderStyle = FormBorderStyle.None;
        BackColor = Theme.Canvas;
        Font = Theme.FontBody;
        Size = new Size(1104, 748);
        MinimumSize = new Size(860, 560);

        _listCard = new CardPanel();
        _listTitleLabel = CreateLabel(
            ResolveListTitle(),
            Theme.FontHeading,
            Theme.TextPrimary);
        _listSubtitleLabel = CreateLabel(
            string.Empty,
            Theme.FontSmall,
            Theme.TextSecondary);
        _searchBox = new RoundedTextBox();
        _sortCombo = new ThemedComboBox();
        _directionButton = new RoundedButton();
        _grid = DataGridStyle.CreateGrid();

        _actionCard = new CardPanel();
        _actionTitleLabel = CreateLabel(
            ResolveActionTitle(),
            Theme.FontHeading,
            Theme.TextPrimary);
        _actionHintLabel = CreateLabel(
            ResolveActionHint(),
            Theme.FontSmall,
            Theme.TextSecondary);
        _banner = new MessageBanner();
        _messageToolTip = new ToolTip();

        _categoryLabel = CreateFieldLabel("Category");
        _categoryInput = new RoundedTextBox();
        _submissionDescriptionLabel = CreateFieldLabel("Description");
        _submissionDescriptionInput = new RoundedTextBox();
        _submitButton = new RoundedButton();
        _clearSubmissionButton = new RoundedButton();

        _selectedSummaryLabel = CreateLabel(
            "Select a complaint from the table.",
            Theme.FontSmallBold,
            Theme.TextPrimary);
        _selectedDescriptionLabel = CreateFieldLabel("Complaint description");
        _selectedDescriptionInput = new RoundedTextBox();
        _priorityLabel = CreateFieldLabel("Priority");
        _priorityCombo = new ThemedComboBox();
        _setPriorityButton = new RoundedButton();
        _assigneeLabel = CreateFieldLabel("Assign or reassign active Faculty");
        _assigneeCombo = new ThemedComboBox();
        _assignButton = new RoundedButton();
        _resolutionLabel = CreateFieldLabel("Resolution note");
        _resolutionInput = new RoundedTextBox();
        _startButton = new RoundedButton();
        _resolveButton = new RoundedButton();
        _closeButton = new RoundedButton();

        _triageCard = new CardPanel();
        _triageTitleLabel = CreateLabel(
            "Priority triage queue",
            Theme.FontHeading,
            Theme.TextPrimary);
        _triageSubtitleLabel = CreateLabel(
            string.Empty,
            Theme.FontSmall,
            Theme.TextSecondary);
        _triageGrid = DataGridStyle.CreateGrid();

        BuildListCard();
        BuildActionCard();
        BuildTriageCard();
        Controls.Add(_listCard);
        Controls.Add(_actionCard);
        Controls.Add(_triageCard);

        ConfigureRoleControls();
        ConfigureMultilineInputs();
        LayoutContent();
        LoadAssigneeOptions();
        ReloadComplaints(selectFirstWhenIdle: true);
        ReloadTriageQueue();
        RefreshActionControls();
        AttachEvents();
        _ready = true;
    }

    /// <summary>Raised after a complaint mutation is saved successfully.</summary>
    public event EventHandler? DataChanged;

    protected override void OnResize(EventArgs e)
    {
        base.OnResize(e);
        LayoutContent();
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            _messageToolTip.Dispose();
        }

        base.Dispose(disposing);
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

    private string ResolveListTitle()
    {
        if (_isStudent)
        {
            return "My complaints";
        }

        if (_isFaculty)
        {
            return "Assigned complaints";
        }

        return "All complaints";
    }

    private string ResolveActionTitle()
    {
        if (_isStudent)
        {
            return "Submit a complaint";
        }

        if (_isFaculty)
        {
            return "Process assignment";
        }

        return "Complaint controls";
    }

    private string ResolveActionHint()
    {
        if (_isStudent)
        {
            return "New complaints start Medium, Open and unassigned.";
        }

        if (_isFaculty)
        {
            return "Start Assigned work, then resolve InProgress work.";
        }

        return "Assign, reprioritise and progress the selected complaint.";
    }

    private void BuildListCard()
    {
        _listCard.SurfaceColor = Theme.Surface;
        _listCard.CornerRadius = 14;

        _searchBox.PlaceholderText =
            "Search ID, category, description, user, status or assignee...";
        _searchBox.MaxLength = 120;

        _sortCombo.Items.Add("Complaint ID");
        _sortCombo.Items.Add("Created at");
        _sortCombo.Items.Add("Category");
        _sortCombo.Items.Add("Priority");
        _sortCombo.Items.Add("Status");
        _sortCombo.Items.Add("Submitted by");
        _sortCombo.Items.Add("Assigned to");
        _sortCombo.SelectedIndex = (int)ComplaintSortField.CreatedAt;

        _directionButton.ButtonStyle = ButtonStyle.Secondary;
        _directionButton.Font = Theme.FontSmallBold;
        _directionButton.Text = "Descending";

        DataGridStyle.AddTextColumn(_grid, "ComplaintId", "ID", 70F, 66);
        DataGridStyle.AddTextColumn(_grid, "SubmittedBy", "Submitted by", 92F, 82);
        DataGridStyle.AddTextColumn(_grid, "Category", "Category", 75F, 68);
        DataGridStyle.AddTextColumn(_grid, "Priority", "Priority", 58F, 55);
        DataGridStyle.AddTextColumn(_grid, "Status", "Status", 70F, 65);
        DataGridStyle.AddTextColumn(_grid, "AssignedTo", "Assigned to", 102F, 88);
        DataGridStyle.AddTextColumn(_grid, "CreatedAt", "Created", 96F, 88);

        _grid.DefaultCellStyle.Padding = new Padding(5, 0, 3, 0);
        _grid.ColumnHeadersDefaultCellStyle.Padding = new Padding(5, 0, 3, 0);
        _grid.Columns["SubmittedBy"].Visible = !_isStudent;

        _listCard.Controls.Add(_listTitleLabel);
        _listCard.Controls.Add(_listSubtitleLabel);
        _listCard.Controls.Add(_searchBox);
        _listCard.Controls.Add(_sortCombo);
        _listCard.Controls.Add(_directionButton);
        _listCard.Controls.Add(_grid);
    }

    private void BuildActionCard()
    {
        _actionCard.SurfaceColor = Theme.Surface;
        _actionCard.CornerRadius = 14;
        _banner.Height = 40;

        _categoryInput.PlaceholderText = "e.g. Electrical, IT, Plumbing";
        _categoryInput.MaxLength = 100;
        _submissionDescriptionInput.PlaceholderText =
            "Describe the maintenance issue and where it occurred";
        _submissionDescriptionInput.MaxLength = 1000;

        _submitButton.ButtonStyle = ButtonStyle.Primary;
        _submitButton.Font = Theme.FontSmallBold;
        _submitButton.Text = "Submit complaint";

        _clearSubmissionButton.ButtonStyle = ButtonStyle.Secondary;
        _clearSubmissionButton.Font = Theme.FontSmallBold;
        _clearSubmissionButton.Text = "Clear";

        _selectedDescriptionInput.InnerTextBox.ReadOnly = true;
        _selectedDescriptionInput.InnerTextBox.BackColor = Theme.Surface;

        _priorityCombo.Items.Add("Low");
        _priorityCombo.Items.Add("Medium");
        _priorityCombo.Items.Add("High");
        _priorityCombo.Items.Add("Critical");
        _priorityCombo.SelectedIndex = 1;

        _setPriorityButton.ButtonStyle = ButtonStyle.Secondary;
        _setPriorityButton.Font = Theme.FontSmallBold;
        _setPriorityButton.Text = "Set priority";

        _assignButton.ButtonStyle = ButtonStyle.Primary;
        _assignButton.Font = Theme.FontSmallBold;
        _assignButton.Text = "Assign";

        _resolutionInput.PlaceholderText =
            "Required when resolving; saved in activity history";
        _resolutionInput.MaxLength = 500;

        _startButton.ButtonStyle = ButtonStyle.Secondary;
        _startButton.Font = Theme.FontSmallBold;
        _startButton.Text = "Start";

        _resolveButton.ButtonStyle = ButtonStyle.Primary;
        _resolveButton.Font = Theme.FontSmallBold;
        _resolveButton.Text = "Resolve";

        _closeButton.ButtonStyle = ButtonStyle.Secondary;
        _closeButton.Font = Theme.FontSmallBold;
        _closeButton.Text = "Close";

        _actionCard.Controls.Add(_actionTitleLabel);
        _actionCard.Controls.Add(_actionHintLabel);
        _actionCard.Controls.Add(_banner);
        _actionCard.Controls.Add(_categoryLabel);
        _actionCard.Controls.Add(_categoryInput);
        _actionCard.Controls.Add(_submissionDescriptionLabel);
        _actionCard.Controls.Add(_submissionDescriptionInput);
        _actionCard.Controls.Add(_submitButton);
        _actionCard.Controls.Add(_clearSubmissionButton);
        _actionCard.Controls.Add(_selectedSummaryLabel);
        _actionCard.Controls.Add(_selectedDescriptionLabel);
        _actionCard.Controls.Add(_selectedDescriptionInput);
        _actionCard.Controls.Add(_priorityLabel);
        _actionCard.Controls.Add(_priorityCombo);
        _actionCard.Controls.Add(_setPriorityButton);
        _actionCard.Controls.Add(_assigneeLabel);
        _actionCard.Controls.Add(_assigneeCombo);
        _actionCard.Controls.Add(_assignButton);
        _actionCard.Controls.Add(_resolutionLabel);
        _actionCard.Controls.Add(_resolutionInput);
        _actionCard.Controls.Add(_startButton);
        _actionCard.Controls.Add(_resolveButton);
        _actionCard.Controls.Add(_closeButton);
    }

    private void BuildTriageCard()
    {
        _triageCard.SurfaceColor = Theme.Surface;
        _triageCard.CornerRadius = 14;

        DataGridStyle.AddTextColumn(_triageGrid, "Position", "#", 24F, 28);
        DataGridStyle.AddTextColumn(_triageGrid, "ComplaintId", "ID", 65F, 62);
        DataGridStyle.AddTextColumn(_triageGrid, "Priority", "Priority", 55F, 54);
        DataGridStyle.AddTextColumn(_triageGrid, "CreatedAt", "Created", 82F, 78);
        DataGridStyle.AddTextColumn(_triageGrid, "Category", "Category", 88F, 74);

        _triageGrid.DefaultCellStyle.Font = Theme.FontTiny;
        _triageGrid.ColumnHeadersDefaultCellStyle.Font = Theme.FontTiny;
        _triageGrid.DefaultCellStyle.Padding = new Padding(4, 0, 2, 0);
        _triageGrid.ColumnHeadersDefaultCellStyle.Padding = new Padding(4, 0, 2, 0);

        _triageCard.Controls.Add(_triageTitleLabel);
        _triageCard.Controls.Add(_triageSubtitleLabel);
        _triageCard.Controls.Add(_triageGrid);
    }

    private void ConfigureRoleControls()
    {
        bool showSubmission = _isStudent;
        bool showProcessing = _isFaculty || _isAdmin;

        _categoryLabel.Visible = showSubmission;
        _categoryInput.Visible = showSubmission;
        _submissionDescriptionLabel.Visible = showSubmission;
        _submissionDescriptionInput.Visible = showSubmission;
        _submitButton.Visible = showSubmission;
        _clearSubmissionButton.Visible = showSubmission;

        _selectedSummaryLabel.Visible = showProcessing;
        _selectedDescriptionLabel.Visible = showProcessing;
        _selectedDescriptionInput.Visible = showProcessing;
        _resolutionLabel.Visible = showProcessing;
        _resolutionInput.Visible = showProcessing;
        _startButton.Visible = showProcessing;
        _resolveButton.Visible = showProcessing;

        _priorityLabel.Visible = _isAdmin;
        _priorityCombo.Visible = _isAdmin;
        _setPriorityButton.Visible = _isAdmin;
        _assigneeLabel.Visible = _isAdmin;
        _assigneeCombo.Visible = _isAdmin;
        _assignButton.Visible = _isAdmin;
        _closeButton.Visible = _isAdmin;
        _triageCard.Visible = _isAdmin;
    }

    private void ConfigureMultilineInputs()
    {
        ConfigureMultilineInput(_submissionDescriptionInput, readOnly: false);
        ConfigureMultilineInput(_selectedDescriptionInput, readOnly: true);
        ConfigureMultilineInput(_resolutionInput, readOnly: false);
    }

    private static void ConfigureMultilineInput(
        RoundedTextBox input,
        bool readOnly)
    {
        input.InnerTextBox.Multiline = true;
        input.InnerTextBox.AcceptsReturn = !readOnly;
        input.InnerTextBox.ScrollBars = ScrollBars.Vertical;
        input.InnerTextBox.ReadOnly = readOnly;
        input.InnerTextBox.BackColor = Theme.Surface;
    }

    private void LayoutContent()
    {
        if (_listCard is null || _actionCard is null || _triageCard is null)
        {
            return;
        }

        int width = Math.Max(680, ClientSize.Width);
        int height = Math.Max(460, ClientSize.Height);
        int rightWidth = Math.Min(ActionWidth, Math.Max(350, width * 39 / 100));
        int listWidth = Math.Max(
            300,
            width - (OuterPadding * 2) - CardGap - rightWidth);
        int contentHeight = height - (OuterPadding * 2);
        int rightX = OuterPadding + listWidth + CardGap;

        _listCard.SetBounds(OuterPadding, OuterPadding, listWidth, contentHeight);

        if (_isAdmin)
        {
            int desiredActionHeight = 420;
            int actionHeight = Math.Min(
                desiredActionHeight,
                Math.Max(398, contentHeight - CardGap - 90));
            int triageHeight = Math.Max(
                78,
                contentHeight - actionHeight - CardGap);
            _actionCard.SetBounds(
                rightX,
                OuterPadding,
                rightWidth,
                actionHeight);
            _triageCard.SetBounds(
                rightX,
                OuterPadding + actionHeight + CardGap,
                rightWidth,
                triageHeight);
        }
        else
        {
            _actionCard.SetBounds(
                rightX,
                OuterPadding,
                rightWidth,
                contentHeight);
        }

        LayoutListCard();
        LayoutActionCard();

        if (_isAdmin)
        {
            LayoutTriageCard();
        }
    }

    private void LayoutListCard()
    {
        int innerWidth = Math.Max(220, _listCard.Width - 40);
        _listTitleLabel.SetBounds(20, 16, innerWidth, 24);
        _listSubtitleLabel.SetBounds(20, 42, innerWidth, 20);

        int toolbarY = 68;
        int directionWidth = 94;
        int sortWidth = Math.Min(132, Math.Max(100, innerWidth / 4));
        int searchWidth = Math.Max(
            100,
            innerWidth - sortWidth - directionWidth - 16);

        _searchBox.SetBounds(20, toolbarY, searchWidth, InputHeight);
        _sortCombo.SetBounds(
            20 + searchWidth + 8,
            toolbarY + 3,
            sortWidth,
            30);
        _directionButton.SetBounds(
            20 + searchWidth + sortWidth + 16,
            toolbarY,
            directionWidth,
            InputHeight);

        int gridTop = toolbarY + InputHeight + 12;
        int gridHeight = Math.Max(80, _listCard.Height - gridTop - 20);
        _grid.SetBounds(20, gridTop, innerWidth, gridHeight);
    }

    private void LayoutActionCard()
    {
        int innerWidth = Math.Max(260, _actionCard.Width - 40);
        _actionTitleLabel.SetBounds(20, 14, innerWidth, 24);
        _actionHintLabel.SetBounds(20, 40, innerWidth, 18);
        _banner.SetBounds(20, 58, innerWidth, 40);

        if (_isStudent)
        {
            LayoutSubmissionControls(innerWidth);
            return;
        }

        if (_isAdmin)
        {
            LayoutAdminControls(innerWidth);
            return;
        }

        LayoutFacultyControls(innerWidth);
    }

    private void LayoutSubmissionControls(int innerWidth)
    {
        int leftX = 20;
        int rowY = 112;

        _categoryLabel.Location = new Point(leftX, rowY);
        _categoryInput.SetBounds(leftX, rowY + 18, innerWidth, InputHeight);
        rowY += 68;

        _submissionDescriptionLabel.Location = new Point(leftX, rowY);
        SetMultilineBounds(
            _submissionDescriptionInput,
            leftX,
            rowY + 18,
            innerWidth,
            150);
        rowY += 180;

        int gap = 10;
        int buttonWidth = Math.Max(100, (innerWidth - gap) / 2);
        _submitButton.SetBounds(leftX, rowY, buttonWidth, InputHeight);
        _clearSubmissionButton.SetBounds(
            leftX + buttonWidth + gap,
            rowY,
            buttonWidth,
            InputHeight);
    }

    private void LayoutFacultyControls(int innerWidth)
    {
        int leftX = 20;
        _selectedSummaryLabel.SetBounds(leftX, 106, innerWidth, 38);
        _selectedDescriptionLabel.Location = new Point(leftX, 148);
        SetMultilineBounds(
            _selectedDescriptionInput,
            leftX,
            166,
            innerWidth,
            92);

        _resolutionLabel.Location = new Point(leftX, 272);
        SetMultilineBounds(
            _resolutionInput,
            leftX,
            290,
            innerWidth,
            96);

        int gap = 10;
        int buttonWidth = Math.Max(100, (innerWidth - gap) / 2);
        _startButton.SetBounds(leftX, 400, buttonWidth, InputHeight);
        _resolveButton.SetBounds(
            leftX + buttonWidth + gap,
            400,
            buttonWidth,
            InputHeight);
    }

    private void LayoutAdminControls(int innerWidth)
    {
        int leftX = 20;
        int buttonWidth = 104;
        int inputWidth = Math.Max(120, innerWidth - buttonWidth - 8);

        _selectedSummaryLabel.SetBounds(leftX, 101, innerWidth, 32);
        _selectedDescriptionLabel.Location = new Point(leftX, 134);
        SetMultilineBounds(
            _selectedDescriptionInput,
            leftX,
            151,
            innerWidth,
            45);

        _priorityLabel.Location = new Point(leftX, 200);
        _priorityCombo.SetBounds(leftX, 217, inputWidth, 29);
        _setPriorityButton.SetBounds(
            leftX + inputWidth + 8,
            215,
            buttonWidth,
            33);

        _assigneeLabel.Location = new Point(leftX, 250);
        _assigneeCombo.SetBounds(leftX, 267, inputWidth, 29);
        _assignButton.SetBounds(
            leftX + inputWidth + 8,
            265,
            buttonWidth,
            33);

        _resolutionLabel.Location = new Point(leftX, 300);
        SetMultilineBounds(
            _resolutionInput,
            leftX,
            317,
            innerWidth,
            44);

        int gap = 6;
        int actionWidth = Math.Max(72, (innerWidth - (gap * 2)) / 3);
        _startButton.SetBounds(leftX, 366, actionWidth, 32);
        _resolveButton.SetBounds(
            leftX + actionWidth + gap,
            366,
            actionWidth,
            32);
        _closeButton.SetBounds(
            leftX + ((actionWidth + gap) * 2),
            366,
            actionWidth,
            32);
    }

    private static void SetMultilineBounds(
        RoundedTextBox input,
        int x,
        int y,
        int width,
        int height)
    {
        input.SetBounds(x, y, width, height);
        input.InnerTextBox.SetBounds(
            14,
            8,
            Math.Max(20, width - 28),
            Math.Max(20, height - 16));
    }

    private void LayoutTriageCard()
    {
        int innerWidth = Math.Max(240, _triageCard.Width - 40);
        _triageTitleLabel.SetBounds(20, 12, innerWidth, 24);
        _triageSubtitleLabel.SetBounds(20, 36, innerWidth, 18);
        int gridTop = 57;
        _triageGrid.SetBounds(
            20,
            gridTop,
            innerWidth,
            Math.Max(28, _triageCard.Height - gridTop - 14));
    }

    private void AttachEvents()
    {
        _searchBox.InnerTextBox.TextChanged += SearchBox_TextChanged;
        _sortCombo.SelectedIndexChanged += SortCombo_SelectedIndexChanged;
        _directionButton.Click += DirectionButton_Click;
        _grid.SelectionChanged += Grid_SelectionChanged;
        _submitButton.Click += SubmitButton_Click;
        _clearSubmissionButton.Click += ClearSubmissionButton_Click;
        _setPriorityButton.Click += SetPriorityButton_Click;
        _assignButton.Click += AssignButton_Click;
        _startButton.Click += StartButton_Click;
        _resolveButton.Click += ResolveButton_Click;
        _closeButton.Click += CloseButton_Click;
        _triageGrid.SelectionChanged += TriageGrid_SelectionChanged;
    }

    private void LoadAssigneeOptions()
    {
        if (!_isAdmin)
        {
            return;
        }

        try
        {
            _assignees = _complaintService.GetActiveFacultyOptions(_session);
        }
        catch (Exception exception) when (IsExpectedServiceException(exception))
        {
            _assignees = Array.Empty<ComplaintAssigneeOption>();
            ShowBanner(BannerKind.Error, exception.Message);
        }

        _suppressEvents = true;
        _assigneeCombo.Items.Clear();

        for (int i = 0; i < _assignees.Length; i++)
        {
            _assigneeCombo.Items.Add(_assignees[i].DisplayName);
        }

        if (_assigneeCombo.Items.Count == 0)
        {
            _assigneeCombo.Items.Add("(No active Faculty accounts)");
        }

        _assigneeCombo.SelectedIndex = 0;
        _suppressEvents = false;
    }

    private void ReloadComplaints(bool selectFirstWhenIdle)
    {
        ComplaintSortField sortBy = (ComplaintSortField)Math.Max(
            0,
            _sortCombo.SelectedIndex);

        try
        {
            _complaints = _complaintService.GetComplaints(
                _session,
                _searchBox.InputText,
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

        for (int i = 0; i < _complaints.Length; i++)
        {
            ComplaintProfile complaint = _complaints[i];

            if (complaint.Status == ComplaintStatus.Open
                || complaint.Status == ComplaintStatus.Assigned
                || complaint.Status == ComplaintStatus.InProgress)
            {
                activeCount++;
            }

            int rowIndex = _grid.Rows.Add(
                complaint.ComplaintId,
                complaint.SubmittedByDisplayName,
                complaint.Category,
                complaint.Priority.ToString(),
                complaint.Status.ToString(),
                complaint.AssigneeDisplayName,
                FormatDate(complaint.CreatedAt));
            DataGridViewRow row = _grid.Rows[rowIndex];
            row.Tag = complaint.ComplaintId;
            row.Cells[0].ToolTipText = complaint.Description;
            row.Cells[1].ToolTipText = complaint.SubmittedByUserId;
            row.Cells[2].ToolTipText = complaint.Description;
            row.Cells[5].ToolTipText = complaint.AssignedTo is null
                ? "Unassigned"
                : "Stored assignee: " + complaint.AssignedTo;
            row.Cells[6].ToolTipText = complaint.CreatedAt.ToString(
                "yyyy-MM-dd HH:mm:ss",
                CultureInfo.InvariantCulture);

            if (complaint.Priority == Priority.Critical)
            {
                row.Cells[3].Style.ForeColor = Theme.Danger;
                row.Cells[3].Style.Font = Theme.FontSmallBold;
            }

            if (complaint.Status == ComplaintStatus.Resolved
                || complaint.Status == ComplaintStatus.Closed)
            {
                row.DefaultCellStyle.ForeColor = Theme.TextMuted;
            }
        }

        string scope = _isStudent
            ? "your submissions"
            : _isFaculty
                ? "assigned to you"
                : "all users";
        _listSubtitleLabel.Text = _complaints.Length + " complaint(s) shown  •  "
            + activeCount + " active  •  " + scope;

        string? targetId = _selectedComplaintId;

        if (targetId is null && selectFirstWhenIdle && _complaints.Length > 0)
        {
            targetId = _complaints[0].ComplaintId;
        }

        if (!SelectRowByComplaintId(targetId) && _complaints.Length > 0)
        {
            SelectRowByComplaintId(_complaints[0].ComplaintId);
        }
        else if (_complaints.Length == 0)
        {
            ClearSelectedComplaint();
        }

        _suppressEvents = false;
        RefreshActionControls();
    }

    private bool SelectRowByComplaintId(string? complaintId)
    {
        _grid.ClearSelection();

        if (complaintId is null)
        {
            return false;
        }

        for (int i = 0; i < _grid.Rows.Count; i++)
        {
            DataGridViewRow row = _grid.Rows[i];

            if (row.Tag is string rowId && rowId == complaintId)
            {
                _grid.CurrentCell = row.Cells[0];
                row.Selected = true;
                ComplaintProfile? complaint = FindComplaintInCurrentList(complaintId);

                if (complaint is not null)
                {
                    PopulateSelectedComplaint(complaint);
                }

                return true;
            }
        }

        return false;
    }

    private ComplaintProfile? FindComplaintInCurrentList(string complaintId)
    {
        for (int i = 0; i < _complaints.Length; i++)
        {
            if (_complaints[i].ComplaintId == complaintId)
            {
                return _complaints[i];
            }
        }

        return null;
    }

    private void PopulateSelectedComplaint(ComplaintProfile complaint)
    {
        bool selectionChanged = !string.Equals(
            _selectedComplaintId,
            complaint.ComplaintId,
            StringComparison.Ordinal);

        _selectedComplaint = complaint;
        _selectedComplaintId = complaint.ComplaintId;

        if (selectionChanged)
        {
            _resolutionInput.InputText = string.Empty;
        }

        _selectedSummaryLabel.Text = complaint.ComplaintId + "  •  "
            + complaint.Priority + "  •  " + complaint.Status + "\n"
            + complaint.Category + "  •  " + complaint.AssigneeDisplayName;
        _selectedDescriptionInput.InputText = complaint.Description;
        SelectPriority(complaint.Priority);
        SelectAssignee(complaint.AssignedFacultyUserId);
        RefreshActionControls();
    }

    private void ClearSelectedComplaint()
    {
        _selectedComplaint = null;
        _selectedComplaintId = null;
        _selectedSummaryLabel.Text = "Select a complaint from the table.";
        _selectedDescriptionInput.InputText = string.Empty;
        _resolutionInput.InputText = string.Empty;
        RefreshActionControls();
    }

    private void SelectPriority(Priority priority)
    {
        int index = (int)priority - 1;

        if (index >= 0 && index < _priorityCombo.Items.Count)
        {
            _priorityCombo.SelectedIndex = index;
        }
    }

    private void SelectAssignee(string? facultyUserId)
    {
        if (!_isAdmin || string.IsNullOrWhiteSpace(facultyUserId))
        {
            return;
        }

        for (int i = 0; i < _assignees.Length; i++)
        {
            if (_assignees[i].UserId == facultyUserId)
            {
                _assigneeCombo.SelectedIndex = i;
                return;
            }
        }
    }

    private void ReloadTriageQueue()
    {
        if (!_isAdmin)
        {
            return;
        }

        ComplaintProfile[] queue;

        try
        {
            queue = _complaintService.GetTriageQueue(_session);
        }
        catch (Exception exception) when (IsExpectedServiceException(exception))
        {
            _triageSubtitleLabel.Text = exception.Message;
            return;
        }

        _suppressEvents = true;
        _triageGrid.Rows.Clear();

        for (int i = 0; i < queue.Length; i++)
        {
            ComplaintProfile complaint = queue[i];
            int rowIndex = _triageGrid.Rows.Add(
                (i + 1).ToString(CultureInfo.InvariantCulture),
                complaint.ComplaintId,
                complaint.Priority.ToString(),
                FormatDate(complaint.CreatedAt),
                complaint.Category);
            DataGridViewRow row = _triageGrid.Rows[rowIndex];
            row.Tag = complaint.ComplaintId;
            row.Cells[0].ToolTipText = "Heap position " + (i + 1);
            row.Cells[1].ToolTipText = complaint.Description;
            row.Cells[4].ToolTipText = complaint.Description;

            if (complaint.Priority == Priority.Critical)
            {
                row.Cells[2].Style.ForeColor = Theme.Danger;
                row.Cells[2].Style.Font = Theme.FontTiny;
            }

            if (_selectedComplaintId == complaint.ComplaintId)
            {
                _triageGrid.CurrentCell = row.Cells[0];
                row.Selected = true;
            }
        }

        _triageSubtitleLabel.Text = queue.Length
            + " Open and unassigned  •  heap extraction order";
        _suppressEvents = false;
    }

    private void RefreshActionControls()
    {
        ComplaintProfile? complaint = _selectedComplaint;
        bool hasSelection = complaint is not null;
        bool active = hasSelection
            && (complaint!.Status == ComplaintStatus.Open
                || complaint.Status == ComplaintStatus.Assigned
                || complaint.Status == ComplaintStatus.InProgress);
        bool canStart = hasSelection
            && complaint!.Status == ComplaintStatus.Assigned;
        bool canResolve = hasSelection
            && complaint!.Status == ComplaintStatus.InProgress;
        bool canClose = hasSelection
            && complaint!.Status == ComplaintStatus.Resolved;

        _priorityCombo.Enabled = _isAdmin && active;
        _setPriorityButton.Enabled = _isAdmin && active;
        _assigneeCombo.Enabled = _isAdmin && active && _assignees.Length > 0;
        _assignButton.Enabled = _isAdmin && active && _assignees.Length > 0;
        _startButton.Enabled = (_isAdmin || _isFaculty) && canStart;
        _resolveButton.Enabled = (_isAdmin || _isFaculty) && canResolve;
        _closeButton.Enabled = _isAdmin && canClose;
        _resolutionInput.Enabled = (_isAdmin || _isFaculty) && canResolve;
    }

    private void SearchBox_TextChanged(object? sender, EventArgs e)
    {
        if (!_ready || _suppressEvents)
        {
            return;
        }

        ReloadComplaints(selectFirstWhenIdle: true);
    }

    private void SortCombo_SelectedIndexChanged(object? sender, EventArgs e)
    {
        if (!_ready || _suppressEvents)
        {
            return;
        }

        ReloadComplaints(selectFirstWhenIdle: true);
    }

    private void DirectionButton_Click(object? sender, EventArgs e)
    {
        _descending = !_descending;
        _directionButton.Text = _descending ? "Descending" : "Ascending";
        ReloadComplaints(selectFirstWhenIdle: true);
    }

    private void Grid_SelectionChanged(object? sender, EventArgs e)
    {
        if (!_ready || _suppressEvents || _grid.SelectedRows.Count == 0)
        {
            return;
        }

        if (_grid.SelectedRows[0].Tag is not string complaintId)
        {
            return;
        }

        ComplaintProfile? complaint = FindComplaintInCurrentList(complaintId);

        if (complaint is null)
        {
            return;
        }

        PopulateSelectedComplaint(complaint);
        HideBanner();
    }

    private void TriageGrid_SelectionChanged(object? sender, EventArgs e)
    {
        if (!_ready || _suppressEvents || _triageGrid.SelectedRows.Count == 0)
        {
            return;
        }

        if (_triageGrid.SelectedRows[0].Tag is not string complaintId)
        {
            return;
        }

        try
        {
            ComplaintProfile? complaint = _complaintService.FindByComplaintId(
                _session,
                complaintId);

            if (complaint is null)
            {
                return;
            }

            _suppressEvents = true;
            SelectRowByComplaintId(complaintId);
            _suppressEvents = false;
            PopulateSelectedComplaint(complaint);
            HideBanner();
        }
        catch (Exception exception) when (IsExpectedServiceException(exception))
        {
            _suppressEvents = false;
            ShowBanner(BannerKind.Error, exception.Message);
        }
    }

    private void SubmitButton_Click(object? sender, EventArgs e)
    {
        if (!_isStudent)
        {
            return;
        }

        HideBanner();
        ComplaintCreateRequest request = new ComplaintCreateRequest();
        request.Category = _categoryInput.InputText;
        request.Description = _submissionDescriptionInput.InputText;

        try
        {
            ComplaintProfile created = _complaintService.SubmitComplaint(
                _session,
                request);
            _categoryInput.InputText = string.Empty;
            _submissionDescriptionInput.InputText = string.Empty;
            ReloadAfterMutation(created);
            ShowBanner(
                BannerKind.Success,
                "Submitted " + created.ComplaintId
                    + " with Medium priority. Track its status in the table.");
            RaiseDataChanged();
        }
        catch (Exception exception) when (IsExpectedServiceException(exception))
        {
            ShowBanner(BannerKind.Error, exception.Message);
            FocusField(GetExceptionFieldName(exception));
        }
    }

    private void ClearSubmissionButton_Click(object? sender, EventArgs e)
    {
        _categoryInput.InputText = string.Empty;
        _submissionDescriptionInput.InputText = string.Empty;
        HideBanner();
        FocusInput(_categoryInput);
    }

    private void SetPriorityButton_Click(object? sender, EventArgs e)
    {
        if (!_isAdmin || _selectedComplaintId is null)
        {
            return;
        }

        HideBanner();

        try
        {
            Priority priority = GetSelectedPriority();
            ComplaintProfile updated = _complaintService.SetComplaintPriority(
                _session,
                _selectedComplaintId,
                priority);
            ReloadAfterMutation(updated);
            ShowBanner(
                BannerKind.Success,
                "Set " + updated.ComplaintId + " priority to "
                    + updated.Priority + ".");
            RaiseDataChanged();
        }
        catch (Exception exception) when (IsExpectedServiceException(exception))
        {
            ShowBanner(BannerKind.Error, exception.Message);
            FocusField(GetExceptionFieldName(exception));
        }
    }

    private void AssignButton_Click(object? sender, EventArgs e)
    {
        if (!_isAdmin || _selectedComplaintId is null)
        {
            return;
        }

        int selectedIndex = _assigneeCombo.SelectedIndex;

        if (selectedIndex < 0 || selectedIndex >= _assignees.Length)
        {
            ShowBanner(BannerKind.Error, "Select an active Faculty account.");
            _assigneeCombo.Focus();
            return;
        }

        HideBanner();

        try
        {
            ComplaintAssigneeOption assignee = _assignees[selectedIndex];
            ComplaintProfile updated = _complaintService.AssignComplaint(
                _session,
                _selectedComplaintId,
                assignee.UserId);
            ReloadAfterMutation(updated);
            ShowBanner(
                BannerKind.Success,
                "Assigned " + updated.ComplaintId + " to "
                    + updated.AssigneeDisplayName + ".");
            RaiseDataChanged();
        }
        catch (Exception exception) when (IsExpectedServiceException(exception))
        {
            ShowBanner(BannerKind.Error, exception.Message);
            FocusField(GetExceptionFieldName(exception));
        }
    }

    private void StartButton_Click(object? sender, EventArgs e)
    {
        if ((!_isAdmin && !_isFaculty) || _selectedComplaintId is null)
        {
            return;
        }

        HideBanner();

        try
        {
            ComplaintProfile updated = _complaintService.StartComplaint(
                _session,
                _selectedComplaintId);
            ReloadAfterMutation(updated);
            ShowBanner(
                BannerKind.Success,
                "Started " + updated.ComplaintId + ". Status is now InProgress.");
            RaiseDataChanged();
        }
        catch (Exception exception) when (IsExpectedServiceException(exception))
        {
            ShowBanner(BannerKind.Error, exception.Message);
        }
    }

    private void ResolveButton_Click(object? sender, EventArgs e)
    {
        if ((!_isAdmin && !_isFaculty) || _selectedComplaintId is null)
        {
            return;
        }

        HideBanner();

        try
        {
            ComplaintProfile updated = _complaintService.ResolveComplaint(
                _session,
                _selectedComplaintId,
                _resolutionInput.InputText);
            _resolutionInput.InputText = string.Empty;
            ReloadAfterMutation(updated);
            ShowBanner(
                BannerKind.Success,
                "Resolved " + updated.ComplaintId
                    + ". The resolution note was saved to activity history.");
            RaiseDataChanged();
        }
        catch (Exception exception) when (IsExpectedServiceException(exception))
        {
            ShowBanner(BannerKind.Error, exception.Message);
            FocusField(GetExceptionFieldName(exception));
        }
    }

    private void CloseButton_Click(object? sender, EventArgs e)
    {
        if (!_isAdmin || _selectedComplaintId is null)
        {
            return;
        }

        HideBanner();

        try
        {
            ComplaintProfile updated = _complaintService.CloseComplaint(
                _session,
                _selectedComplaintId);
            ReloadAfterMutation(updated);
            ShowBanner(
                BannerKind.Success,
                "Closed " + updated.ComplaintId + ".");
            RaiseDataChanged();
        }
        catch (Exception exception) when (IsExpectedServiceException(exception))
        {
            ShowBanner(BannerKind.Error, exception.Message);
        }
    }

    private void ReloadAfterMutation(ComplaintProfile complaint)
    {
        _selectedComplaintId = complaint.ComplaintId;
        _selectedComplaint = complaint;
        _suppressEvents = true;
        ReloadComplaints(selectFirstWhenIdle: true);
        ReloadTriageQueue();
        _suppressEvents = false;
        RefreshActionControls();
    }

    private Priority GetSelectedPriority()
    {
        switch (_priorityCombo.SelectedIndex)
        {
            case 0:
                return Priority.Low;
            case 1:
                return Priority.Medium;
            case 2:
                return Priority.High;
            case 3:
                return Priority.Critical;
            default:
                throw new ValidationException(
                    "Priority",
                    "Select a complaint priority.");
        }
    }

    private void FocusField(string? fieldName)
    {
        switch (fieldName)
        {
            case "Category":
                FocusInput(_categoryInput);
                break;
            case "Description":
                FocusInput(_submissionDescriptionInput);
                break;
            case "Priority":
                _priorityCombo.Focus();
                break;
            case "AssignedTo":
                _assigneeCombo.Focus();
                break;
            case "ResolutionNote":
                FocusInput(_resolutionInput);
                break;
        }
    }

    private static void FocusInput(RoundedTextBox input)
    {
        input.InnerTextBox.Focus();
        input.InnerTextBox.SelectAll();
    }

    private static string FormatDate(DateTime value)
    {
        return value.ToString(GridDateFormat, CultureInfo.InvariantCulture);
    }

    private static string? GetExceptionFieldName(Exception exception)
    {
        if (exception is ValidationException validationException)
        {
            return validationException.FieldName;
        }

        return null;
    }

    private static bool IsExpectedServiceException(Exception exception)
    {
        return exception is ValidationException
            || exception is NotFoundException
            || exception is ConflictException
            || exception is AuthorizationException
            || exception is StorageException;
    }

    private void ShowBanner(BannerKind kind, string message)
    {
        _banner.Kind = kind;
        _banner.Message = message;
        _messageToolTip.SetToolTip(_banner, message);
        _banner.Invalidate();
    }

    private void HideBanner()
    {
        _banner.Message = string.Empty;
        _messageToolTip.SetToolTip(_banner, string.Empty);
    }

    private void RaiseDataChanged()
    {
        DataChanged?.Invoke(this, EventArgs.Empty);
    }
}
