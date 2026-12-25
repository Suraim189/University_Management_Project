using System.Globalization;
using CampusConnect.Algorithms;
using CampusConnect.DataAccess;
using CampusConnect.DataStructures;
using CampusConnect.Models;
using CampusConnect.Utilities;

namespace CampusConnect.Services;

/// <summary>
/// Complaint submission, role-scoped visibility, Admin triage, assignment and
/// lifecycle rules. The authoritative linked list and ComplaintId hash stay in
/// sync with a derived max heap containing only Open, unassigned complaints.
/// </summary>
public sealed class ComplaintService
{
    private const string ComplaintPrefix = "CMP";

    private readonly CampusDataStore _store;
    private readonly AuthorizationService _authorization;
    private readonly CustomMaxHeap<Complaint> _triageHeap;

    public ComplaintService(CampusDataStore store, AuthorizationService authorization)
    {
        if (store is null)
        {
            throw new ArgumentNullException(nameof(store));
        }

        if (authorization is null)
        {
            throw new ArgumentNullException(nameof(authorization));
        }

        _store = store;
        _authorization = authorization;
        _triageHeap = new CustomMaxHeap<Complaint>(new ComplaintTriageComparer());
        RebuildTriageHeap();
    }

    /// <summary>
    /// Returns searchable profile copies within the caller's role scope:
    /// Students see their submissions, Faculty see their assignments and Admin
    /// accounts see every complaint. Complexity: O(n log n) after filtering.
    /// </summary>
    public ComplaintProfile[] GetComplaints(
        LoginSession? session,
        string? searchText,
        ComplaintSortField sortBy,
        bool descending)
    {
        _authorization.RequireAuthenticated(session);
        ValidationHelper.RequireEnum(sortBy, "SortBy");

        string trimmedSearch = searchText is null ? string.Empty : searchText.Trim();

        if (trimmedSearch.Length > 0
            && _store.ComplaintsById.TryGet(trimmedSearch, out Complaint exact)
            && CanViewComplaint(session!, exact))
        {
            return new ComplaintProfile[] { CreateProfile(exact) };
        }

        Complaint[] complaints = _store.Complaints.ToArray();
        CustomLinkedList<ComplaintProfile> visible =
            new CustomLinkedList<ComplaintProfile>();

        for (int i = 0; i < complaints.Length; i++)
        {
            Complaint complaint = complaints[i];

            if (!CanViewComplaint(session!, complaint))
            {
                continue;
            }

            ComplaintProfile profile = CreateProfile(complaint);

            if (trimmedSearch.Length == 0 || MatchesSearch(profile, trimmedSearch))
            {
                visible.AddLast(profile);
            }
        }

        ComplaintProfile[] result = visible.ToArray();
        SortAlgorithms.MergeSort(
            result,
            new ComplaintProfileComparer(sortBy, descending));
        return result;
    }

    /// <summary>
    /// Finds one complaint through the ComplaintId hash. A complaint outside
    /// the caller's role scope is deliberately returned as null. Average O(1).
    /// </summary>
    public ComplaintProfile? FindByComplaintId(
        LoginSession? session,
        string? complaintId)
    {
        _authorization.RequireAuthenticated(session);

        string key = ValidationHelper.RequireText(
            complaintId,
            "ComplaintId",
            maxLength: 40);

        if (!_store.ComplaintsById.TryGet(key, out Complaint complaint))
        {
            return null;
        }

        if (!CanViewComplaint(session!, complaint))
        {
            return null;
        }

        return CreateProfile(complaint);
    }

    /// <summary>
    /// Returns Open, unassigned complaints in max-heap processing order:
    /// highest priority, earliest creation time, then ordinal ComplaintId.
    /// A temporary heap is drained because a heap array is not fully sorted.
    /// </summary>
    public ComplaintProfile[] GetTriageQueue(LoginSession? session)
    {
        _authorization.RequireRole(session, Role.Admin);

        // Rebuilding also protects this derived view if startup data was
        // reloaded while the singleton service remained alive.
        RebuildTriageHeap();
        Complaint[] heapItems = _triageHeap.ToArray();

        if (heapItems.Length == 0)
        {
            return Array.Empty<ComplaintProfile>();
        }

        CustomMaxHeap<Complaint> temporaryHeap = new CustomMaxHeap<Complaint>(
            new ComplaintTriageComparer(),
            Math.Max(4, heapItems.Length));

        for (int i = 0; i < heapItems.Length; i++)
        {
            temporaryHeap.Insert(heapItems[i]);
        }

        ComplaintProfile[] ordered = new ComplaintProfile[temporaryHeap.Count];
        int targetIndex = 0;

        while (!temporaryHeap.IsEmpty)
        {
            Complaint complaint = temporaryHeap.Extract();
            ordered[targetIndex] = CreateProfile(complaint);
            targetIndex++;
        }

        return ordered;
    }

    /// <summary>Returns active Faculty choices for Admin assignment controls.</summary>
    public ComplaintAssigneeOption[] GetActiveFacultyOptions(LoginSession? session)
    {
        _authorization.RequireRole(session, Role.Admin);

        Faculty[] facultyMembers = _store.FacultyMembers.ToArray();
        CustomLinkedList<ComplaintAssigneeOption> active =
            new CustomLinkedList<ComplaintAssigneeOption>();

        for (int i = 0; i < facultyMembers.Length; i++)
        {
            Faculty faculty = facultyMembers[i];

            if (!_store.UsersById.TryGet(faculty.UserId, out User user))
            {
                continue;
            }

            if (user.Role != Role.Faculty || !user.IsActive)
            {
                continue;
            }

            ComplaintAssigneeOption option = new ComplaintAssigneeOption();
            option.UserId = faculty.UserId;
            option.FacultyId = faculty.FacultyId;
            option.FullName = faculty.FullName;
            option.Designation = faculty.Designation;
            option.DisplayName = BuildFacultyDisplayName(faculty);
            active.AddLast(option);
        }

        ComplaintAssigneeOption[] result = active.ToArray();
        SortAlgorithms.MergeSort(result, new AssigneeOptionComparer());
        return result;
    }

    /// <summary>
    /// Submits a Student complaint with service-owned initial values: Medium,
    /// Open, unassigned and the current local time.
    /// </summary>
    public ComplaintProfile SubmitComplaint(
        LoginSession? session,
        ComplaintCreateRequest request)
    {
        _authorization.RequireRole(session, Role.Student);

        if (request is null)
        {
            throw new ArgumentNullException(nameof(request));
        }

        string category = ValidationHelper.RequireText(
            request.Category,
            "Category",
            maxLength: 100);
        string description = ValidationHelper.RequireText(
            request.Description,
            "Description",
            maxLength: 1000);
        string complaintId = GenerateNextComplaintId();

        Complaint complaint = new Complaint
        {
            ComplaintId = complaintId,
            SubmittedByUserId = session!.UserId,
            Category = category,
            Description = description,
            Priority = Priority.Medium,
            Status = ComplaintStatus.Open,
            AssignedTo = null,
            CreatedAt = DateTime.Now
        };

        _store.Complaints.AddLast(complaint);
        RebuildComplaintViews();

        try
        {
            SaveComplaintFile();
            ActivityLogger.Append(
                _store,
                session.UserId,
                "ComplaintSubmitted",
                "Submitted complaint " + complaint.ComplaintId + " in category "
                    + complaint.Category + ".");
        }
        catch (StorageException exception)
        {
            _store.Complaints.Remove(complaint);
            RebuildComplaintViews();
            RestoreComplaintFile(exception);
            throw;
        }

        return CreateProfile(complaint);
    }

    /// <summary>Changes priority on an active complaint. Admin only.</summary>
    public ComplaintProfile SetComplaintPriority(
        LoginSession? session,
        string? complaintId,
        Priority priority)
    {
        _authorization.RequireRole(session, Role.Admin);
        ValidationHelper.RequireEnum(priority, "Priority");

        Complaint complaint = FindRequiredComplaint(complaintId);
        EnsurePriorityCanChange(complaint);

        if (complaint.Priority == priority)
        {
            return CreateProfile(complaint);
        }

        Priority previousPriority = complaint.Priority;
        complaint.Priority = priority;
        RebuildComplaintViews();

        try
        {
            SaveComplaintFile();
            ActivityLogger.Append(
                _store,
                session!.UserId,
                "ComplaintPriorityChanged",
                "Changed complaint " + complaint.ComplaintId + " priority from "
                    + previousPriority + " to " + priority + ".");
        }
        catch (StorageException exception)
        {
            complaint.Priority = previousPriority;
            RebuildComplaintViews();
            RestoreComplaintFile(exception);
            throw;
        }

        return CreateProfile(complaint);
    }

    /// <summary>
    /// Assigns or reassigns an active complaint to an active Faculty account.
    /// New values always persist Faculty.UserId even when a legacy FacultyId was
    /// supplied. Open complaints move to Assigned; later active states remain.
    /// </summary>
    public ComplaintProfile AssignComplaint(
        LoginSession? session,
        string? complaintId,
        string? facultyUserId)
    {
        _authorization.RequireRole(session, Role.Admin);

        Complaint complaint = FindRequiredComplaint(complaintId);
        EnsureComplaintCanBeAssigned(complaint);
        Faculty faculty = FindRequiredActiveFaculty(facultyUserId);
        string canonicalUserId = faculty.UserId;

        bool statusWillChange = complaint.Status == ComplaintStatus.Open;
        bool assigneeWillChange = !string.Equals(
            complaint.AssignedTo,
            canonicalUserId,
            StringComparison.Ordinal);

        if (!statusWillChange && !assigneeWillChange)
        {
            return CreateProfile(complaint);
        }

        string? previousAssignedTo = complaint.AssignedTo;
        ComplaintStatus previousStatus = complaint.Status;
        complaint.AssignedTo = canonicalUserId;

        if (complaint.Status == ComplaintStatus.Open)
        {
            complaint.Status = ComplaintStatus.Assigned;
        }

        RebuildComplaintViews();

        try
        {
            SaveComplaintFile();
            string actionType = previousAssignedTo is null
                ? "ComplaintAssigned"
                : "ComplaintReassigned";
            ActivityLogger.Append(
                _store,
                session!.UserId,
                actionType,
                "Assigned complaint " + complaint.ComplaintId + " to "
                    + BuildFacultyDisplayName(faculty) + " (UserId "
                    + canonicalUserId + ").");
        }
        catch (StorageException exception)
        {
            complaint.AssignedTo = previousAssignedTo;
            complaint.Status = previousStatus;
            RebuildComplaintViews();
            RestoreComplaintFile(exception);
            throw;
        }

        return CreateProfile(complaint);
    }

    /// <summary>
    /// Moves Assigned to InProgress. Admin may start any assigned complaint;
    /// Faculty may start only a complaint assigned to their UserId or FacultyId.
    /// </summary>
    public ComplaintProfile StartComplaint(
        LoginSession? session,
        string? complaintId)
    {
        _authorization.RequireAnyRole(session, Role.Admin, Role.Faculty);

        Complaint complaint = FindRequiredComplaint(complaintId);
        EnsureCanProgressComplaint(session!, complaint);
        EnsureHasActiveFacultyAssignee(complaint);

        if (complaint.Status != ComplaintStatus.Assigned)
        {
            throw new ConflictException(
                "Only an Assigned complaint can be started. Complaint '"
                    + complaint.ComplaintId + "' is " + complaint.Status + ".");
        }

        ComplaintStatus previousStatus = complaint.Status;
        complaint.Status = ComplaintStatus.InProgress;
        RebuildComplaintViews();

        try
        {
            SaveComplaintFile();
            ActivityLogger.Append(
                _store,
                session!.UserId,
                "ComplaintStarted",
                "Started complaint " + complaint.ComplaintId + ".");
        }
        catch (StorageException exception)
        {
            complaint.Status = previousStatus;
            RebuildComplaintViews();
            RestoreComplaintFile(exception);
            throw;
        }

        return CreateProfile(complaint);
    }

    /// <summary>
    /// Moves InProgress to Resolved for Admin or the assigned Faculty member.
    /// The required note is persisted in the ComplaintResolved activity row.
    /// </summary>
    public ComplaintProfile ResolveComplaint(
        LoginSession? session,
        string? complaintId,
        string? resolutionNote)
    {
        _authorization.RequireAnyRole(session, Role.Admin, Role.Faculty);

        Complaint complaint = FindRequiredComplaint(complaintId);
        EnsureCanProgressComplaint(session!, complaint);
        EnsureHasActiveFacultyAssignee(complaint);

        if (complaint.Status != ComplaintStatus.InProgress)
        {
            throw new ConflictException(
                "Only an InProgress complaint can be resolved. Complaint '"
                    + complaint.ComplaintId + "' is " + complaint.Status + ".");
        }

        string note = ValidationHelper.RequireText(
            resolutionNote,
            "ResolutionNote",
            maxLength: 500);
        ComplaintStatus previousStatus = complaint.Status;
        complaint.Status = ComplaintStatus.Resolved;
        RebuildComplaintViews();

        try
        {
            SaveComplaintFile();
            ActivityLogger.Append(
                _store,
                session!.UserId,
                "ComplaintResolved",
                "Resolved complaint " + complaint.ComplaintId
                    + "; resolution: " + note);
        }
        catch (StorageException exception)
        {
            complaint.Status = previousStatus;
            RebuildComplaintViews();
            RestoreComplaintFile(exception);
            throw;
        }

        return CreateProfile(complaint);
    }

    /// <summary>Moves Resolved to Closed. Admin only.</summary>
    public ComplaintProfile CloseComplaint(
        LoginSession? session,
        string? complaintId)
    {
        _authorization.RequireRole(session, Role.Admin);

        Complaint complaint = FindRequiredComplaint(complaintId);

        if (complaint.Status != ComplaintStatus.Resolved)
        {
            throw new ConflictException(
                "Only a Resolved complaint can be closed. Complaint '"
                    + complaint.ComplaintId + "' is " + complaint.Status + ".");
        }

        ComplaintStatus previousStatus = complaint.Status;
        complaint.Status = ComplaintStatus.Closed;
        RebuildComplaintViews();

        try
        {
            SaveComplaintFile();
            ActivityLogger.Append(
                _store,
                session!.UserId,
                "ComplaintClosed",
                "Closed complaint " + complaint.ComplaintId + ".");
        }
        catch (StorageException exception)
        {
            complaint.Status = previousStatus;
            RebuildComplaintViews();
            RestoreComplaintFile(exception);
            throw;
        }

        return CreateProfile(complaint);
    }

    private Complaint FindRequiredComplaint(string? complaintId)
    {
        string key = ValidationHelper.RequireText(
            complaintId,
            "ComplaintId",
            maxLength: 40);

        if (!_store.ComplaintsById.TryGet(key, out Complaint complaint))
        {
            throw new NotFoundException(
                "Complaint '" + key + "' was not found.");
        }

        return complaint;
    }

    private Faculty FindRequiredActiveFaculty(string? facultyIdentifier)
    {
        string key = ValidationHelper.RequireText(
            facultyIdentifier,
            "AssignedTo",
            maxLength: 100);
        Faculty? faculty = FindFacultyByAnyId(key);

        if (faculty is null
            || string.IsNullOrWhiteSpace(faculty.UserId)
            || !_store.UsersById.TryGet(faculty.UserId, out User user)
            || user.Role != Role.Faculty
            || !user.IsActive)
        {
            throw new ValidationException(
                "AssignedTo",
                "Select an active Faculty account.");
        }

        return faculty;
    }

    private void EnsureCanProgressComplaint(
        LoginSession session,
        Complaint complaint)
    {
        if (session.Role == Role.Admin)
        {
            return;
        }

        if (session.Role == Role.Faculty
            && IsAssignedToFaculty(complaint, session.UserId))
        {
            return;
        }

        throw new AuthorizationException(
            "Faculty may update only complaints assigned to them.");
    }

    private void EnsureHasActiveFacultyAssignee(Complaint complaint)
    {
        Faculty? faculty = FindFacultyByAnyId(complaint.AssignedTo);

        if (faculty is not null
            && !string.IsNullOrWhiteSpace(faculty.UserId)
            && _store.UsersById.TryGet(faculty.UserId, out User user)
            && user.Role == Role.Faculty
            && user.IsActive)
        {
            return;
        }

        throw new ConflictException(
            "Complaint '" + complaint.ComplaintId
                + "' must be assigned to an active Faculty account before it can progress.");
    }

    private static void EnsurePriorityCanChange(Complaint complaint)
    {
        if (complaint.Status == ComplaintStatus.Open
            || complaint.Status == ComplaintStatus.Assigned
            || complaint.Status == ComplaintStatus.InProgress)
        {
            return;
        }

        throw new ConflictException(
            "Priority cannot be changed after complaint '"
                + complaint.ComplaintId + "' is " + complaint.Status + ".");
    }

    private static void EnsureComplaintCanBeAssigned(Complaint complaint)
    {
        if (complaint.Status == ComplaintStatus.Open
            || complaint.Status == ComplaintStatus.Assigned
            || complaint.Status == ComplaintStatus.InProgress)
        {
            return;
        }

        throw new ConflictException(
            "Resolved or Closed complaints cannot be assigned.");
    }

    private bool CanViewComplaint(LoginSession session, Complaint complaint)
    {
        if (session.Role == Role.Admin)
        {
            return true;
        }

        if (session.Role == Role.Student)
        {
            return string.Equals(
                complaint.SubmittedByUserId,
                session.UserId,
                StringComparison.Ordinal);
        }

        if (session.Role == Role.Faculty)
        {
            return IsAssignedToFaculty(complaint, session.UserId);
        }

        return false;
    }

    private bool IsAssignedToFaculty(Complaint complaint, string facultyUserId)
    {
        if (string.IsNullOrWhiteSpace(complaint.AssignedTo))
        {
            return false;
        }

        string assignedTo = complaint.AssignedTo.Trim();

        if (string.Equals(
            assignedTo,
            facultyUserId,
            StringComparison.Ordinal))
        {
            return true;
        }

        if (!_store.FacultyByUserId.TryGet(facultyUserId, out Faculty faculty))
        {
            return false;
        }

        return string.Equals(
            assignedTo,
            faculty.FacultyId,
            StringComparison.Ordinal);
    }

    private ComplaintProfile CreateProfile(Complaint complaint)
    {
        ComplaintProfile profile = new ComplaintProfile();
        profile.ComplaintId = complaint.ComplaintId;
        profile.SubmittedByUserId = complaint.SubmittedByUserId;
        profile.SubmittedByDisplayName = ResolveUserDisplayName(
            complaint.SubmittedByUserId);
        profile.Category = complaint.Category;
        profile.Description = complaint.Description;
        profile.Priority = complaint.Priority;
        profile.Status = complaint.Status;
        profile.AssignedTo = complaint.AssignedTo;
        profile.CreatedAt = complaint.CreatedAt;

        Faculty? assignee = FindFacultyByAnyId(complaint.AssignedTo);

        if (assignee is not null)
        {
            profile.AssignedFacultyUserId = assignee.UserId;
            profile.AssignedFacultyId = assignee.FacultyId;
            profile.AssigneeDisplayName = BuildFacultyDisplayName(assignee);
        }
        else if (!string.IsNullOrWhiteSpace(complaint.AssignedTo))
        {
            profile.AssigneeDisplayName = complaint.AssignedTo.Trim()
                + " (unavailable)";
        }

        return profile;
    }

    private string ResolveUserDisplayName(string userId)
    {
        if (_store.StudentsByUserId.TryGet(userId, out Student student)
            && !string.IsNullOrWhiteSpace(student.FullName))
        {
            return student.FullName;
        }

        if (_store.FacultyByUserId.TryGet(userId, out Faculty faculty)
            && !string.IsNullOrWhiteSpace(faculty.FullName))
        {
            return faculty.FullName;
        }

        if (_store.UsersById.TryGet(userId, out User user)
            && !string.IsNullOrWhiteSpace(user.Username))
        {
            return user.Username;
        }

        return userId;
    }

    private Faculty? FindFacultyByAnyId(string? identifier)
    {
        if (string.IsNullOrWhiteSpace(identifier))
        {
            return null;
        }

        string key = identifier.Trim();

        if (_store.FacultyByUserId.TryGet(key, out Faculty byUserId))
        {
            return byUserId;
        }

        if (_store.FacultyById.TryGet(key, out Faculty byFacultyId))
        {
            return byFacultyId;
        }

        return null;
    }

    private static string BuildFacultyDisplayName(Faculty faculty)
    {
        string name = string.IsNullOrWhiteSpace(faculty.FullName)
            ? faculty.UserId
            : faculty.FullName.Trim();
        string facultyId = string.IsNullOrWhiteSpace(faculty.FacultyId)
            ? faculty.UserId
            : faculty.FacultyId.Trim();

        if (string.IsNullOrWhiteSpace(faculty.Designation))
        {
            return name + " (" + facultyId + ")";
        }

        return name + " — " + faculty.Designation.Trim()
            + " (" + facultyId + ")";
    }

    private static bool MatchesSearch(ComplaintProfile profile, string term)
    {
        return ContainsText(profile.ComplaintId, term)
            || ContainsText(profile.SubmittedByUserId, term)
            || ContainsText(profile.SubmittedByDisplayName, term)
            || ContainsText(profile.Category, term)
            || ContainsText(profile.Description, term)
            || ContainsText(profile.Priority.ToString(), term)
            || ContainsText(profile.Status.ToString(), term)
            || ContainsText(profile.AssignedTo, term)
            || ContainsText(profile.AssigneeDisplayName, term)
            || ContainsText(
                profile.CreatedAt.ToString(
                    "yyyy-MM-dd HH:mm",
                    CultureInfo.InvariantCulture),
                term);
    }

    private static bool ContainsText(string? value, string term)
    {
        if (string.IsNullOrEmpty(value))
        {
            return false;
        }

        return value.IndexOf(term, StringComparison.OrdinalIgnoreCase) >= 0;
    }

    private string GenerateNextComplaintId()
    {
        Complaint[] complaints = _store.Complaints.ToArray();
        string[] existingIds = new string[complaints.Length];

        for (int i = 0; i < complaints.Length; i++)
        {
            existingIds[i] = complaints[i].ComplaintId;
        }

        return IdGenerator.NextId(ComplaintPrefix, existingIds);
    }

    private void RebuildComplaintViews()
    {
        _store.RebuildIndexes();
        RebuildTriageHeap();
    }

    private void RebuildTriageHeap()
    {
        _triageHeap.Clear();
        Complaint[] complaints = _store.Complaints.ToArray();

        for (int i = 0; i < complaints.Length; i++)
        {
            Complaint complaint = complaints[i];
            bool isOpen = complaint.Status == ComplaintStatus.Open;
            bool isUnassigned = string.IsNullOrWhiteSpace(complaint.AssignedTo);

            if (isOpen && isUnassigned)
            {
                _triageHeap.Insert(complaint);
            }
        }
    }

    private void SaveComplaintFile()
    {
        new ComplaintRepository(_store.DataFolder).SaveAll(
            _store.Complaints.ToArray());
    }

    private void RestoreComplaintFile(Exception originalException)
    {
        try
        {
            SaveComplaintFile();
        }
        catch (StorageException restoreException)
        {
            throw new StorageException(
                originalException.Message
                    + " The in-memory data was restored, but the previous text data file "
                    + "could not be rewritten: " + restoreException.Message,
                originalException);
        }
    }

    /// <summary>Orders profile rows by one chosen field and then ComplaintId.</summary>
    private sealed class ComplaintProfileComparer : IComparer<ComplaintProfile>
    {
        private readonly ComplaintSortField _sortBy;
        private readonly bool _descending;

        public ComplaintProfileComparer(
            ComplaintSortField sortBy,
            bool descending)
        {
            _sortBy = sortBy;
            _descending = descending;
        }

        public int Compare(ComplaintProfile? first, ComplaintProfile? second)
        {
            if (ReferenceEquals(first, second))
            {
                return 0;
            }

            if (first is null)
            {
                return 1;
            }

            if (second is null)
            {
                return -1;
            }

            int result;

            switch (_sortBy)
            {
                case ComplaintSortField.ComplaintId:
                    result = string.CompareOrdinal(
                        first.ComplaintId,
                        second.ComplaintId);
                    break;
                case ComplaintSortField.CreatedAt:
                    result = first.CreatedAt.CompareTo(second.CreatedAt);
                    break;
                case ComplaintSortField.Category:
                    result = CompareText(first.Category, second.Category);
                    break;
                case ComplaintSortField.Priority:
                    result = first.Priority.CompareTo(second.Priority);
                    break;
                case ComplaintSortField.Status:
                    result = first.Status.CompareTo(second.Status);
                    break;
                case ComplaintSortField.SubmittedBy:
                    result = CompareText(
                        first.SubmittedByDisplayName,
                        second.SubmittedByDisplayName);
                    break;
                case ComplaintSortField.AssignedTo:
                    result = CompareText(
                        first.AssigneeDisplayName,
                        second.AssigneeDisplayName);
                    break;
                default:
                    result = 0;
                    break;
            }

            if (result != 0)
            {
                return _descending ? -result : result;
            }

            return string.CompareOrdinal(
                first.ComplaintId,
                second.ComplaintId);
        }

        private static int CompareText(string? first, string? second)
        {
            return string.Compare(
                first ?? string.Empty,
                second ?? string.Empty,
                StringComparison.OrdinalIgnoreCase);
        }
    }

    /// <summary>
    /// Defines max-heap precedence: higher priority, earlier CreatedAt, then
    /// lower ordinal ComplaintId all compare as greater values.
    /// </summary>
    private sealed class ComplaintTriageComparer : IComparer<Complaint>
    {
        public int Compare(Complaint? first, Complaint? second)
        {
            if (ReferenceEquals(first, second))
            {
                return 0;
            }

            if (first is null)
            {
                return -1;
            }

            if (second is null)
            {
                return 1;
            }

            int byPriority = first.Priority.CompareTo(second.Priority);

            if (byPriority != 0)
            {
                return byPriority;
            }

            int byCreatedAt = second.CreatedAt.CompareTo(first.CreatedAt);

            if (byCreatedAt != 0)
            {
                return byCreatedAt;
            }

            return string.CompareOrdinal(
                second.ComplaintId,
                first.ComplaintId);
        }
    }

    /// <summary>Orders active faculty options by display name and UserId.</summary>
    private sealed class AssigneeOptionComparer : IComparer<ComplaintAssigneeOption>
    {
        public int Compare(
            ComplaintAssigneeOption? first,
            ComplaintAssigneeOption? second)
        {
            if (ReferenceEquals(first, second))
            {
                return 0;
            }

            if (first is null)
            {
                return 1;
            }

            if (second is null)
            {
                return -1;
            }

            int byName = string.Compare(
                first.DisplayName,
                second.DisplayName,
                StringComparison.OrdinalIgnoreCase);

            if (byName != 0)
            {
                return byName;
            }

            return string.CompareOrdinal(first.UserId, second.UserId);
        }
    }
}
