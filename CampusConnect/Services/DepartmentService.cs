using CampusConnect.Algorithms;
using CampusConnect.DataAccess;
using CampusConnect.DataStructures;
using CampusConnect.Models;
using CampusConnect.Utilities;

namespace CampusConnect.Services;

/// <summary>Fields that the department list can be sorted by.</summary>
public enum DepartmentSortField
{
    DepartmentId,
    DepartmentName,
    StudentCount,
    FacultyCount
}

/// <summary>
/// Department management rules: authorization, validation, unique names,
/// membership views, safe deletion and synchronized indexes. Admin accounts
/// create, edit and delete departments; Admin and Faculty may view them.
/// </summary>
public sealed class DepartmentService
{
    private const string DepartmentPrefix = "DEP";

    private readonly CampusDataStore _store;
    private readonly AuthorizationService _authorization;

    public DepartmentService(CampusDataStore store, AuthorizationService authorization)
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
    /// Returns a filtered, sorted copy of all departments with live member
    /// counts. Searching an exact department ID uses the hash table; an
    /// unfiltered sort by name walks the custom BST in order.
    /// Complexity: O(n + m) for counts plus O(n log n) sorting when needed.
    /// </summary>
    public DepartmentProfile[] GetDepartments(
        LoginSession? session,
        string? searchText,
        DepartmentSortField sortBy,
        bool descending)
    {
        _authorization.RequireAnyRole(session, Role.Admin, Role.Faculty);

        string trimmedSearch = searchText is null ? string.Empty : searchText.Trim();

        if (trimmedSearch.Length == 0)
        {
            if (sortBy == DepartmentSortField.DepartmentName)
            {
                return BuildProfilesFromNameIndex(descending);
            }

            DepartmentProfile[] allProfiles = BuildAllProfiles();
            SortProfiles(allProfiles, sortBy, descending);
            return allProfiles;
        }

        if (_store.DepartmentsById.TryGet(trimmedSearch, out Department exactById))
        {
            return new DepartmentProfile[] { CreateProfile(exactById) };
        }

        if (_store.DepartmentsByName.TryGet(trimmedSearch, out Department exactByName))
        {
            return new DepartmentProfile[] { CreateProfile(exactByName) };
        }

        DepartmentProfile[] profiles = BuildAllProfiles();
        CustomLinkedList<DepartmentProfile> matches = new CustomLinkedList<DepartmentProfile>();

        for (int i = 0; i < profiles.Length; i++)
        {
            if (MatchesSearch(profiles[i], trimmedSearch))
            {
                matches.AddLast(profiles[i]);
            }
        }

        DepartmentProfile[] result = matches.ToArray();
        SortProfiles(result, sortBy, descending);
        return result;
    }

    /// <summary>
    /// Returns the students and faculty assigned to one department. The
    /// arrays are safe copies ordered by full name. Complexities: O(n + m)
    /// over all people, then O(k log k) for the members.
    /// </summary>
    public DepartmentMembers GetMembers(LoginSession? session, string? departmentId)
    {
        _authorization.RequireAnyRole(session, Role.Admin, Role.Faculty);

        string key = ValidationHelper.RequireText(
            departmentId,
            "DepartmentId",
            maxLength: 40);

        if (!_store.DepartmentsById.TryGet(key, out Department department))
        {
            throw new NotFoundException(
                "Department '" + key + "' was not found.");
        }

        CustomLinkedList<DepartmentMember> students =
            new CustomLinkedList<DepartmentMember>();
        Student[] studentRecords = _store.Students.ToArray();

        for (int i = 0; i < studentRecords.Length; i++)
        {
            Student student = studentRecords[i];

            if (student.DepartmentId != department.DepartmentId)
            {
                continue;
            }

            User? account = null;

            if (!string.IsNullOrWhiteSpace(student.UserId))
            {
                _store.UsersById.TryGet(student.UserId, out account);
            }

            DepartmentMember member = new DepartmentMember();
            member.Role = Role.Student;
            member.MemberId = student.RegistrationNo;
            member.UserId = student.UserId;
            member.FullName = student.FullName;
            member.Username = account is null ? "(missing account)" : account.Username;
            member.Email = student.Email;
            member.Detail = "Semester " + student.Semester;
            member.IsActive = account is null ? student.IsActive : account.IsActive;
            students.AddLast(member);
        }

        CustomLinkedList<DepartmentMember> facultyMembers =
            new CustomLinkedList<DepartmentMember>();
        Faculty[] facultyRecords = _store.FacultyMembers.ToArray();

        for (int i = 0; i < facultyRecords.Length; i++)
        {
            Faculty faculty = facultyRecords[i];

            if (faculty.DepartmentId != department.DepartmentId)
            {
                continue;
            }

            User? account = null;

            if (!string.IsNullOrWhiteSpace(faculty.UserId))
            {
                _store.UsersById.TryGet(faculty.UserId, out account);
            }

            DepartmentMember member = new DepartmentMember();
            member.Role = Role.Faculty;
            member.MemberId = faculty.FacultyId;
            member.UserId = faculty.UserId;
            member.FullName = faculty.FullName;
            member.Username = account is null ? "(missing account)" : account.Username;
            member.Email = faculty.Email;
            member.Detail = faculty.Designation;
            member.IsActive = account is null ? faculty.IsActive : account.IsActive;
            facultyMembers.AddLast(member);
        }

        DepartmentMember[] studentResult = students.ToArray();
        DepartmentMember[] facultyResult = facultyMembers.ToArray();
        SortAlgorithms.MergeSort(studentResult, new MemberNameComparer());
        SortAlgorithms.MergeSort(facultyResult, new MemberNameComparer());

        DepartmentMembers result = new DepartmentMembers();
        result.Department = CreateProfile(department);
        result.Students = studentResult;
        result.Faculty = facultyResult;
        return result;
    }

    /// <summary>
    /// Creates a department after checking that its ID and name are unique,
    /// updates all indexes, saves and logs the activity. Rolls back memory,
    /// indexes and file if persistence fails.
    /// </summary>
    public DepartmentProfile CreateDepartment(
        LoginSession? session,
        DepartmentCreateRequest request)
    {
        _authorization.RequireRole(session, Role.Admin);

        if (request is null)
        {
            throw new ArgumentNullException(nameof(request));
        }

        string departmentName = ValidateDepartmentName(request.DepartmentName);
        EnsureUniqueName(departmentName, excludedDepartmentId: null);
        string description = ValidateDescription(request.Description);
        string departmentId = ResolveDepartmentIdForCreate(request.DepartmentId);

        Department department = new Department
        {
            DepartmentId = departmentId,
            DepartmentName = departmentName,
            Description = description
        };

        _store.Departments.AddLast(department);
        _store.RebuildIndexes();

        try
        {
            SaveDepartmentFile();
            ActivityLogger.Append(
                _store,
                session!.UserId,
                "DepartmentAdded",
                "Added department " + departmentName + " (" + departmentId + ")");
        }
        catch (StorageException exception)
        {
            _store.Departments.Remove(department);
            _store.RebuildIndexes();
            RestoreDepartmentFile(exception);
            throw;
        }

        return CreateProfile(department);
    }

    /// <summary>
    /// Updates a department's name and description after checking uniqueness.
    /// The department ID stays stable across edits.
    /// </summary>
    public DepartmentProfile UpdateDepartment(
        LoginSession? session,
        string? departmentId,
        DepartmentUpdateRequest request)
    {
        _authorization.RequireRole(session, Role.Admin);

        if (request is null)
        {
            throw new ArgumentNullException(nameof(request));
        }

        Department department = FindRequiredDepartment(departmentId);
        string departmentName = ValidateDepartmentName(request.DepartmentName);
        EnsureUniqueName(departmentName, department.DepartmentId);
        string description = ValidateDescription(request.Description);

        string oldName = department.DepartmentName;
        string oldDescription = department.Description;

        department.DepartmentName = departmentName;
        department.Description = description;
        _store.RebuildIndexes();

        try
        {
            SaveDepartmentFile();
            ActivityLogger.Append(
                _store,
                session!.UserId,
                "DepartmentUpdated",
                "Updated department " + departmentName
                    + " (" + department.DepartmentId + ")");
        }
        catch (StorageException exception)
        {
            department.DepartmentName = oldName;
            department.Description = oldDescription;
            _store.RebuildIndexes();
            RestoreDepartmentFile(exception);
            throw;
        }

        return CreateProfile(department);
    }

    /// <summary>
    /// Deletes a department only when no student or faculty member references
    /// it. A blocked delete throws ConflictException with current counts.
    /// </summary>
    public void DeleteDepartment(LoginSession? session, string? departmentId)
    {
        _authorization.RequireRole(session, Role.Admin);

        Department department = FindRequiredDepartment(departmentId);
        EnsureDepartmentCanBeDeleted(department);

        int departmentIndex = _store.Departments.IndexOf(department);
        _store.Departments.Remove(department);
        _store.RebuildIndexes();

        try
        {
            SaveDepartmentFile();
            ActivityLogger.Append(
                _store,
                session!.UserId,
                "DepartmentDeleted",
                "Deleted department " + department.DepartmentName
                    + " (" + department.DepartmentId + ")");
        }
        catch (StorageException exception)
        {
            if (departmentIndex >= 0)
            {
                _store.Departments.InsertAt(departmentIndex, department);
            }

            _store.RebuildIndexes();
            RestoreDepartmentFile(exception);
            throw;
        }
    }

    private Department FindRequiredDepartment(string? departmentId)
    {
        string key = ValidationHelper.RequireText(
            departmentId,
            "DepartmentId",
            maxLength: 40);

        if (!_store.DepartmentsById.TryGet(key, out Department department))
        {
            throw new NotFoundException("Department '" + key + "' was not found.");
        }

        return department;
    }

    private static string ValidateDepartmentName(string? value)
    {
        return ValidationHelper.RequireText(
            value,
            "DepartmentName",
            maxLength: 150);
    }

    private static string ValidateDescription(string? value)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            return string.Empty;
        }

        return ValidationHelper.RequireText(value, "Description", maxLength: 500);
    }

    private void EnsureUniqueName(string departmentName, string? excludedDepartmentId)
    {
        if (_store.DepartmentsByName.TryGet(departmentName, out Department existing)
            && existing.DepartmentId != excludedDepartmentId)
        {
            throw new DuplicateException(
                "DepartmentName",
                "A department named '" + departmentName + "' already exists.");
        }
    }

    private string ResolveDepartmentIdForCreate(string? requestedDepartmentId)
    {
        if (!string.IsNullOrWhiteSpace(requestedDepartmentId))
        {
            string explicitId = ValidationHelper.RequireText(
                requestedDepartmentId,
                "DepartmentId",
                maxLength: 40);

            if (_store.DepartmentsById.ContainsKey(explicitId))
            {
                throw new DuplicateException(
                    "DepartmentId",
                    "Department ID '" + explicitId + "' already exists.");
            }

            return explicitId;
        }

        Department[] departments = _store.Departments.ToArray();
        string[] existingIds = new string[departments.Length];

        for (int i = 0; i < departments.Length; i++)
        {
            existingIds[i] = departments[i].DepartmentId;
        }

        return IdGenerator.NextId(DepartmentPrefix, existingIds);
    }

    private void EnsureDepartmentCanBeDeleted(Department department)
    {
        int studentCount = 0;
        int facultyCount = 0;

        Student[] students = _store.Students.ToArray();

        for (int i = 0; i < students.Length; i++)
        {
            if (students[i].DepartmentId == department.DepartmentId)
            {
                studentCount++;
            }
        }

        Faculty[] facultyMembers = _store.FacultyMembers.ToArray();

        for (int i = 0; i < facultyMembers.Length; i++)
        {
            if (facultyMembers[i].DepartmentId == department.DepartmentId)
            {
                facultyCount++;
            }
        }

        if (studentCount == 0 && facultyCount == 0)
        {
            return;
        }

        throw new ConflictException(
            "Cannot delete department '" + department.DepartmentName
            + "' while " + studentCount + " student(s) and "
            + facultyCount + " faculty member(s) still belong to it. "
            + "Move them to another department first.");
    }

    private DepartmentProfile[] BuildProfilesFromNameIndex(bool descending)
    {
        string[] names = _store.DepartmentNames.InOrder();
        CustomLinkedList<DepartmentProfile> profiles =
            new CustomLinkedList<DepartmentProfile>();

        for (int i = 0; i < names.Length; i++)
        {
            if (_store.DepartmentsByName.TryGet(names[i], out Department department))
            {
                profiles.AddLast(CreateProfile(department));
            }
        }

        DepartmentProfile[] result = profiles.ToArray();

        if (descending)
        {
            ReverseArray(result);
        }

        return result;
    }

    private DepartmentProfile[] BuildAllProfiles()
    {
        Department[] departments = _store.Departments.ToArray();
        DepartmentProfile[] profiles = new DepartmentProfile[departments.Length];

        for (int i = 0; i < departments.Length; i++)
        {
            profiles[i] = CreateProfile(departments[i]);
        }

        return profiles;
    }

    private DepartmentProfile CreateProfile(Department department)
    {
        int studentCount = 0;
        int facultyCount = 0;

        Student[] students = _store.Students.ToArray();

        for (int i = 0; i < students.Length; i++)
        {
            if (students[i].DepartmentId == department.DepartmentId)
            {
                studentCount++;
            }
        }

        Faculty[] facultyMembers = _store.FacultyMembers.ToArray();

        for (int i = 0; i < facultyMembers.Length; i++)
        {
            if (facultyMembers[i].DepartmentId == department.DepartmentId)
            {
                facultyCount++;
            }
        }

        DepartmentProfile profile = new DepartmentProfile();
        profile.DepartmentId = department.DepartmentId;
        profile.DepartmentName = department.DepartmentName;
        profile.Description = department.Description;
        profile.StudentCount = studentCount;
        profile.FacultyCount = facultyCount;
        return profile;
    }

    private static bool MatchesSearch(DepartmentProfile profile, string term)
    {
        return ContainsText(profile.DepartmentId, term)
            || ContainsText(profile.DepartmentName, term)
            || ContainsText(profile.Description, term);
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
        DepartmentProfile[] profiles,
        DepartmentSortField sortBy,
        bool descending)
    {
        SortAlgorithms.MergeSort(profiles, new DepartmentProfileComparer(sortBy));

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

    private void SaveDepartmentFile()
    {
        new DepartmentRepository(_store.DataFolder).SaveAll(
            _store.Departments.ToArray());
    }

    private void RestoreDepartmentFile(Exception originalException)
    {
        try
        {
            SaveDepartmentFile();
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

    /// <summary>Orders departments by one chosen field with deterministic ties.</summary>
    private sealed class DepartmentProfileComparer : IComparer<DepartmentProfile>
    {
        private readonly DepartmentSortField _sortBy;

        public DepartmentProfileComparer(DepartmentSortField sortBy)
        {
            _sortBy = sortBy;
        }

        public int Compare(DepartmentProfile? first, DepartmentProfile? second)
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
                case DepartmentSortField.DepartmentId:
                    result = CompareText(first.DepartmentId, second.DepartmentId);
                    break;
                case DepartmentSortField.DepartmentName:
                    result = CompareText(first.DepartmentName, second.DepartmentName);
                    break;
                case DepartmentSortField.StudentCount:
                    result = first.StudentCount.CompareTo(second.StudentCount);
                    break;
                case DepartmentSortField.FacultyCount:
                    result = first.FacultyCount.CompareTo(second.FacultyCount);
                    break;
            }

            if (result != 0)
            {
                return result;
            }

            return CompareText(first.DepartmentName, second.DepartmentName);
        }

        private static int CompareText(string? first, string? second)
        {
            return string.Compare(
                first ?? string.Empty,
                second ?? string.Empty,
                StringComparison.OrdinalIgnoreCase);
        }
    }

    /// <summary>Orders department members alphabetically by full name.</summary>
    private sealed class MemberNameComparer : IComparer<DepartmentMember>
    {
        public int Compare(DepartmentMember? first, DepartmentMember? second)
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

            int result = string.Compare(
                first.FullName,
                second.FullName,
                StringComparison.OrdinalIgnoreCase);

            if (result != 0)
            {
                return result;
            }

            return string.CompareOrdinal(first.MemberId, second.MemberId);
        }
    }
}
