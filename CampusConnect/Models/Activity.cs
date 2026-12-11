namespace CampusConnect.Models;

/// <summary>An auditable user action recorded for the activity history.</summary>
public sealed class Activity
{
    public string ActivityId { get; set; } = string.Empty;

    public string UserId { get; set; } = string.Empty;

    public string ActionType { get; set; } = string.Empty;

    public string Description { get; set; } = string.Empty;

    public DateTime Timestamp { get; set; } = DateTime.UtcNow;
}
