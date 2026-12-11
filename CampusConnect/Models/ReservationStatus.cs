namespace CampusConnect.Models;

/// <summary>Lifecycle of a facility reservation.</summary>
public enum ReservationStatus
{
    Pending,
    Confirmed,
    Waitlisted,
    Cancelled,
    Completed
}
