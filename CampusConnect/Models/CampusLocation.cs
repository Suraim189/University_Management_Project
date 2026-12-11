namespace CampusConnect.Models;

/// <summary>A named campus location with optional map coordinates.</summary>
public sealed class CampusLocation
{
    public string LocationId { get; set; } = string.Empty;

    public string Name { get; set; } = string.Empty;

    public double X { get; set; }

    public double Y { get; set; }

    public string Description { get; set; } = string.Empty;
}
