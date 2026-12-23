namespace CampusConnect.Services;

/// <summary>
/// A point-in-time snapshot of the live campus counts shown on the
/// dashboard. <see cref="DashboardService"/> builds a fresh snapshot on every
/// request so the numbers always match the in-memory collections.
/// </summary>
public sealed class DashboardSummary
{
    public int TotalStudents { get; set; }

    public int TotalFaculty { get; set; }

    public int TotalDepartments { get; set; }

    public int TotalFacilities { get; set; }

    public int ActiveFacilities { get; set; }

    /// <summary>Non-cancelled reservations whose start date is today.</summary>
    public int TodayReservations { get; set; }

    public int WaitlistedReservations { get; set; }

    /// <summary>Complaints that are Open, Assigned or InProgress.</summary>
    public int OpenComplaints { get; set; }

    public int TotalEvents { get; set; }

    /// <summary>Published events whose start time is still in the future.</summary>
    public int UpcomingEvents { get; set; }

    public int TotalUsers { get; set; }

    public int CampusLocations { get; set; }

    public int TotalRecords { get; set; }

    public int WarningCount { get; set; }

    public DateTime GeneratedAt { get; set; }
}
