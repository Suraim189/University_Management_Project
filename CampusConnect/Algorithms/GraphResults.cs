namespace CampusConnect.Algorithms;

/// <summary>A weighted edge in a path or minimum spanning tree.</summary>
public sealed class GraphEdge<TVertex>
    where TVertex : notnull
{
    public GraphEdge(TVertex from, TVertex to, double weight)
    {
        From = from;
        To = to;
        Weight = weight;
    }

    public TVertex From { get; }

    public TVertex To { get; }

    public double Weight { get; }
}

/// <summary>Result of Dijkstra's shortest-path algorithm.</summary>
public sealed class DijkstraResult<TVertex>
    where TVertex : notnull
{
    public DijkstraResult(bool found, double distance, TVertex[] path)
    {
        Found = found;
        Distance = distance;
        Path = path;
    }

    public bool Found { get; }

    /// <summary>Total distance, or <see cref="double.PositiveInfinity"/> when unreachable.</summary>
    public double Distance { get; }

    /// <summary>Vertices from source to destination; empty when unreachable.</summary>
    public TVertex[] Path { get; }

    public static DijkstraResult<TVertex> Unreachable { get; } =
        new(false, double.PositiveInfinity, Array.Empty<TVertex>());
}

/// <summary>Result of Prim's minimum spanning tree algorithm on one component.</summary>
public sealed class PrimResult<TVertex>
    where TVertex : notnull
{
    public PrimResult(
        bool isConnected,
        double totalWeight,
        GraphEdge<TVertex>[] edges,
        TVertex[] visitedVertices)
    {
        IsConnected = isConnected;
        TotalWeight = totalWeight;
        Edges = edges;
        VisitedVertices = visitedVertices;
    }

    /// <summary>True when the visited component spans every vertex in the graph.</summary>
    public bool IsConnected { get; }

    public double TotalWeight { get; }

    public GraphEdge<TVertex>[] Edges { get; }

    public TVertex[] VisitedVertices { get; }
}
