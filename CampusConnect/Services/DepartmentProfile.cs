namespace CampusConnect.Services;

/// <summary>
/// Safe display copy of a department together with live membership counts.
/// </summary>
public sealed class DepartmentProfile
{
    public string DepartmentId { get; set; } = string.Empty;

    public string DepartmentName { get; set; } = string.Empty;

    public string Description { get; set; } = string.Empty;

    public int StudentCount { get; set; }

    public int FacultyCount { get; set; }
}
