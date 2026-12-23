using System.IO;
using CampusConnect.DataAccess;
using CampusConnect.Models;
using CampusConnect.Services;
using CampusConnect.Utilities;
using Xunit;

namespace CampusConnect.Tests;

public sealed class DepartmentServiceTests
{
    [Fact]
    public void Constructor_NullArguments_ThrowArgumentNullException()
    {
        CampusDataStore store = new CampusDataStore(Path.Combine(Path.GetTempPath(), "Unused"));

        Assert.Throws<ArgumentNullException>(
            () => new DepartmentService(null!, new AuthorizationService()));
        Assert.Throws<ArgumentNullException>(
            () => new DepartmentService(store, null!));
    }

    [Fact]
    public void CreateDepartment_Admin_CreatesRecordIndexesFileAndActivity()
    {
        string folder = CreateTempFolder();

        try
        {
            CampusDataStore store = CreateStore(folder);
            DepartmentService service = CreateService(store);
            DepartmentCreateRequest request = new DepartmentCreateRequest();
            request.DepartmentName = "Software Engineering";
            request.Description = "Software design and testing";

            DepartmentProfile profile = service.CreateDepartment(
                CreateSession(Role.Admin),
                request);

            Assert.Equal("DEP-0002", profile.DepartmentId);
            Assert.Equal("Software Engineering", profile.DepartmentName);
            Assert.Equal("Software design and testing", profile.Description);
            Assert.Equal(0, profile.StudentCount);
            Assert.Equal(0, profile.FacultyCount);
            Assert.Equal(2, store.Departments.Count);
            Assert.True(store.DepartmentsById.ContainsKey("DEP-0002"));
            Assert.True(store.DepartmentsByName.ContainsKey("software engineering"));
            Assert.True(store.DepartmentNames.Contains("Software Engineering"));
            Assert.Equal("DepartmentAdded", store.Activities.GetAt(0).ActionType);

            CampusDataStore reloaded = CampusDataStore.Load(folder);
            Assert.Equal(2, reloaded.Departments.Count);
            Assert.True(reloaded.DepartmentsById.TryGet("DEP-0002", out Department saved));
            Assert.Equal("Software Engineering", saved.DepartmentName);
            Assert.True(reloaded.DepartmentsByName.ContainsKey("SOFTWARE ENGINEERING"));
            Assert.True(reloaded.DepartmentNames.Contains("Software Engineering"));
        }
        finally
        {
            DeleteTempFolder(folder);
        }
    }

    [Fact]
    public void CreateDepartment_DuplicateNameDifferentCase_ThrowsDuplicateException()
    {
        string folder = CreateTempFolder();

        try
        {
            CampusDataStore store = CreateStore(folder);
            DepartmentService service = CreateService(store);
            DepartmentCreateRequest request = new DepartmentCreateRequest();
            request.DepartmentName = "computer science";

            DuplicateException exception = Assert.Throws<DuplicateException>(
                () => service.CreateDepartment(CreateSession(Role.Admin), request));

            Assert.Equal("DepartmentName", exception.FieldName);
            Assert.Equal(1, store.Departments.Count);
        }
        finally
        {
            DeleteTempFolder(folder);
        }
    }

    [Fact]
    public void CreateDepartment_DuplicateId_ThrowsDuplicateException()
    {
        string folder = CreateTempFolder();

        try
        {
            CampusDataStore store = CreateStore(folder);
            DepartmentService service = CreateService(store);
            DepartmentCreateRequest request = new DepartmentCreateRequest();
            request.DepartmentId = "DEP-0001";
            request.DepartmentName = "Software Engineering";

            DuplicateException exception = Assert.Throws<DuplicateException>(
                () => service.CreateDepartment(CreateSession(Role.Admin), request));

            Assert.Equal("DepartmentId", exception.FieldName);
        }
        finally
        {
            DeleteTempFolder(folder);
        }
    }

    [Fact]
    public void CreateDepartment_BlankName_ThrowsValidationException()
    {
        string folder = CreateTempFolder();

        try
        {
            CampusDataStore store = CreateStore(folder);
            DepartmentService service = CreateService(store);
            DepartmentCreateRequest request = new DepartmentCreateRequest();
            request.DepartmentName = " ";

            ValidationException exception = Assert.Throws<ValidationException>(
                () => service.CreateDepartment(CreateSession(Role.Admin), request));

            Assert.Equal("DepartmentName", exception.FieldName);
            Assert.Equal(1, store.Departments.Count);
        }
        finally
        {
            DeleteTempFolder(folder);
        }
    }

    [Fact]
    public void Mutations_NonAdminRoles_ThrowAuthorizationException()
    {
        string folder = CreateTempFolder();

        try
        {
            CampusDataStore store = CreateStore(folder);
            DepartmentService service = CreateService(store);
            DepartmentCreateRequest request = new DepartmentCreateRequest();
            request.DepartmentName = "Software Engineering";
            DepartmentUpdateRequest update = new DepartmentUpdateRequest();
            update.DepartmentName = "Computing";

            Assert.Throws<AuthorizationException>(
                () => service.CreateDepartment(CreateSession(Role.Faculty), request));
            Assert.Throws<AuthorizationException>(
                () => service.CreateDepartment(CreateSession(Role.Student), request));
            Assert.Throws<AuthorizationException>(
                () => service.UpdateDepartment(
                    CreateSession(Role.Faculty),
                    "DEP-0001",
                    update));
            Assert.Throws<AuthorizationException>(
                () => service.DeleteDepartment(CreateSession(Role.Faculty), "DEP-0001"));
            Assert.Equal(1, store.Departments.Count);
        }
        finally
        {
            DeleteTempFolder(folder);
        }
    }

    [Fact]
    public void GetDepartments_FacultyAndAdminAllowed_StudentDenied()
    {
        string folder = CreateTempFolder();

        try
        {
            CampusDataStore store = CreateStore(folder);
            DepartmentService service = CreateService(store);

            DepartmentProfile[] adminRows = service.GetDepartments(
                CreateSession(Role.Admin),
                null,
                DepartmentSortField.DepartmentName,
                false);
            DepartmentProfile[] facultyRows = service.GetDepartments(
                CreateSession(Role.Faculty),
                null,
                DepartmentSortField.DepartmentName,
                false);

            Assert.Single(adminRows);
            Assert.Single(facultyRows);
            Assert.Throws<AuthorizationException>(
                () => service.GetDepartments(
                    CreateSession(Role.Student),
                    null,
                    DepartmentSortField.DepartmentName,
                    false));
        }
        finally
        {
            DeleteTempFolder(folder);
        }
    }

    [Fact]
    public void GetDepartments_CountsSearchAndSort_ReturnsExpectedRows()
    {
        string folder = CreateTempFolder();

        try
        {
            CampusDataStore store = CreateStore(folder);
            DepartmentService service = CreateService(store);
            AddPersonRecords(store);
            store.RebuildIndexes();

            DepartmentProfile[] byName = service.GetDepartments(
                CreateSession(Role.Admin),
                null,
                DepartmentSortField.DepartmentName,
                false);
            DepartmentProfile[] descending = service.GetDepartments(
                CreateSession(Role.Admin),
                null,
                DepartmentSortField.DepartmentName,
                true);
            DepartmentProfile[] byStudents = service.GetDepartments(
                CreateSession(Role.Admin),
                null,
                DepartmentSortField.StudentCount,
                false);
            DepartmentProfile[] exactId = service.GetDepartments(
                CreateSession(Role.Admin),
                "DEP-0001",
                DepartmentSortField.DepartmentName,
                false);
            DepartmentProfile[] exactName = service.GetDepartments(
                CreateSession(Role.Admin),
                "computer science",
                DepartmentSortField.DepartmentName,
                false);

            Assert.Equal("Computer Science", byName[0].DepartmentName);
            Assert.Equal("Electrical Engineering", byName[1].DepartmentName);
            Assert.Equal("Electrical Engineering", descending[0].DepartmentName);
            Assert.Equal("Electrical Engineering", byStudents[0].DepartmentName);
            Assert.Equal(1, byStudents[0].StudentCount);
            Assert.Equal(1, byStudents[0].FacultyCount);
            Assert.Equal(2, byStudents[1].StudentCount);
            Assert.Equal(1, byStudents[1].FacultyCount);
            Assert.Single(exactId);
            Assert.Equal("Computer Science", exactId[0].DepartmentName);
            Assert.Single(exactName);
            Assert.Equal("DEP-0001", exactName[0].DepartmentId);
        }
        finally
        {
            DeleteTempFolder(folder);
        }
    }

    [Fact]
    public void UpdateDepartment_ChangesNameAndDescription_UpdatesIndexesAndLeaderViews()
    {
        string folder = CreateTempFolder();

        try
        {
            CampusDataStore store = CreateStore(folder);
            DepartmentService service = CreateService(store);
            AddPersonRecords(store);
            store.RebuildIndexes();
            DepartmentUpdateRequest request = new DepartmentUpdateRequest();
            request.DepartmentName = "Computing and Informatics";
            request.Description = "Updated description";

            DepartmentProfile updated = service.UpdateDepartment(
                CreateSession(Role.Admin),
                "DEP-0001",
                request);

            Assert.Equal("Computing and Informatics", updated.DepartmentName);
            Assert.Equal("Updated description", updated.Description);
            Assert.Equal(2, updated.StudentCount);
            Assert.Equal(1, updated.FacultyCount);
            Assert.False(store.DepartmentsByName.ContainsKey("Computer Science"));
            Assert.True(store.DepartmentsByName.ContainsKey("computing and informatics"));
            Assert.False(store.DepartmentNames.Contains("Computer Science"));
            Assert.True(store.DepartmentNames.Contains("Computing and Informatics"));

            StudentService studentService = new StudentService(store, new AuthorizationService());
            StudentProfile? student = studentService.FindByRegistrationNo(
                CreateSession(Role.Admin),
                "STU-0001");
            Assert.NotNull(student);
            Assert.Equal("Computing and Informatics", student!.DepartmentName);

            CampusDataStore reloaded = CampusDataStore.Load(folder);
            Assert.True(reloaded.DepartmentsById.TryGet("DEP-0001", out Department saved));
            Assert.Equal("Computing and Informatics", saved.DepartmentName);
            Assert.Equal("Updated description", saved.Description);
        }
        finally
        {
            DeleteTempFolder(folder);
        }
    }

    [Fact]
    public void DeleteDepartment_NoMembers_RemovesRecordIndexesAndFile()
    {
        string folder = CreateTempFolder();

        try
        {
            CampusDataStore store = CreateStore(folder);
            DepartmentService service = CreateService(store);
            DepartmentCreateRequest request = new DepartmentCreateRequest();
            request.DepartmentName = "Software Engineering";
            DepartmentProfile created = service.CreateDepartment(
                CreateSession(Role.Admin),
                request);

            service.DeleteDepartment(CreateSession(Role.Admin), created.DepartmentId);

            Assert.Equal(1, store.Departments.Count);
            Assert.False(store.DepartmentsById.ContainsKey(created.DepartmentId));
            Assert.False(store.DepartmentsByName.ContainsKey("software engineering"));
            Assert.False(store.DepartmentNames.Contains("Software Engineering"));
            Assert.Single(new DepartmentRepository(folder).LoadAll());
            Assert.Equal("DepartmentDeleted", store.Activities.GetAt(store.Activities.Count - 1).ActionType);
        }
        finally
        {
            DeleteTempFolder(folder);
        }
    }

    [Fact]
    public void DeleteDepartment_WithStudentOrFaculty_ThrowsConflictException()
    {
        string folder = CreateTempFolder();

        try
        {
            CampusDataStore store = CreateStore(folder);
            DepartmentService service = CreateService(store);
            AddPersonRecords(store);
            store.RebuildIndexes();

            Assert.Throws<ConflictException>(
                () => service.DeleteDepartment(CreateSession(Role.Admin), "DEP-0001"));
            Assert.Throws<ConflictException>(
                () => service.DeleteDepartment(CreateSession(Role.Admin), "DEP-0002"));
            Assert.Equal(2, store.Departments.Count);
            Assert.True(store.DepartmentsById.ContainsKey("DEP-0001"));
            Assert.True(store.DepartmentsById.ContainsKey("DEP-0002"));
        }
        finally
        {
            DeleteTempFolder(folder);
        }
    }

    [Fact]
    public void GetMembers_ReturnsSortedStudentsAndFacultyForDepartment()
    {
        string folder = CreateTempFolder();

        try
        {
            CampusDataStore store = CreateStore(folder);
            DepartmentService service = CreateService(store);
            AddPersonRecords(store);
            store.RebuildIndexes();

            DepartmentMembers members = service.GetMembers(
                CreateSession(Role.Faculty),
                "DEP-0001");

            Assert.Equal("Computer Science", members.Department.DepartmentName);
            Assert.Equal(2, members.Department.StudentCount);
            Assert.Equal(1, members.Department.FacultyCount);
            Assert.Equal(2, members.Students.Length);
            Assert.Equal("Ali Raza", members.Students[0].FullName);
            Assert.Equal("STU-0001", members.Students[0].MemberId);
            Assert.Equal("Semester 5", members.Students[0].Detail);
            Assert.Equal("Sara Khan", members.Students[1].FullName);
            Assert.Single(members.Faculty);
            Assert.Equal("Ayesha Khan", members.Faculty[0].FullName);
            Assert.Equal("FAC-0001", members.Faculty[0].MemberId);
            Assert.Equal("Assistant Professor", members.Faculty[0].Detail);
            Assert.Throws<NotFoundException>(
                () => service.GetMembers(CreateSession(Role.Admin), "DEP-9999"));
        }
        finally
        {
            DeleteTempFolder(folder);
        }
    }

    [Fact]
    public void CreateDepartment_ActivitySaveFailure_RollsBackMemoryIndexesAndFile()
    {
        string folder = CreateTempFolder();

        try
        {
            CampusDataStore store = CreateStore(folder);
            DepartmentService service = CreateService(store);
            string activitiesPath = Path.Combine(folder, ActivityRepository.FileName);
            File.Delete(activitiesPath);
            Directory.CreateDirectory(activitiesPath);
            DepartmentCreateRequest request = new DepartmentCreateRequest();
            request.DepartmentName = "Software Engineering";

            Assert.Throws<StorageException>(
                () => service.CreateDepartment(CreateSession(Role.Admin), request));

            Assert.Equal(1, store.Departments.Count);
            Assert.False(store.DepartmentsById.ContainsKey("DEP-0002"));
            Assert.False(store.DepartmentsByName.ContainsKey("software engineering"));
            Assert.False(store.DepartmentNames.Contains("Software Engineering"));
            Assert.Equal(0, store.Activities.Count);
            Assert.Single(new DepartmentRepository(folder).LoadAll());
        }
        finally
        {
            DeleteTempFolder(folder);
        }
    }

    private static DepartmentService CreateService(CampusDataStore store)
    {
        return new DepartmentService(store, new AuthorizationService());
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

    private static void AddPersonRecords(CampusDataStore store)
    {
        store.Departments.AddLast(new Department
        {
            DepartmentId = "DEP-0002",
            DepartmentName = "Electrical Engineering",
            Description = "Electrical department"
        });

        store.Users.AddLast(new User
        {
            UserId = "USR-0002",
            Username = "student1",
            PasswordHash = "100000.a.b",
            Role = Role.Student,
            IsActive = true
        });
        store.Users.AddLast(new User
        {
            UserId = "USR-0003",
            Username = "student2",
            PasswordHash = "100000.a.b",
            Role = Role.Student,
            IsActive = true
        });
        store.Users.AddLast(new User
        {
            UserId = "USR-0004",
            Username = "faculty1",
            PasswordHash = "100000.a.b",
            Role = Role.Faculty,
            IsActive = true
        });
        store.Users.AddLast(new User
        {
            UserId = "USR-0005",
            Username = "faculty2",
            PasswordHash = "100000.a.b",
            Role = Role.Faculty,
            IsActive = true
        });
        store.Users.AddLast(new User
        {
            UserId = "USR-0006",
            Username = "student3",
            PasswordHash = "100000.a.b",
            Role = Role.Student,
            IsActive = true
        });

        store.Students.AddLast(new Student
        {
            UserId = "USR-0002",
            RegistrationNo = "STU-0001",
            FullName = "Ali Raza",
            DepartmentId = "DEP-0001",
            Semester = 5,
            Email = "ali@example.edu"
        });
        store.Students.AddLast(new Student
        {
            UserId = "USR-0003",
            RegistrationNo = "STU-0002",
            FullName = "Sara Khan",
            DepartmentId = "DEP-0001",
            Semester = 3,
            Email = "sara@example.edu"
        });
        store.Students.AddLast(new Student
        {
            UserId = "USR-0006",
            RegistrationNo = "STU-0003",
            FullName = "Usman Tariq",
            DepartmentId = "DEP-0002",
            Semester = 1,
            Email = "usman@example.edu"
        });
        store.FacultyMembers.AddLast(new Faculty
        {
            UserId = "USR-0004",
            FacultyId = "FAC-0001",
            FullName = "Ayesha Khan",
            DepartmentId = "DEP-0001",
            Designation = "Assistant Professor",
            Email = "ayesha@example.edu"
        });
        store.FacultyMembers.AddLast(new Faculty
        {
            UserId = "USR-0005",
            FacultyId = "FAC-0002",
            FullName = "Bilal Ahmed",
            DepartmentId = "DEP-0002",
            Designation = "Lecturer",
            Email = "bilal@example.edu"
        });
    }

    private static string CreateTempFolder()
    {
        string folder = Path.Combine(
            Path.GetTempPath(),
            "CampusConnectDepartmentServiceTests",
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
