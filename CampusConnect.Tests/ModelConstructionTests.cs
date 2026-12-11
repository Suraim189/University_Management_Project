using CampusConnect.Models;
using Xunit;

namespace CampusConnect.Tests;

public sealed class ModelConstructionTests
{
    [Fact]
    public void Student_DefaultsToStudentRoleAndActiveAccount()
    {
        Student student = new();

        Assert.Equal(Role.Student, student.Role);
        Assert.True(student.IsActive);
        Assert.Equal(string.Empty, student.FullName);
        Assert.Equal(0, student.Semester);
    }

    [Fact]
    public void Faculty_DefaultsToFacultyRole()
    {
        Faculty faculty = new();

        Assert.Equal(Role.Faculty, faculty.Role);
        Assert.True(faculty.IsActive);
    }

    [Fact]
    public void Reservation_DefaultsToPendingAndTimestampsCreation()
    {
        DateTime before = DateTime.UtcNow;

        Reservation reservation = new();

        DateTime after = DateTime.UtcNow;

        Assert.Equal(ReservationStatus.Pending, reservation.Status);
        Assert.InRange(reservation.CreatedAt, before, after);
    }

    [Fact]
    public void Complaint_DefaultsToMediumPriorityOpenStatusAndUnassigned()
    {
        Complaint complaint = new();

        Assert.Equal(Priority.Medium, complaint.Priority);
        Assert.Equal(ComplaintStatus.Open, complaint.Status);
        Assert.Null(complaint.AssignedTo);
    }

    [Fact]
    public void Event_DefaultsToDraft()
    {
        Event campusEvent = new();

        Assert.Equal(EventStatus.Draft, campusEvent.Status);
        Assert.Equal(0, campusEvent.Capacity);
    }

    [Fact]
    public void EventRegistration_DefaultsToRegistered()
    {
        EventRegistration registration = new();

        Assert.Equal(RegistrationStatus.Registered, registration.Status);
    }

    [Fact]
    public void CampusModels_SupportKnownValues()
    {
        CampusLocation location = new()
        {
            LocationId = "LOC-0001",
            Name = "Main Gate",
            X = 12.5,
            Y = 30.25
        };

        CampusEdge edge = new()
        {
            FromLocationId = "LOC-0001",
            ToLocationId = "LOC-0002",
            Distance = 120.5
        };

        Assert.Equal("Main Gate", location.Name);
        Assert.Equal(12.5, location.X);
        Assert.Equal(120.5, edge.Distance);
    }
}
