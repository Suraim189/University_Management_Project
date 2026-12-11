namespace CampusConnect.Models;

/// <summary>A campus event with a fixed capacity.</summary>
public sealed class Event
{
    public string EventId { get; set; } = string.Empty;

    public string EventName { get; set; } = string.Empty;

    public string Description { get; set; } = string.Empty;

    public DateTime StartTime { get; set; }

    public int Capacity { get; set; }

    public EventStatus Status { get; set; } = EventStatus.Draft;
}
