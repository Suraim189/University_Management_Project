# Architecture Decision Records

Short, dated records of decisions that affect the whole project. Add a new record instead of silently changing an old one. When a decision is replaced, mark it **Superseded** and link the replacement.

Status values: `Proposed` · `Accepted` · `Superseded` · `Rejected`.

## Template

```md
## ADR-XXX — Title

- **Date:** YYYY-MM-DD
- **Status:** Proposed | Accepted | Superseded | Rejected
- **Deciders:** names
- **Supersedes:** ADR-YYY (if any)

### Context
What problem or choice prompted this?

### Decision
What was chosen?

### Consequences
Positive and negative effects, follow-up work.

### Alternatives considered
What else was evaluated and why it was not chosen.
```

---

## ADR-001 — C# Windows Forms over C++ Qt

- **Date:** 2026-12-11
- **Status:** Accepted
- **Deciders:** M. Umair, Suraim, Zain Ali
- **Supersedes:** the C++/Qt statement in `CampusConnect_DSA_Project_Proposal.docx`

### Context
The original proposal named C++ with Qt Widgets. The implementation blueprint specifies C# with Windows Forms, a layered architecture and a 16-phase plan.

### Decision
Build CampusConnect in **C# with Windows Forms (.NET)**. The blueprint is authoritative; the proposal is historical context.

### Consequences
- All code, prompts and docs target C#/.NET.
- Development and demos require Windows.
- The Qt/C++ parts of the proposal are not implemented and must not be mixed in.

### Alternatives considered
- C++/Qt as originally proposed — rejected because the blueprint, phase plan and team agreement target C# WinForms.

---

## ADR-002 — Text files (.txt) instead of a database

- **Date:** 2026-12-11
- **Status:** Accepted
- **Deciders:** Team

### Context
The project must persist records but does not require a database server.

### Decision
Use one `.txt` text data file per entity under `Data/`, storing UTF-8 comma-separated rows with RFC 4180-style quoting/escaping and atomic writes. No database, no ORM. The parser helpers keep their `Csv*` class names because they implement this comma-separated format.

### Consequences
- Simple to inspect, diff and demo.
- We must implement safe parsing/writing and index rebuilding ourselves.
- No concurrent multi-user editing; the app is single-user/desktop.
- Large datasets are not a goal.

### Alternatives considered
- SQLite/MySQL — unnecessary complexity and outside the agreed scope.
- Binary serialization — opaque and harder to debug.

---

## ADR-003 — Layered single application project

- **Date:** 2026-12-11
- **Status:** Accepted
- **Deciders:** Team

### Context
The blueprint defines `Forms`, `Models`, `DataStructures`, `Algorithms`, `Services`, `DataAccess`, `Utilities`, and `Tests`.

### Decision
Create one WinForms application project `CampusConnect` with folder-based layers, plus a separate test project. Revisit a `CampusConnect.Core` class library only if test tooling cannot reference the WinForms project cleanly.

### Consequences
- Matches the blueprint and keeps setup simple.
- Layer discipline is enforced by review, not by the compiler.
- Extracting `Core` later is possible without changing namespaces much.

### Alternatives considered
- Multiple projects per layer — cleaner enforcement but more setup overhead for a semester project.
- One unstructured project — rejected; would blur layers and hurt the viva.

---

## ADR-004 — Hand-written DSA only

- **Date:** 2026-12-11
- **Status:** Accepted
- **Deciders:** Team

### Context
The course requires demonstrating custom implementations.

### Decision
Implement linked list, stack, queue, BST, heap, hash table and graph ourselves. Prohibit `List<T>`, `LinkedList<T>`, `Stack<T>`, `Queue<T>`, `Dictionary<,>`, `SortedDictionary<,>`, `PriorityQueue<T>`, `HashSet<T>`, `SortedSet<T>`, LINQ `OrderBy`, `Sort()`, `Array.Sort()` and `Array.BinarySearch` for required DSA.

### Consequences
- Every required topic is demonstrable.
- More code and more tests; bugs are ours to fix.
- Code reviews must actively check for prohibited usage.
- Built-in collections may still be used for non-DSA plumbing only with team approval, documented here.

### Alternatives considered
- Built-ins for convenience — rejected; fails the assignment requirement.

---

## ADR-005 — PBKDF2 password hashing

- **Date:** 2026-12-11
- **Status:** Accepted
- **Deciders:** Team

### Context
Seed accounts need authentication without storing plain-text passwords.

### Decision
Hash passwords with `Rfc2898DeriveBytes` (PBKDF2, SHA-256, per-user random salt, ≥ 100,000 iterations). Store as `iterations.salt.hash` (Base64) in `users.txt`.

### Consequences
- No plain-text passwords on disk.
- Seed hashes must be generated with identical parameters on every machine.
- Password reset means regenerating the hash; there is no recovery flow in scope.

### Alternatives considered
- Plain text — rejected.
- Fast SHA-256 — rejected; not suitable for passwords.
- External identity provider — out of scope.

---

## ADR-006 — One authoritative collection per entity

- **Date:** 2026-12-11
- **Status:** Accepted
- **Deciders:** Team

### Context
Multiple structures (linked list, hash table, BST, heap, queue) need the same records.

### Decision
Each entity has one authoritative in-memory collection (a custom linked list). Other structures store IDs or references as indexes/views. Every mutation updates all affected indexes or rolls back.

### Consequences
- No conflicting copies or divergent data.
- Services own the mutation sequence; forms never mutate collections directly.
- Index synchronization is a primary review and test concern.

### Alternatives considered
- Independent copies per structure — rejected; causes stale/duplicate data.

---

## ADR-007 — Atomic text-file writes with backup

- **Date:** 2026-12-11
- **Status:** Accepted
- **Deciders:** Team

### Context
A crash or failed write must not destroy the last good data file.

### Decision
Write to `<file>.tmp`, flush/close, then replace the original; keep a `.bak` where practical. Validate before writing and surface failures as `StorageException`.

### Consequences
- More file operations and cleanup of temp files.
- Slightly more complex `FileManager`.
- Data loss risk is substantially reduced.

### Alternatives considered
- Direct overwrite — rejected; truncates the only good copy on failure.

---

## ADR-008 — Target framework

- **Date:** 2026-12-11
- **Status:** Accepted
- **Deciders:** Team (confirmed in Phase 1)

### Context
The blueprint says to select one supported .NET target and use it on all machines.

### Decision
Use **.NET 8 (LTS), `net8.0-windows`**, with nullable reference types enabled, `EnableWindowsTargeting` for cross-platform compile checks, and the latest C# language version supported by the SDK.

### Consequences
- Modern, supported, widely available.
- Requires .NET 8 SDK/desktop runtime on every dev and presentation machine.
- If a machine cannot install it, choose an older supported target together and update this ADR.

### Alternatives considered
- .NET Framework 4.8 — Windows-only but older tooling and language features.
- .NET 9/10 — newer; confirm machine support before adopting.

---

## ADR-009 — Seed demo accounts for three roles

- **Date:** 2026-12-11
- **Status:** Accepted
- **Deciders:** Team

### Context
The demo and tests need predictable accounts.

### Decision
Seed one Admin (`admin`), one Faculty (`faculty1`) and one Student (`student1`) with documented demo passwords stored as PBKDF2 hashes.

### Consequences
- Easy demo and testing.
- Credentials are public in the repo; acceptable for a course project, must be changed for any real use.

### Alternatives considered
- First-run registration — unnecessary scope.

---

## ADR-010 — Test framework and project placement

- **Date:** 2026-12-11
- **Status:** Accepted
- **Deciders:** Team (confirmed in Phase 2)

### Context
DSA and services need automated tests.

### Decision
Use **xUnit** in `CampusConnect.Tests` targeting `net8.0-windows`, referencing the application project; Phase 2 added the first model/validation tests. If referencing WinForms causes issues, extract non-UI code to `CampusConnect.Core` (superseding ADR-003) rather than abandoning tests.

### Consequences
- Automated regression safety.
- Possible extra project split.
- CI (if added) must run on Windows.

### Alternatives considered
- NUnit/MSTest — also fine; pick one and stay consistent.
- Manual testing only — rejected; too risky for the DSA surface area.

---

## ADR-011 — ID format

- **Date:** 2026-12-11
- **Status:** Accepted
- **Deciders:** Team

### Context
Stable, readable IDs are needed for data files, lookups and cross-references.

### Decision
Use a three-letter prefix plus a zero-padded sequence: `STU-0001`, `FAC-0001`, `DEP-0001`, `FCL-0001`, `RSV-0001`, `CMP-0001`, `EVT-0001`, `REG-0001`, `ACT-0001`, `LOC-0001`, `USR-0001`. IDs are never reused.

### Consequences
- Human-readable files and demos.
- `IdGenerator` must track the highest sequence per entity on load.

### Alternatives considered
- GUIDs — safe but unreadable in reports and demos.

---

## ADR-012 — Waiting lists are strictly FCFS

- **Date:** 2026-12-11
- **Status:** Accepted
- **Deciders:** Team

### Context
Reservations and events need a fair, explainable promotion rule.

### Decision
Waiting requests are ordered by creation timestamp, then ID. Promotions take the earliest eligible request and re-validate capacity/conflict before confirming.

### Consequences
- Simple to explain and test.
- No priority/override except an explicitly logged admin action.
- Timestamp ties are resolved deterministically by ID.

### Alternatives considered
- Priority-based waitlists — more complex and outside scope.

---

## ADR-013 — DSA implementation conventions

- **Date:** 2026-12-11
- **Status:** Accepted
- **Deciders:** Team

### Context
Phase 3 implements the custom structures and algorithms. Several behaviours are not fixed by the blueprint but must be consistent across services and tests.

### Decision
- Duplicate BST keys are **rejected** (`Insert` returns `false`); services translate this into a user-facing duplicate error.
- Hash-table duplicate keys throw `ArgumentException`; missing `Update` keys throw `KeyNotFoundException`.
- Graph edges must have **positive, finite** weights; self-loops are rejected. Undirected edges are stored in both adjacency lists but counted once in `EdgeCount`.
- Re-adding an existing graph edge **overwrites** its weight instead of creating a parallel edge.
- `Dijkstra` returns `DijkstraResult.Unreachable` (`Found = false`, infinite distance, empty path) rather than throwing for disconnected pairs.
- `Prim` returns the MST of the reached component and sets `IsConnected = false` when vertices remain unvisited.
- All traversal/query methods return **new arrays**; internal nodes are never exposed.
- No built-in collection or library sort/search is used in `DataStructures/` or `Algorithms/`; only arrays, `IComparer<T>`/`IEqualityComparer<T>` and comparer interfaces.

### Consequences
- Predictable behaviour for services and tests.
- Callers must check `bool` results and `Found`/`IsConnected` flags instead of catching exceptions.
- Graph updates touching an existing edge do not change `EdgeCount`.

### Alternatives considered
- Allowing duplicate keys with counts — more complex and unnecessary for unique campus IDs.
- Allowing zero/negative weights — breaks Dijkstra and has no campus meaning.

---

## ADR-014 — Username normalization, sessions and service-side authorization

- **Date:** 2026-12-18
- **Status:** Accepted
- **Deciders:** Team

### Context
Phase 5 had to settle the username case policy left open by `MODULES.md` and provide session objects that every later service can use for role enforcement.

### Decision
- Usernames are trimmed and compared case-insensitively using `ToLowerInvariant`; the stored spelling is preserved for display.
- `AuthenticationService` owns the in-memory `LoginSession` (`UserId`, `Username`, `Role`, `DisplayName`, `SignedInAt`); logout clears it. The session never contains password data.
- Every restricted service calls `AuthorizationService.RequireAuthenticated`, `RequireRole` or `RequireAnyRole`; failures throw `AuthorizationException`.
- Unknown, inactive and wrong-password logins return the same generic failure message. A successful login appends and saves a `Login` activity, rolling back the in-memory activity if the save fails.

### Consequences
- Users can type `ADMIN` or `admin`; duplicates differing only by case are treated as duplicates in `UsersByUsername`.
- Forms may hide buttons for convenience, but security checks live in services and are unit-testable.
- `SessionForm` was a temporary Phase 5 placeholder; Phase 6 replaced it with `MainDashboard` without changing the service/session contracts (ADR-015).

### Alternatives considered
- Case-sensitive usernames — rejected; confusing during login and demo.
- Checking roles only in forms — rejected by the architecture rules and not testable in services.

---

## ADR-015 — Custom GDI+ presentation design system and role-aware dashboard shell

- **Date:** 2026-12-20
- **Status:** Accepted
- **Deciders:** Team

### Context
Phase 6 needed a professional, consistent look across the sign-in screen and dashboard shell without adding third-party UI packages, icon fonts or image assets, while keeping Forms strictly presentation-only. It also had to replace the temporary Phase 5 `SessionForm` with one role-aware shell.

### Decision
- Add a presentation-only design system under `Forms/UI/` (`namespace CampusConnect.Forms.UI`): `Theme` for colours/fonts/spacing, `Icons` with `IconKind` for GDI+ vector icons, and custom-painted controls (`RoundedButton`, `IconButton`, `RoundedTextBox`, `CardPanel`, `GradientPanel`, `NavButton`, `StatCard`, `PillLabel`, `AvatarBadge`, `ToggleSwitch`, `MessageBanner`).
- Redesign `LoginForm` as a borderless split-screen window (brand panel + form panel) with custom window controls, password reveal, show-password toggle, inline error banner, demo-account fill buttons and **Sign in / Exit**; it opens `MainDashboard` and returns to itself on logout.
- Replace `SessionForm` with `MainDashboard`: navy sidebar with role-filtered navigation, white header with module title/date/Refresh, content host for child views, footer with text/session status, and a user card with logout.
- Read dashboard data through `DashboardService` (`GetSummary`, `GetRecentActivity` using `SortAlgorithms.MergeSort`); require an authenticated session through `AuthorizationService`. Forms never read data files or run algorithms.
- Show `ModulePlaceholderView` pages for modules scheduled for Phases 7–13, naming the phase and planned capabilities.
- Role visibility: all roles see Dashboard, Reservations, Complaints, Events, Campus Navigation and DSA Lab; Admin/Faculty also see Students, Faculty, Departments and Reports; Admin also sees Facilities. Services remain the real authorization guard.

### Consequences
- The whole UI shares one visual language and has no external image/icon/font dependency; GDI+ painting code must be maintained with the controls.
- `RoundedButton` explicitly clears its own background before drawing because `ButtonBase` marks the control opaque and the shared double buffer can keep stale pixels at rounded corners.
- All later modules load as child views into the existing `MainDashboard` content host, so no second dashboard architecture or duplicate window is added.
- Navigation visibility is convenience only; every service still checks the session and role.
- WinForms UI behaviour is verified visually under Wine and manually on Windows; service logic stays covered by xUnit tests.

### Alternatives considered
- Default WinForms controls and theme colours — rejected as visually dated and inconsistent.
- Third-party UI control libraries — rejected to keep the project self-contained and explainable in the viva.
- MDI child windows — rejected; a single content host avoids duplicate dashboards and focus confusion.
- Bitmap icon assets or icon fonts — rejected; GDI+ vector icons scale cleanly and need no extra runtime files.

---

## ADR-016 — People and department management rules (Phase 7)

- **Date:** 2026-12-23
- **Status:** Accepted
- **Deciders:** Team

### Context
Phase 7 adds student, faculty and department CRUD modules. The team needed consistent rules for authorization, uniqueness, safe deletion, department membership and persistence rollback across services and forms.

### Decision
- Services own all business rules: `StudentService` and `FacultyService` allow Admin create/update/activate/deactivate/delete, Admin+Faculty directory search/sort, and own-role profile reads; `DepartmentService` allows Admin CRUD and Admin+Faculty lists/membership.
- Usernames remain unique case-insensitively across all users; emails are unique across both students and faculty; registration numbers and faculty IDs are unique through their hash tables; department names are unique case-insensitively through a new `DepartmentsByName` index and `DepartmentNames` BST.
- Deactivation is the preferred way to retire a person and blocks future logins; hard delete is allowed only when no reservation, complaint or event registration references the account. Department deletion is blocked while any student or faculty member references it. Blocked operations throw `ConflictException` with counts/reasons.
- Add typed `DuplicateException` (with `FieldName`), `ConflictException` and `NotFoundException` utilities so forms can show specific messages and focus fields without parsing text.
- Persist people mutations to `users.txt` plus `students.txt`/`faculty.txt`, departments to `departments.txt`, and append/save audit rows through `ActivityLogger`. Remove the appended activity row if saving fails; services restore in-memory records/indexes/files on `StorageException`.
- `CampusDataStore` maintains `UsersById`, `StudentsByUserId`, `FacultyByUserId`, `DepartmentsById`, `DepartmentsByName` and `DepartmentNames`, rebuilt on every `RebuildIndexes()` call.
- Department membership views return separate student/faculty arrays sorted by full name then member ID using `SortAlgorithms.MergeSort`.
- `StudentForm`, `FacultyForm` and `DepartmentForm` render inside the existing `MainDashboard` content host; Faculty see read-only controls, but services remain the security boundary.

### Consequences
- All people/department changes stay consistent across primary lists, indexes, text data files and activity history, including rollback on write failure.
- Student/faculty active status lives in `users.txt`; profile files store role fields only, so status changes always persist both files.
- Students/Faculty own-profile reads exist in services for later profile screens without adding a new screen in Phase 7.
- Forms remain presentation-only, and every rule is unit-testable through services.

### Alternatives considered
- Allowing hard delete of people with history — rejected because reservations, complaints and registrations reference them and audit history should remain intact.
- Case-sensitive department names — rejected as confusing for search and membership assignment.
- Checking duplicates or roles only in forms — rejected by the layered architecture and service-level authorization rule.

---

## ADR-017 — Facility and reservation booking rules (Phase 8)

- **Date:** 2026-12-23
- **Status:** Accepted
- **Deciders:** Team

### Context
Phase 8 adds facility management and conflict-free reservations with a first-come, first-served waiting list, safe undo and service-level authorization. The team needed explicit rules for duplicate facilities, overlap boundaries, promotion eligibility, Admin overrides, undo safety and persistence rollback across two linked reservation records.

### Decision
- `FacilityService` lets Admin create/update/activate/deactivate/delete facilities and read campus locations; every signed-in role may list/search/sort/find facilities. Facility names are unique case-insensitively through `FacilitiesByName`; location must exist; capacity must be positive; explicit Facility IDs are accepted on create when unique, otherwise `FCL-####` IDs are generated. Deletion is blocked with `ConflictException` while any reservation (any status) references the facility, so deactivation is the safe retirement path.
- `ReservationService` allows any signed-in role to request future reservations and every role to view the FCFS waiting list for a selected facility. Admin sees/cancels all reservations; Faculty and Student see/cancel/delete/undo only their own. Time ranges require future start and `StartTime < EndTime`.
- Overlap is tested against `Confirmed` reservations for the same facility using half-open intervals (`newStart < existingEnd && newEnd > existingStart`), so exact/partial overlaps are rejected and back-to-back bookings (`end == start`) are allowed.
- A conflicting request becomes `Waitlisted` when `JoinWaitlist` is true. Waitlists are derived on demand from authoritative reservations: `ReservationService` collects `Waitlisted` rows for one facility, sorts by `(CreatedAt, ReservationId)` using `SortAlgorithms.MergeSort`, and loads a `CustomQueue<Reservation>` for display and promotion.
- Cancelling a `Confirmed` booking promotes the earliest eligible `Waitlisted` request after revalidation (future valid slot, active existing facility, no conflict with other confirmed reservations), skipping ineligible rows. Cancellation + promotion save/rollback both records and log both activities together via `ActivityLogger.AppendBatch`.
- Admin override requires the Admin role, `AllowAdminOverride` and a non-blank reason, logs `ReservationOverride`, and only bypasses a confirmed-booking conflict — not missing/inactive facility or invalid/past time validation.
- Undo uses a per-service `CustomStack<ReservationUndoAction>` only for safe operations: cancellation with no promotion and deletion of a `Waitlisted` request. Undo revalidates facility active status, future start and conflicts before restoring; Admin may undo any latest entry, other users only their own. Operations that promoted another request are intentionally not undoable.
- `CampusDataStore` maintains `FacilitiesById`, `FacilitiesByName`, `FacilityNames` BST and `ReservationsByStartTime` BST in `RebuildIndexes()`. Every mutation restores records/positions, rebuilds indexes and rewrites the previous .txt file on `StorageException`.

### Consequences
- Overlap and promotion rules are deterministic, explainable and enforced in services regardless of hidden UI controls.
- Facility booking history remains intact; blocked deletes and unsafe undos explain why instead of silently changing records.
- Waitlisted views stay consistent with the authoritative linked list because the queue is rebuilt on demand, at the cost of O(k log k) ordering per request for k waitlisted rows.
- The undo stack is in memory per service instance (LIFO across the session's reservations) and is not restored after restart; undo does not persist a redo stack.
- Changing a slot or facility state after cancellation can make an undo invalid; such undo is rejected with a clear conflict message rather than creating an overlap.

### Alternatives considered
- Treating `end == start` as an overlap — rejected as needlessly blocking consecutive bookings.
- Storing the waiting queue as a separate persisted `.txt` file — rejected because the authoritative reservations list plus status and creation timestamp already determines FCFS order, and a second persisted collection could drift.
- Allowing only Admin to request bookings or see the waiting list — rejected; students/faculty need to book and understand queue position, with services limiting them to their own reservations.
- Making every cancellation undoable, including ones that promoted a request — rejected because demoting a promoted booking would surprise another user and complicate conflict guarantees.
- Allowing Admin override to ignore inactive facilities or past times — rejected; those are validation invariants rather than booking conflicts.

---

## ADR-018 — Semester-sized complaint workflow (Phase 9)

- **Date:** 2026-12-24
- **Status:** Accepted
- **Deciders:** M. Umair (team phase-gate review pending)

### Context
The full blueprint allows separate submitter and Admin screens plus broader maintenance features. CampusConnect is a semester DSA project, so Phase 9 must visibly demonstrate the max heap, hash lookup, linked-list records, role checks and persistence without introducing a maintenance role, comments, attachments, notifications or enterprise workflow.

### Decision
- Use one role-aware `ComplaintForm` rather than separate `ComplaintForm` and `ComplaintAdminForm` classes. `ComplaintService` remains the authorization boundary.
- Students submit category/description and view only their own complaints. New complaints are always `Medium`, `Open`, unassigned and timestamped by the service.
- Faculty view only assigned complaints and may perform `Assigned → InProgress → Resolved`. Admin views all, changes active complaint priority, assigns/reassigns active Faculty, may start/resolve, and closes `Resolved` complaints. There is no maintenance role, unassign, reopen or hard delete.
- Persist `Faculty.UserId` in `AssignedTo`, while accepting legacy `FacultyId` values when reading. Starting/resolving requires a resolvable active Faculty account.
- The triage `CustomMaxHeap<Complaint>` contains only unassigned `Open` complaints. Higher priority wins; ties use earlier `CreatedAt`, then ascending ordinal `ComplaintId`. Rebuild after every priority/status/assignment mutation.
- Keep the existing complaint schema. A required resolution note is persisted in the append-only `ComplaintResolved` activity description. Detailed complaint activity is Admin-only in the shared dashboard feed.
- General undo/redo stays in Phase 12. Phase 9 adds no attachments, notifications, SLA tracking or separate complaint-history entity.

### Consequences
- The module remains small enough to explain in a semester viva while demonstrating the required max heap in a real workflow.
- One form reduces duplicate WinForms layout code; service-level role checks still prevent cross-role access.
- Rebuilding the heap is O(n log n) after a mutation, which is acceptable for the project dataset and avoids stale mutable heap entries.
- Resolution notes are persisted but unstructured; future note-specific reporting would require a schema change or separate history model.
- The scope differs from the blueprint's suggested two-screen inventory, so this ADR records the approved simplification instead of silently omitting it.

### Alternatives considered
- Add a Maintenance role — rejected because the agreed authentication model contains only Admin, Faculty and Student.
- Let submitters choose priority — rejected to prevent every complaint being marked Critical; Admin owns triage.
- Add a resolution-note column/history entity — rejected to avoid a Phase 9 schema migration for a semester-sized workflow.
- Update heap entries in place — rejected because mutable complaint references can leave heap ordering stale; rebuilding is simpler and safer.