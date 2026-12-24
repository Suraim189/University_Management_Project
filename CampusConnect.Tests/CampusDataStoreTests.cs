using System.IO;
using CampusConnect.DataAccess;
using CampusConnect.Models;
using Xunit;

namespace CampusConnect.Tests;

public sealed class CampusDataStoreTests
{
    [Fact]
    public void Load_EmptyFolder_CreatesAllTextFiles()
    {
        string folder = CreateTempFolder();

        try
        {
            CampusDataStore store = CampusDataStore.Load(folder);

            Assert.Equal(0, store.TotalRecordCount);
            Assert.Equal(0, store.SkippedRowCount);
            Assert.Empty(store.Warnings);

            string[] expectedFiles =
            {
                "users.txt",
                "students.txt",
                "faculty.txt",
                "departments.txt",
                "facilities.txt",
                "reservations.txt",
                "complaints.txt",
                "events.txt",
                "event_registrations.txt",
                "activities.txt",
                "campus_locations.txt",
                "campus_edges.txt"
            };

            for (int i = 0; i < expectedFiles.Length; i++)
            {
                Assert.True(
                    File.Exists(Path.Combine(folder, expectedFiles[i])),
                    "Missing data file: " + expectedFiles[i]);
            }

            Assert.Equal(
                "UserId,Username,PasswordHash,Role,IsActive\r\n",
                File.ReadAllText(Path.Combine(folder, "users.txt")));
        }
        finally
        {
            DeleteTempFolder(folder);
        }
    }

    [Fact]
    public void SaveAndReload_RoundTripsEveryEntity()
    {
        string folder = CreateTempFolder();

        try
        {
            CampusDataStore store = CampusDataStore.Load(folder);
            FillWithSampleData(store);

            store.RebuildIndexes();
            store.SaveAll();

            CampusDataStore reloaded = CampusDataStore.Load(folder);

            Assert.Equal(0, reloaded.SkippedRowCount);
            Assert.Empty(reloaded.Warnings);
            Assert.Equal(store.TotalRecordCount, reloaded.TotalRecordCount);

            Assert.Equal(1, reloaded.Users.Count);
            Assert.Equal(1, reloaded.Students.Count);
            Assert.Equal(1, reloaded.FacultyMembers.Count);
            Assert.Equal(1, reloaded.Departments.Count);
            Assert.Equal(1, reloaded.Facilities.Count);
            Assert.Equal(1, reloaded.Reservations.Count);
            Assert.Equal(2, reloaded.Complaints.Count);
            Assert.Equal(1, reloaded.Events.Count);
            Assert.Equal(1, reloaded.EventRegistrations.Count);
            Assert.Equal(1, reloaded.Activities.Count);
            Assert.Equal(2, reloaded.CampusLocations.Count);
            Assert.Equal(1, reloaded.CampusEdges.Count);

            User user = reloaded.Users.GetAt(0);
            Assert.Equal("USR-0001", user.UserId);
            Assert.Equal("admin", user.Username);
            Assert.Equal(Role.Admin, user.Role);
            Assert.True(user.IsActive);

            Student student = reloaded.Students.GetAt(0);
            Assert.Equal("STU-0001", student.RegistrationNo);
            Assert.Equal(5, student.Semester);
            Assert.Equal(Role.Student, student.Role);

            Faculty faculty = reloaded.FacultyMembers.GetAt(0);
            Assert.Equal("FAC-0001", faculty.FacultyId);
            Assert.Equal("Assistant Professor", faculty.Designation);
            Assert.Equal(Role.Faculty, faculty.Role);

            Facility facility = reloaded.Facilities.GetAt(0);
            Assert.Equal(40, facility.Capacity);
            Assert.True(facility.IsActive);

            Reservation reservation = reloaded.Reservations.GetAt(0);
            Assert.Equal(new DateTime(2026, 12, 20, 9, 0, 0), reservation.StartTime);
            Assert.Equal(new DateTime(2026, 12, 20, 11, 0, 0), reservation.EndTime);
            Assert.Equal(ReservationStatus.Confirmed, reservation.Status);
            Assert.Equal(new DateTime(2026, 12, 18, 8, 30, 0), reservation.CreatedAt);

            Complaint firstComplaint = reloaded.Complaints.GetAt(0);
            Assert.Equal("Fan not working, room 204\nPlease \"fix\" fast", firstComplaint.Description);
            Assert.Equal(Priority.High, firstComplaint.Priority);
            Assert.Equal(ComplaintStatus.Open, firstComplaint.Status);
            Assert.Null(firstComplaint.AssignedTo);

            Complaint secondComplaint = reloaded.Complaints.GetAt(1);
            Assert.Equal("USR-0003", secondComplaint.AssignedTo);
            Assert.Equal(Priority.Low, secondComplaint.Priority);

            Event campusEvent = reloaded.Events.GetAt(0);
            Assert.Equal(EventStatus.Published, campusEvent.Status);
            Assert.Equal(new DateTime(2027, 1, 15, 9, 0, 0), campusEvent.StartTime);

            EventRegistration registration = reloaded.EventRegistrations.GetAt(0);
            Assert.Equal(RegistrationStatus.Registered, registration.Status);

            Activity activity = reloaded.Activities.GetAt(0);
            Assert.Equal("Login", activity.ActionType);
            Assert.Equal(new DateTime(2026, 12, 18, 8, 0, 0), activity.Timestamp);

            CampusLocation location = reloaded.CampusLocations.GetAt(0);
            Assert.Equal(10, location.X);
            Assert.Equal(20.5, location.Y);

            CampusEdge edge = reloaded.CampusEdges.GetAt(0);
            Assert.Equal(120.5, edge.Distance);
        }
        finally
        {
            DeleteTempFolder(folder);
        }
    }

    [Fact]
    public void RebuildIndexes_FindsRecordsByKey()
    {
        string folder = CreateTempFolder();

        try
        {
            CampusDataStore store = CampusDataStore.Load(folder);
            FillWithSampleData(store);
            store.RebuildIndexes();

            Assert.True(store.UsersByUsername.TryGet("admin", out User user));
            Assert.Equal("USR-0001", user.UserId);

            Assert.True(store.StudentsByRegistrationNo.TryGet("STU-0001", out Student student));
            Assert.Equal("Suraim Ahmad", student.FullName);

            Assert.True(store.FacultyById.TryGet("FAC-0001", out Faculty faculty));
            Assert.Equal("Ayesha Khan", faculty.FullName);

            Assert.True(store.FacilitiesById.TryGet("FCL-0001", out Facility facility));
            Assert.Equal("CS Lab 1", facility.Name);
            Assert.True(store.FacilitiesByName.TryGet("cs lab 1", out Facility namedFacility));
            Assert.Equal("FCL-0001", namedFacility.FacilityId);
            Assert.True(store.FacilityNames.Contains("CS Lab 1"));

            Assert.True(store.ReservationsById.TryGet("RSV-0001", out Reservation reservation));
            Assert.Equal("FCL-0001", reservation.FacilityId);
            Assert.True(store.ReservationsByStartTime.Contains(reservation));

            Assert.True(store.ComplaintsById.TryGet("CMP-0001", out Complaint complaint));
            Assert.Equal("Electrical", complaint.Category);

            Assert.True(store.StudentRegistrationNumbers.Contains("STU-0001"));
            Assert.True(store.FacultyIds.Contains("FAC-0001"));
        }
        finally
        {
            DeleteTempFolder(folder);
        }
    }

    [Fact]
    public void MalformedRows_AreSkippedAndCounted()
    {
        string folder = CreateTempFolder();

        try
        {
            string content =
                "UserId,RegistrationNo,FullName,DepartmentId,Semester,Email,Phone\r\n"
                + "USR-0002,STU-0001,Good One,DEP-0001,5,good@example.edu,03001234567\r\n"
                + "USR-0003,STU-0002,Too,Few,Columns\r\n"
                + "USR-0004,STU-0003,Bad Semester,DEP-0001,abc,bad@example.edu,03001234568\r\n"
                + "USR-0005,STU-0004,Good Two,DEP-0001,7,good2@example.edu,03001234569\r\n";

            Directory.CreateDirectory(folder);
            File.WriteAllText(Path.Combine(folder, "students.txt"), content);

            CampusDataStore store = CampusDataStore.Load(folder);

            Assert.Equal(2, store.Students.Count);
            Assert.Equal(2, store.SkippedRowCount);
            Assert.Equal("Good One", store.Students.GetAt(0).FullName);
            Assert.Equal("Good Two", store.Students.GetAt(1).FullName);
        }
        finally
        {
            DeleteTempFolder(folder);
        }
    }

    [Fact]
    public void DuplicateIndexKeys_AreIgnoredAndCounted()
    {
        string folder = CreateTempFolder();

        try
        {
            string content =
                "UserId,Username,PasswordHash,Role,IsActive\r\n"
                + "USR-0001,admin,100000.a.b,Admin,true\r\n"
                + "USR-0002,admin,100000.c.d,Admin,true\r\n"
                + "USR-0003,other,100000.e.f,Student,true\r\n";

            Directory.CreateDirectory(folder);
            File.WriteAllText(Path.Combine(folder, "users.txt"), content);

            CampusDataStore store = CampusDataStore.Load(folder);

            Assert.Equal(3, store.Users.Count);
            Assert.Equal(2, store.UsersByUsername.Count);
            Assert.Equal(1, store.DuplicateIndexCount);
            Assert.True(store.UsersByUsername.TryGet("admin", out User storedAdmin));
            Assert.Equal("USR-0001", storedAdmin.UserId);
        }
        finally
        {
            DeleteTempFolder(folder);
        }
    }

    [Fact]
    public void MissingFile_IsRecreated_AndOtherFilesStillLoad()
    {
        string folder = CreateTempFolder();

        try
        {
            CampusDataStore store = CampusDataStore.Load(folder);
            FillWithSampleData(store);
            store.SaveAll();

            string complaintsPath = Path.Combine(folder, "complaints.txt");
            File.Delete(complaintsPath);

            CampusDataStore reloaded = CampusDataStore.Load(folder);

            Assert.True(File.Exists(complaintsPath));
            Assert.Equal(1, reloaded.Students.Count);
            Assert.Equal(0, reloaded.Complaints.Count);
            Assert.Equal(0, reloaded.SkippedRowCount);
        }
        finally
        {
            DeleteTempFolder(folder);
        }
    }

    [Fact]
    public void InvalidTextFile_ReportsWarning_AndOtherFilesStillLoad()
    {
        string folder = CreateTempFolder();

        try
        {
            Directory.CreateDirectory(folder);

            File.WriteAllText(
                Path.Combine(folder, "users.txt"),
                "UserId,Username,PasswordHash,Role,IsActive\r\n"
                + "USR-0001,admin,100000.a.b,Admin,true\r\n");

            File.WriteAllText(
                Path.Combine(folder, "complaints.txt"),
                "ComplaintId,SubmittedByUserId,Category,Description,Priority,Status,AssignedTo,CreatedAt\r\n"
                + "CMP-0001,USR-0002,Electrical,\"never closed\r\n");

            CampusDataStore store = CampusDataStore.Load(folder);

            Assert.Equal(1, store.Users.Count);
            Assert.Equal(0, store.Complaints.Count);
            Assert.Single(store.Warnings);
            Assert.Contains("complaints.txt", store.Warnings[0]);
        }
        finally
        {
            DeleteTempFolder(folder);
        }
    }

    private static void FillWithSampleData(CampusDataStore store)
    {
        store.Users.AddLast(new User
        {
            UserId = "USR-0001",
            Username = "admin",
            PasswordHash = "100000.salt.hash",
            Role = Role.Admin,
            IsActive = true
        });

        store.Students.AddLast(new Student
        {
            UserId = "USR-0002",
            RegistrationNo = "STU-0001",
            FullName = "Suraim Ahmad",
            DepartmentId = "DEP-0001",
            Semester = 5,
            Email = "suraim@example.edu",
            Phone = "03001234567"
        });

        store.FacultyMembers.AddLast(new Faculty
        {
            UserId = "USR-0003",
            FacultyId = "FAC-0001",
            FullName = "Ayesha Khan",
            DepartmentId = "DEP-0001",
            Designation = "Assistant Professor",
            Email = "ayesha@example.edu",
            Phone = "03007654321"
        });

        store.Departments.AddLast(new Department
        {
            DepartmentId = "DEP-0001",
            DepartmentName = "Computer Science",
            Description = "Computing programs"
        });

        store.Facilities.AddLast(new Facility
        {
            FacilityId = "FCL-0001",
            Name = "CS Lab 1",
            Type = "Lab",
            LocationId = "LOC-0001",
            Capacity = 40,
            IsActive = true
        });

        store.Reservations.AddLast(new Reservation
        {
            ReservationId = "RSV-0001",
            UserId = "USR-0002",
            FacilityId = "FCL-0001",
            StartTime = new DateTime(2026, 12, 20, 9, 0, 0),
            EndTime = new DateTime(2026, 12, 20, 11, 0, 0),
            Status = ReservationStatus.Confirmed,
            CreatedAt = new DateTime(2026, 12, 18, 8, 30, 0)
        });

        store.Complaints.AddLast(new Complaint
        {
            ComplaintId = "CMP-0001",
            SubmittedByUserId = "USR-0002",
            Category = "Electrical",
            Description = "Fan not working, room 204\nPlease \"fix\" fast",
            Priority = Priority.High,
            Status = ComplaintStatus.Open,
            AssignedTo = null,
            CreatedAt = new DateTime(2026, 12, 18, 10, 0, 0)
        });

        store.Complaints.AddLast(new Complaint
        {
            ComplaintId = "CMP-0002",
            SubmittedByUserId = "USR-0002",
            Category = "Plumbing",
            Description = "Leaking tap in washroom",
            Priority = Priority.Low,
            Status = ComplaintStatus.Assigned,
            AssignedTo = "USR-0003",
            CreatedAt = new DateTime(2026, 12, 18, 11, 15, 0)
        });

        store.Events.AddLast(new Event
        {
            EventId = "EVT-0001",
            EventName = "Tech Fest 2026",
            Description = "Annual technology festival, main hall",
            StartTime = new DateTime(2027, 1, 15, 9, 0, 0),
            Capacity = 100,
            Status = EventStatus.Published
        });

        store.EventRegistrations.AddLast(new EventRegistration
        {
            RegistrationId = "REG-0001",
            EventId = "EVT-0001",
            StudentId = "STU-0001",
            Status = RegistrationStatus.Registered,
            RegisteredAt = new DateTime(2026, 12, 18, 12, 0, 0)
        });

        store.Activities.AddLast(new Activity
        {
            ActivityId = "ACT-0001",
            UserId = "USR-0001",
            ActionType = "Login",
            Description = "Admin logged in",
            Timestamp = new DateTime(2026, 12, 18, 8, 0, 0)
        });

        store.CampusLocations.AddLast(new CampusLocation
        {
            LocationId = "LOC-0001",
            Name = "Main Academic Block",
            X = 10,
            Y = 20.5,
            Description = "Teaching buildings and labs"
        });

        store.CampusLocations.AddLast(new CampusLocation
        {
            LocationId = "LOC-0002",
            Name = "Central Library",
            X = 60,
            Y = 80,
            Description = "Study space and book lending"
        });

        store.CampusEdges.AddLast(new CampusEdge
        {
            FromLocationId = "LOC-0001",
            ToLocationId = "LOC-0002",
            Distance = 120.5
        });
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
