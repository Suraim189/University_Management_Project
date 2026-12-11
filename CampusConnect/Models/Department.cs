namespace CampusConnect.Models;

/// <summary>An academic department that students and faculty belong to.</summary>
public sealed class Department
{
    public string DepartmentId { get; set; } = string.Empty;

    public string DepartmentName { get; set; } = string.Empty;

    public string Description { get; set; } = string.Empty;
}
