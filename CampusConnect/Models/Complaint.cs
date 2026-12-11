namespace CampusConnect.Models;

/// <summary>A maintenance complaint submitted by a campus user.</summary>
public sealed class Complaint
{
    public string ComplaintId { get; set; } = string.Empty;

    public string SubmittedByUserId { get; set; } = string.Empty;

    public string Category { get; set; } = string.Empty;

    public string Description { get; set; } = string.Empty;

    public Priority Priority { get; set; } = Priority.Medium;

    public ComplaintStatus Status { get; set; } = ComplaintStatus.Open;

    /// <summary>User/faculty ID of the assignee, or null while unassigned.</summary>
    public string? AssignedTo { get; set; }

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}
