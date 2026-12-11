namespace CampusConnect.Models;

/// <summary>A time-boxed booking of a facility by a user.</summary>
public sealed class Reservation
{
    public string ReservationId { get; set; } = string.Empty;

    public string UserId { get; set; } = string.Empty;

    public string FacilityId { get; set; } = string.Empty;

    public DateTime StartTime { get; set; }

    public DateTime EndTime { get; set; }

    public ReservationStatus Status { get; set; } = ReservationStatus.Pending;

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}
