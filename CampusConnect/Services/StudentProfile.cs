namespace CampusConnect.Services;

/// <summary>
/// Safe display copy of one student record joined with its login account and
/// department name. Forms read this object and never see live store records.
/// </summary>
public sealed class StudentProfile
{
    public string UserId { get; set; } = string.Empty;

    public string RegistrationNo { get; set; } = string.Empty;

    public string Username { get; set; } = string.Empty;

    public string FullName { get; set; } = string.Empty;

    public string DepartmentId { get; set; } = string.Empty;

    public string DepartmentName { get; set; } = string.Empty;

    public int Semester { get; set; }

    public string Email { get; set; } = string.Empty;

    public string Phone { get; set; } = string.Empty;

    public bool IsActive { get; set; }
}
