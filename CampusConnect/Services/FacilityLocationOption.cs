namespace CampusConnect.Services;

/// <summary>One selectable campus location for the facility editor.</summary>
public sealed class FacilityLocationOption
{
    public string LocationId { get; set; } = string.Empty;

    public string Name { get; set; } = string.Empty;
}
