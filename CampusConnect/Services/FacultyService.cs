using CampusConnect.Algorithms;
using CampusConnect.DataAccess;
using CampusConnect.DataStructures;
using CampusConnect.Models;
using CampusConnect.Utilities;

namespace CampusConnect.Services;

/// <summary>Fields that the faculty list can be sorted by.</summary>
public enum FacultySortField
{
    FacultyId,
    FullName,
    Designation,
    Department,
    Email
}

/// <summary>
/// Faculty management rules: authorization, validation, duplicate checks,
/// linked-list mutations, index synchronization, persistence and activity
/// logging. Admin accounts manage faculty; Admin and Faculty may read the
/// directory; a faculty member may read their own profile.
/// </summary>
public sealed class FacultyService
{
    public const int MinimumPasswordLength = 8;
    public const int MaximumPasswordLength = 128;

    private const string UserPrefix = "USR";
    private const string FacultyPrefix = "FAC";

    private readonly CampusDataStore _store;
    private readonly AuthorizationService _authorization;

    public FacultyService(CampusDataStore store, AuthorizationService authorization)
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
    }

    /// <summary>
    /// Returns a filtered and sorted copy of the faculty directory.
    /// Searching an exact faculty ID uses the hash table; an unfiltered sort
    /// by faculty ID walks the BST in order.
    /// Complexity: O(n) copy work plus O(n log n) sorting when needed.
    /// </summary>
    public FacultyProfile[] GetFaculty(
        LoginSession? session,
        string? searchText,
        FacultySortField sortBy,
        bool descending)
    {
        _authorization.RequireAnyRole(session, Role.Admin, Role.Faculty);

        string trimmedSearch = searchText is null ? string.Empty : searchText.Trim();

        if (trimmedSearch.Length == 0)
        {
            if (sortBy == FacultySortField.FacultyId)
            {
                return BuildProfilesFromFacultyIndex(descending);
            }

            FacultyProfile[] allProfiles = BuildAllProfiles();
            SortProfiles(allProfiles, sortBy, descending);
            return allProfiles;
        }

        if (_store.FacultyById.TryGet(trimmedSearch, out Faculty exactFaculty))
        {
            return new FacultyProfile[] { CreateProfile(exactFaculty) };
        }

        FacultyProfile[] profiles = BuildAllProfiles();
        CustomLinkedList<FacultyProfile> matches = new CustomLinkedList<FacultyProfile>();

        for (int i = 0; i < profiles.Length; i++)
        {
            if (MatchesSearch(profiles[i], trimmedSearch))
            {
                matches.AddLast(profiles[i]);
            }
        }

        FacultyProfile[] result = matches.ToArray();
        SortProfiles(result, sortBy, descending);
        return result;
    }

    /// <summary>
    /// Finds one faculty member by exact ID using the hash table. Returns null
    /// when not found. Average O(1).
    /// </summary>
    public FacultyProfile? FindByFacultyId(LoginSession? session, string? facultyId)
    {
        _authorization.RequireAnyRole(session, Role.Admin, Role.Faculty);

        string key = ValidationHelper.RequireText(facultyId, "FacultyId", maxLength: 40);

        if (!_store.FacultyById.TryGet(key, out Faculty faculty))
        {
            return null;
        }

        return CreateProfile(faculty);
    }

    /// <summary>Returns the signed-in faculty member's own profile. Average O(1).</summary>
    public FacultyProfile GetOwnProfile(LoginSession? session)
    {
        _authorization.RequireRole(session, Role.Faculty);

        if (!_store.FacultyByUserId.TryGet(session!.UserId, out Faculty faculty))
        {
            throw new NotFoundException(
                "No faculty profile was found for the signed-in account.");
        }

        return CreateProfile(faculty);
    }

    /// <summary>
    /// Creates a login account and faculty profile, updates all indexes,
    /// persists both text data files and logs the activity. Rolls back memory,
    /// indexes and files if persistence fails.
    /// </summary>
    public FacultyProfile CreateFaculty(
        LoginSession? session,
        FacultyCreateRequest request)
    {
        _authorization.RequireRole(session, Role.Admin);

        if (request is null)
        {
            throw new ArgumentNullException(nameof(request));
        }

        string username = ValidateUsername(request.Username, excludedUserId: null);
        string password = ValidatePassword(request.Password, "Password");
        string fullName = ValidationHelper.RequireText(
            request.FullName,
            "FullName",
            maxLength: 150);
        string departmentId = ValidateDepartment(request.DepartmentId);
        string designation = ValidationHelper.RequireText(
            request.Designation,
            "Designation",
            maxLength: 100);
        string email = ValidateEmail(request.Email, excludedUserId: null);
        string phone = ValidatePhone(request.Phone);
        string facultyId = ResolveFacultyIdForCreate(request.FacultyId);
        string userId = GenerateNextUserId();
        string passwordHash = PasswordHasher.HashPassword(password);

        User user = new User
        {
            UserId = userId,
            Username = username,
            PasswordHash = passwordHash,
            Role = Role.Faculty,
            IsActive = true
        };

        Faculty faculty = new Faculty
        {
            UserId = userId,
            Username = username,
            PasswordHash = passwordHash,
            FacultyId = facultyId,
            FullName = fullName,
            DepartmentId = departmentId,
            Designation = designation,
            Email = email,
            Phone = phone,
            IsActive = true
        };

        _store.Users.AddLast(user);
        _store.FacultyMembers.AddLast(faculty);
        _store.RebuildIndexes();

        try
        {
            SaveFacultyFiles();
            ActivityLogger.Append(
                _store,
                session!.UserId,
                "FacultyAdded",
                "Added faculty " + fullName + " (" + facultyId + ")");
        }
        catch (StorageException exception)
        {
            _store.Users.Remove(user);
            _store.FacultyMembers.Remove(faculty);
            _store.RebuildIndexes();
            RestoreFacultyFiles(exception);
            throw;
        }

        return CreateProfile(faculty);
    }

    /// <summary>
    /// Updates a faculty member's login name, optional password and profile
    /// fields. Faculty IDs stay stable across edits.
    /// </summary>
    public FacultyProfile UpdateFaculty(
        LoginSession? session,
        string? facultyId,
        FacultyUpdateRequest request)
    {
        _authorization.RequireRole(session, Role.Admin);

        if (request is null)
        {
            throw new ArgumentNullException(nameof(request));
        }

        Faculty faculty = FindRequiredFaculty(facultyId);
        User user = FindRequiredUser(faculty);

        string username = ValidateUsername(request.Username, user.UserId);
        string fullName = ValidationHelper.RequireText(
            request.FullName,
            "FullName",
            maxLength: 150);
        string departmentId = ValidateDepartment(request.DepartmentId);
        string designation = ValidationHelper.RequireText(
            request.Designation,
            "Designation",
            maxLength: 100);
        string email = ValidateEmail(request.Email, user.UserId);
        string phone = ValidatePhone(request.Phone);
        string newPasswordHash = ResolvePasswordHash(user, request.NewPassword);

        string oldUsername = user.Username;
        string oldPasswordHash = user.PasswordHash;
        string oldFullName = faculty.FullName;
        string oldDepartmentId = faculty.DepartmentId;
        string oldDesignation = faculty.Designation;
        string oldEmail = faculty.Email;
        string oldPhone = faculty.Phone;

        user.Username = username;
        user.PasswordHash = newPasswordHash;
        faculty.Username = username;
        faculty.PasswordHash = newPasswordHash;
        faculty.FullName = fullName;
        faculty.DepartmentId = departmentId;
        faculty.Designation = designation;
        faculty.Email = email;
        faculty.Phone = phone;
        _store.RebuildIndexes();

        try
        {
            SaveFacultyFiles();
            ActivityLogger.Append(
                _store,
                session!.UserId,
                "FacultyUpdated",
                "Updated faculty " + fullName + " (" + faculty.FacultyId + ")");
        }
        catch (StorageException exception)
        {
            user.Username = oldUsername;
            user.PasswordHash = oldPasswordHash;
            faculty.Username = oldUsername;
            faculty.PasswordHash = oldPasswordHash;
            faculty.FullName = oldFullName;
            faculty.DepartmentId = oldDepartmentId;
            faculty.Designation = oldDesignation;
            faculty.Email = oldEmail;
            faculty.Phone = oldPhone;
            _store.RebuildIndexes();
            RestoreFacultyFiles(exception);
            throw;
        }

        return CreateProfile(faculty);
    }

    /// <summary>Activates or deactivates a faculty account without losing history.</summary>
    public FacultyProfile SetFacultyActive(
        LoginSession? session,
        string? facultyId,
        bool isActive)
    {
        _authorization.RequireRole(session, Role.Admin);

        Faculty faculty = FindRequiredFaculty(facultyId);
        User user = FindRequiredUser(faculty);

        if (user.IsActive == isActive && faculty.IsActive == isActive)
        {
            return CreateProfile(faculty);
        }

        bool oldUserActive = user.IsActive;
        bool oldFacultyActive = faculty.IsActive;

        user.IsActive = isActive;
        faculty.IsActive = isActive;
        _store.RebuildIndexes();

        try
        {
            SaveFacultyFiles();

            string actionType = isActive ? "FacultyActivated" : "FacultyDeactivated";
            string actionWord = isActive ? "Activated" : "Deactivated";
            ActivityLogger.Append(
                _store,
                session!.UserId,
                actionType,
                actionWord + " faculty " + faculty.FullName
                    + " (" + faculty.FacultyId + ")");
        }
        catch (StorageException exception)
        {
            user.IsActive = oldUserActive;
            faculty.IsActive = oldFacultyActive;
            _store.RebuildIndexes();
            RestoreFacultyFiles(exception);
            throw;
        }

        return CreateProfile(faculty);
    }

    /// <summary>Convenience wrapper for <see cref="SetFacultyActive"/>.</summary>
    public FacultyProfile DeactivateFaculty(LoginSession? session, string? facultyId)
    {
        return SetFacultyActive(session, facultyId, false);
    }

    /// <summary>Convenience wrapper for <see cref="SetFacultyActive"/>.</summary>
    public FacultyProfile ActivateFaculty(LoginSession? session, string? facultyId)
    {
        return SetFacultyActive(session, facultyId, true);
    }

    /// <summary>
    /// Hard-deletes a faculty member only when no reservation or complaint
    /// references the account. Otherwise a ConflictException explains why the
    /// delete is blocked and recommends deactivation.
    /// </summary>
    public void DeleteFaculty(LoginSession? session, string? facultyId)
    {
        _authorization.RequireRole(session, Role.Admin);

        Faculty faculty = FindRequiredFaculty(facultyId);
        User user = FindRequiredUser(faculty);
        EnsureFacultyCanBeDeleted(faculty);

        int userIndex = _store.Users.IndexOf(user);
        int facultyIndex = _store.FacultyMembers.IndexOf(faculty);

        _store.Users.Remove(user);
        _store.FacultyMembers.Remove(faculty);
        _store.RebuildIndexes();

        try
        {
            SaveFacultyFiles();
            ActivityLogger.Append(
                _store,
                session!.UserId,
                "FacultyDeleted",
                "Deleted faculty " + faculty.FullName
                    + " (" + faculty.FacultyId + ")");
        }
        catch (StorageException exception)
        {
            if (userIndex >= 0)
            {
                _store.Users.InsertAt(userIndex, user);
            }

            if (facultyIndex >= 0)
            {
                _store.FacultyMembers.InsertAt(facultyIndex, faculty);
            }

            _store.RebuildIndexes();
            RestoreFacultyFiles(exception);
            throw;
        }
    }

    private Faculty FindRequiredFaculty(string? facultyId)
    {
        string key = ValidationHelper.RequireText(facultyId, "FacultyId", maxLength: 40);

        if (!_store.FacultyById.TryGet(key, out Faculty faculty))
        {
            throw new NotFoundException("Faculty '" + key + "' was not found.");
        }

        return faculty;
    }

    private User FindRequiredUser(Faculty faculty)
    {
        if (!_store.UsersById.TryGet(faculty.UserId, out User user))
        {
            throw new NotFoundException(
                "The login account for faculty '" + faculty.FacultyId
                + "' is missing.");
        }

        return user;
    }

    private string ValidateUsername(string? value, string? excludedUserId)
    {
        string username = ValidationHelper.RequireText(
            value,
            "Username",
            minLength: 3,
            maxLength: 30);
        string key = UsernameNormalizer.Normalize(username);

        if (_store.UsersByUsername.TryGet(key, out User existing)
            && existing.UserId != excludedUserId)
        {
            throw new DuplicateException(
                "Username",
                "The username '" + username + "' is already in use.");
        }

        return username;
    }

    private static string ValidatePassword(string? value, string fieldName)
    {
        return ValidationHelper.RequireText(
            value,
            fieldName,
            minLength: MinimumPasswordLength,
            maxLength: MaximumPasswordLength);
    }

    private static string ResolvePasswordHash(User user, string? newPassword)
    {
        if (string.IsNullOrWhiteSpace(newPassword))
        {
            return user.PasswordHash;
        }

        string password = ValidatePassword(newPassword, "NewPassword");
        return PasswordHasher.HashPassword(password);
    }

    private string ValidateDepartment(string? departmentId)
    {
        string key = ValidationHelper.RequireText(
            departmentId,
            "DepartmentId",
            maxLength: 40);

        if (!_store.DepartmentsById.TryGet(key, out Department _))
        {
            throw new ValidationException(
                "DepartmentId",
                "Select an existing department.");
        }

        return key;
    }

    private string ValidateEmail(string? email, string? excludedUserId)
    {
        string cleanEmail = ValidationHelper.RequireEmail(email, "Email");
        Student[] students = _store.Students.ToArray();

        for (int i = 0; i < students.Length; i++)
        {
            bool differentAccount = students[i].UserId != excludedUserId;
            bool sameEmail = string.Equals(
                students[i].Email.Trim(),
                cleanEmail,
                StringComparison.OrdinalIgnoreCase);

            if (differentAccount && sameEmail)
            {
                throw new DuplicateException(
                    "Email",
                    "A student or faculty member with this email already exists.");
            }
        }

        Faculty[] facultyMembers = _store.FacultyMembers.ToArray();

        for (int i = 0; i < facultyMembers.Length; i++)
        {
            bool differentAccount = facultyMembers[i].UserId != excludedUserId;
            bool sameEmail = string.Equals(
                facultyMembers[i].Email.Trim(),
                cleanEmail,
                StringComparison.OrdinalIgnoreCase);

            if (differentAccount && sameEmail)
            {
                throw new DuplicateException(
                    "Email",
                    "A student or faculty member with this email already exists.");
            }
        }

        return cleanEmail;
    }

    private static string ValidatePhone(string? phone)
    {
        string? cleanPhone = ValidationHelper.ValidateOptionalPhone(phone, "Phone");
        return cleanPhone ?? string.Empty;
    }

    private string ResolveFacultyIdForCreate(string? requestedFacultyId)
    {
        if (!string.IsNullOrWhiteSpace(requestedFacultyId))
        {
            string explicitId = ValidationHelper.RequireText(
                requestedFacultyId,
                "FacultyId",
                maxLength: 40);

            if (_store.FacultyById.ContainsKey(explicitId))
            {
                throw new DuplicateException(
                    "FacultyId",
                    "Faculty ID '" + explicitId + "' already exists.");
            }

            return explicitId;
        }

        Faculty[] facultyMembers = _store.FacultyMembers.ToArray();
        string[] existingIds = new string[facultyMembers.Length];

        for (int i = 0; i < facultyMembers.Length; i++)
        {
            existingIds[i] = facultyMembers[i].FacultyId;
        }

        return IdGenerator.NextId(FacultyPrefix, existingIds);
    }

    private string GenerateNextUserId()
    {
        User[] users = _store.Users.ToArray();
        string[] existingIds = new string[users.Length];

        for (int i = 0; i < users.Length; i++)
        {
            existingIds[i] = users[i].UserId;
        }

        return IdGenerator.NextId(UserPrefix, existingIds);
    }

    private void EnsureFacultyCanBeDeleted(Faculty faculty)
    {
        int reservationCount = 0;
        int complaintCount = 0;

        Reservation[] reservations = _store.Reservations.ToArray();

        for (int i = 0; i < reservations.Length; i++)
        {
            if (reservations[i].UserId == faculty.UserId)
            {
                reservationCount++;
            }
        }

        Complaint[] complaints = _store.Complaints.ToArray();

        for (int i = 0; i < complaints.Length; i++)
        {
            string assignedTo = complaints[i].AssignedTo ?? string.Empty;
            bool submittedByFaculty = complaints[i].SubmittedByUserId == faculty.UserId;
            bool assignedToAccount = assignedTo == faculty.UserId;
            bool assignedToFacultyId = assignedTo == faculty.FacultyId;

            if (submittedByFaculty || assignedToAccount || assignedToFacultyId)
            {
                complaintCount++;
            }
        }

        if (reservationCount == 0 && complaintCount == 0)
        {
            return;
        }

        throw new ConflictException(
            "Cannot delete faculty '" + faculty.FullName + "' ("
            + faculty.FacultyId + ") because " + reservationCount
            + " reservation(s) and " + complaintCount
            + " complaint(s) still reference it. Deactivate the account instead "
            + "so history stays intact.");
    }

    private FacultyProfile[] BuildProfilesFromFacultyIndex(bool descending)
    {
        string[] keys = _store.FacultyIds.InOrder();
        CustomLinkedList<FacultyProfile> profiles = new CustomLinkedList<FacultyProfile>();

        for (int i = 0; i < keys.Length; i++)
        {
            if (_store.FacultyById.TryGet(keys[i], out Faculty faculty))
            {
                profiles.AddLast(CreateProfile(faculty));
            }
        }

        FacultyProfile[] result = profiles.ToArray();

        if (descending)
        {
            ReverseArray(result);
        }

        return result;
    }

    private FacultyProfile[] BuildAllProfiles()
    {
        Faculty[] facultyMembers = _store.FacultyMembers.ToArray();
        FacultyProfile[] profiles = new FacultyProfile[facultyMembers.Length];

        for (int i = 0; i < facultyMembers.Length; i++)
        {
            profiles[i] = CreateProfile(facultyMembers[i]);
        }

        return profiles;
    }

    private FacultyProfile CreateProfile(Faculty faculty)
    {
        User? user = null;

        if (!string.IsNullOrWhiteSpace(faculty.UserId))
        {
            _store.UsersById.TryGet(faculty.UserId, out user);
        }

        string departmentName = "(missing department)";

        if (_store.DepartmentsById.TryGet(
                faculty.DepartmentId,
                out Department department))
        {
            departmentName = department.DepartmentName;
        }

        FacultyProfile profile = new FacultyProfile();
        profile.UserId = faculty.UserId;
        profile.FacultyId = faculty.FacultyId;
        profile.Username = user is null ? "(missing account)" : user.Username;
        profile.FullName = faculty.FullName;
        profile.DepartmentId = faculty.DepartmentId;
        profile.DepartmentName = departmentName;
        profile.Designation = faculty.Designation;
        profile.Email = faculty.Email;
        profile.Phone = faculty.Phone;
        profile.IsActive = user is null ? faculty.IsActive : user.IsActive;
        return profile;
    }

    private static bool MatchesSearch(FacultyProfile profile, string term)
    {
        return ContainsText(profile.FacultyId, term)
            || ContainsText(profile.FullName, term)
            || ContainsText(profile.Username, term)
            || ContainsText(profile.Designation, term)
            || ContainsText(profile.Email, term)
            || ContainsText(profile.Phone, term)
            || ContainsText(profile.DepartmentName, term)
            || ContainsText(profile.DepartmentId, term);
    }

    private static bool ContainsText(string? value, string term)
    {
        if (string.IsNullOrEmpty(value))
        {
            return false;
        }

        return value.IndexOf(term, StringComparison.OrdinalIgnoreCase) >= 0;
    }

    private static void SortProfiles(
        FacultyProfile[] profiles,
        FacultySortField sortBy,
        bool descending)
    {
        SortAlgorithms.MergeSort(profiles, new FacultyProfileComparer(sortBy));

        if (descending)
        {
            ReverseArray(profiles);
        }
    }

    private static void ReverseArray<T>(T[] items)
    {
        int left = 0;
        int right = items.Length - 1;

        while (left < right)
        {
            T temporary = items[left];
            items[left] = items[right];
            items[right] = temporary;
            left++;
            right--;
        }
    }

    private void SaveFacultyFiles()
    {
        new UserRepository(_store.DataFolder).SaveAll(_store.Users.ToArray());
        new FacultyRepository(_store.DataFolder).SaveAll(
            _store.FacultyMembers.ToArray());
    }

    private void RestoreFacultyFiles(Exception originalException)
    {
        try
        {
            SaveFacultyFiles();
        }
        catch (StorageException restoreException)
        {
            throw new StorageException(
                originalException.Message
                + " The in-memory data was restored, but the previous text data files "
                + "could not be rewritten: " + restoreException.Message,
                originalException);
        }
    }

    /// <summary>Orders faculty profiles by one chosen field with deterministic ties.</summary>
    private sealed class FacultyProfileComparer : IComparer<FacultyProfile>
    {
        private readonly FacultySortField _sortBy;

        public FacultyProfileComparer(FacultySortField sortBy)
        {
            _sortBy = sortBy;
        }

        public int Compare(FacultyProfile? first, FacultyProfile? second)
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

            int result = 0;

            switch (_sortBy)
            {
                case FacultySortField.FacultyId:
                    result = CompareText(first.FacultyId, second.FacultyId);
                    break;
                case FacultySortField.FullName:
                    result = CompareText(first.FullName, second.FullName);
                    break;
                case FacultySortField.Designation:
                    result = CompareText(first.Designation, second.Designation);
                    break;
                case FacultySortField.Department:
                    result = CompareText(first.DepartmentName, second.DepartmentName);
                    break;
                case FacultySortField.Email:
                    result = CompareText(first.Email, second.Email);
                    break;
            }

            if (result != 0)
            {
                return result;
            }

            result = CompareText(first.FullName, second.FullName);

            if (result != 0)
            {
                return result;
            }

            return CompareText(first.FacultyId, second.FacultyId);
        }

        private static int CompareText(string? first, string? second)
        {
            return string.Compare(
                first ?? string.Empty,
                second ?? string.Empty,
                StringComparison.OrdinalIgnoreCase);
        }
    }
}
