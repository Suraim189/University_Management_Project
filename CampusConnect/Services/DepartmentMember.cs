using CampusConnect.Models;

namespace CampusConnect.Services;

/// <summary>
/// One row in a department membership view. The role tells whether the
/// member is a student or a faculty member.
/// </summary>
public sealed class DepartmentMember
{
    public Role Role { get; set; }

    public string MemberId { get; set; } = string.Empty;

    public string UserId { get; set; } = string.Empty;

    public string FullName { get; set; } = string.Empty;

    public string Username { get; set; } = string.Empty;

    public string Email { get; set; } = string.Empty;

    public string Detail { get; set; } = string.Empty;

    public bool IsActive { get; set; }
}
