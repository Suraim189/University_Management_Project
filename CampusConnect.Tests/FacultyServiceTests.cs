using System.IO;
using CampusConnect.DataAccess;
using CampusConnect.Models;
using CampusConnect.Services;
using CampusConnect.Utilities;
using Xunit;

namespace CampusConnect.Tests;

public sealed class FacultyServiceTests
{
    [Fact]
    public void Constructor_NullArguments_ThrowArgumentNullException()
    {
        CampusDataStore store = new CampusDataStore(Path.Combine(Path.GetTempPath(), "Unused"));

        Assert.Throws<ArgumentNullException>(
            () => new FacultyService(null!, new AuthorizationService()));
        Assert.Throws<ArgumentNullException>(
            () => new FacultyService(store, null!));
    }

    [Fact]
    public void CreateFaculty_Admin_CreatesAccountProfileIndexesFilesAndActivity()
    {
        string folder = CreateTempFolder();

        try
        {
            CampusDataStore store = CreateStore(folder);
            FacultyService service = CreateService(store);
            FacultyCreateRequest request = CreateRequest();

            FacultyProfile profile = service.CreateFaculty(
                CreateSession(Role.Admin),
                request);

            Assert.Equal("USR-0002", profile.UserId);
            Assert.Equal("FAC-0001", profile.FacultyId);
            Assert.Equal("newfaculty", profile.Username);
            Assert.Equal("Imran Malik", profile.FullName);
            Assert.Equal("DEP-0001", profile.DepartmentId);
            Assert.Equal("Computer Science", profile.DepartmentName);
            Assert.Equal("Assistant Professor", profile.Designation);
            Assert.Equal("imran@example.edu", profile.Email);
            Assert.Equal("03001112233", profile.Phone);
            Assert.True(profile.IsActive);

            Assert.Equal(2, store.Users.Count);
            Assert.Equal(1, store.FacultyMembers.Count);
            Assert.True(store.UsersByUsername.ContainsKey("newfaculty"));
            Assert.True(store.UsersById.TryGet("USR-0002", out User createdUser));
            Assert.Equal(Role.Faculty, createdUser.Role);
            Assert.NotEqual("Faculty@123", createdUser.PasswordHash);
            Assert.True(PasswordHasher.VerifyPassword("Faculty@123", createdUser.PasswordHash));
            Assert.True(store.FacultyById.ContainsKey("FAC-0001"));
            Assert.True(store.FacultyByUserId.ContainsKey("USR-0002"));
            Assert.True(store.FacultyIds.Contains("FAC-0001"));
            Assert.Equal(1, store.Activities.Count);
            Assert.Equal("FacultyAdded", store.Activities.GetAt(0).ActionType);

            CampusDataStore reloaded = CampusDataStore.Load(folder);
            Assert.Equal(1, reloaded.FacultyMembers.Count);
            Assert.True(reloaded.FacultyById.TryGet("FAC-0001", out Faculty saved));
            Assert.Equal("Imran Malik", saved.FullName);
        }
        finally
        {
            DeleteTempFolder(folder);
        }
    }

    [Fact]
    public void CreateFaculty_DuplicateUsername_ThrowsDuplicateException()
    {
        string folder = CreateTempFolder();

        try
        {
            CampusDataStore store = CreateStore(folder);
            FacultyService service = CreateService(store);
            FacultyCreateRequest request = CreateRequest();
            request.Username = "Admin";

            DuplicateException exception = Assert.Throws<DuplicateException>(
                () => service.CreateFaculty(CreateSession(Role.Admin), request));

            Assert.Equal("Username", exception.FieldName);
            Assert.Equal(0, store.FacultyMembers.Count);
        }
        finally
        {
            DeleteTempFolder(folder);
        }
    }

    [Fact]
    public void CreateFaculty_DuplicateFacultyId_ThrowsDuplicateException()
    {
        string folder = CreateTempFolder();

        try
        {
            CampusDataStore store = CreateStore(folder);
            FacultyService service = CreateService(store);
            LoginSession admin = CreateSession(Role.Admin);
            service.CreateFaculty(admin, CreateRequest());
            FacultyCreateRequest second = CreateRequest();
            second.Username = "secondfaculty";
            second.Email = "second@example.edu";
            second.FacultyId = "FAC-0001";

            DuplicateException exception = Assert.Throws<DuplicateException>(
                () => service.CreateFaculty(admin, second));

            Assert.Equal("FacultyId", exception.FieldName);
            Assert.Equal(1, store.FacultyMembers.Count);
        }
        finally
        {
            DeleteTempFolder(folder);
        }
    }

    [Fact]
    public void CreateFaculty_DuplicateEmailUsedByStudent_ThrowsDuplicateException()
    {
        string folder = CreateTempFolder();

        try
        {
            CampusDataStore store = CreateStore(folder);
            store.Users.AddLast(new User
            {
                UserId = "USR-0003",
                Username = "student1",
                PasswordHash = "100000.a.b",
                Role = Role.Student,
                IsActive = true
            });
            store.Students.AddLast(new Student
            {
                UserId = "USR-0003",
                RegistrationNo = "STU-0001",
                FullName = "Suraim Ahmad",
                DepartmentId = "DEP-0001",
                Semester = 5,
                Email = "shared@example.edu"
            });
            store.RebuildIndexes();

            FacultyService service = CreateService(store);
            FacultyCreateRequest request = CreateRequest();
            request.Email = "Shared@Example.edu";

            DuplicateException exception = Assert.Throws<DuplicateException>(
                () => service.CreateFaculty(CreateSession(Role.Admin), request));

            Assert.Equal("Email", exception.FieldName);
            Assert.Equal(0, store.FacultyMembers.Count);
        }
        finally
        {
            DeleteTempFolder(folder);
        }
    }

    [Fact]
    public void CreateFaculty_MissingDepartmentOrDesignation_ThrowsValidationException()
    {
        string folder = CreateTempFolder();

        try
        {
            CampusDataStore store = CreateStore(folder);
            FacultyService service = CreateService(store);
            LoginSession admin = CreateSession(Role.Admin);
            FacultyCreateRequest missingDepartment = CreateRequest();
            missingDepartment.DepartmentId = "DEP-9999";
            FacultyCreateRequest missingDesignation = CreateRequest();
            missingDesignation.Designation = " ";

            ValidationException departmentError = Assert.Throws<ValidationException>(
                () => service.CreateFaculty(admin, missingDepartment));
            ValidationException designationError = Assert.Throws<ValidationException>(
                () => service.CreateFaculty(admin, missingDesignation));

            Assert.Equal("DepartmentId", departmentError.FieldName);
            Assert.Equal("Designation", designationError.FieldName);
        }
        finally
        {
            DeleteTempFolder(folder);
        }
    }

    [Fact]
    public void CreateFaculty_NonAdminRole_ThrowsAuthorizationException()
    {
        string folder = CreateTempFolder();

        try
        {
            CampusDataStore store = CreateStore(folder);
            FacultyService service = CreateService(store);

            Assert.Throws<AuthorizationException>(
                () => service.CreateFaculty(CreateSession(Role.Faculty), CreateRequest()));
            Assert.Throws<AuthorizationException>(
                () => service.CreateFaculty(CreateSession(Role.Student), CreateRequest()));
        }
        finally
        {
            DeleteTempFolder(folder);
        }
    }

    [Fact]
    public void GetFaculty_SearchSortAndBstOrder_ReturnsExpectedRows()
    {
        string folder = CreateTempFolder();

        try
        {
            CampusDataStore store = CreateStore(folder);
            FacultyService service = CreateService(store);
            LoginSession admin = CreateSession(Role.Admin);
            service.CreateFaculty(admin, CreateRequest());
            FacultyCreateRequest second = CreateRequest();
            second.Username = "faculty2";
            second.FacultyId = "FAC-0002";
            second.FullName = "Zara Ali";
            second.Designation = "Lecturer";
            second.Email = "zara@example.edu";
            service.CreateFaculty(admin, second);

            FacultyProfile[] byName = service.GetFaculty(
                admin,
                null,
                FacultySortField.FullName,
                false);
            FacultyProfile[] byId = service.GetFaculty(
                admin,
                null,
                FacultySortField.FacultyId,
                true);
            FacultyProfile[] found = service.GetFaculty(
                admin,
                "zara",
                FacultySortField.FullName,
                false);
            FacultyProfile? exact = service.FindByFacultyId(admin, "FAC-0002");

            Assert.Equal("Imran Malik", byName[0].FullName);
            Assert.Equal("Zara Ali", byName[1].FullName);
            Assert.Equal("FAC-0002", byId[0].FacultyId);
            Assert.Equal("FAC-0001", byId[1].FacultyId);
            Assert.Single(found);
            Assert.Equal("FAC-0002", found[0].FacultyId);
            Assert.NotNull(exact);
            Assert.Equal("Zara Ali", exact!.FullName);
        }
        finally
        {
            DeleteTempFolder(folder);
        }
    }

    [Fact]
    public void GetFaculty_StudentRole_ThrowsAuthorizationException()
    {
        string folder = CreateTempFolder();

        try
        {
            CampusDataStore store = CreateStore(folder);
            FacultyService service = CreateService(store);

            Assert.Throws<AuthorizationException>(
                () => service.GetFaculty(
                    CreateSession(Role.Student),
                    null,
                    FacultySortField.FullName,
                    false));
        }
        finally
        {
            DeleteTempFolder(folder);
        }
    }

    [Fact]
    public void UpdateFaculty_ValidChanges_UpdatesIndexesPasswordAndFile()
    {
        string folder = CreateTempFolder();

        try
        {
            CampusDataStore store = CreateStore(folder);
            FacultyService service = CreateService(store);
            LoginSession admin = CreateSession(Role.Admin);
            service.CreateFaculty(admin, CreateRequest());

            FacultyUpdateRequest request = new FacultyUpdateRequest();
            request.Username = "imran.malik";
            request.FullName = "Dr Imran Malik";
            request.DepartmentId = "DEP-0001";
            request.Designation = "Professor";
            request.Email = "imran.malik@example.edu";
            request.Phone = "03009998877";
            request.NewPassword = "NewFaculty@123";

            FacultyProfile updated = service.UpdateFaculty(admin, "FAC-0001", request);

            Assert.Equal("FAC-0001", updated.FacultyId);
            Assert.Equal("USR-0002", updated.UserId);
            Assert.Equal("imran.malik", updated.Username);
            Assert.Equal("Dr Imran Malik", updated.FullName);
            Assert.Equal("Professor", updated.Designation);
            Assert.Equal("imran.malik@example.edu", updated.Email);
            Assert.False(store.UsersByUsername.ContainsKey("newfaculty"));
            Assert.True(store.UsersByUsername.ContainsKey("imran.malik"));
            Assert.True(store.UsersById.TryGet("USR-0002", out User user));
            Assert.True(PasswordHasher.VerifyPassword("NewFaculty@123", user.PasswordHash));
            Assert.Equal("FacultyUpdated", store.Activities.GetAt(store.Activities.Count - 1).ActionType);

            CampusDataStore reloaded = CampusDataStore.Load(folder);
            Assert.True(reloaded.FacultyById.TryGet("FAC-0001", out Faculty saved));
            Assert.Equal("Professor", saved.Designation);
        }
        finally
        {
            DeleteTempFolder(folder);
        }
    }

    [Fact]
    public void SetFacultyActive_False_BlocksLoginAndPreservesHistory()
    {
        string folder = CreateTempFolder();

        try
        {
            CampusDataStore store = CreateStore(folder);
            FacultyService service = CreateService(store);
            LoginSession admin = CreateSession(Role.Admin);
            service.CreateFaculty(admin, CreateRequest());

            FacultyProfile deactivated = service.DeactivateFaculty(admin, "FAC-0001");

            Assert.False(deactivated.IsActive);
            Assert.Equal(1, store.FacultyMembers.Count);
            AuthenticationService authentication = new AuthenticationService(store);
            Assert.False(authentication.Login("newfaculty", "Faculty@123").Succeeded);

            FacultyProfile activated = service.ActivateFaculty(admin, "FAC-0001");
            Assert.True(activated.IsActive);
            Assert.True(authentication.Login("newfaculty", "Faculty@123").Succeeded);
        }
        finally
        {
            DeleteTempFolder(folder);
        }
    }

    [Fact]
    public void DeleteFaculty_NoDependents_RemovesAccountProfileIndexesAndFile()
    {
        string folder = CreateTempFolder();

        try
        {
            CampusDataStore store = CreateStore(folder);
            FacultyService service = CreateService(store);
            LoginSession admin = CreateSession(Role.Admin);
            service.CreateFaculty(admin, CreateRequest());

            service.DeleteFaculty(admin, "FAC-0001");

            Assert.Equal(1, store.Users.Count);
            Assert.Equal(0, store.FacultyMembers.Count);
            Assert.False(store.FacultyById.ContainsKey("FAC-0001"));
            Assert.False(store.FacultyByUserId.ContainsKey("USR-0002"));
            Assert.False(store.FacultyIds.Contains("FAC-0001"));
            Assert.False(store.UsersById.ContainsKey("USR-0002"));
            Assert.Empty(new FacultyRepository(folder).LoadAll());
            Assert.Equal("FacultyDeleted", store.Activities.GetAt(store.Activities.Count - 1).ActionType);
        }
        finally
        {
            DeleteTempFolder(folder);
        }
    }

    [Fact]
    public void DeleteFaculty_WithComplaintAssignedToFacultyId_ThrowsConflictException()
    {
        string folder = CreateTempFolder();

        try
        {
            CampusDataStore store = CreateStore(folder);
            FacultyService service = CreateService(store);
            LoginSession admin = CreateSession(Role.Admin);
            service.CreateFaculty(admin, CreateRequest());
            store.Complaints.AddLast(new Complaint
            {
                ComplaintId = "CMP-0001",
                SubmittedByUserId = "USR-0003",
                Category = "IT",
                Description = "Projector not working",
                AssignedTo = "FAC-0001"
            });

            Assert.Throws<ConflictException>(
                () => service.DeleteFaculty(admin, "FAC-0001"));
            Assert.Equal(1, store.FacultyMembers.Count);
            Assert.True(store.FacultyById.ContainsKey("FAC-0001"));
        }
        finally
        {
            DeleteTempFolder(folder);
        }
    }

    [Fact]
    public void DeleteFaculty_WithReservation_ThrowsConflictException()
    {
        string folder = CreateTempFolder();

        try
        {
            CampusDataStore store = CreateStore(folder);
            FacultyService service = CreateService(store);
            LoginSession admin = CreateSession(Role.Admin);
            service.CreateFaculty(admin, CreateRequest());
            store.Reservations.AddLast(new Reservation
            {
                ReservationId = "RSV-0001",
                UserId = "USR-0002",
                FacilityId = "FCL-0001",
                StartTime = DateTime.Now.AddHours(1),
                EndTime = DateTime.Now.AddHours(2)
            });

            Assert.Throws<ConflictException>(
                () => service.DeleteFaculty(admin, "FAC-0001"));
            Assert.Equal(1, store.FacultyMembers.Count);
        }
        finally
        {
            DeleteTempFolder(folder);
        }
    }

    [Fact]
    public void CreateFaculty_StorageFailure_RollsBackMemoryIndexesAndFiles()
    {
        string folder = CreateTempFolder();

        try
        {
            CampusDataStore store = CreateStore(folder);
            FacultyService service = CreateService(store);
            string activitiesPath = Path.Combine(folder, ActivityRepository.FileName);
            File.Delete(activitiesPath);
            Directory.CreateDirectory(activitiesPath);

            Assert.Throws<StorageException>(
                () => service.CreateFaculty(CreateSession(Role.Admin), CreateRequest()));

            Assert.Equal(1, store.Users.Count);
            Assert.Equal(0, store.FacultyMembers.Count);
            Assert.False(store.UsersByUsername.ContainsKey("newfaculty"));
            Assert.False(store.FacultyById.ContainsKey("FAC-0001"));
            Assert.False(store.FacultyIds.Contains("FAC-0001"));
            Assert.Equal(0, store.Activities.Count);
            Assert.Single(new UserRepository(folder).LoadAll());
            Assert.Empty(new FacultyRepository(folder).LoadAll());
        }
        finally
        {
            DeleteTempFolder(folder);
        }
    }

    [Fact]
    public void GetOwnProfile_Faculty_ReturnsSignedInFacultyProfile()
    {
        string folder = CreateTempFolder();

        try
        {
            CampusDataStore store = CreateStore(folder);
            FacultyService service = CreateService(store);
            service.CreateFaculty(CreateSession(Role.Admin), CreateRequest());
            LoginSession ownSession = new LoginSession(
                "USR-0002",
                "newfaculty",
                Role.Faculty,
                "Imran Malik");

            FacultyProfile profile = service.GetOwnProfile(ownSession);

            Assert.Equal("FAC-0001", profile.FacultyId);
            Assert.Throws<AuthorizationException>(
                () => service.GetOwnProfile(CreateSession(Role.Admin)));
        }
        finally
        {
            DeleteTempFolder(folder);
        }
    }

    private static FacultyService CreateService(CampusDataStore store)
    {
        return new FacultyService(store, new AuthorizationService());
    }

    private static FacultyCreateRequest CreateRequest()
    {
        FacultyCreateRequest request = new FacultyCreateRequest();
        request.Username = "newfaculty";
        request.Password = "Faculty@123";
        request.FullName = "Imran Malik";
        request.DepartmentId = "DEP-0001";
        request.Designation = "Assistant Professor";
        request.Email = "imran@example.edu";
        request.Phone = "03001112233";
        return request;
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
            "CampusConnectFacultyServiceTests",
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
