# Architecture

CampusConnect uses a **layered architecture**. Each layer has one job. Forms do not contain algorithms or file parsing; services do not know about controls; data structures do not know about CampusConnect's business models.

## Layers and responsibilities

```text
┌─────────────────────────────────────────────────────────────┐
│  Forms (UI)                                                 │
│  Read input, call services, render results and messages     │
└───────────────────────────┬─────────────────────────────────┘
                            │ service calls
┌───────────────────────────▼─────────────────────────────────┐
│  Services (application rules)                               │
│  Validation, permissions, workflows, indexes, transactions  │
└───────────────┬──────────────────────────────┬──────────────┘
                │                              │
┌───────────────▼──────────────┐  ┌────────────▼──────────────┐
│  DataStructures / Algorithms │  │  DataAccess (repositories)│
│  Generic, reusable, no UI    │  │  CSV read/write, files    │
└──────────────────────────────┘  └────────────┬──────────────┘
                                               │
                                  ┌────────────▼──────────────┐
                                  │  Models (entities/enums)  │
                                  └───────────────────────────┘
```

| Layer | Responsibility | Must not do |
|---|---|---|
| `Forms` | Read input, call services, display data/validation, navigation | Implement DSA, parse CSV, duplicate business rules |
| `Models` | Represent users, students, facilities, complaints, etc. | Reference controls, services or forms |
| `DataStructures` | Generic custom structures (list, stack, queue, BST, heap, hash table, graph) | Reference WinForms or business types |
| `Algorithms` | Searching, sorting, DFS, Dijkstra, Prim | Reference WinForms or specific forms |
| `Services` | Coordinate workflows, validate, authorize, maintain indexes | Show `MessageBox`, manipulate controls |
| `DataAccess` | Load/save records, safe CSV escaping, atomic writes | Contain business rules or UI logic |
| `Utilities` | Validation, ID generation, password hashing, date/csv helpers | Hold module state |

## Dependency rules

Allowed references point **downward only**:

```text
Forms ──► Services ──► DataStructures / Algorithms
                 ├──► DataAccess ──► Models
                 └──► Utilities
Models ──► (nothing project-specific)
DataStructures ──► (nothing project-specific)
```

- A project reference from `DataStructures` to `Services` is a bug.
- A `using System.Windows.Forms` inside `Services` is a bug.
- Models may use `System` types only.

## Folder / namespace map

Root namespace: `CampusConnect`.

| Folder | Namespace | Example |
|---|---|---|
| `Forms/` | `CampusConnect.Forms` | `LoginForm`, `MainDashboard` |
| `Models/` | `CampusConnect.Models` | `Student`, `Complaint`, `Priority` |
| `DataStructures/` | `CampusConnect.DataStructures` | `CustomLinkedList<T>`, `CustomMaxHeap<T>` |
| `Algorithms/` | `CampusConnect.Algorithms` | `SortAlgorithms`, `Dijkstra` |
| `Services/` | `CampusConnect.Services` | `StudentService`, `ReservationService` |
| `DataAccess/` | `CampusConnect.DataAccess` | `CsvFileManager`, `StudentRepository` |
| `Utilities/` | `CampusConnect.Utilities` | `ValidationHelper`, `PasswordHasher` |
| `CampusConnect.Tests/` | `CampusConnect.Tests` | `CustomBSTTests`, `ReservationServiceTests` |

One authoritative model definition per entity, owned by the team (see [docs/TEAM.md](docs/TEAM.md)). Nobody creates a private duplicate `Student` or `Reservation`.

## Data flow

### Startup

```text
Program.Main
  └─► FileManager.EnsureDataFiles()        create missing folders/files
      └─► Repositories.LoadAll()           parse CSV into Model objects
          └─► Services.Initialize()        build primary lists + indexes
              └─► LoginForm                authenticate
                  └─► MainDashboard        role-aware shell
```

Index rebuild rules:

- **Linked list** = authoritative in-memory collection for each entity.
- **Hash table** = ID → record reference (or ID → index) for O(1) average lookup.
- **BST** = ordered index keyed by the field used for sorted views (name, date, score).
- **Heaps/queues** = derived views rebuilt from records with eligible status.

If a CSV file is missing, start with an empty collection and log a warning — do not crash. If a row is malformed, skip it, count it and surface the count in the UI/log.

### Request flow (example: create reservation)

```text
ReservationForm
  └─► ReservationService.Create(request)
        1. authorize current session (role, ownership)
        2. validate fields and references (user, facility, time range)
        3. check overlap with confirmed reservations
        4. if available  → append record, save, update indexes
           if conflicting → enqueue waiting request
        5. record activity
        6. return Result (success / conflict / validation error)
  └─► Form displays returned result
```

The service never calls `MessageBox`. It returns a result object or throws a typed exception, and the form decides how to present it.

## In-memory index synchronization

**Rule:** one authoritative record collection per entity; all other structures hold IDs or references.

Mutation sequence for add / update / delete:

1. Validate the operation and check uniqueness/conflicts.
2. Snapshot the affected record (for rollback and undo).
3. Mutate the authoritative list.
4. Update every index: hash table, BST, heap/queue views.
5. Persist to CSV.
6. If persistence fails, roll back both the list and indexes, then report the error.
7. On success, push an undo action (only for explicitly reversible operations).

Never leave a half-updated index. Services must expose a single method per mutation that owns the whole sequence.

## Persistence

- One CSV file per entity under `Data/`, UTF-8, header row required.
- RFC 4180-style escaping: wrap fields containing comma, quote, CR or LF in double quotes and double embedded quotes.
- Dates/times in ISO 8601 (`yyyy-MM-ddTHH:mm:ss`); enums by name; booleans as `true`/`false`.
- Write atomically: write `<file>.tmp`, flush, then replace the original. Never truncate the only good file before the new content is complete.
- Keep a `.bak` of the previous file when practical.
- Full schema in [DATA_MODEL.md](DATA_MODEL.md).

Phase 4 implementation (2026-12-18):

| Class | File | Responsibility |
|---|---|---|
| `FileManager` | `DataAccess/FileManager.cs` | missing-folder/file creation, safe read, atomic write + `.bak` |
| `CsvText` | `Utilities/CsvText.cs` | RFC 4180 escape, format and character-by-character parse |
| `CsvTable`, `CsvFile`, `CsvRow` | `DataAccess/` | table object, file read/write, invariant field conversions |
| 12 `*Repository` classes | `DataAccess/` | one CSV file per entity, skip-and-count malformed rows |
| `CampusDataStore` | `DataAccess/CampusDataStore.cs` | authoritative lists, hash/BST indexes, `Load`, `Reload`, `SaveAll`, `RebuildIndexes` |
| `StorageException` | `Utilities/StorageException.cs` | readable read/write failure shown by the UI |

At startup `Program` calls `CampusDataStore.Load(AppContext.BaseDirectory/Data)`. A missing file is created with its header row. A broken file is reported in `Warnings`; the remaining files still load. Services will own mutation transactions and rollback in later phases.

## Security

- Passwords hashed with PBKDF2 (`Rfc2898DeriveBytes`, SHA-256, per-user salt, ≥ 100,000 iterations); format `iterations.salt.hash` in Base64.
- Authorization is enforced **in services**, not only by hiding buttons or menu items.
- Sessions carry `UserId` and `Role`; services check them on every mutating call.
- Never log passwords or full credential records.

## UI shell

- One `MainDashboard` per login. Child modules load into a content panel as forms or user controls; do not open duplicate dashboards.
- Navigation visibility follows the role, but service-level checks remain the real authority.
- Long operations (loading files, rebuilding indexes) happen at startup, not on the UI thread per keystroke.
- DataGridView is display-only; bind to safe view models or copies, never to internal node objects.

## Error handling

| Exception | Meaning | UI response |
|---|---|---|
| `ValidationException` | Missing/invalid field | Inline message near the field |
| `DuplicateException` | ID or unique key exists | Inline message / dialog |
| `ConflictException` | Booking overlap, capacity full | Explain conflict and offer waitlist |
| `NotFoundException` | Referenced record gone | Refresh view, explain |
| `AuthorizationException` | Role/ownership denied | Access denied message |
| `StorageException` | Read/write failure | Clear error; do not silently lose data |

All custom exceptions live in `Utilities/` or `Services/` (choose one location and keep it consistent).

## Out of scope

- Multi-user concurrent editing and network deployment.
- A database server.
- Real-time map data; sample campus coordinates are used.
- Mobile or web clients.
- Advanced features not required by the blueprint.
