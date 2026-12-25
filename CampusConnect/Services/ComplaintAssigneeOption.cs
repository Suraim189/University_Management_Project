namespace CampusConnect.Services;

/// <summary>An active faculty member that an Admin may assign to a complaint.</summary>
public sealed class ComplaintAssigneeOption
{
    public string UserId { get; set; } = string.Empty;

    public string FacultyId { get; set; } = string.Empty;

    public string FullName { get; set; } = string.Empty;

    public string Designation { get; set; } = string.Empty;

    public string DisplayName { get; set; } = string.Empty;
}
