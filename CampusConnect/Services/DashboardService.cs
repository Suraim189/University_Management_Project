using CampusConnect.Algorithms;
using CampusConnect.DataAccess;
using CampusConnect.Models;

namespace CampusConnect.Services;

/// <summary>
/// Read-only dashboard queries. Every signed-in role may read campus counts.
/// Recent activity hides detailed complaint entries from non-Admin roles because
/// those descriptions can contain assignment details and resolution notes.
/// The service never changes a record or an index.
/// </summary>
public sealed class DashboardService
{
    private readonly CampusDataStore _store;
    private readonly AuthorizationService _authorization;

    public DashboardService(CampusDataStore store, AuthorizationService authorization)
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
    /// Counts the current dashboard figures from the authoritative lists.
    /// Complexity: O(n) over the number of stored records.
    /// </summary>
    public DashboardSummary GetSummary(LoginSession? session)
    {
        _authorization.RequireAuthenticated(session);

        DateTime now = DateTime.Now;
        DateTime today = now.Date;

        Student[] students = _store.Students.ToArray();
        Faculty[] facultyMembers = _store.FacultyMembers.ToArray();
        Department[] departments = _store.Departments.ToArray();
        Facility[] facilities = _store.Facilities.ToArray();
        Reservation[] reservations = _store.Reservations.ToArray();
        Complaint[] complaints = _store.Complaints.ToArray();
        Event[] events = _store.Events.ToArray();
        User[] users = _store.Users.ToArray();

        int activeFacilities = 0;

        for (int i = 0; i < facilities.Length; i++)
        {
            if (facilities[i].IsActive)
            {
                activeFacilities++;
            }
        }

        int todayReservations = 0;
        int waitlistedReservations = 0;

        for (int i = 0; i < reservations.Length; i++)
        {
            Reservation reservation = reservations[i];

            if (reservation.Status == ReservationStatus.Waitlisted)
            {
                waitlistedReservations++;
            }

            bool startsToday = reservation.StartTime.Date == today;
            bool cancelled = reservation.Status == ReservationStatus.Cancelled;

            if (startsToday && !cancelled)
            {
                todayReservations++;
            }
        }

        int openComplaints = 0;

        for (int i = 0; i < complaints.Length; i++)
        {
            ComplaintStatus status = complaints[i].Status;
            bool isOpen = status == ComplaintStatus.Open
                || status == ComplaintStatus.Assigned
                || status == ComplaintStatus.InProgress;

            if (isOpen)
            {
                openComplaints++;
            }
        }

        int upcomingEvents = 0;

        for (int i = 0; i < events.Length; i++)
        {
            bool published = events[i].Status == EventStatus.Published;
            bool startsLater = events[i].StartTime >= now;

            if (published && startsLater)
            {
                upcomingEvents++;
            }
        }

        DashboardSummary summary = new DashboardSummary();
        summary.TotalStudents = students.Length;
        summary.TotalFaculty = facultyMembers.Length;
        summary.TotalDepartments = departments.Length;
        summary.TotalFacilities = facilities.Length;
        summary.ActiveFacilities = activeFacilities;
        summary.TodayReservations = todayReservations;
        summary.WaitlistedReservations = waitlistedReservations;
        summary.OpenComplaints = openComplaints;
        summary.TotalEvents = events.Length;
        summary.UpcomingEvents = upcomingEvents;
        summary.TotalUsers = users.Length;
        summary.CampusLocations = _store.CampusLocations.Count;
        summary.TotalRecords = _store.TotalRecordCount;
        summary.WarningCount = _store.Warnings.Length;
        summary.GeneratedAt = now;

        return summary;
    }

    /// <summary>
    /// Returns up to <paramref name="limit"/> newest activity entries visible to
    /// the caller. Detailed complaint activities are Admin-only because their
    /// descriptions may contain assignment data and free-form resolution notes.
    /// The array copy is sorted with the project's own merge sort and comparer.
    /// Complexity: O(n log n) for n stored activity rows, plus O(n) filtering.
    /// </summary>
    public Activity[] GetRecentActivity(LoginSession? session, int limit)
    {
        _authorization.RequireAuthenticated(session);

        if (limit < 1)
        {
            throw new ArgumentOutOfRangeException(
                nameof(limit),
                "The activity limit must be at least 1.");
        }

        Activity[] activities = _store.Activities.ToArray();
        SortAlgorithms.MergeSort(activities, new NewestActivityFirstComparer());

        Activity[] visible = new Activity[Math.Min(limit, activities.Length)];
        int count = 0;

        for (int i = 0; i < activities.Length && count < limit; i++)
        {
            if (!CanViewActivity(session!, activities[i]))
            {
                continue;
            }

            visible[count] = activities[i];
            count++;
        }

        if (count == visible.Length)
        {
            return visible;
        }

        Activity[] result = new Activity[count];

        for (int i = 0; i < count; i++)
        {
            result[i] = visible[i];
        }

        return result;
    }

    private static bool CanViewActivity(LoginSession session, Activity activity)
    {
        if (session.Role == Role.Admin)
        {
            return true;
        }

        return !activity.ActionType.StartsWith(
            "Complaint",
            StringComparison.Ordinal);
    }

    /// <summary>
    /// Orders activities newest first. When two rows share a timestamp the
    /// higher ActivityId sorts first so the order is always predictable.
    /// </summary>
    private sealed class NewestActivityFirstComparer : IComparer<Activity>
    {
        public int Compare(Activity? first, Activity? second)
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

            int byTimestamp = second.Timestamp.CompareTo(first.Timestamp);

            if (byTimestamp != 0)
            {
                return byTimestamp;
            }

            return string.CompareOrdinal(second.ActivityId, first.ActivityId);
        }
    }
}
