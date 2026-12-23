namespace CampusConnect.Services;

/// <summary>
/// Department details plus separate student and faculty member lists for the
/// department membership view.
/// </summary>
public sealed class DepartmentMembers
{
    public DepartmentProfile Department { get; set; } = new DepartmentProfile();

    public DepartmentMember[] Students { get; set; } = Array.Empty<DepartmentMember>();

    public DepartmentMember[] Faculty { get; set; } = Array.Empty<DepartmentMember>();
}
