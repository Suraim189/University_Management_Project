# Glossary

| Term | Meaning in this project |
|---|---|
| **ADR** | Architecture Decision Record — a short note capturing a decision, its context and consequences (`docs/DECISIONS.md`). |
| **Adjacency list** | Graph representation where each vertex stores its own list of neighbors/edges. |
| **Atomic write** | Writing to a temporary file and replacing the original only after the full content is written, so a failure cannot destroy the last good file. |
| **Authoritative collection** | The single in-memory collection that owns the records for an entity; all indexes derive from it. |
| **BST** | Binary Search Tree — ordered tree with left < node < right; average O(log n) search. |
| **CRUD** | Create, Read, Update, Delete. |
| **Comma-separated text** | RFC 4180-style rows stored inside `.txt` data files, with quoting/escaping for commas, quotes and line breaks. |
| **DFS** | Depth-First Search — explore as deep as possible before backtracking; O(V+E). |
| **Dijkstra** | Shortest-path algorithm for graphs with non-negative weights; O((V+E) log V) with a binary heap. |
| **DSA** | Data Structures and Algorithms. |
| **FCFS** | First-Come-First-Served; waiting requests are promoted in arrival order. |
| **FIFO / LIFO** | First-In-First-Out (queue) / Last-In-First-Out (stack). |
| **Hash collision** | Two keys mapping to the same bucket. Resolved here by separate chaining. |
| **Hash table** | Key→value structure with average O(1) lookup; separate chaining + resizing here. |
| **Heap** | Complete binary tree stored in an array; min/max element at the root; insert/extract O(log n). |
| **Index** | A secondary structure (hash table, BST, heap, queue) that references records for fast access; never a duplicate source of truth. |
| **Load factor** | `count / bucketCount` in a hash table; triggers rehash above ~0.75. |
| **MST** | Minimum Spanning Tree — subset of edges connecting all vertices with minimum total weight (Prim). |
| **Nullable reference types** | C# compiler feature that warns about possible null references; enabled project-wide. |
| **PBKDF2** | Password-Based Key Derivation Function 2; used with salt + many iterations to hash passwords. |
| **Prim** | MST algorithm that grows a tree from a start vertex using the cheapest crossing edge (min heap). |
| **Queue** | FIFO structure used for reservation/event waiting lists. |
| **Repository** | DataAccess class that loads/saves one entity from/to its `.txt` data file. |
| **RFC 4180** | Common comma-separated text format rules, including quoting fields with commas/quotes/newlines. |
| **Rollback** | Reverting in-memory changes when validation or persistence fails, so state stays consistent. |
| **Seed data** | Committed sample records used for demos and tests. |
| **Separate chaining** | Collision resolution where each bucket holds a linked list of entries. |
| **Service** | Layer that enforces rules, authorization, indexes and workflows; returns results, never shows UI. |
| **Stable sort / tie-break** | Preserving the relative order of equal keys; here complaints use priority, then timestamp, then sequence. |
| **Stack** | LIFO structure used for undo/redo and recent history. |
| **Transaction (in-memory)** | A mutation that updates the authoritative collection and all indexes together or rolls back. |
| **V / E** | Number of vertices / edges in a graph. |
| **View model** | A display-only object copied from records, safe to bind to UI grids. |
| **Waterfall** | Sequential development model with phase gates and sign-off. |
| **WinForms** | Windows Forms — .NET desktop UI framework used for all screens. |
