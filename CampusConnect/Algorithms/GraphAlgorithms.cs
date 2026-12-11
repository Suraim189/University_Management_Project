using System.Collections.Generic;
using CampusConnect.DataStructures;

namespace CampusConnect.Algorithms;

/// <summary>
/// Graph algorithms implemented with the custom graph, heap, stack, linked list
/// and hash table. Edge weights must be positive.
/// </summary>
public static class GraphAlgorithms
{
    /// <summary>Recursive depth-first traversal. O(V + E).</summary>
    public static TVertex[] Dfs<TVertex>(CustomGraph<TVertex> graph, TVertex start)
        where TVertex : notnull
    {
        ArgumentNullException.ThrowIfNull(graph);

        if (!graph.ContainsVertex(start))
        {
            throw new ArgumentException($"Vertex '{start}' was not found.", nameof(start));
        }

        CustomHashTable<TVertex, bool> visited = new();
        CustomLinkedList<TVertex> order = new();

        Visit(start);
        return order.ToArray();

        void Visit(TVertex vertex)
        {
            if (visited.ContainsKey(vertex))
            {
                return;
            }

            visited.Add(vertex, true);
            order.AddLast(vertex);

            (TVertex Neighbor, double Weight)[] neighbors = graph.GetNeighbors(vertex);

            for (int i = 0; i < neighbors.Length; i++)
            {
                Visit(neighbors[i].Neighbor);
            }
        }
    }

    /// <summary>
    /// Dijkstra shortest path using the custom min heap. O((V + E) log V).
    /// Returns an unreachable result instead of throwing for a disconnected pair.
    /// </summary>
    public static DijkstraResult<TVertex> Dijkstra<TVertex>(
        CustomGraph<TVertex> graph,
        TVertex start,
        TVertex end)
        where TVertex : notnull
    {
        ArgumentNullException.ThrowIfNull(graph);

        if (!graph.ContainsVertex(start))
        {
            throw new ArgumentException($"Vertex '{start}' was not found.", nameof(start));
        }

        if (!graph.ContainsVertex(end))
        {
            throw new ArgumentException($"Vertex '{end}' was not found.", nameof(end));
        }

        CustomHashTable<TVertex, double> distances = new();
        CustomHashTable<TVertex, TVertex> previous = new();
        CustomHashTable<TVertex, bool> settled = new();
        TVertex[] vertices = graph.Vertices();

        for (int i = 0; i < vertices.Length; i++)
        {
            distances.Add(vertices[i], double.PositiveInfinity);
        }

        distances.Update(start, 0);

        CustomMinHeap<(TVertex Vertex, double Distance)> queue =
            new(new DistanceComparer<TVertex>());
        queue.Insert((start, 0));

        while (!queue.IsEmpty)
        {
            (TVertex vertex, double distance) = queue.Extract();

            if (settled.ContainsKey(vertex)
                || distance > GetDistance(distances, vertex))
            {
                continue;
            }

            settled.Add(vertex, true);

            if (EqualityComparer<TVertex>.Default.Equals(vertex, end))
            {
                break;
            }

            (TVertex Neighbor, double Weight)[] neighbors = graph.GetNeighbors(vertex);

            for (int i = 0; i < neighbors.Length; i++)
            {
                TVertex neighbor = neighbors[i].Neighbor;

                if (settled.ContainsKey(neighbor))
                {
                    continue;
                }

                double candidate = distance + neighbors[i].Weight;

                if (candidate < GetDistance(distances, neighbor))
                {
                    distances.Update(neighbor, candidate);

                    if (previous.ContainsKey(neighbor))
                    {
                        previous.Update(neighbor, vertex);
                    }
                    else
                    {
                        previous.Add(neighbor, vertex);
                    }

                    queue.Insert((neighbor, candidate));
                }
            }
        }

        if (!settled.ContainsKey(end))
        {
            return DijkstraResult<TVertex>.Unreachable;
        }

        CustomStack<TVertex> pathStack = new();
        TVertex cursor = end;

        while (!EqualityComparer<TVertex>.Default.Equals(cursor, start))
        {
            pathStack.Push(cursor);

            if (!previous.TryGet(cursor, out TVertex previousVertex))
            {
                return DijkstraResult<TVertex>.Unreachable;
            }

            cursor = previousVertex;
        }

        pathStack.Push(start);
        TVertex[] path = new TVertex[pathStack.Count];

        for (int i = 0; i < path.Length; i++)
        {
            path[i] = pathStack.Pop();
        }

        return new DijkstraResult<TVertex>(true, GetDistance(distances, end), path);
    }

    /// <summary>
    /// Prim minimum spanning tree (or forest for the start component) using the
    /// custom min heap. O(E log V).
    /// </summary>
    public static PrimResult<TVertex> Prim<TVertex>(
        CustomGraph<TVertex> graph,
        TVertex start)
        where TVertex : notnull
    {
        ArgumentNullException.ThrowIfNull(graph);

        if (!graph.ContainsVertex(start))
        {
            throw new ArgumentException($"Vertex '{start}' was not found.", nameof(start));
        }

        CustomHashTable<TVertex, bool> visited = new();
        CustomLinkedList<TVertex> visitedOrder = new();
        CustomLinkedList<GraphEdge<TVertex>> treeEdges = new();
        CustomMinHeap<GraphEdge<TVertex>> edgeHeap =
            new(new EdgeWeightComparer<TVertex>());
        double totalWeight = 0;

        MarkVisited(start);

        while (!edgeHeap.IsEmpty)
        {
            GraphEdge<TVertex> edge = edgeHeap.Extract();

            if (visited.ContainsKey(edge.To))
            {
                continue;
            }

            MarkVisited(edge.To);
            treeEdges.AddLast(edge);
            totalWeight += edge.Weight;

            (TVertex Neighbor, double Weight)[] neighbors = graph.GetNeighbors(edge.To);

            for (int i = 0; i < neighbors.Length; i++)
            {
                if (!visited.ContainsKey(neighbors[i].Neighbor))
                {
                    edgeHeap.Insert(
                        new GraphEdge<TVertex>(edge.To, neighbors[i].Neighbor, neighbors[i].Weight));
                }
            }
        }

        return new PrimResult<TVertex>(
            visitedOrder.Count == graph.VertexCount,
            totalWeight,
            treeEdges.ToArray(),
            visitedOrder.ToArray());

        void MarkVisited(TVertex vertex)
        {
            visited.Add(vertex, true);
            visitedOrder.AddLast(vertex);

            (TVertex Neighbor, double Weight)[] neighbors = graph.GetNeighbors(vertex);

            for (int i = 0; i < neighbors.Length; i++)
            {
                if (!visited.ContainsKey(neighbors[i].Neighbor))
                {
                    edgeHeap.Insert(
                        new GraphEdge<TVertex>(vertex, neighbors[i].Neighbor, neighbors[i].Weight));
                }
            }
        }
    }

    private static double GetDistance<TVertex>(
        CustomHashTable<TVertex, double> distances,
        TVertex vertex)
        where TVertex : notnull
    {
        return distances.TryGet(vertex, out double distance)
            ? distance
            : double.PositiveInfinity;
    }

    private sealed class DistanceComparer<TVertex> : IComparer<(TVertex Vertex, double Distance)>
        where TVertex : notnull
    {
        public int Compare(
            (TVertex Vertex, double Distance) x,
            (TVertex Vertex, double Distance) y)
        {
            return x.Distance.CompareTo(y.Distance);
        }
    }

    private sealed class EdgeWeightComparer<TVertex> : IComparer<GraphEdge<TVertex>>
        where TVertex : notnull
    {
        public int Compare(GraphEdge<TVertex>? x, GraphEdge<TVertex>? y)
        {
            if (ReferenceEquals(x, y))
            {
                return 0;
            }

            if (x is null)
            {
                return -1;
            }

            if (y is null)
            {
                return 1;
            }

            return x.Weight.CompareTo(y.Weight);
        }
    }
}
