namespace CampusConnect.Services;

/// <summary>Columns that the visible complaint list can be sorted by.</summary>
public enum ComplaintSortField
{
    ComplaintId,
    CreatedAt,
    Category,
    Priority,
    Status,
    SubmittedBy,
    AssignedTo
}

/// <summary>Student input needed to submit a maintenance complaint.</summary>
public sealed class ComplaintCreateRequest
{
    public string Category { get; set; } = string.Empty;

    public string Description { get; set; } = string.Empty;
}
