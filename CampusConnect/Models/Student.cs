using StudentRole = CampusConnect.Models.Role;

namespace CampusConnect.Models;

/// <summary>A student account with academic details in addition to login identity.</summary>
public sealed class Student : User
{
    public Student()
    {
        Role = StudentRole.Student;
    }

    public string RegistrationNo { get; set; } = string.Empty;

    public string FullName { get; set; } = string.Empty;

    public string DepartmentId { get; set; } = string.Empty;

    public int Semester { get; set; }

    public string Email { get; set; } = string.Empty;

    public string Phone { get; set; } = string.Empty;
}
