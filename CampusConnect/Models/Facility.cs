namespace CampusConnect.Models;

/// <summary>A bookable campus resource such as a lab, classroom or seminar hall.</summary>
public sealed class Facility
{
    public string FacilityId { get; set; } = string.Empty;

    public string Name { get; set; } = string.Empty;

    public string Type { get; set; } = string.Empty;

    public string LocationId { get; set; } = string.Empty;

    public int Capacity { get; set; }

    public bool IsActive { get; set; } = true;
}
