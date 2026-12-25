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
│  Generic, reusable, no UI    │  │  .txt read/write, files    │
└──────────────────────────────┘  └────────────┬──────────────┘
                                               │
                                  ┌────────────▼──────────────┐
                                  │  Models (entities/enums)  │
                                  └───────────────────────────┘
```

| Layer | Responsibility | Must not do |
|---|---|---|
| `Forms` | Read input, call services, display data/validation, navigation | Implement DSA, parse data files, duplicate business rules |
| `Models` | Represent users, students, facilities, complaints, etc. | Reference controls, services or forms |
| `DataStructures` | Generic custom structures (list, stack, queue, BST, heap, hash table, graph) | Reference WinForms or business types |
| `Algorithms` | Searching, sorting, DFS, Dijkstra, Prim | Reference WinForms or specific forms |
| `Services` | Coordinate workflows, validate, authorize, maintain indexes | Show `MessageBox`, manipulate controls |
| `DataAccess` | Load/save records, safe escaping, atomic writes | Contain business rules or UI logic |
| `Utilities` | Validation, ID generation, password hashing, date/text helpers | Hold module state |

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
| `Forms/UI/` | `CampusConnect.Forms.UI` | `Theme`, `Icons`, `RoundedButton`, `NavButton` |
| `Forms/Views/` | `CampusConnect.Forms.Views` | `DashboardHomeView`, `ModulePlaceholderView` |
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
  └─► CampusDataStore.Load()               create missing text data files, load lists, rebuild indexes
      └─► AuthenticationService            verifies login against UsersByUsername
          └─► LoginForm                    username/password/role session
              └─► MainDashboard (Phase 6)  role-aware shell; on logout return to LoginForm
```

Index rebuild rules:

- **Linked list** = authoritative in-memory collection for each entity.
- **Hash table** = ID → record reference (or ID → index) for O(1) average lookup.
- **BST** = ordered index keyed by the field used for sorted views (name, date, score).
- **Heaps/queues** = derived views rebuilt from records with eligible status.

If a text data file is missing, start with an empty collection and log a warning — do not crash. If a row is malformed, skip it, count it and surface the count in the UI/log.

### Request flow (example: create reservation)

```text
ReservationForm
  └─► ReservationService.CreateReservation(session, request)
        1. authorize current session (role, ownership)
        2. validate fields and references (facility active, future start/end)
        3. check overlap with Confirmed reservations for that facility
        4. if available  → append Confirmed record, save, rebuild indexes
           if conflicting → Waitlisted record (JoinWaitlist) or Admin override with reason
        5. record activity (single save; cancellation + promotion log a batch)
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
5. Persist to the `.txt` data files.
6. If persistence fails, roll back both the list and indexes, then report the error.
7. On success, push an undo action (only for explicitly reversible operations).

Never leave a half-updated index. Services must expose a single method per mutation that owns the whole sequence.

## Persistence

- One `.txt` text data file per entity under `Data/`, UTF-8, header row required.
- RFC 4180-style escaping: wrap fields containing comma, quote, CR or LF in double quotes and double embedded quotes.
- Dates/times in ISO 8601 (`yyyy-MM-ddTHH:mm:ss`); enums by name; booleans as `true`/`false`.
- Write atomically: write `<file>.tmp`, flush, then replace the original. Never truncate the only good file before the new content is complete.
- Keep a `.bak` of the previous file when practical.
- Each `.txt` file stores comma-separated rows with RFC 4180-style quoting; `CsvText`, `CsvFile`, `CsvTable` and `CsvRow` keep their names because they implement that format.
- Full schema in [DATA_MODEL.md](DATA_MODEL.md).

Phase 4 implementation (2026-12-18):

| Class | File | Responsibility |
|---|---|---|
| `FileManager` | `DataAccess/FileManager.cs` | missing-folder/file creation, safe read, atomic write + `.bak` |
| `CsvText` | `Utilities/CsvText.cs` | RFC 4180 escape, format and character-by-character parse |
| `CsvTable`, `CsvFile`, `CsvRow` | `DataAccess/` | table object, file read/write, invariant field conversions |
| 12 `*Repository` classes | `DataAccess/` | one text data file per entity, skip-and-count malformed rows |
| `CampusDataStore` | `DataAccess/CampusDataStore.cs` | authoritative lists, hash/BST indexes, `Load`, `Reload`, `SaveAll`, `RebuildIndexes` |
| `StorageException` | `Utilities/StorageException.cs` | readable read/write failure shown by the UI |

At startup `Program` calls `CampusDataStore.Load(AppContext.BaseDirectory/Data)`. A missing file is created with its header row. A broken file is reported in `Warnings`; the remaining files still load. Services will own mutation transactions and rollback in later phases.

## Security

- Passwords hashed with PBKDF2 (`Rfc2898DeriveBytes`, SHA-256, per-user salt, ≥ 100,000 iterations); format `iterations.salt.hash` in Base64.
- Authorization is enforced **in services**, not only by hiding buttons or menu items.
- Sessions carry `UserId` and `Role`; services check them on every mutating call.
- Never log passwords or full credential records.

Phase 5 implementation (2026-12-18):

| Class | File | Responsibility |
|---|---|---|
| `PasswordHasher` | `Utilities/PasswordHasher.cs` | PBKDF2-HMAC-SHA256 hash/verify, fixed-time compare |
| `UsernameNormalizer` | `Utilities/UsernameNormalizer.cs` | trim + lowercase lookup key; stored spelling is kept |
| `IdGenerator` | `Utilities/IdGenerator.cs` | next padded ID from existing IDs |
| `LoginSession` | `Services/LoginSession.cs` | immutable `UserId`, `Username`, `Role`, `DisplayName`, `SignedInAt` |
| `LoginResult` | `Services/LoginResult.cs` | success/session or generic failure message |
| `AuthenticationService` | `Services/AuthenticationService.cs` | login, logout, current session, login activity append + save/rollback |
| `AuthorizationService` | `Services/AuthorizationService.cs` | `RequireAuthenticated`, `RequireRole`, `RequireAnyRole` |
| `AuthorizationException` | `Utilities/AuthorizationException.cs` | service-level access denial |
| `LoginForm` | `Forms/LoginForm.cs` | username, masked password, show/hide, Login, Exit, error/status labels |
| `SessionForm` | `Forms/SessionForm.cs` | temporary Phase 5 session summary; removed in Phase 6 |

`AuthenticationService` returns the same `"Invalid username or password."` failure for unknown, inactive and wrong-password accounts. Successful login appends a `Login` activity (never containing the password) and persists `activities.txt`; if the write fails, the in-memory activity is removed. Forms never read data files or verify hashes directly.

Phase 6 implementation (2026-12-20):

| Class | File | Responsibility |
|---|---|---|
| `Theme`, `Icons`, `IconKind` | `Forms/UI/` | colours, fonts, rounded shapes and GDI+ vector icons for the whole UI |
| design-system controls | `Forms/UI/` | `RoundedButton`, `IconButton`, `RoundedTextBox`, `CardPanel`, `GradientPanel`, `NavButton`, `StatCard`, `PillLabel`, `AvatarBadge`, `ToggleSwitch`, `MessageBanner` |
| `DashboardSummary` | `Services/DashboardSummary.cs` | point-in-time dashboard counts |
| `DashboardService` | `Services/DashboardService.cs` | `GetSummary` counts and `GetRecentActivity` sorted with `SortAlgorithms.MergeSort`; requires an authenticated session |
| `MainDashboard` | `Forms/MainDashboard.cs` + `.Designer.cs` | role-aware shell: sidebar, header, footer, user card, logout and content host |
| `DashboardHomeView` | `Forms/Views/DashboardHomeView.cs` | greeting banner, six live statistic cards, recent activity and storage snapshot |
| `ModulePlaceholderView` | `Forms/Views/ModulePlaceholderView.cs` | honest placeholder naming the future phase and planned capabilities of each module |
| `LoginForm` | `Forms/LoginForm.cs` + `.Designer.cs` | redesigned borderless split login screen; opens `MainDashboard` and returns after logout |

`Program` creates `AuthenticationService`, `AuthorizationService` and `DashboardService`, then passes both services to `LoginForm`. Only one `MainDashboard` may be open per login; `LoginForm` hides while the dashboard is shown and either returns after logout or exits when the dashboard is closed with X. Module placeholders never fake unfinished behaviour: each lists its scheduled phase and capabilities until its module phase implements it.

Phase 7 implementation (2026-12-23):

| Class | File | Responsibility |
|---|---|---|
| `StudentService`, `FacultyService` | `Services/` | Admin create/update/activate/deactivate/hard-delete; Admin+Faculty directory search/sort; own-role profile read (`GetOwnProfile`: Student via `StudentService`, Faculty via `FacultyService`); field validation, cross-role email/username uniqueness, index sync, persistence and rollback |
| `DepartmentService` | `Services/DepartmentService.cs` | Admin CRUD; Admin+Faculty list/search/sort and membership view; case-insensitive unique name; delete blocked while members reference it |
| `ActivityLogger` | `Services/ActivityLogger.cs` | append one people/department audit activity (and Phase 8's `AppendBatch` for linked activity rows) and persist `activities.txt`; remove appended rows if saving fails |
| Profiles and DTOs | `Services/StudentProfile.cs`, `FacultyProfile.cs`, `DepartmentProfile.cs`, `DepartmentMember.cs`, `DepartmentMembers.cs`, `PeopleRequests.cs` | safe copies for forms and explicit create/update request objects |
| Exceptions | `Utilities/DuplicateException.cs`, `ConflictException.cs`, `NotFoundException.cs` | typed service errors (`DuplicateException.FieldName` lets forms focus the field) |
| Indexes | `DataAccess/CampusDataStore.cs` | `UsersById`, `StudentsByUserId`, `FacultyByUserId`, `DepartmentsById`, `DepartmentsByName` (case-insensitive) and `DepartmentNames` BST, rebuilt by `RebuildIndexes()` |
| `StudentForm`, `FacultyForm`, `DepartmentForm` | `Forms/` | add/edit/delete/deactivate/search/sort UIs and the department Students/Faculty membership view; Admin sees edit controls, Faculty gets read-only views |
| `ThemedComboBox`, `DataGridStyle` | `Forms/UI/` | themed drop-downs and consistent data-grid painting used by the Phase 7 forms |

Phase 7 mutation transaction: validate and snapshot affected values/positions, mutate the authoritative linked lists, call `RebuildIndexes()`, save the affected text data files (people: `users.txt` + `students.txt` or `faculty.txt`; department: `departments.txt`), then append/save the activity. On `StorageException` the service restores the in-memory records and saved files, rebuilds indexes and rethrows. `MainDashboard` loads `StudentForm`/`FacultyForm`/`DepartmentForm` as visible child controls in the existing content host; `DataChanged` refreshes the dashboard footer.

Phase 8 implementation (2026-12-23):

| Class | File | Responsibility |
|---|---|---|
| `FacilityService` | `Services/FacilityService.cs` | Admin create/update/activate/deactivate/delete and location choices; all signed-in roles list/search/sort/find facilities; unique case-insensitive names, required location, positive capacity; delete blocked by any referencing reservation; index sync, persistence and rollback |
| `ReservationService` | `Services/ReservationService.cs` | authenticated list/search/sort/find/create/cancel/delete-waitlisted/FCFS waiting list/undo; owner-or-Admin visibility and management; future start/end validation; overlap rejection against `Confirmed` bookings; waitlist creation; Admin conflict override with required/logged reason; revalidated earliest-eligible promotion; `CustomStack` undo for safe actions; index sync, persistence and rollback |
| `FacilityProfile`, `FacilityLocationOption`, `FacilityRequests.cs` | `Services/` | safe facility view copies, campus location choices and create/update request DTOs |
| `ReservationProfile`, `ReservationRequests.cs`, `ReservationResults.cs` | `Services/` | safe reservation view copies, create request DTO and cancellation/undo result objects |
| `ActivityLogger.AppendBatch` | `Services/ActivityLogger.cs` | append linked activity rows (e.g., cancellation + promotion) with one `activities.txt` save and rollback on failure |
| Indexes | `DataAccess/CampusDataStore.cs` | `FacilitiesById`, `FacilitiesByName` (case-insensitive), `FacilityNames` BST and `ReservationsByStartTime` BST (`StartTime`, then `ReservationId`), rebuilt by `RebuildIndexes()` |
| `FacilityForm`, `ReservationForm` | `Forms/` | Phase 8 modules with list/search/sort grids, inline validation/result banners, role-aware controls, FCFS waiting-list grid and confirmation dialogs for destructive/cancel actions |
| Wiring | `Program.cs`, `Forms/LoginForm.cs`, `Forms/MainDashboard.cs` | construct and inject `FacilityService`/`ReservationService`; open real forms for Facilities and Reservations and refresh the dashboard footer on `DataChanged` |

Phase 8 mutation transaction: validate and snapshot affected values/statuses/positions, mutate the authoritative linked lists, call `RebuildIndexes()`, save `facilities.txt` or `reservations.txt`, then append/save activity rows. Cancel + promotion changes two records and logs two activity rows through `ActivityLogger.AppendBatch` with one save. On `StorageException` the service restores all changed in-memory records/positions, rebuilds indexes, rewrites the previous .txt file and rethrows. Waitlisted FCFS queues are built on demand in `ReservationService` with `CustomQueue<Reservation>` from `Waitlisted` rows ordered by `(CreatedAt, ReservationId)`; undo actions are held in a per-service `CustomStack<ReservationUndoAction>` (not persisted).

## Phase 9 complaint slice

| Component | Location | Responsibility |
|---|---|---|
| `ComplaintService` and DTOs | `Services/` | Role-scoped reads; Student submission; Admin priority/active-Faculty assignment; Faculty/Admin progression; deterministic max-heap triage; validation, persistence and rollback |
| `ComplaintForm` | `Forms/ComplaintForm.cs` | One role-aware semester-sized screen for Student tracking/submission, Faculty assigned work and Admin triage/lifecycle controls |
| Existing storage/indexes | `DataAccess/` | Authoritative complaint linked list, `ComplaintsById` custom hash index and `complaints.txt` repository |
| Wiring | `Program.cs`, `Forms/LoginForm.cs`, `Forms/MainDashboard.cs` | Construct one shared service and replace the Complaints placeholder with the real form |

`ComplaintService` rebuilds its derived `CustomMaxHeap<Complaint>` after every complaint mutation. Only unassigned `Open` complaints enter the heap; extraction uses priority descending, creation time ascending and complaint ID ascending. Resolution notes remain outside the entity schema and are persisted in `ComplaintResolved` activity descriptions. Non-Admin dashboard activity filters detailed complaint actions to preserve role-scoped complaint privacy.

## UI shell

- One `MainDashboard` per login. Child modules load into the content panel (`_contentHost`) as visible user controls or forms; Students, Faculty, Departments, Facilities, Reservations and Complaints now load their real Phase 7–9 forms, while later modules load `ModulePlaceholderView`; no duplicate dashboard windows are opened.
- Navigation visibility follows the role, but service-level checks remain the real authority:
  - All roles: Dashboard, Reservations, Complaints, Events, Campus Navigation, DSA Lab.
  - Admin/Faculty: Students, Faculty, Departments, Reports.
  - Admin only: Facilities.
- Dashboard counts come from `DashboardService.GetSummary`; recent activity comes from `DashboardService.GetRecentActivity` (newest first, tie-broken by ActivityId). Refreshing rebuilds the current view from the lists.
- Visual styling is centralised in `Forms/UI/Theme` and custom-painted controls, including GDI+ vector icons in `Icons`. Forms never draw business data directly from files or repositories.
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
