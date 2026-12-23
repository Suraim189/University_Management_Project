namespace CampusConnect.Services;

/// <summary>Input needed to request or waitlist a facility reservation.</summary>
public sealed class ReservationCreateRequest
{
    public string FacilityId { get; set; } = string.Empty;

    public DateTime StartTime { get; set; }

    public DateTime EndTime { get; set; }

    /// <summary>When true, a conflicting request is saved as Waitlisted.</summary>
    public bool JoinWaitlist { get; set; }

    /// <summary>Admin-only explicit conflict override.</summary>
    public bool AllowAdminOverride { get; set; }

    /// <summary>Required reason logged when an Admin overrides a conflict.</summary>
    public string? OverrideReason { get; set; }
}
