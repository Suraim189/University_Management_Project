using CampusConnect.Models;

namespace CampusConnect.Services;

/// <summary>
/// Safe display copy of one complaint with submitter and faculty names resolved
/// from the application's lookup indexes.
/// </summary>
public sealed class ComplaintProfile
{
    public string ComplaintId { get; set; } = string.Empty;

    public string SubmittedByUserId { get; set; } = string.Empty;

    public string SubmittedByDisplayName { get; set; } = string.Empty;

    public string Category { get; set; } = string.Empty;

    public string Description { get; set; } = string.Empty;

    public Priority Priority { get; set; }

    public ComplaintStatus Status { get; set; }

    /// <summary>The value currently stored in the complaint data row.</summary>
    public string? AssignedTo { get; set; }

    /// <summary>Canonical faculty account ID when the assignee can be resolved.</summary>
    public string? AssignedFacultyUserId { get; set; }

    /// <summary>Faculty business ID when the assignee can be resolved.</summary>
    public string? AssignedFacultyId { get; set; }

    public string AssigneeDisplayName { get; set; } = "Unassigned";

    public DateTime CreatedAt { get; set; }
}
