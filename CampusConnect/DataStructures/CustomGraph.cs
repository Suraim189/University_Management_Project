using System.Collections.Generic;

namespace CampusConnect.DataStructures;

/// <summary>
/// Weighted graph stored as a custom adjacency list. Vertices are kept in a
/// linked list; a custom hash table provides fast vertex lookup. Edges are
/// undirected by default and reject non-positive weights and self-loops.
/// </summary>
public sealed class CustomGraph<TVertex>
    where TVertex : notnull
{
    private sealed class Vertex
    {
        public Vertex(TVertex value)
        {
            Value = value;
        }

        public TVertex Value { get; }

        public CustomLinkedList<Edge> Edges { get; } = new();
    }

    private sealed class Edge
    {
        public Edge(TVertex to, double weight)
        {
            To = to;
            Weight = weight;
        }

        public TVertex To { get; }

        public double Weight { get; set; }
    }

    private readonly CustomLinkedList<Vertex> _vertices = new();
    private readonly CustomHashTable<TVertex, Vertex> _index;
    private int _storedEdgeCount;

    public CustomGraph()
        : this(17)
    {
    }

    public CustomGraph(int initialVertexCapacity)
    {
        _index = new CustomHashTable<TVertex, Vertex>(initialVertexCapacity);
    }

    public int VertexCount => _vertices.Count;

    /// <summary>
    /// Number of edges added. An undirected edge counts once even though it is
    /// stored as two directed adjacency entries.
    /// </summary>
    public int EdgeCount => _storedEdgeCount;

    /// <summary>Adds a vertex. Returns false when it already exists. Average O(1).</summary>
    public bool AddVertex(TVertex vertex)
    {
        ArgumentNullException.ThrowIfNull(vertex);

        if (_index.ContainsKey(vertex))
        {
            return false;
        }

        Vertex created = new(vertex);
        _vertices.AddLast(created);
        _index.Add(vertex, created);
        return true;
    }

    /// <summary>
    /// Adds or updates an edge. Returns true when a new edge was created.
    /// Undirected edges add both directions. O(d) where d is the degree.
    /// </summary>
    public bool AddEdge(TVertex from, TVertex to, double weight, bool directed = false)
    {
        ArgumentNullException.ThrowIfNull(from);
        ArgumentNullException.ThrowIfNull(to);

        if (!double.IsFinite(weight) || weight <= 0)
        {
            throw new ArgumentOutOfRangeException(nameof(weight), "Edge weight must be positive.");
        }

        if (EqualityComparer<TVertex>.Default.Equals(from, to))
        {
            throw new ArgumentException("Self-loops are not supported.", nameof(to));
        }

        Vertex fromVertex = GetVertexOrThrow(from);
        Vertex toVertex = GetVertexOrThrow(to);

        bool added = AddDirectedEdge(fromVertex, to, weight);

        if (!directed)
        {
            AddDirectedEdge(toVertex, from, weight);
        }

        if (added)
        {
            _storedEdgeCount++;
        }

        return added;
    }

    /// <summary>Removes an edge. Undirected removal removes both directions. O(d).</summary>
    public bool RemoveEdge(TVertex from, TVertex to, bool directed = false)
    {
        if (!_index.TryGet(from, out Vertex? fromVertex)
            || !_index.TryGet(to, out Vertex? toVertex))
        {
            return false;
        }

        bool removed = RemoveDirectedEdge(fromVertex, to);

        if (!directed)
        {
            removed |= RemoveDirectedEdge(toVertex, from);
        }

        if (removed)
        {
            _storedEdgeCount--;
        }

        return removed;
    }

    /// <summary>Returns neighbours and weights. Throws when the vertex is missing. O(d).</summary>
    public (TVertex Neighbor, double Weight)[] GetNeighbors(TVertex vertex)
    {
        Vertex source = GetVertexOrThrow(vertex);
        Edge[] edges = source.Edges.ToArray();
        (TVertex, double)[] result = new (TVertex, double)[edges.Length];

        for (int i = 0; i < edges.Length; i++)
        {
            result[i] = (edges[i].To, edges[i].Weight);
        }

        return result;
    }

    public TVertex[] Vertices()
    {
        Vertex[] vertices = _vertices.ToArray();
        TVertex[] result = new TVertex[vertices.Length];

        for (int i = 0; i < vertices.Length; i++)
        {
            result[i] = vertices[i].Value;
        }

        return result;
    }

    public bool ContainsVertex(TVertex vertex)
    {
        ArgumentNullException.ThrowIfNull(vertex);
        return _index.ContainsKey(vertex);
    }

    public bool ContainsEdge(TVertex from, TVertex to)
    {
        if (!_index.TryGet(from, out Vertex? fromVertex))
        {
            return false;
        }

        Edge[] edges = fromVertex!.Edges.ToArray();

        for (int i = 0; i < edges.Length; i++)
        {
            if (EqualityComparer<TVertex>.Default.Equals(edges[i].To, to))
            {
                return true;
            }
        }

        return false;
    }

    public void Clear()
    {
        _vertices.Clear();
        _index.Clear();
        _storedEdgeCount = 0;
    }

    private Vertex GetVertexOrThrow(TVertex vertex)
    {
        if (!_index.TryGet(vertex, out Vertex? stored))
        {
            throw new ArgumentException($"Vertex '{vertex}' was not found.", nameof(vertex));
        }

        return stored!;
    }

    private static bool AddDirectedEdge(Vertex from, TVertex to, double weight)
    {
        Edge[] edges = from.Edges.ToArray();

        for (int i = 0; i < edges.Length; i++)
        {
            if (EqualityComparer<TVertex>.Default.Equals(edges[i].To, to))
            {
                edges[i].Weight = weight;
                return false;
            }
        }

        from.Edges.AddLast(new Edge(to, weight));
        return true;
    }

    private static bool RemoveDirectedEdge(Vertex from, TVertex to)
    {
        Edge[] edges = from.Edges.ToArray();

        for (int i = 0; i < edges.Length; i++)
        {
            if (EqualityComparer<TVertex>.Default.Equals(edges[i].To, to))
            {
                return from.Edges.RemoveAt(i);
            }
        }

        return false;
    }
}
