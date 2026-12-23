namespace CampusConnect.Services;

/// <summary>
/// Safe display copy of one faculty member joined with the login account and
/// department name.
/// </summary>
public sealed class FacultyProfile
{
    public string UserId { get; set; } = string.Empty;

    public string FacultyId { get; set; } = string.Empty;

    public string Username { get; set; } = string.Empty;

    public string FullName { get; set; } = string.Empty;

    public string DepartmentId { get; set; } = string.Empty;

    public string DepartmentName { get; set; } = string.Empty;

    public string Designation { get; set; } = string.Empty;

    public string Email { get; set; } = string.Empty;

    public string Phone { get; set; } = string.Empty;

    public bool IsActive { get; set; }
}
