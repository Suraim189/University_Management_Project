using FacultyRole = CampusConnect.Models.Role;

namespace CampusConnect.Models;

/// <summary>A faculty account with employment details in addition to login identity.</summary>
public sealed class Faculty : User
{
    public Faculty()
    {
        Role = FacultyRole.Faculty;
    }

    public string FacultyId { get; set; } = string.Empty;

    public string FullName { get; set; } = string.Empty;

    public string DepartmentId { get; set; } = string.Empty;

    public string Designation { get; set; } = string.Empty;

    public string Email { get; set; } = string.Empty;

    public string Phone { get; set; } = string.Empty;
}
