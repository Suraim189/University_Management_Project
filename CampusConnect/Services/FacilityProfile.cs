namespace CampusConnect.Services;

/// <summary>
/// Safe read-only view of a facility shown in forms and lists. Counts are
/// calculated from the current reservations list when the profile is built.
/// </summary>
public sealed class FacilityProfile
{
    public string FacilityId { get; set; } = string.Empty;

    public string Name { get; set; } = string.Empty;

    public string Type { get; set; } = string.Empty;

    public string LocationId { get; set; } = string.Empty;

    public string LocationName { get; set; } = string.Empty;

    public int Capacity { get; set; }

    public bool IsActive { get; set; }

    public int ReservationCount { get; set; }

    public int ConfirmedReservationCount { get; set; }
}
