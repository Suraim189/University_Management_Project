using CampusConnect.Algorithms;
using CampusConnect.DataStructures;
using Xunit;

namespace CampusConnect.Tests;

public sealed class GraphAlgorithmsTests
{
    [Fact]
    public void Dijkstra_FindsShortestPathAndDistance()
    {
        CustomGraph<string> graph = BuildGraph();

        DijkstraResult<string> result = GraphAlgorithms.Dijkstra(graph, "A", "E");

        Assert.True(result.Found);
        Assert.Equal(10d, result.Distance, 6);
        Assert.Equal(new[] { "A", "C", "B", "D", "E" }, result.Path);
        Assert.Equal(10d, PathDistance(graph, result.Path), 6);
    }

    [Fact]
    public void Dijkstra_StartEqualsEnd_ReturnsZeroDistance()
    {
        CustomGraph<string> graph = BuildGraph();

        DijkstraResult<string> result = GraphAlgorithms.Dijkstra(graph, "C", "C");

        Assert.True(result.Found);
        Assert.Equal(0d, result.Distance, 6);
        Assert.Equal(new[] { "C" }, result.Path);
    }

    [Fact]
    public void Dijkstra_UnreachableDestination_ReturnsNotFound()
    {
        CustomGraph<string> graph = BuildGraph(addIsolatedVertex: true);

        DijkstraResult<string> result = GraphAlgorithms.Dijkstra(graph, "A", "F");

        Assert.False(result.Found);
        Assert.Empty(result.Path);
        Assert.True(double.IsPositiveInfinity(result.Distance));
    }

    [Fact]
    public void Dfs_VisitsReachableVerticesOnce()
    {
        CustomGraph<string> graph = BuildGraph(addIsolatedVertex: true);

        string[] visited = GraphAlgorithms.Dfs(graph, "A");

        Assert.Equal(new[] { "A", "B", "C", "D", "E" }, visited);
        Assert.DoesNotContain("F", visited);
    }

    [Fact]
    public void Prim_ReturnsMinimumSpanningTree()
    {
        CustomGraph<string> graph = BuildGraph();

        PrimResult<string> result = GraphAlgorithms.Prim(graph, "A");

        Assert.True(result.IsConnected);
        Assert.Equal(10d, result.TotalWeight, 6);
        Assert.Equal(4, result.Edges.Length);
        Assert.Equal(5, result.VisitedVertices.Length);
        Assert.Equal(result.VisitedVertices.Length - 1, result.Edges.Length);
    }

    [Fact]
    public void Prim_DisconnectedGraph_ReturnsComponentForest()
    {
        CustomGraph<string> graph = BuildGraph(addIsolatedVertex: true);

        PrimResult<string> result = GraphAlgorithms.Prim(graph, "A");

        Assert.False(result.IsConnected);
        Assert.Equal(10d, result.TotalWeight, 6);
        Assert.Equal(5, result.VisitedVertices.Length);
        Assert.Equal(4, result.Edges.Length);
    }

    [Fact]
    public void Algorithms_RejectUnknownVertices()
    {
        CustomGraph<string> graph = BuildGraph();

        Assert.Throws<ArgumentException>(() => GraphAlgorithms.Dfs(graph, "missing"));
        Assert.Throws<ArgumentException>(() => GraphAlgorithms.Dijkstra(graph, "A", "missing"));
        Assert.Throws<ArgumentException>(() => GraphAlgorithms.Dijkstra(graph, "missing", "E"));
        Assert.Throws<ArgumentException>(() => GraphAlgorithms.Prim(graph, "missing"));
    }

    private static CustomGraph<string> BuildGraph(bool addIsolatedVertex = false)
    {
        CustomGraph<string> graph = new();

        foreach (string vertex in new[] { "A", "B", "C", "D", "E" })
        {
            graph.AddVertex(vertex);
        }

        graph.AddEdge("A", "B", 4);
        graph.AddEdge("A", "C", 2);
        graph.AddEdge("B", "C", 1);
        graph.AddEdge("B", "D", 5);
        graph.AddEdge("C", "D", 8);
        graph.AddEdge("D", "E", 2);

        if (addIsolatedVertex)
        {
            graph.AddVertex("F");
        }

        return graph;
    }

    private static double PathDistance(CustomGraph<string> graph, string[] path)
    {
        double total = 0;

        for (int i = 0; i < path.Length - 1; i++)
        {
            (string Neighbor, double Weight)[] neighbors = graph.GetNeighbors(path[i]);
            bool found = false;

            for (int j = 0; j < neighbors.Length; j++)
            {
                if (neighbors[j].Neighbor == path[i + 1])
                {
                    total += neighbors[j].Weight;
                    found = true;
                    break;
                }
            }

            Assert.True(found, $"No edge between {path[i]} and {path[i + 1]}.");
        }

        return total;
    }
}
