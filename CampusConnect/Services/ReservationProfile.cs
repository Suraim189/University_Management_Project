using CampusConnect.Models;

namespace CampusConnect.Services;

/// <summary>
/// Safe read-only view of a reservation with its user and facility display
/// names filled in from the lookup indexes.
/// </summary>
public sealed class ReservationProfile
{
    public string ReservationId { get; set; } = string.Empty;

    public string UserId { get; set; } = string.Empty;

    public string Username { get; set; } = string.Empty;

    public string FacilityId { get; set; } = string.Empty;

    public string FacilityName { get; set; } = string.Empty;

    public DateTime StartTime { get; set; }

    public DateTime EndTime { get; set; }

    public ReservationStatus Status { get; set; }

    public DateTime CreatedAt { get; set; }
}
