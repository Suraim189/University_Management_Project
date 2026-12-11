using CampusConnect.DataStructures;
using Xunit;

namespace CampusConnect.Tests;

public sealed class CustomGraphTests
{
    [Fact]
    public void AddVertex_RejectsDuplicates()
    {
        CustomGraph<string> graph = new();

        Assert.True(graph.AddVertex("A"));
        Assert.False(graph.AddVertex("A"));
        Assert.Equal(1, graph.VertexCount);
        Assert.True(graph.ContainsVertex("A"));
        Assert.False(graph.ContainsVertex("B"));
    }

    [Fact]
    public void UndirectedEdge_IsVisibleFromBothSides()
    {
        CustomGraph<string> graph = new();
        graph.AddVertex("A");
        graph.AddVertex("B");

        Assert.True(graph.AddEdge("A", "B", 4.5));

        Assert.Equal(1, graph.EdgeCount);
        Assert.True(graph.ContainsEdge("A", "B"));
        Assert.True(graph.ContainsEdge("B", "A"));
        Assert.Single(graph.GetNeighbors("A"));
        Assert.Single(graph.GetNeighbors("B"));
        Assert.Equal(4.5, graph.GetNeighbors("A")[0].Weight);
    }

    [Fact]
    public void DirectedEdge_IsOnlyVisibleForward()
    {
        CustomGraph<string> graph = new();
        graph.AddVertex("A");
        graph.AddVertex("B");
        graph.AddEdge("A", "B", 2, directed: true);

        Assert.Single(graph.GetNeighbors("A"));
        Assert.Empty(graph.GetNeighbors("B"));
        Assert.False(graph.ContainsEdge("B", "A"));
    }

    [Fact]
    public void DuplicateEdge_UpdatesWeightWithoutGrowingCount()
    {
        CustomGraph<string> graph = new();
        graph.AddVertex("A");
        graph.AddVertex("B");

        Assert.True(graph.AddEdge("A", "B", 2));
        Assert.False(graph.AddEdge("A", "B", 9));

        Assert.Equal(1, graph.EdgeCount);
        Assert.Equal(9, graph.GetNeighbors("A")[0].Weight);
        Assert.Equal(9, graph.GetNeighbors("B")[0].Weight);
    }

    [Fact]
    public void InvalidEdges_AreRejected()
    {
        CustomGraph<string> graph = new();
        graph.AddVertex("A");
        graph.AddVertex("B");

        Assert.Throws<ArgumentOutOfRangeException>(() => graph.AddEdge("A", "B", 0));
        Assert.Throws<ArgumentOutOfRangeException>(() => graph.AddEdge("A", "B", -1));
        Assert.Throws<ArgumentOutOfRangeException>(() => graph.AddEdge("A", "B", double.NaN));
        Assert.Throws<ArgumentOutOfRangeException>(() => graph.AddEdge("A", "B", double.PositiveInfinity));
        Assert.Throws<ArgumentException>(() => graph.AddEdge("A", "A", 1));
        Assert.Throws<ArgumentException>(() => graph.AddEdge("A", "missing", 1));
        Assert.Throws<ArgumentException>(() => graph.GetNeighbors("missing"));
    }

    [Fact]
    public void RemoveEdge_UpdatesBothDirections()
    {
        CustomGraph<string> graph = new();
        graph.AddVertex("A");
        graph.AddVertex("B");
        graph.AddEdge("A", "B", 3);

        Assert.True(graph.RemoveEdge("A", "B"));
        Assert.Equal(0, graph.EdgeCount);
        Assert.False(graph.ContainsEdge("A", "B"));
        Assert.False(graph.ContainsEdge("B", "A"));
        Assert.False(graph.RemoveEdge("A", "B"));
    }

    [Fact]
    public void VerticesAndClear_Work()
    {
        CustomGraph<string> graph = new();
        graph.AddVertex("A");
        graph.AddVertex("B");
        graph.AddEdge("A", "B", 1);

        Assert.Equal(new[] { "A", "B" }, graph.Vertices());

        graph.Clear();

        Assert.Equal(0, graph.VertexCount);
        Assert.Equal(0, graph.EdgeCount);
        Assert.Empty(graph.Vertices());
    }
}
