# DSA Implementation Guide

This is the contract for every required data structure and algorithm. All implementations are hand-written in C#. They are generic, reusable, and free of WinForms or business-model dependencies.

## Non-negotiable rules

1. **No prohibited built-in collections** for core DSA: `List<T>`, `LinkedList<T>`, `Stack<T>`, `Queue<T>`, `Dictionary<TKey,TValue>`, `SortedDictionary<TKey,TValue>`, `SortedList<TKey,TValue>`, `PriorityQueue<T>`, `HashSet<T>`, `SortedSet<T>`.
2. **No library shortcuts** for required algorithms: no LINQ `OrderBy`/`ThenBy`, no `Sort()`/`Array.Sort()`, no `Array.BinarySearch`, no built-in graph libraries.
3. Allowed: plain arrays, basic C# types, `IComparer<T>`/`Comparison<T>`, `string`, `DateTime`, `Math`, file I/O, WinForms controls, and framework utilities for presentation/persistence.
4. Every structure exposes **safe, read-only** results (copies or enumerable views), never internal node links or mutable arrays.
5. Every class documents public methods and time complexity (XML comments welcome).
6. Every structure has tests for empty, single-item, duplicate, boundary and invalid-input cases.

## Implementation status

Phase 3 is complete (2026-12-11). Every catalog entry below is implemented and covered by xUnit tests in `CampusConnect.Tests/`.

| Area | Files | Tests |
|---|---|---|
| Structures | `CustomLinkedList`, `CustomStack`, `CustomQueue`, `CustomBST`, `CustomHashTable`, `CustomMinHeap`, `CustomMaxHeap`, `CustomGraph` | 38 |
| Searching & sorting | `SearchAlgorithms`, `SortAlgorithms` | 6 |
| Graph algorithms | `GraphAlgorithms` + `GraphResults` | 7 |
| Phase 2 models & validation | `Models/`, `Utilities/` | 32 |
| **Total** | | **83** |

Verification: `dotnet build CampusConnect.sln` → 0 warnings, 0 errors. The `net8.0-windows` test host cannot run on Linux, so the suite was executed through an equivalent `net8.0` harness that links the same source files — `83 passed, 0 failed`. Run `dotnet test` on the Windows development machine to confirm on the target platform.

**Phase 7 status (2026-12-23):** the custom library was reused without adding new DSA contracts. The authoritative collections remain `CustomLinkedList<T>` in `CampusDataStore`; `CustomHashTable<,>` provides student/faculty/department/user lookup; `CustomBST<string>` provides ordered views for registration numbers, faculty IDs and department names; `SortAlgorithms.MergeSort` orders directory and membership views. No prohibited built-in collection or library sort/search was introduced.

**Phase 8 status (2026-12-23):** the custom library was reused without adding new DSA contracts. `FacilityService` uses `CustomHashTable<,>` for ID/name lookup and `CustomBST<string>` for case-insensitive ordered facility names; `ReservationService` uses `CustomBST<Reservation>` for start-time ordered views, `CustomQueue<Reservation>` for FCFS waiting lists (`CreatedAt`, then `ReservationId`), `CustomStack<ReservationUndoAction>` for safe LIFO undo, and `SortAlgorithms.MergeSort` for list/search ordering. `ActivityLogger.AppendBatch` appends cancellation and promotion audit rows with one text-file save and rollback. No prohibited built-in collection or library sort/search was introduced.

## Structure catalog

| Topic | Class | File | Key operations | Complexity |
|---|---|---|---|---|
| Linked list | `CustomLinkedList<T>` | `DataStructures/CustomLinkedList.cs` | `AddFirst`, `AddLast`, `InsertAt`, `Remove`, `Find`, `Update`, `ToArray`, `Count` | add first O(1); add last O(1) with tail; search/remove O(n); traverse O(n) |
| Stack | `CustomStack<T>` | `DataStructures/CustomStack.cs` | `Push`, `Pop`, `Peek`, `IsEmpty`, `Clear`, `Count` | O(1) per op |
| Queue | `CustomQueue<T>` | `DataStructures/CustomQueue.cs` | `Enqueue`, `Dequeue`, `Peek`, `IsEmpty`, `Count`, `Clear` | O(1) per op |
| BST | `CustomBST<T>` | `DataStructures/CustomBST.cs` | `Insert`, `Search`, `Delete`, `Contains`, `InOrder`, `PreOrder`, `PostOrder`, `Min`, `Max` | average O(log n); worst O(n); traversal O(n) |
| Hash table | `CustomHashTable<TKey,TValue>` | `DataStructures/CustomHashTable.cs` | `Add`, `TryGet`, `Update`, `Remove`, `ContainsKey`, `Keys`, `Values`, `LoadFactor`, `Count` | average O(1); worst O(n) |
| Min heap | `CustomMinHeap<T>` | `DataStructures/CustomMinHeap.cs` | `Insert`, `Peek`, `Extract`, `Count`, `IsEmpty`, `Clear` | insert/extract O(log n); peek O(1) |
| Max heap | `CustomMaxHeap<T>` | `DataStructures/CustomMaxHeap.cs` | `Insert`, `Peek`, `Extract`, `Count`, `IsEmpty`, `Clear` | insert/extract O(log n); peek O(1) |
| Graph | `CustomGraph<TVertex>` | `DataStructures/CustomGraph.cs` | `AddVertex`, `AddEdge`, `RemoveEdge`, `GetNeighbors`, `Vertices`, `ContainsVertex`, `ContainsEdge`, `EdgeCount` | space O(V+E); add/remove edge O(d) |

## Algorithm catalog

| Algorithm | File | Signature / behavior | Complexity |
|---|---|---|---|
| Linear search | `Algorithms/SearchAlgorithms.cs` | `int LinearSearch<T>(T[] items, Func<T,bool> match)` | O(n) |
| Binary search | `Algorithms/SearchAlgorithms.cs` | `int BinarySearch<T>(T[] sorted, T key, IComparer<T> comparer)` | O(log n); requires sorted input |
| Bubble sort | `Algorithms/SortAlgorithms.cs` | in-place, stable | O(n²); best O(n) with early exit |
| Selection sort | `Algorithms/SortAlgorithms.cs` | in-place, not stable | O(n²) |
| Insertion sort | `Algorithms/SortAlgorithms.cs` | in-place, stable | O(n²); best O(n) |
| Merge sort | `Algorithms/SortAlgorithms.cs` | stable, extra memory | O(n log n) |
| Quick sort | `Algorithms/SortAlgorithms.cs` | in-place, median-of-three pivot | average O(n log n); worst O(n²) |
| DFS | `Algorithms/GraphAlgorithms.cs` | recursive, returns visited order | O(V+E) |
| Dijkstra | `Algorithms/GraphAlgorithms.cs` | shortest path, non-negative weights, custom min heap | O((V+E) log V) |
| Prim | `Algorithms/GraphAlgorithms.cs` | minimum spanning tree (or forest) | O(E log V) with binary heap |

`V` = vertices, `E` = edges.

## Public API contracts

Signatures are the agreed baseline. Adjust only with team approval and update this file.

### `CustomLinkedList<T>`

```csharp
public sealed class CustomLinkedList<T>
{
    public int Count { get; }
    public void AddFirst(T value);
    public void AddLast(T value);
    public void InsertAt(int index, T value);     // ArgumentOutOfRangeException
    public bool Remove(T value);                  // uses EqualityComparer<T>.Default
    public bool RemoveAt(int index);
    public T GetAt(int index);
    public int IndexOf(T value);                  // -1 when absent
    public bool Contains(T value);
    public bool UpdateAt(int index, T value);
    public T[] ToArray();                          // copy, never internal nodes
    public void Clear();
}
```

### `CustomStack<T>`

```csharp
public sealed class CustomStack<T>
{
    public int Count { get; }
    public bool IsEmpty { get; }
    public void Push(T value);
    public T Pop();        // InvalidOperationException when empty
    public T Peek();       // InvalidOperationException when empty
    public void Clear();
}
```

### `CustomQueue<T>`

```csharp
public sealed class CustomQueue<T>
{
    public int Count { get; }
    public bool IsEmpty { get; }
    public void Enqueue(T value);
    public T Dequeue();    // InvalidOperationException when empty
    public T Peek();       // InvalidOperationException when empty
    public void Clear();
}
```

### `CustomBST<T>`

```csharp
public sealed class CustomBST<T>
{
    public CustomBST(IComparer<T> comparer);
    public int Count { get; }
    public bool Insert(T value);            // false when the key already exists
    public bool Contains(T value);
    public bool TryFind(T value, out T found);
    public bool Delete(T value);            // handles leaf, one child, two children
    public T Min();                        // throws when empty
    public T Max();                        // throws when empty
    public T[] InOrder();                   // sorted order
    public T[] PreOrder();
    public T[] PostOrder();
}
```

Recommendation: reject duplicate keys by default (`Insert` returns `false`). Services translate that into a `DuplicateException` with a user-facing message; the data structure itself stays free of business exceptions. Document the final decision in [docs/DECISIONS.md](docs/DECISIONS.md).

### `CustomHashTable<TKey,TValue>`

```csharp
public sealed class CustomHashTable<TKey,TValue>
{
    public CustomHashTable(int initialCapacity = 17, IEqualityComparer<TKey>? comparer = null);
    public int Count { get; }
    public double LoadFactor { get; }
    public void Add(TKey key, TValue value);          // duplicate key throws
    public bool TryGet(TKey key, out TValue value);
    public void Update(TKey key, TValue value);
    public bool Remove(TKey key);
    public bool ContainsKey(TKey key);
    public TKey[] Keys();
    public TValue[] Values();
    public void Clear();
}
```

- Separate chaining, buckets built from `CustomLinkedList<Entry>`.
- Resize (rehash) when `LoadFactor > 0.75`.
- Null keys are not allowed; validate up front.

### `CustomMinHeap<T>` / `CustomMaxHeap<T>`

```csharp
public sealed class CustomMinHeap<T>
{
    public CustomMinHeap();
    public CustomMinHeap(int initialCapacity);
    public CustomMinHeap(IComparer<T> comparer, int initialCapacity = 4);
    public int Count { get; }
    public bool IsEmpty { get; }
    public void Insert(T value);   // sift up
    public T Peek();               // root, O(1); throws when empty
    public T Extract();            // sift down; throws when empty
    public T[] ToArray();          // copy
    public void Clear();
}
// CustomMaxHeap<T> mirrors this API; comparator is inverted internally.
```

- Array-backed, comparison-based.
- `ComplaintService` uses `CustomMaxHeap<Complaint>` for unassigned `Open` complaints. Higher `Priority` wins; equal priorities use earlier `CreatedAt`, then ascending ordinal `ComplaintId` as the deterministic stable tie-break.
- The service rebuilds this derived heap after every priority, status or assignment mutation. `ToArray()` is heap-array order, so the Admin triage view drains a temporary heap to produce a fully ordered result.
- Dijkstra may reuse `CustomMinHeap<T>` rather than reimplementing a priority queue.

### `CustomGraph<TVertex>`

```csharp
public sealed class CustomGraph<TVertex> where TVertex : notnull
{
    public CustomGraph();
    public CustomGraph(int initialVertexCapacity);
    public int VertexCount { get; }
    public int EdgeCount { get; }
    public bool AddVertex(TVertex vertex);                 // false when it exists
    public bool AddEdge(TVertex from, TVertex to, double weight, bool directed = false);
    public bool RemoveEdge(TVertex from, TVertex to, bool directed = false);
    public (TVertex Neighbor, double Weight)[] GetNeighbors(TVertex vertex);
    public TVertex[] Vertices();
    public bool ContainsVertex(TVertex vertex);
    public bool ContainsEdge(TVertex from, TVertex to);
    public void Clear();
}
```

- Custom adjacency list: linked list of vertices; a custom hash table indexes vertices; each vertex keeps its own linked list of edges.
- Reject non-positive, `NaN` and infinite edge weights (`ArgumentOutOfRangeException`), because Dijkstra depends on positive weights.
- Reject self-loops (`ArgumentException`).
- Undirected edges add both directions and count once in `EdgeCount`; re-adding an edge overwrites its weight instead of duplicating it.

### Graph algorithm results

```csharp
public static class GraphAlgorithms
{
    public static TVertex[] Dfs<TVertex>(CustomGraph<TVertex> graph, TVertex start);
    public static DijkstraResult<TVertex> Dijkstra<TVertex>(CustomGraph<TVertex> graph, TVertex start, TVertex end);
    public static PrimResult<TVertex> Prim<TVertex>(CustomGraph<TVertex> graph, TVertex start);
}

public sealed class DijkstraResult<TVertex>
{
    public bool Found { get; }
    public double Distance { get; }       // PositiveInfinity when unreachable
    public TVertex[] Path { get; }        // empty when unreachable
}

public sealed class PrimResult<TVertex>
{
    public bool IsConnected { get; }      // true when every vertex was reached
    public double TotalWeight { get; }
    public GraphEdge<TVertex>[] Edges { get; }
    public TVertex[] VisitedVertices { get; }
}
```

## Algorithm notes and edge cases

### Searching
- Linear search works on unsorted data.
- Binary search **only** on data sorted ascending by the same comparer.
- Report `-1` or a `bool TryFind` result for missing keys; never return a misleading index.

### Sorting
- All sorts operate on arrays and take an `IComparer<T>`.
- State stability per algorithm in code comments.
- Empty array and one-element array return immediately.
- Quick sort: guard against already-sorted worst case with median-of-three; use insertion sort for small partitions if desired (document it).

### BST
- Delete must cover: no child, one child, two children (in-order successor).
- Duplicate policy must be consistent with services (e.g., student registration numbers are unique).
- Traversals return arrays for safe display.
- Degenerate sorted insertion gives O(n) — mention this in the viva and in reports.

### Heaps
- Rebuild or update entries after priority/status changes; do not process stale heap entries.
- Complaints: only unassigned `Open` records enter the Phase 9 triage heap; assignment removes an item by rebuilding the heap.
- Ranking: max heap by score, tie-break by earlier registration time or student ID.

### Graph
- DFS is recursive and must track a visited set (custom hash table or boolean array keyed by vertex).
- Dijkstra: initialize all distances to infinity, source to 0; relax only non-negative edges; reconstruct path via predecessor array. No route → return a clear "unreachable" result, not an exception.
- Prim: start from a chosen vertex, grow the MST using a min heap of edges; if the graph is disconnected, return the MST of the reached component and clearly label it a forest, or report unreachable vertices.
- Keep graph algorithms generic over `TVertex`; the campus service maps location IDs to names.

## DSA-to-module matrix

| Module | Main DSA | Supporting |
|---|---|---|
| Student & Faculty | linked list, hash table | BST, search, sort |
| Departments | linked list / BST | recursion for hierarchy |
| Reservations | queue | linked list, hash table, stack, sort |
| Complaints | max heap | linked list, hash table, stack, sort |
| Events | queue | linked list, hash table, heap, sort |
| Campus Navigation | graph | DFS, Dijkstra, Prim, min heap, recursion |
| Undo/Redo | stack | action/command model |
| Reports | sorting, searching | BST traversal, linked-list traversal |
| DSA Lab | all | all |

## DSA Lab rules

- The lab runs on **sample or copied** data, never the live repositories.
- Show structure state and operation results in a readable way (grid, list, tree levels, route path).
- Show comparisons/operations performed for sorts and searches where practical.
- Every required topic must be demonstrable: linked list, stack, queue, BST, heap, hash table, graph, recursion, searching, sorting.
- Keep it simple. The lab exists to demonstrate implementations, not to become a second product.

## Viva checklist

Be ready to explain for each structure:

- What it stores and why that structure was chosen.
- The exact operations implemented and their best/average/worst complexity.
- Where it is used in CampusConnect and what breaks without it.
- Edge cases: empty, full, duplicate, missing, disconnected, invalid input.
- The one non-obvious implementation detail (e.g., tail pointer, rehash, sift-down, in-order successor, tie-break).
