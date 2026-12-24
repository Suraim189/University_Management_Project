using System.IO;
using CampusConnect.DataAccess;
using CampusConnect.Models;
using CampusConnect.Services;
using CampusConnect.Utilities;
using Xunit;

namespace CampusConnect.Tests;

public sealed class AuthenticationServiceTests
{
    [Fact]
    public void Login_ValidAdminCredentials_ReturnsSessionAndLogsActivity()
    {
        string folder = CreateTempFolder();

        try
        {
            CampusDataStore store = CampusDataStore.Load(folder);
            AddUser(store, "USR-0001", "admin", "Admin@123", Role.Admin, isActive: true);
            store.SaveAll();

            AuthenticationService service = new AuthenticationService(store);
            LoginResult result = service.Login("admin", "Admin@123");

            Assert.True(result.Succeeded);
            Assert.NotNull(result.Session);
            Assert.Equal("USR-0001", result.Session!.UserId);
            Assert.Equal("admin", result.Session.Username);
            Assert.Equal(Role.Admin, result.Session.Role);
            Assert.Equal("admin", result.Session.DisplayName);

            Assert.NotNull(service.CurrentSession);
            Assert.Equal("USR-0001", service.CurrentSession!.UserId);
            Assert.Equal(1, store.Activities.Count);

            Activity activity = store.Activities.GetAt(0);

            Assert.Equal("ACT-0001", activity.ActivityId);
            Assert.Equal("USR-0001", activity.UserId);
            Assert.Equal("Login", activity.ActionType);
            Assert.Contains("admin", activity.Description);
            Assert.DoesNotContain("Admin@123", activity.Description);
            Assert.Single(new ActivityRepository(folder).LoadAll());
        }
        finally
        {
            DeleteTempFolder(folder);
        }
    }

    [Fact]
    public void Login_Student_UsesProfileFullNameAsDisplayName()
    {
        string folder = CreateTempFolder();

        try
        {
            CampusDataStore store = CampusDataStore.Load(folder);
            AddUser(store, "USR-0003", "student1", "Student@123", Role.Student, isActive: true);
            store.Students.AddLast(new Student
            {
                UserId = "USR-0003",
                RegistrationNo = "STU-0001",
                FullName = "Suraim Ahmad",
                DepartmentId = "DEP-0001",
                Semester = 5,
                Email = "suraim@example.edu",
                Phone = "03001234567"
            });

            AuthenticationService service = new AuthenticationService(store);
            LoginResult result = service.Login("student1", "Student@123");

            Assert.True(result.Succeeded);
            Assert.Equal("Suraim Ahmad", result.Session!.DisplayName);
            Assert.Equal(Role.Student, result.Session.Role);
        }
        finally
        {
            DeleteTempFolder(folder);
        }
    }

    [Fact]
    public void Login_Faculty_UsesProfileFullNameAsDisplayName()
    {
        string folder = CreateTempFolder();

        try
        {
            CampusDataStore store = CampusDataStore.Load(folder);
            AddUser(store, "USR-0002", "faculty1", "Faculty@123", Role.Faculty, isActive: true);
            store.FacultyMembers.AddLast(new Faculty
            {
                UserId = "USR-0002",
                FacultyId = "FAC-0001",
                FullName = "Ayesha Khan",
                DepartmentId = "DEP-0001",
                Designation = "Assistant Professor",
                Email = "ayesha@example.edu",
                Phone = "03007654321"
            });

            AuthenticationService service = new AuthenticationService(store);
            LoginResult result = service.Login("faculty1", "Faculty@123");

            Assert.True(result.Succeeded);
            Assert.Equal("Ayesha Khan", result.Session!.DisplayName);
            Assert.Equal(Role.Faculty, result.Session.Role);
        }
        finally
        {
            DeleteTempFolder(folder);
        }
    }

    [Fact]
    public void Login_WrongPassword_ReturnsGenericFailure()
    {
        string folder = CreateTempFolder();

        try
        {
            CampusDataStore store = CampusDataStore.Load(folder);
            AddUser(store, "USR-0001", "admin", "Admin@123", Role.Admin, isActive: true);
            AuthenticationService service = new AuthenticationService(store);

            LoginResult result = service.Login("admin", "Wrong@123");

            Assert.False(result.Succeeded);
            Assert.Null(result.Session);
            Assert.Equal(AuthenticationService.InvalidCredentialsMessage, result.ErrorMessage);
            Assert.Null(service.CurrentSession);
            Assert.Equal(0, store.Activities.Count);
        }
        finally
        {
            DeleteTempFolder(folder);
        }
    }

    [Fact]
    public void Login_UnknownUser_ReturnsSameGenericFailure()
    {
        string folder = CreateTempFolder();

        try
        {
            CampusDataStore store = CampusDataStore.Load(folder);
            AuthenticationService service = new AuthenticationService(store);

            LoginResult result = service.Login("missing", "Admin@123");

            Assert.False(result.Succeeded);
            Assert.Null(result.Session);
            Assert.Equal(AuthenticationService.InvalidCredentialsMessage, result.ErrorMessage);
            Assert.Equal(0, store.Activities.Count);
        }
        finally
        {
            DeleteTempFolder(folder);
        }
    }

    [Fact]
    public void Login_InactiveUser_ReturnsSameGenericFailure()
    {
        string folder = CreateTempFolder();

        try
        {
            CampusDataStore store = CampusDataStore.Load(folder);
            AddUser(store, "USR-0001", "admin", "Admin@123", Role.Admin, isActive: false);
            AuthenticationService service = new AuthenticationService(store);

            LoginResult result = service.Login("admin", "Admin@123");

            Assert.False(result.Succeeded);
            Assert.Null(result.Session);
            Assert.Equal(AuthenticationService.InvalidCredentialsMessage, result.ErrorMessage);
            Assert.Null(service.CurrentSession);
            Assert.Equal(0, store.Activities.Count);
        }
        finally
        {
            DeleteTempFolder(folder);
        }
    }

    [Fact]
    public void Login_UsernameTrimmedAndCaseInsensitive_Succeeds()
    {
        string folder = CreateTempFolder();

        try
        {
            CampusDataStore store = CampusDataStore.Load(folder);
            AddUser(store, "USR-0001", "AdminUser", "Admin@123", Role.Admin, isActive: true);
            AuthenticationService service = new AuthenticationService(store);

            LoginResult result = service.Login("  ADMINUSER  ", "Admin@123");

            Assert.True(result.Succeeded);
            Assert.Equal("AdminUser", result.Session!.Username);
        }
        finally
        {
            DeleteTempFolder(folder);
        }
    }

    [Theory]
    [InlineData(null, "Admin@123")]
    [InlineData("", "Admin@123")]
    [InlineData("   ", "Admin@123")]
    [InlineData("admin", null)]
    [InlineData("admin", "")]
    public void Login_MissingUsernameOrPassword_ReturnsMissingMessage(
        string? username,
        string? password)
    {
        string folder = CreateTempFolder();

        try
        {
            CampusDataStore store = CampusDataStore.Load(folder);
            AuthenticationService service = new AuthenticationService(store);

            LoginResult result = service.Login(username, password);

            Assert.False(result.Succeeded);
            Assert.Null(result.Session);
            Assert.Equal(AuthenticationService.MissingCredentialsMessage, result.ErrorMessage);
        }
        finally
        {
            DeleteTempFolder(folder);
        }
    }

    [Fact]
    public void Logout_ClearsCurrentSession()
    {
        string folder = CreateTempFolder();

        try
        {
            CampusDataStore store = CampusDataStore.Load(folder);
            AddUser(store, "USR-0001", "admin", "Admin@123", Role.Admin, isActive: true);
            AuthenticationService service = new AuthenticationService(store);

            service.Login("admin", "Admin@123");

            Assert.True(service.IsAuthenticated);

            service.Logout();

            Assert.False(service.IsAuthenticated);
            Assert.Null(service.CurrentSession);
        }
        finally
        {
            DeleteTempFolder(folder);
        }
    }

    [Fact]
    public void Login_ActivitySaveFailure_RollsBackActivityAndSession()
    {
        string folder = CreateTempFolder();

        try
        {
            CampusDataStore store = CampusDataStore.Load(folder);
            AddUser(store, "USR-0001", "admin", "Admin@123", Role.Admin, isActive: true);

            string activitiesPath = Path.Combine(folder, "activities.txt");

            File.Delete(activitiesPath);
            Directory.CreateDirectory(activitiesPath);

            AuthenticationService service = new AuthenticationService(store);

            Assert.Throws<StorageException>(
                () => service.Login("admin", "Admin@123"));
            Assert.Equal(0, store.Activities.Count);
            Assert.Null(service.CurrentSession);
            Assert.False(File.Exists(activitiesPath + ".tmp"));
        }
        finally
        {
            DeleteTempFolder(folder);
        }
    }

    [Fact]
    public void SeedData_AllDemoAccounts_CanLogin()
    {
        string sourceDataFolder = Path.Combine(AppContext.BaseDirectory, "Data");
        Assert.True(
            Directory.Exists(sourceDataFolder),
            "Seed Data folder was not copied to the test output: " + sourceDataFolder);

        string folder = CreateTempFolder();

        try
        {
            CopyTextFiles(sourceDataFolder, folder);

            CampusDataStore store = CampusDataStore.Load(folder);
            AuthenticationService service = new AuthenticationService(store);
            int initialActivityCount = store.Activities.Count;

            LoginResult admin = service.Login("admin", "Admin@123");

            Assert.True(admin.Succeeded);
            Assert.Equal(Role.Admin, admin.Session!.Role);

            LoginResult faculty = service.Login("faculty1", "Faculty@123");

            Assert.True(faculty.Succeeded);
            Assert.Equal(Role.Faculty, faculty.Session!.Role);
            Assert.Equal("Ayesha Khan", faculty.Session.DisplayName);

            LoginResult student = service.Login("student1", "Student@123");

            Assert.True(student.Succeeded);
            Assert.Equal(Role.Student, student.Session!.Role);
            Assert.Equal("Suraim Ahmad", student.Session.DisplayName);

            LoginResult wrongPassword = service.Login("student1", "Wrong@123");

            Assert.False(wrongPassword.Succeeded);
            Assert.Equal(initialActivityCount + 3, store.Activities.Count);
        }
        finally
        {
            DeleteTempFolder(folder);
        }
    }

    private static void AddUser(
        CampusDataStore store,
        string userId,
        string username,
        string password,
        Role role,
        bool isActive)
    {
        User user = new User
        {
            UserId = userId,
            Username = username,
            PasswordHash = PasswordHasher.HashPassword(password),
            Role = role,
            IsActive = isActive
        };

        store.Users.AddLast(user);
        store.RebuildIndexes();
    }

    private static void CopyTextFiles(string sourceFolder, string targetFolder)
    {
        string[] files = Directory.GetFiles(sourceFolder, "*.txt");

        for (int i = 0; i < files.Length; i++)
        {
            string targetPath = Path.Combine(targetFolder, Path.GetFileName(files[i]));
            File.Copy(files[i], targetPath, overwrite: true);
        }
    }

    private static string CreateTempFolder()
    {
        string folder = Path.Combine(
            Path.GetTempPath(),
            "CampusConnectTests",
            Guid.NewGuid().ToString("N"));

        Directory.CreateDirectory(folder);
        return folder;
    }

    private static void DeleteTempFolder(string folder)
    {
        if (Directory.Exists(folder))
        {
            Directory.Delete(folder, recursive: true);
        }
    }
}
