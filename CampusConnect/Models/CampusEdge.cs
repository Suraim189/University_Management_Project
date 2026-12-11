namespace CampusConnect.Models;

/// <summary>A weighted walkway between two campus locations.</summary>
public sealed class CampusEdge
{
    public string FromLocationId { get; set; } = string.Empty;

    public string ToLocationId { get; set; } = string.Empty;

    /// <summary>Distance in metres. Must be positive for Dijkstra.</summary>
    public double Distance { get; set; }
}
