using CampusConnect.Algorithms;
using CampusConnect.DataAccess;
using CampusConnect.DataStructures;
using CampusConnect.Models;
using CampusConnect.Utilities;

namespace CampusConnect.Services;

/// <summary>Fields that the student list can be sorted by.</summary>
public enum StudentSortField
{
    RegistrationNo,
    FullName,
    Semester,
    Department,
    Email
}

/// <summary>
/// Student management rules: authorization, validation, duplicate checks,
/// linked-list mutations, index synchronization, persistence and activity
/// logging. Admin accounts manage students; Admin and Faculty accounts may
/// read the directory; a student may read only their own profile.
/// </summary>
public sealed class StudentService
{
    public const int MinimumPasswordLength = 8;
    public const int MaximumPasswordLength = 128;

    private const string UserPrefix = "USR";
    private const string RegistrationPrefix = "STU";

    private readonly CampusDataStore _store;
    private readonly AuthorizationService _authorization;

    public StudentService(CampusDataStore store, AuthorizationService authorization)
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
    /// Returns a filtered and sorted copy of the student directory.
    /// Searching an exact registration number uses the hash table; an
    /// unfiltered sort by registration number walks the BST in order.
    /// Complexity: O(n) to build copies plus sorting cost O(n log n).
    /// </summary>
    public StudentProfile[] GetStudents(
        LoginSession? session,
        string? searchText,
        StudentSortField sortBy,
        bool descending)
    {
        _authorization.RequireAnyRole(session, Role.Admin, Role.Faculty);

        string trimmedSearch = searchText is null ? string.Empty : searchText.Trim();

        if (trimmedSearch.Length == 0)
        {
            if (sortBy == StudentSortField.RegistrationNo)
            {
                return BuildProfilesFromRegistrationIndex(descending);
            }

            StudentProfile[] allProfiles = BuildAllProfiles();
            SortProfiles(allProfiles, sortBy, descending);
            return allProfiles;
        }

        // An exact registration number is an O(1) average hash-table lookup.
        if (_store.StudentsByRegistrationNo.TryGet(trimmedSearch, out Student exactStudent))
        {
            return new StudentProfile[] { CreateProfile(exactStudent) };
        }

        StudentProfile[] profiles = BuildAllProfiles();
        CustomLinkedList<StudentProfile> matches = new CustomLinkedList<StudentProfile>();

        for (int i = 0; i < profiles.Length; i++)
        {
            if (MatchesSearch(profiles[i], trimmedSearch))
            {
                matches.AddLast(profiles[i]);
            }
        }

        StudentProfile[] result = matches.ToArray();
        SortProfiles(result, sortBy, descending);
        return result;
    }

    /// <summary>
    /// Finds one student by exact registration number through the hash table.
    /// Returns null when no matching student exists. Average O(1).
    /// </summary>
    public StudentProfile? FindByRegistrationNo(LoginSession? session, string? registrationNo)
    {
        _authorization.RequireAnyRole(session, Role.Admin, Role.Faculty);

        string key = ValidationHelper.RequireText(
            registrationNo,
            "RegistrationNo",
            maxLength: 40);

        if (!_store.StudentsByRegistrationNo.TryGet(key, out Student student))
        {
            return null;
        }

        return CreateProfile(student);
    }

    /// <summary>
    /// Returns the signed-in student's own profile. A student cannot use this
    /// method to read another student's record. Average O(1).
    /// </summary>
    public StudentProfile GetOwnProfile(LoginSession? session)
    {
        _authorization.RequireRole(session, Role.Student);

        if (!_store.StudentsByUserId.TryGet(session!.UserId, out Student student))
        {
            throw new NotFoundException(
                "No student profile was found for the signed-in account.");
        }

        return CreateProfile(student);
    }

    /// <summary>
    /// Creates a login account and student profile, validates every field,
    /// checks duplicates, updates all indexes, saves both text data files and logs
    /// the activity. On a storage failure both memory and files are restored.
    /// </summary>
    public StudentProfile CreateStudent(LoginSession? session, StudentCreateRequest request)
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
        ValidationHelper.RequireRange(request.Semester, 1, 12, "Semester");
        string email = ValidateEmail(request.Email, excludedUserId: null);
        string phone = ValidatePhone(request.Phone);
        string registrationNo = ResolveRegistrationNoForCreate(request.RegistrationNo);
        string userId = GenerateNextUserId();
        string passwordHash = PasswordHasher.HashPassword(password);

        User user = new User
        {
            UserId = userId,
            Username = username,
            PasswordHash = passwordHash,
            Role = Role.Student,
            IsActive = true
        };

        Student student = new Student
        {
            UserId = userId,
            Username = username,
            PasswordHash = passwordHash,
            RegistrationNo = registrationNo,
            FullName = fullName,
            DepartmentId = departmentId,
            Semester = request.Semester,
            Email = email,
            Phone = phone,
            IsActive = true
        };

        _store.Users.AddLast(user);
        _store.Students.AddLast(student);
        _store.RebuildIndexes();

        try
        {
            SavePeopleFiles();
            ActivityLogger.Append(
                _store,
                session!.UserId,
                "StudentAdded",
                "Added student " + fullName + " (" + registrationNo + ")");
        }
        catch (StorageException exception)
        {
            // Roll back the authoritative list and every index together.
            _store.Users.Remove(user);
            _store.Students.Remove(student);
            _store.RebuildIndexes();
            RestorePeopleFiles(exception);
            throw;
        }

        return CreateProfile(student);
    }

    /// <summary>
    /// Updates a student's login name, optional password and profile fields.
    /// IDs stay stable across edits. Rolls back memory, indexes and files if
    /// persistence fails.
    /// </summary>
    public StudentProfile UpdateStudent(
        LoginSession? session,
        string? registrationNo,
        StudentUpdateRequest request)
    {
        _authorization.RequireRole(session, Role.Admin);

        if (request is null)
        {
            throw new ArgumentNullException(nameof(request));
        }

        Student student = FindRequiredStudent(registrationNo);
        User user = FindRequiredUser(student);

        string username = ValidateUsername(request.Username, user.UserId);
        string fullName = ValidationHelper.RequireText(
            request.FullName,
            "FullName",
            maxLength: 150);
        string departmentId = ValidateDepartment(request.DepartmentId);
        ValidationHelper.RequireRange(request.Semester, 1, 12, "Semester");
        string email = ValidateEmail(request.Email, user.UserId);
        string phone = ValidatePhone(request.Phone);
        string newPasswordHash = ResolvePasswordHash(user, request.NewPassword);

        string oldUsername = user.Username;
        string oldPasswordHash = user.PasswordHash;
        string oldFullName = student.FullName;
        string oldDepartmentId = student.DepartmentId;
        int oldSemester = student.Semester;
        string oldEmail = student.Email;
        string oldPhone = student.Phone;

        user.Username = username;
        user.PasswordHash = newPasswordHash;
        student.Username = username;
        student.PasswordHash = newPasswordHash;
        student.FullName = fullName;
        student.DepartmentId = departmentId;
        student.Semester = request.Semester;
        student.Email = email;
        student.Phone = phone;
        _store.RebuildIndexes();

        try
        {
            SavePeopleFiles();
            ActivityLogger.Append(
                _store,
                session!.UserId,
                "StudentUpdated",
                "Updated student " + fullName + " (" + student.RegistrationNo + ")");
        }
        catch (StorageException exception)
        {
            user.Username = oldUsername;
            user.PasswordHash = oldPasswordHash;
            student.Username = oldUsername;
            student.PasswordHash = oldPasswordHash;
            student.FullName = oldFullName;
            student.DepartmentId = oldDepartmentId;
            student.Semester = oldSemester;
            student.Email = oldEmail;
            student.Phone = oldPhone;
            _store.RebuildIndexes();
            RestorePeopleFiles(exception);
            throw;
        }

        return CreateProfile(student);
    }

    /// <summary>
    /// Activates or deactivates a student account. Deactivation keeps the
    /// profile and history intact and blocks future logins.
    /// </summary>
    public StudentProfile SetStudentActive(
        LoginSession? session,
        string? registrationNo,
        bool isActive)
    {
        _authorization.RequireRole(session, Role.Admin);

        Student student = FindRequiredStudent(registrationNo);
        User user = FindRequiredUser(student);

        if (user.IsActive == isActive && student.IsActive == isActive)
        {
            return CreateProfile(student);
        }

        bool oldUserActive = user.IsActive;
        bool oldStudentActive = student.IsActive;

        user.IsActive = isActive;
        student.IsActive = isActive;
        _store.RebuildIndexes();

        try
        {
            SavePeopleFiles();

            string actionType = isActive ? "StudentActivated" : "StudentDeactivated";
            string actionWord = isActive ? "Activated" : "Deactivated";
            ActivityLogger.Append(
                _store,
                session!.UserId,
                actionType,
                actionWord + " student " + student.FullName
                    + " (" + student.RegistrationNo + ")");
        }
        catch (StorageException exception)
        {
            user.IsActive = oldUserActive;
            student.IsActive = oldStudentActive;
            _store.RebuildIndexes();
            RestorePeopleFiles(exception);
            throw;
        }

        return CreateProfile(student);
    }

    /// <summary>Convenience wrapper for <see cref="SetStudentActive"/>.</summary>
    public StudentProfile DeactivateStudent(LoginSession? session, string? registrationNo)
    {
        return SetStudentActive(session, registrationNo, false);
    }

    /// <summary>Convenience wrapper for <see cref="SetStudentActive"/>.</summary>
    public StudentProfile ActivateStudent(LoginSession? session, string? registrationNo)
    {
        return SetStudentActive(session, registrationNo, true);
    }

    /// <summary>
    /// Hard-deletes a student only when no reservation, complaint or event
    /// registration references the account. Otherwise a ConflictException
    /// explains which records block the delete and suggests deactivation.
    /// </summary>
    public void DeleteStudent(LoginSession? session, string? registrationNo)
    {
        _authorization.RequireRole(session, Role.Admin);

        Student student = FindRequiredStudent(registrationNo);
        User user = FindRequiredUser(student);
        EnsureStudentCanBeDeleted(student);

        int userIndex = _store.Users.IndexOf(user);
        int studentIndex = _store.Students.IndexOf(student);

        _store.Users.Remove(user);
        _store.Students.Remove(student);
        _store.RebuildIndexes();

        try
        {
            SavePeopleFiles();
            ActivityLogger.Append(
                _store,
                session!.UserId,
                "StudentDeleted",
                "Deleted student " + student.FullName
                    + " (" + student.RegistrationNo + ")");
        }
        catch (StorageException exception)
        {
            if (userIndex >= 0)
            {
                // InsertAt restores the original list position after rollback.
                _store.Users.InsertAt(userIndex, user);
            }

            if (studentIndex >= 0)
            {
                _store.Students.InsertAt(studentIndex, student);
            }

            _store.RebuildIndexes();
            RestorePeopleFiles(exception);
            throw;
        }
    }

    private Student FindRequiredStudent(string? registrationNo)
    {
        string key = ValidationHelper.RequireText(
            registrationNo,
            "RegistrationNo",
            maxLength: 40);

        if (!_store.StudentsByRegistrationNo.TryGet(key, out Student student))
        {
            throw new NotFoundException(
                "Student '" + key + "' was not found.");
        }

        return student;
    }

    private User FindRequiredUser(Student student)
    {
        if (!_store.UsersById.TryGet(student.UserId, out User user))
        {
            throw new NotFoundException(
                "The login account for student '" + student.RegistrationNo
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

    private string ValidatePassword(string? value, string fieldName)
    {
        return ValidationHelper.RequireText(
            value,
            fieldName,
            minLength: MinimumPasswordLength,
            maxLength: MaximumPasswordLength);
    }

    private string ResolvePasswordHash(User user, string? newPassword)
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

    private string ResolveRegistrationNoForCreate(string? requestedRegistrationNo)
    {
        if (!string.IsNullOrWhiteSpace(requestedRegistrationNo))
        {
            string explicitId = ValidationHelper.RequireText(
                requestedRegistrationNo,
                "RegistrationNo",
                maxLength: 40);

            if (_store.StudentsByRegistrationNo.ContainsKey(explicitId))
            {
                throw new DuplicateException(
                    "RegistrationNo",
                    "Registration number '" + explicitId + "' already exists.");
            }

            return explicitId;
        }

        Student[] students = _store.Students.ToArray();
        string[] existingIds = new string[students.Length];

        for (int i = 0; i < students.Length; i++)
        {
            existingIds[i] = students[i].RegistrationNo;
        }

        return IdGenerator.NextId(RegistrationPrefix, existingIds);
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

    private void EnsureStudentCanBeDeleted(Student student)
    {
        int reservationCount = 0;
        int complaintCount = 0;
        int registrationCount = 0;

        Reservation[] reservations = _store.Reservations.ToArray();

        for (int i = 0; i < reservations.Length; i++)
        {
            if (reservations[i].UserId == student.UserId)
            {
                reservationCount++;
            }
        }

        Complaint[] complaints = _store.Complaints.ToArray();

        for (int i = 0; i < complaints.Length; i++)
        {
            bool submittedByStudent = complaints[i].SubmittedByUserId == student.UserId;
            bool assignedToStudent = complaints[i].AssignedTo == student.UserId;

            if (submittedByStudent || assignedToStudent)
            {
                complaintCount++;
            }
        }

        EventRegistration[] registrations = _store.EventRegistrations.ToArray();

        for (int i = 0; i < registrations.Length; i++)
        {
            string registeredStudentId = registrations[i].StudentId;
            bool matchesProfile = registeredStudentId == student.RegistrationNo;
            bool matchesAccount = registeredStudentId == student.UserId;

            if (matchesProfile || matchesAccount)
            {
                registrationCount++;
            }
        }

        int totalDependents = reservationCount + complaintCount + registrationCount;

        if (totalDependents == 0)
        {
            return;
        }

        throw new ConflictException(
            "Cannot delete student '" + student.FullName + "' ("
            + student.RegistrationNo + ") because " + reservationCount
            + " reservation(s), " + complaintCount + " complaint(s) and "
            + registrationCount + " event registration(s) still reference it. "
            + "Deactivate the account instead so history stays intact.");
    }

    /// <summary>
    /// Builds the sorted registration-number view by walking the custom BST
    /// in order and resolving each key through the hash table. O(n).
    /// </summary>
    private StudentProfile[] BuildProfilesFromRegistrationIndex(bool descending)
    {
        string[] keys = _store.StudentRegistrationNumbers.InOrder();
        CustomLinkedList<StudentProfile> profiles = new CustomLinkedList<StudentProfile>();

        for (int i = 0; i < keys.Length; i++)
        {
            if (_store.StudentsByRegistrationNo.TryGet(keys[i], out Student student))
            {
                profiles.AddLast(CreateProfile(student));
            }
        }

        StudentProfile[] result = profiles.ToArray();

        if (descending)
        {
            ReverseArray(result);
        }

        return result;
    }

    private StudentProfile[] BuildAllProfiles()
    {
        Student[] students = _store.Students.ToArray();
        StudentProfile[] profiles = new StudentProfile[students.Length];

        for (int i = 0; i < students.Length; i++)
        {
            profiles[i] = CreateProfile(students[i]);
        }

        return profiles;
    }

    private StudentProfile CreateProfile(Student student)
    {
        User? user = null;

        if (!string.IsNullOrWhiteSpace(student.UserId))
        {
            _store.UsersById.TryGet(student.UserId, out user);
        }

        string departmentName = "(missing department)";

        if (_store.DepartmentsById.TryGet(
                student.DepartmentId,
                out Department department))
        {
            departmentName = department.DepartmentName;
        }

        StudentProfile profile = new StudentProfile();
        profile.UserId = student.UserId;
        profile.RegistrationNo = student.RegistrationNo;
        profile.Username = user is null ? "(missing account)" : user.Username;
        profile.FullName = student.FullName;
        profile.DepartmentId = student.DepartmentId;
        profile.DepartmentName = departmentName;
        profile.Semester = student.Semester;
        profile.Email = student.Email;
        profile.Phone = student.Phone;
        profile.IsActive = user is null ? student.IsActive : user.IsActive;
        return profile;
    }

    private static bool MatchesSearch(StudentProfile profile, string term)
    {
        return ContainsText(profile.RegistrationNo, term)
            || ContainsText(profile.FullName, term)
            || ContainsText(profile.Username, term)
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
        StudentProfile[] profiles,
        StudentSortField sortBy,
        bool descending)
    {
        SortAlgorithms.MergeSort(profiles, new StudentProfileComparer(sortBy));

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

    private void SavePeopleFiles()
    {
        new UserRepository(_store.DataFolder).SaveAll(_store.Users.ToArray());
        new StudentRepository(_store.DataFolder).SaveAll(_store.Students.ToArray());
    }

    private void RestorePeopleFiles(Exception originalException)
    {
        try
        {
            SavePeopleFiles();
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

    /// <summary>Orders student profiles by one chosen field with deterministic ties.</summary>
    private sealed class StudentProfileComparer : IComparer<StudentProfile>
    {
        private readonly StudentSortField _sortBy;

        public StudentProfileComparer(StudentSortField sortBy)
        {
            _sortBy = sortBy;
        }

        public int Compare(StudentProfile? first, StudentProfile? second)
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
                case StudentSortField.RegistrationNo:
                    result = CompareText(first.RegistrationNo, second.RegistrationNo);
                    break;
                case StudentSortField.FullName:
                    result = CompareText(first.FullName, second.FullName);
                    break;
                case StudentSortField.Semester:
                    result = first.Semester.CompareTo(second.Semester);
                    break;
                case StudentSortField.Department:
                    result = CompareText(first.DepartmentName, second.DepartmentName);
                    break;
                case StudentSortField.Email:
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

            return CompareText(first.RegistrationNo, second.RegistrationNo);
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
