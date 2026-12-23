using System.IO;
using CampusConnect.DataAccess;
using CampusConnect.Models;
using CampusConnect.Services;
using CampusConnect.Utilities;
using Xunit;

namespace CampusConnect.Tests;

public sealed class DashboardServiceTests
{
    [Fact]
    public void Constructor_NullArguments_ThrowArgumentNullException()
    {
        CampusDataStore store = CreateEmptyStore();
        AuthorizationService authorization = new AuthorizationService();

        Assert.Throws<ArgumentNullException>(() => new DashboardService(null!, authorization));
        Assert.Throws<ArgumentNullException>(() => new DashboardService(store, null!));
    }

    [Fact]
    public void GetSummary_WithoutSession_ThrowsAuthorizationException()
    {
        DashboardService service = CreateService(CreateEmptyStore());

        Assert.Throws<AuthorizationException>(() => service.GetSummary(null));
    }

    [Fact]
    public void GetSummary_EmptyStore_ReturnsZeroCounts()
    {
        DashboardService service = CreateService(CreateEmptyStore());

        DashboardSummary summary = service.GetSummary(CreateSession(Role.Admin));

        Assert.Equal(0, summary.TotalStudents);
        Assert.Equal(0, summary.TotalFaculty);
        Assert.Equal(0, summary.ActiveFacilities);
        Assert.Equal(0, summary.TodayReservations);
        Assert.Equal(0, summary.OpenComplaints);
        Assert.Equal(0, summary.UpcomingEvents);
        Assert.Equal(0, summary.TotalRecords);
    }

    [Fact]
    public void GetSummary_CountsRecordsAndOnlyEligibleStates()
    {
        CampusDataStore store = PopulateStore();
        DashboardService service = CreateService(store);

        DashboardSummary summary = service.GetSummary(CreateSession(Role.Admin));

        Assert.Equal(3, summary.TotalStudents);
        Assert.Equal(2, summary.TotalFaculty);
        Assert.Equal(2, summary.TotalDepartments);
        Assert.Equal(3, summary.TotalFacilities);
        Assert.Equal(2, summary.ActiveFacilities);
        Assert.Equal(2, summary.TodayReservations);
        Assert.Equal(1, summary.WaitlistedReservations);
        Assert.Equal(3, summary.OpenComplaints);
        Assert.Equal(5, summary.TotalEvents);
        Assert.Equal(1, summary.UpcomingEvents);
        Assert.Equal(2, summary.TotalUsers);
        Assert.Equal(2, summary.CampusLocations);
        Assert.Equal(31, summary.TotalRecords);
        Assert.Equal(0, summary.WarningCount);
    }

    [Fact]
    public void GetSummary_AfterListChange_ReflectsNewCountsImmediately()
    {
        CampusDataStore store = CreateEmptyStore();
        DashboardService service = CreateService(store);
        LoginSession session = CreateSession(Role.Admin);

        store.Students.AddLast(new Student
        {
            UserId = "USR-0100",
            RegistrationNo = "STU-0100",
            FullName = "New Student"
        });

        DashboardSummary summary = service.GetSummary(session);

        Assert.Equal(1, summary.TotalStudents);
        Assert.Equal(1, summary.TotalRecords);
    }

    [Fact]
    public void GetSummary_AllSignedInRoles_AreAllowed()
    {
        DashboardService service = CreateService(PopulateStore());

        // Each role may view the shared campus snapshot.
        Assert.NotNull(service.GetSummary(CreateSession(Role.Admin)));
        Assert.NotNull(service.GetSummary(CreateSession(Role.Faculty)));
        Assert.NotNull(service.GetSummary(CreateSession(Role.Student)));
    }

    [Fact]
    public void GetRecentActivity_ReturnsNewestFirstAndRespectsLimit()
    {
        CampusDataStore store = CreateEmptyStore();
        AddActivity(store, "ACT-0001", new DateTime(2026, 12, 18, 8, 0, 0));
        AddActivity(store, "ACT-0002", new DateTime(2026, 12, 18, 10, 0, 0));
        AddActivity(store, "ACT-0003", new DateTime(2026, 12, 18, 9, 0, 0));
        AddActivity(store, "ACT-0004", new DateTime(2026, 12, 18, 11, 0, 0));

        DashboardService service = CreateService(store);
        Activity[] recent = service.GetRecentActivity(CreateSession(Role.Student), 3);

        Assert.Equal(3, recent.Length);
        Assert.Equal("ACT-0004", recent[0].ActivityId);
        Assert.Equal("ACT-0002", recent[1].ActivityId);
        Assert.Equal("ACT-0003", recent[2].ActivityId);
    }

    [Fact]
    public void GetRecentActivity_SameTimestamp_BreaksTieByHigherIdFirst()
    {
        CampusDataStore store = CreateEmptyStore();
        DateTime sharedTime = new DateTime(2026, 12, 18, 9, 30, 0);
        AddActivity(store, "ACT-0001", sharedTime);
        AddActivity(store, "ACT-0003", sharedTime);
        AddActivity(store, "ACT-0002", sharedTime);

        DashboardService service = CreateService(store);
        Activity[] recent = service.GetRecentActivity(CreateSession(Role.Admin), 10);

        Assert.Equal(3, recent.Length);
        Assert.Equal("ACT-0003", recent[0].ActivityId);
        Assert.Equal("ACT-0002", recent[1].ActivityId);
        Assert.Equal("ACT-0001", recent[2].ActivityId);
    }

    [Fact]
    public void GetRecentActivity_EmptyList_ReturnsEmptyArray()
    {
        DashboardService service = CreateService(CreateEmptyStore());

        Activity[] recent = service.GetRecentActivity(CreateSession(Role.Admin), 5);

        Assert.Empty(recent);
    }

    [Fact]
    public void GetRecentActivity_LimitBelowOne_ThrowsArgumentOutOfRangeException()
    {
        DashboardService service = CreateService(CreateEmptyStore());

        Assert.Throws<ArgumentOutOfRangeException>(
            () => service.GetRecentActivity(CreateSession(Role.Admin), 0));
    }

    [Fact]
    public void GetRecentActivity_WithoutSession_ThrowsAuthorizationException()
    {
        DashboardService service = CreateService(CreateEmptyStore());

        Assert.Throws<AuthorizationException>(() => service.GetRecentActivity(null, 5));
    }

    private static DashboardService CreateService(CampusDataStore store)
    {
        return new DashboardService(store, new AuthorizationService());
    }

    private static CampusDataStore CreateEmptyStore()
    {
        // The store constructor only records the folder path; dashboard counts
        // are read from the in-memory lists, so no files are created here.
        string folder = Path.Combine(Path.GetTempPath(), "CampusConnectDashboardTests");
        return new CampusDataStore(folder);
    }

    private static LoginSession CreateSession(Role role)
    {
        string username = role.ToString().ToLowerInvariant();
        return new LoginSession("USR-0001", username, role, "Test User");
    }

    private static void AddActivity(CampusDataStore store, string activityId, DateTime timestamp)
    {
        store.Activities.AddLast(new Activity
        {
            ActivityId = activityId,
            UserId = "USR-0001",
            ActionType = "Login",
            Description = "Test activity " + activityId,
            Timestamp = timestamp
        });
    }

    private static CampusDataStore PopulateStore()
    {
        CampusDataStore store = CreateEmptyStore();

        store.Users.AddLast(new User
        {
            UserId = "USR-0001",
            Username = "admin",
            PasswordHash = "100000.a.b",
            Role = Role.Admin,
            IsActive = true
        });
        store.Users.AddLast(new User
        {
            UserId = "USR-0002",
            Username = "student1",
            PasswordHash = "100000.c.d",
            Role = Role.Student,
            IsActive = true
        });

        for (int i = 1; i <= 3; i++)
        {
            store.Students.AddLast(new Student
            {
                UserId = "USR-01" + i,
                RegistrationNo = "STU-000" + i,
                FullName = "Student " + i
            });
        }

        for (int i = 1; i <= 2; i++)
        {
            store.FacultyMembers.AddLast(new Faculty
            {
                UserId = "USR-02" + i,
                FacultyId = "FAC-000" + i,
                FullName = "Faculty " + i
            });
        }

        store.Departments.AddLast(new Department
        {
            DepartmentId = "DEP-0001",
            DepartmentName = "Computer Science"
        });
        store.Departments.AddLast(new Department
        {
            DepartmentId = "DEP-0002",
            DepartmentName = "Electrical Engineering"
        });

        store.Facilities.AddLast(new Facility
        {
            FacilityId = "FCL-0001",
            Name = "CS Lab 1",
            Capacity = 40,
            IsActive = true
        });
        store.Facilities.AddLast(new Facility
        {
            FacilityId = "FCL-0002",
            Name = "Seminar Hall",
            Capacity = 120,
            IsActive = true
        });
        store.Facilities.AddLast(new Facility
        {
            FacilityId = "FCL-0003",
            Name = "Old Lab",
            Capacity = 20,
            IsActive = false
        });

        DateTime today = DateTime.Today;
        AddReservation(store, "RSV-0001", ReservationStatus.Confirmed, today.AddHours(9), today.AddHours(11));
        AddReservation(store, "RSV-0002", ReservationStatus.Waitlisted, today.AddHours(12), today.AddHours(13));
        AddReservation(store, "RSV-0003", ReservationStatus.Cancelled, today.AddHours(14), today.AddHours(15));
        AddReservation(store, "RSV-0004", ReservationStatus.Confirmed, today.AddDays(1).AddHours(9), today.AddDays(1).AddHours(10));
        AddReservation(store, "RSV-0005", ReservationStatus.Confirmed, today.AddDays(-1).AddHours(9), today.AddDays(-1).AddHours(10));

        AddComplaint(store, "CMP-0001", ComplaintStatus.Open);
        AddComplaint(store, "CMP-0002", ComplaintStatus.Assigned);
        AddComplaint(store, "CMP-0003", ComplaintStatus.InProgress);
        AddComplaint(store, "CMP-0004", ComplaintStatus.Resolved);
        AddComplaint(store, "CMP-0005", ComplaintStatus.Closed);

        DateTime tomorrow = DateTime.Now.AddDays(2);
        DateTime yesterday = DateTime.Now.AddDays(-2);
        AddEvent(store, "EVT-0001", EventStatus.Published, tomorrow);
        AddEvent(store, "EVT-0002", EventStatus.Published, yesterday);
        AddEvent(store, "EVT-0003", EventStatus.Draft, tomorrow);
        AddEvent(store, "EVT-0004", EventStatus.Completed, tomorrow);
        AddEvent(store, "EVT-0005", EventStatus.Cancelled, tomorrow);

        store.Activities.AddLast(new Activity
        {
            ActivityId = "ACT-0001",
            UserId = "USR-0001",
            ActionType = "Login",
            Description = "Admin logged in",
            Timestamp = DateTime.Now
        });

        store.CampusLocations.AddLast(new CampusLocation
        {
            LocationId = "LOC-0001",
            Name = "Main Academic Block"
        });
        store.CampusLocations.AddLast(new CampusLocation
        {
            LocationId = "LOC-0002",
            Name = "Central Library"
        });

        store.CampusEdges.AddLast(new CampusEdge
        {
            FromLocationId = "LOC-0001",
            ToLocationId = "LOC-0002",
            Distance = 120
        });

        return store;
    }

    private static void AddReservation(
        CampusDataStore store,
        string reservationId,
        ReservationStatus status,
        DateTime start,
        DateTime end)
    {
        store.Reservations.AddLast(new Reservation
        {
            ReservationId = reservationId,
            UserId = "USR-0002",
            FacilityId = "FCL-0001",
            StartTime = start,
            EndTime = end,
            Status = status
        });
    }

    private static void AddComplaint(CampusDataStore store, string complaintId, ComplaintStatus status)
    {
        store.Complaints.AddLast(new Complaint
        {
            ComplaintId = complaintId,
            SubmittedByUserId = "USR-0002",
            Category = "General",
            Description = "Test complaint " + complaintId,
            Status = status
        });
    }

    private static void AddEvent(
        CampusDataStore store,
        string eventId,
        EventStatus status,
        DateTime startTime)
    {
        store.Events.AddLast(new Event
        {
            EventId = eventId,
            EventName = "Event " + eventId,
            StartTime = startTime,
            Capacity = 50,
            Status = status
        });
    }
}
