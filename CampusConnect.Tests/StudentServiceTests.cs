using System.IO;
using CampusConnect.DataAccess;
using CampusConnect.Models;
using CampusConnect.Services;
using CampusConnect.Utilities;
using Xunit;

namespace CampusConnect.Tests;

public sealed class StudentServiceTests
{
    [Fact]
    public void Constructor_NullArguments_ThrowArgumentNullException()
    {
        CampusDataStore store = new CampusDataStore(Path.Combine(Path.GetTempPath(), "Unused"));
        StudentService service = new StudentService(store, new AuthorizationService());

        Assert.Throws<ArgumentNullException>(
            () => new StudentService(null!, new AuthorizationService()));
        Assert.Throws<ArgumentNullException>(
            () => new StudentService(store, null!));
        Assert.NotNull(service);
    }

    [Fact]
    public void GetStudents_WithoutSession_ThrowsAuthorizationException()
    {
        string folder = CreateTempFolder();

        try
        {
            CampusDataStore store = CreateStore(folder);
            StudentService service = CreateService(store);

            Assert.Throws<AuthorizationException>(
                () => service.GetStudents(null, null, StudentSortField.FullName, false));
        }
        finally
        {
            DeleteTempFolder(folder);
        }
    }

    [Fact]
    public void GetStudents_StudentRole_ThrowsAuthorizationException()
    {
        string folder = CreateTempFolder();

        try
        {
            CampusDataStore store = CreateStore(folder);
            StudentService service = CreateService(store);

            Assert.Throws<AuthorizationException>(
                () => service.GetStudents(
                    CreateSession(Role.Student),
                    null,
                    StudentSortField.FullName,
                    false));
        }
        finally
        {
            DeleteTempFolder(folder);
        }
    }

    [Fact]
    public void CreateStudent_Admin_CreatesAccountProfileIndexesFilesAndActivity()
    {
        string folder = CreateTempFolder();

        try
        {
            CampusDataStore store = CreateStore(folder);
            StudentService service = CreateService(store);
            StudentCreateRequest request = CreateRequest();

            StudentProfile profile = service.CreateStudent(
                CreateSession(Role.Admin),
                request);

            Assert.Equal("USR-0002", profile.UserId);
            Assert.Equal("STU-0001", profile.RegistrationNo);
            Assert.Equal("newstudent", profile.Username);
            Assert.Equal("Nadia Ahmed", profile.FullName);
            Assert.Equal("DEP-0001", profile.DepartmentId);
            Assert.Equal("Computer Science", profile.DepartmentName);
            Assert.Equal(3, profile.Semester);
            Assert.Equal("nadia@example.edu", profile.Email);
            Assert.Equal("03001234567", profile.Phone);
            Assert.True(profile.IsActive);

            Assert.Equal(2, store.Users.Count);
            Assert.Equal(1, store.Students.Count);
            Assert.True(store.UsersByUsername.ContainsKey("newstudent"));
            Assert.True(store.UsersById.TryGet("USR-0002", out User createdUser));
            Assert.Equal(Role.Student, createdUser.Role);
            Assert.NotEqual("Student@123", createdUser.PasswordHash);
            Assert.True(PasswordHasher.VerifyPassword("Student@123", createdUser.PasswordHash));
            Assert.True(store.StudentsByRegistrationNo.ContainsKey("STU-0001"));
            Assert.True(store.StudentsByUserId.ContainsKey("USR-0002"));
            Assert.True(store.StudentRegistrationNumbers.Contains("STU-0001"));
            Assert.Equal(1, store.Activities.Count);
            Assert.Equal("StudentAdded", store.Activities.GetAt(0).ActionType);

            CampusDataStore reloaded = CampusDataStore.Load(folder);
            Assert.Equal(2, reloaded.Users.Count);
            Assert.Equal(1, reloaded.Students.Count);
            Assert.Equal("Nadia Ahmed", reloaded.StudentsByRegistrationNo
                .TryGet("STU-0001", out Student savedStudent)
                ? savedStudent.FullName
                : string.Empty);
            Assert.Equal("StudentAdded", reloaded.Activities.GetAt(0).ActionType);
        }
        finally
        {
            DeleteTempFolder(folder);
        }
    }

    [Fact]
    public void CreateStudent_DuplicateUsernameInDifferentCase_ThrowsDuplicateException()
    {
        string folder = CreateTempFolder();

        try
        {
            CampusDataStore store = CreateStore(folder);
            StudentService service = CreateService(store);
            StudentCreateRequest request = CreateRequest();
            request.Username = "ADMIN";

            DuplicateException exception = Assert.Throws<DuplicateException>(
                () => service.CreateStudent(CreateSession(Role.Admin), request));

            Assert.Equal("Username", exception.FieldName);
            Assert.Equal(1, store.Users.Count);
            Assert.Equal(0, store.Students.Count);
        }
        finally
        {
            DeleteTempFolder(folder);
        }
    }

    [Fact]
    public void CreateStudent_DuplicateEmailUsedByFaculty_ThrowsDuplicateException()
    {
        string folder = CreateTempFolder();

        try
        {
            CampusDataStore store = CreateStore(folder);
            store.Users.AddLast(new User
            {
                UserId = "USR-0003",
                Username = "faculty1",
                PasswordHash = "100000.a.b",
                Role = Role.Faculty,
                IsActive = true
            });
            store.FacultyMembers.AddLast(new Faculty
            {
                UserId = "USR-0003",
                FacultyId = "FAC-0001",
                FullName = "Ayesha Khan",
                DepartmentId = "DEP-0001",
                Designation = "Lecturer",
                Email = "shared@example.edu"
            });
            store.RebuildIndexes();

            StudentService service = CreateService(store);
            StudentCreateRequest request = CreateRequest();
            request.Email = "SHARED@example.edu";

            DuplicateException exception = Assert.Throws<DuplicateException>(
                () => service.CreateStudent(CreateSession(Role.Admin), request));

            Assert.Equal("Email", exception.FieldName);
            Assert.Equal(0, store.Students.Count);
        }
        finally
        {
            DeleteTempFolder(folder);
        }
    }

    [Fact]
    public void CreateStudent_MissingDepartment_ThrowsValidationException()
    {
        string folder = CreateTempFolder();

        try
        {
            CampusDataStore store = CreateStore(folder);
            StudentService service = CreateService(store);
            StudentCreateRequest request = CreateRequest();
            request.DepartmentId = "DEP-9999";

            ValidationException exception = Assert.Throws<ValidationException>(
                () => service.CreateStudent(CreateSession(Role.Admin), request));

            Assert.Equal("DepartmentId", exception.FieldName);
        }
        finally
        {
            DeleteTempFolder(folder);
        }
    }

    [Fact]
    public void CreateStudent_InvalidSemester_ThrowsValidationException()
    {
        string folder = CreateTempFolder();

        try
        {
            CampusDataStore store = CreateStore(folder);
            StudentService service = CreateService(store);
            StudentCreateRequest request = CreateRequest();
            request.Semester = 13;

            ValidationException exception = Assert.Throws<ValidationException>(
                () => service.CreateStudent(CreateSession(Role.Admin), request));

            Assert.Equal("Semester", exception.FieldName);
        }
        finally
        {
            DeleteTempFolder(folder);
        }
    }

    [Fact]
    public void CreateStudent_NonAdminRole_ThrowsAuthorizationException()
    {
        string folder = CreateTempFolder();

        try
        {
            CampusDataStore store = CreateStore(folder);
            StudentService service = CreateService(store);

            Assert.Throws<AuthorizationException>(
                () => service.CreateStudent(CreateSession(Role.Faculty), CreateRequest()));
            Assert.Equal(1, store.Users.Count);
        }
        finally
        {
            DeleteTempFolder(folder);
        }
    }

    [Fact]
    public void GetStudents_SearchAndSortByName_ReturnsMatchingRowsInOrder()
    {
        string folder = CreateTempFolder();

        try
        {
            CampusDataStore store = CreateStore(folder);
            StudentService service = CreateService(store);
            LoginSession admin = CreateSession(Role.Admin);
            CreateStudent(service, admin, "student2", "STU-0002", "Zara Khan", 4, "zara@example.edu");
            CreateStudent(service, admin, "student3", "STU-0003", "Ali Raza", 2, "ali@example.edu");
            CreateStudent(service, admin, "student4", "STU-0004", "Ayesha Ali", 3, "ayesha@example.edu");

            StudentProfile[] ascending = service.GetStudents(
                admin,
                null,
                StudentSortField.FullName,
                false);
            StudentProfile[] descending = service.GetStudents(
                admin,
                null,
                StudentSortField.FullName,
                true);
            StudentProfile[] matches = service.GetStudents(
                admin,
                "ali",
                StudentSortField.FullName,
                false);

            Assert.Equal(3, ascending.Length);
            Assert.Equal("Ali Raza", ascending[0].FullName);
            Assert.Equal("Ayesha Ali", ascending[1].FullName);
            Assert.Equal("Zara Khan", ascending[2].FullName);
            Assert.Equal("Zara Khan", descending[0].FullName);
            Assert.Equal("Ayesha Ali", descending[1].FullName);
            Assert.Equal(2, matches.Length);
            Assert.Equal("Ali Raza", matches[0].FullName);
            Assert.Equal("Ayesha Ali", matches[1].FullName);
        }
        finally
        {
            DeleteTempFolder(folder);
        }
    }

    [Fact]
    public void GetStudents_SortByRegistrationNo_UsesBstOrderDescending()
    {
        string folder = CreateTempFolder();

        try
        {
            CampusDataStore store = CreateStore(folder);
            StudentService service = CreateService(store);
            LoginSession admin = CreateSession(Role.Admin);
            CreateStudent(service, admin, "student2", "STU-0002", "Zara Khan", 4, "zara@example.edu");
            CreateStudent(service, admin, "student3", "STU-0001", "Ali Raza", 2, "ali@example.edu");
            CreateStudent(service, admin, "student4", "STU-0003", "Ayesha Ali", 3, "ayesha@example.edu");

            StudentProfile[] ascending = service.GetStudents(
                admin,
                null,
                StudentSortField.RegistrationNo,
                false);
            StudentProfile[] descending = service.GetStudents(
                admin,
                null,
                StudentSortField.RegistrationNo,
                true);

            Assert.Equal("STU-0001", ascending[0].RegistrationNo);
            Assert.Equal("STU-0002", ascending[1].RegistrationNo);
            Assert.Equal("STU-0003", ascending[2].RegistrationNo);
            Assert.Equal("STU-0003", descending[0].RegistrationNo);
            Assert.Equal("STU-0001", descending[2].RegistrationNo);
        }
        finally
        {
            DeleteTempFolder(folder);
        }
    }

    [Fact]
    public void FindByRegistrationNo_ExactKey_ReturnsProfileOrNull()
    {
        string folder = CreateTempFolder();

        try
        {
            CampusDataStore store = CreateStore(folder);
            StudentService service = CreateService(store);
            LoginSession admin = CreateSession(Role.Admin);
            CreateStudent(service, admin, "student2", "STU-0002", "Zara Khan", 4, "zara@example.edu");

            StudentProfile? found = service.FindByRegistrationNo(admin, "STU-0002");
            StudentProfile? missing = service.FindByRegistrationNo(admin, "STU-9999");

            Assert.NotNull(found);
            Assert.Equal("Zara Khan", found!.FullName);
            Assert.Null(missing);
        }
        finally
        {
            DeleteTempFolder(folder);
        }
    }

    [Fact]
    public void UpdateStudent_ValidChanges_UpdatesLinkedDataIndexesPasswordAndFile()
    {
        string folder = CreateTempFolder();

        try
        {
            CampusDataStore store = CreateStore(folder);
            StudentService service = CreateService(store);
            LoginSession admin = CreateSession(Role.Admin);
            CreateStudent(service, admin, "student2", "STU-0002", "Zara Khan", 4, "zara@example.edu");

            StudentUpdateRequest request = new StudentUpdateRequest();
            request.Username = "zara.khan";
            request.FullName = "Zara Khan Updated";
            request.DepartmentId = "DEP-0001";
            request.Semester = 6;
            request.Email = "zara.updated@example.edu";
            request.Phone = "03007654321";
            request.NewPassword = "NewPassword@123";

            StudentProfile updated = service.UpdateStudent(admin, "STU-0002", request);

            Assert.Equal("STU-0002", updated.RegistrationNo);
            Assert.Equal("USR-0002", updated.UserId);
            Assert.Equal("zara.khan", updated.Username);
            Assert.Equal("Zara Khan Updated", updated.FullName);
            Assert.Equal(6, updated.Semester);
            Assert.Equal("zara.updated@example.edu", updated.Email);
            Assert.Equal("03007654321", updated.Phone);
            Assert.False(store.UsersByUsername.ContainsKey("student2"));
            Assert.True(store.UsersByUsername.ContainsKey("zara.khan"));
            Assert.True(store.UsersById.TryGet("USR-0002", out User user));
            Assert.True(PasswordHasher.VerifyPassword("NewPassword@123", user.PasswordHash));
            Assert.Equal("StudentUpdated", store.Activities.GetAt(store.Activities.Count - 1).ActionType);

            CampusDataStore reloaded = CampusDataStore.Load(folder);
            Assert.True(reloaded.StudentsByRegistrationNo.TryGet("STU-0002", out Student saved));
            Assert.Equal("Zara Khan Updated", saved.FullName);
            Assert.True(reloaded.UsersById.TryGet("USR-0002", out User savedUser));
            Assert.Equal("zara.khan", savedUser.Username);
        }
        finally
        {
            DeleteTempFolder(folder);
        }
    }

    [Fact]
    public void SetStudentActive_False_BlocksLoginAndPreservesProfile()
    {
        string folder = CreateTempFolder();

        try
        {
            CampusDataStore store = CreateStore(folder);
            StudentService service = CreateService(store);
            LoginSession admin = CreateSession(Role.Admin);
            CreateStudent(service, admin, "student2", "STU-0002", "Zara Khan", 4, "zara@example.edu");

            StudentProfile deactivated = service.DeactivateStudent(admin, "STU-0002");

            Assert.False(deactivated.IsActive);
            Assert.Equal(1, store.Students.Count);
            Assert.True(store.StudentsByRegistrationNo.ContainsKey("STU-0002"));
            AuthenticationService authentication = new AuthenticationService(store);
            LoginResult result = authentication.Login("student2", "Student@123");
            Assert.False(result.Succeeded);

            StudentProfile activated = service.ActivateStudent(admin, "STU-0002");
            Assert.True(activated.IsActive);
            LoginResult secondResult = authentication.Login("student2", "Student@123");
            Assert.True(secondResult.Succeeded);
        }
        finally
        {
            DeleteTempFolder(folder);
        }
    }

    [Fact]
    public void DeleteStudent_NoDependents_RemovesUserProfileIndexesAndFile()
    {
        string folder = CreateTempFolder();

        try
        {
            CampusDataStore store = CreateStore(folder);
            StudentService service = CreateService(store);
            LoginSession admin = CreateSession(Role.Admin);
            CreateStudent(service, admin, "student2", "STU-0002", "Zara Khan", 4, "zara@example.edu");

            service.DeleteStudent(admin, "STU-0002");

            Assert.Equal(1, store.Users.Count);
            Assert.Equal(0, store.Students.Count);
            Assert.False(store.StudentsByRegistrationNo.ContainsKey("STU-0002"));
            Assert.False(store.StudentsByUserId.ContainsKey("USR-0002"));
            Assert.False(store.StudentRegistrationNumbers.Contains("STU-0002"));
            Assert.False(store.UsersById.ContainsKey("USR-0002"));
            Assert.Empty(new StudentRepository(folder).LoadAll());
            Assert.Single(new UserRepository(folder).LoadAll());
            Assert.Equal("StudentDeleted", store.Activities.GetAt(store.Activities.Count - 1).ActionType);
        }
        finally
        {
            DeleteTempFolder(folder);
        }
    }

    [Fact]
    public void DeleteStudent_WithReservation_ThrowsConflictExceptionAndKeepsRecord()
    {
        string folder = CreateTempFolder();

        try
        {
            CampusDataStore store = CreateStore(folder);
            StudentService service = CreateService(store);
            LoginSession admin = CreateSession(Role.Admin);
            CreateStudent(service, admin, "student2", "STU-0002", "Zara Khan", 4, "zara@example.edu");
            store.Reservations.AddLast(new Reservation
            {
                ReservationId = "RSV-0001",
                UserId = "USR-0002",
                FacilityId = "FCL-0001",
                StartTime = DateTime.Now.AddHours(1),
                EndTime = DateTime.Now.AddHours(2)
            });

            Assert.Throws<ConflictException>(
                () => service.DeleteStudent(admin, "STU-0002"));
            Assert.Equal(1, store.Students.Count);
            Assert.True(store.StudentsByRegistrationNo.ContainsKey("STU-0002"));
        }
        finally
        {
            DeleteTempFolder(folder);
        }
    }

    [Fact]
    public void DeleteStudent_WithEventRegistration_ThrowsConflictException()
    {
        string folder = CreateTempFolder();

        try
        {
            CampusDataStore store = CreateStore(folder);
            StudentService service = CreateService(store);
            LoginSession admin = CreateSession(Role.Admin);
            CreateStudent(service, admin, "student2", "STU-0002", "Zara Khan", 4, "zara@example.edu");
            store.EventRegistrations.AddLast(new EventRegistration
            {
                RegistrationId = "REG-0001",
                EventId = "EVT-0001",
                StudentId = "STU-0002",
                Status = RegistrationStatus.Registered
            });

            Assert.Throws<ConflictException>(
                () => service.DeleteStudent(admin, "STU-0002"));
            Assert.Equal(1, store.Students.Count);
        }
        finally
        {
            DeleteTempFolder(folder);
        }
    }

    [Fact]
    public void CreateStudent_ActivitySaveFailure_RollsBackMemoryIndexesAndFiles()
    {
        string folder = CreateTempFolder();

        try
        {
            CampusDataStore store = CreateStore(folder);
            StudentService service = CreateService(store);
            string activitiesPath = Path.Combine(folder, ActivityRepository.FileName);
            File.Delete(activitiesPath);
            Directory.CreateDirectory(activitiesPath);

            Assert.Throws<StorageException>(
                () => service.CreateStudent(CreateSession(Role.Admin), CreateRequest()));

            Assert.Equal(1, store.Users.Count);
            Assert.Equal(0, store.Students.Count);
            Assert.False(store.UsersByUsername.ContainsKey("newstudent"));
            Assert.False(store.StudentsByRegistrationNo.ContainsKey("STU-0001"));
            Assert.False(store.StudentRegistrationNumbers.Contains("STU-0001"));
            Assert.Equal(0, store.Activities.Count);
            Assert.Single(new UserRepository(folder).LoadAll());
            Assert.Empty(new StudentRepository(folder).LoadAll());
        }
        finally
        {
            DeleteTempFolder(folder);
        }
    }

    [Fact]
    public void GetOwnProfile_Student_ReturnsOwnProfileOnly()
    {
        string folder = CreateTempFolder();

        try
        {
            CampusDataStore store = CreateStore(folder);
            StudentService service = CreateService(store);
            LoginSession admin = CreateSession(Role.Admin);
            CreateStudent(service, admin, "student2", "STU-0002", "Zara Khan", 4, "zara@example.edu");
            LoginSession ownSession = new LoginSession(
                "USR-0002",
                "student2",
                Role.Student,
                "Zara Khan");

            StudentProfile profile = service.GetOwnProfile(ownSession);

            Assert.Equal("STU-0002", profile.RegistrationNo);
            Assert.Throws<AuthorizationException>(
                () => service.GetOwnProfile(CreateSession(Role.Admin)));
        }
        finally
        {
            DeleteTempFolder(folder);
        }
    }

    private static StudentService CreateService(CampusDataStore store)
    {
        return new StudentService(store, new AuthorizationService());
    }

    private static StudentCreateRequest CreateRequest()
    {
        StudentCreateRequest request = new StudentCreateRequest();
        request.Username = "newstudent";
        request.Password = "Student@123";
        request.FullName = "Nadia Ahmed";
        request.DepartmentId = "DEP-0001";
        request.Semester = 3;
        request.Email = "nadia@example.edu";
        request.Phone = "03001234567";
        return request;
    }

    private static StudentProfile CreateStudent(
        StudentService service,
        LoginSession session,
        string username,
        string registrationNo,
        string fullName,
        int semester,
        string email)
    {
        StudentCreateRequest request = new StudentCreateRequest();
        request.Username = username;
        request.Password = "Student@123";
        request.RegistrationNo = registrationNo;
        request.FullName = fullName;
        request.DepartmentId = "DEP-0001";
        request.Semester = semester;
        request.Email = email;
        return service.CreateStudent(session, request);
    }

    private static LoginSession CreateSession(Role role)
    {
        return new LoginSession("USR-0100", "admintest", role, "Test User");
    }

    private static CampusDataStore CreateStore(string folder)
    {
        CampusDataStore store = CampusDataStore.Load(folder);
        store.Departments.AddLast(new Department
        {
            DepartmentId = "DEP-0001",
            DepartmentName = "Computer Science",
            Description = "Computing department"
        });
        store.Users.AddLast(new User
        {
            UserId = "USR-0001",
            Username = "admin",
            PasswordHash = "100000.a.b",
            Role = Role.Admin,
            IsActive = true
        });
        store.RebuildIndexes();
        store.SaveAll();
        return store;
    }

    private static string CreateTempFolder()
    {
        string folder = Path.Combine(
            Path.GetTempPath(),
            "CampusConnectStudentServiceTests",
            Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(folder);
        return folder;
    }

    private static void DeleteTempFolder(string folder)
    {
        if (Directory.Exists(folder))
        {
            Directory.Delete(folder, true);
        }
    }
}
