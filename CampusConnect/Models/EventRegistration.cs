namespace CampusConnect.Models;

/// <summary>Links a student to an event, including waiting-list state.</summary>
public sealed class EventRegistration
{
    public string RegistrationId { get; set; } = string.Empty;

    public string EventId { get; set; } = string.Empty;

    public string StudentId { get; set; } = string.Empty;

    public RegistrationStatus Status { get; set; } = RegistrationStatus.Registered;

    public DateTime RegisteredAt { get; set; } = DateTime.UtcNow;
}
