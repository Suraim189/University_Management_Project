# Roadmap & Phase Plan

CampusConnect follows a **waterfall** process: sequential phases, each ending in a build, test run, team review and sign-off gate. Do not start a phase until the previous one passes its exit criteria.

Status legend: `⬜` not started · `🟨` in progress · `✅` done · `⛔` blocked

> Update this file at every phase gate and record details in [docs/PHASE_LOG.md](docs/PHASE_LOG.md).

## Progress board

| # | Phase | Status | Owner | Gate |
|---|---|---|---|---|
| 0 | Documentation scaffold | ✅ | Team | Docs reviewed |
| 1 | Requirements, environment & solution setup | ✅ | Team | Blank app builds and launches |
| 2 | Base models & validation | ✅ | M. Umair | Models compile, rules documented |
| 3 | Custom DSA library | ✅ | Team | All structures pass tests |
| 4 | File storage & startup loading | ✅ | Zain Ali | Data survives restart |
| 5 | Login, authentication & roles | ✅ | TBD | All three roles log in |
| 6 | Dashboard & navigation shell | ✅ | Zain Ali | Role-aware shell works |
| 7 | Students, faculty & departments | ✅ | M. Umair | CRUD + indexes synced |
| 8 | Facilities & reservations | ✅ | Suraim | Conflict + queue promotion |
| 9 | Complaints & maintenance | 🟨 | Suraim | Implemented; manual UI/team sign-off pending |
| 10 | Events & registrations | ⬜ | Suraim | Capacity + waitlist |
| 11 | Campus graph & navigation | ⬜ | Zain Ali | Dijkstra/DFS/Prim pass |
| 12 | Undo, redo & activity history | ⬜ | TBD | Reversible ops restored |
| 13 | Reports & DSA Performance Lab | ⬜ | TBD | All DSA demonstrable |
| 14 | Full system integration | ⬜ | Team | End-to-end scenario works |
| 15 | Testing, fixes & acceptance | ⬜ | Team | Acceptance checklist passes |
| 16 | Documentation & demonstration | ⬜ | Team | Demo rehearsed |

---

## Phase details

### Phase 1 — Requirements, environment & solution setup
**Status:** ✅ Complete (2026-12-11) — `net8.0-windows`, solution builds, startup form launches.
**Goal:** a clean, agreed skeleton.

- Confirm .NET target and Visual Studio version; record in [docs/DECISIONS.md](docs/DECISIONS.md).
- Create the WinForms solution `CampusConnect.sln` and the folder/namespace structure in [ARCHITECTURE.md](ARCHITECTURE.md).
- Set naming conventions, nullable policy and error-handling approach.
- Initialize Git, protect `main`, create one working branch per member.
- Write a short mandatory-feature list.

**Deliverable:** skeleton solution, `README` update, first commit.
**Exit:** blank form builds and launches; structure reviewed by all members.

### Phase 2 — Base models & validation
**Status:** ✅ Complete (2026-12-11) — models/enums and `ValidationHelper` implemented with tests.
**Goal:** all entities as plain C# classes.

- Implement all models and enums from [DATA_MODEL.md](DATA_MODEL.md).
- Add constructors/safe initialization and stable IDs.
- Implement `ValidationHelper`: required fields, email, date/time, capacity, ranges.
- Define referential rules for delete/deactivate.
- Create sample objects and verify construction.

**Deliverable:** `Models/`, `Utilities/ValidationHelper`.
**Exit:** models compile; no model references a Form/control; rules documented.

### Phase 3 — Custom DSA library
**Status:** ✅ Complete (2026-12-11) — all structures, algorithms and 51 DSA tests implemented; no prohibited built-ins.
**Goal:** every required structure and algorithm, independently tested.

- `CustomLinkedList<T>`, `CustomStack<T>`, `CustomQueue<T>`.
- `CustomBST<T>` with all traversals and three-case delete.
- `CustomHashTable<TKey,TValue>` with separate chaining and rehash.
- `CustomMinHeap<T>` / `CustomMaxHeap<T>`.
- `CustomGraph<TVertex>` with adjacency list.
- Linear/binary search; bubble, selection, insertion, merge, quick sort.
- Recursive DFS, Dijkstra, Prim (custom heap).
- Tests for empty, single-item, duplicate, collision, boundary and disconnected cases.

**Deliverable:** `DataStructures/`, `Algorithms/`, tests.
**Exit:** all tests pass; no prohibited built-in collection or sort/search is used (code review).

### Phase 4 — File storage & startup loading
**Status:** ✅ Complete (2026-12-18) — repositories, RFC 4180 comma-separated text, atomic writes + `.bak`, startup load, indexes, seed data and 37 tests.
**Goal:** durable `.txt` text-file persistence with safe I/O.

- Repository interfaces/classes and `FileManager`.
- RFC 4180-safe text-file reader/writer; ISO dates; enum/bool handling.
- Read/write all entities in [DATA_MODEL.md](DATA_MODEL.md).
- Seed/demo data; tolerate missing or empty files.
- Rebuild all indexes at startup; atomic writes (`.tmp` → replace) and `.bak`.

**Deliverable:** `DataAccess/`, `Data/*.txt`.
**Exit:** restart preserves data; missing files don't crash; indexes rebuild.

### Phase 5 — Login, authentication & roles
**Status:** ✅ Complete (2026-12-18) — PBKDF2 hashing, `AuthenticationService`, `AuthorizationService`, `LoginForm`, temporary session window, login activity logging and 55 tests.
**Goal:** secure entry and sessions.

- `LoginForm` with username, password, show/hide, login, exit.
- `AuthenticationService` using the user hash table.
- PBKDF2 password hashing (`Rfc2898DeriveBytes`, SHA-256, salt, ≥100k iterations).
- `LoginSession` with user ID and role; service-level authorization.
- Seed Admin/Faculty/Student demo accounts.

**Deliverable:** login form + auth service.
**Exit:** valid logins work; invalid/inactive rejected; role checks enforced.

### Phase 6 — Dashboard & navigation shell
**Status:** ✅ Complete (2026-12-20) — role-aware `MainDashboard` shell, `DashboardService` live counts and recent activity, `DashboardHomeView`, module placeholders, custom UI design system, redesigned `LoginForm`, 11 new tests (186 total).
**Goal:** one role-aware shell.

- Sidebar, header, user display, content panel, logout.
- Navigation entries for every module (see [MODULES.md](MODULES.md)).
- Load child forms/controls without duplicate dashboards.
- `DashboardService` live counts.

**Deliverable:** `MainDashboard`, `DashboardService`, `Forms/UI/` design system and shell navigation. `SessionForm` removed.
**Exit:** login opens the correct role-aware dashboard; navigation and logout work.

### Phase 7 — Students, faculty & departments
**Status:** ✅ Complete (2026-12-23) — `StudentService`, `FacultyService`, `DepartmentService`, synchronized people/department indexes, `StudentForm`, `FacultyForm`, `DepartmentForm` membership view, activity logging, 48 new tests (234 total).
**Goal:** complete people management.

- `StudentForm`, `FacultyForm`, `DepartmentForm` with add/edit/delete/deactivate/search/view/sort.
- Linked list primary, hash table lookup, BST ordered views.
- Duplicate-ID checks and safe deletion rules.
- Synchronize all indexes and persist.

**Deliverable:** people + department modules.
**Exit:** CRUD, search, sort, persistence and index sync verified. ✅

### Phase 8 — Facilities & reservations
**Status:** ✅ Complete (2026-12-23) — `FacilityService`, `ReservationService`, FCFS waiting queue and revalidated promotion, Admin override with logged reason, safe stack-based undo, synchronized facility/reservation indexes, real `FacilityForm`/`ReservationForm` modules and 38 new tests (272 total).
**Goal:** conflict-free booking with a working waitlist.

- `FacilityForm` CRUD, capacity, location, active status.
- `ReservationForm` request/cancel, overlap rejection.
- FCFS waiting queue; promote the next eligible request on cancellation.
- Linked list + hash table + BST/sort + stack undo.

**Deliverable:** facility and reservation modules.
**Exit:** conflicts rejected; queue order correct; promotion works; persists.

### Phase 9 — Complaints & maintenance
**Status:** 🟨 Implemented (2026-12-24) — role-scoped `ComplaintService`, one role-aware `ComplaintForm`, deterministic max-heap triage, active-Faculty assignment, lifecycle/activity persistence and dashboard wiring; clean build and 272/272 existing tests pass. Manual Windows UI smoke test and team sign-off remain.
**Goal:** priority-driven complaint processing.

- `ComplaintForm` role-aware submission, tracking, assignment and lifecycle controls.
- Student submits/tracks own complaints; Faculty processes assigned complaints; Admin triages, assigns active Faculty, reprioritizes and closes.
- Max heap ordered by priority descending, then `CreatedAt` ascending, then `ComplaintId` ascending; rebuild on every relevant mutation.
- Hash lookup, authoritative linked-list records and persisted activity log.

**Deliverable:** complaint modules.
**Exit:** highest-priority eligible complaint is selected; state stays consistent.

### Phase 10 — Events & registrations
**Goal:** capacity-safe registration and rankings.

- `EventForm` CRUD, dates, capacity, status.
- `EventRegistrationForm` register/cancel, participant list.
- Duplicate prevention, capacity enforcement, FCFS waitlist and promotion.
- Heap-based rankings where scores exist; reports.

**Deliverable:** event and registration modules.
**Exit:** capacity, duplicates, waitlist and ranking rules verified.

### Phase 11 — Campus graph & navigation
**Goal:** correct route algorithms over a real campus graph.

- Location/edge management with non-negative weights.
- Custom adjacency-list graph.
- `CampusNavigationForm`: source/destination, path, distance, unreachable message.
- Recursive DFS, Dijkstra (min heap), Prim (MST/forest).
- Optional map drawing from X/Y coordinates.

**Deliverable:** navigation module.
**Exit:** DFS, Dijkstra and Prim pass known test graphs; path and distance correct.

### Phase 12 — Undo, redo & activity history
**Goal:** safe, limited reversibility.

- Action/command model with before/after data.
- Custom undo/redo stacks; new action clears redo.
- Support add/update/delete and safe cancellations first.
- Persist and display activity history with filters.

**Deliverable:** undo/redo + history.
**Exit:** undo/redo restores data and indexes; unsupported actions are clearly excluded.

### Phase 13 — Reports & DSA Performance Lab
**Goal:** reporting plus visible DSA demonstration.

- `ReportsForm` with counts, usage, complaints, event participation.
- Custom sorting/searching for report data.
- `DSAVisualizerForm` tabs for every required structure/algorithm.
- Visualizer uses copied/sample data only.

**Deliverable:** reports + lab.
**Exit:** report values correct; every required DSA is demonstrable.

### Phase 14 — Full system integration
**Goal:** one connected application.

- Wire all forms through services and shared repositories.
- Verify cross-module references and dashboard refresh.
- Verify index rebuild/sync after edits and deletes.
- Verify permissions on every service operation and persistence after restart.

**Deliverable:** integrated application.
**Exit:** full scenario (login → multiple modules → restart) works.

### Phase 15 — Testing, fixes & acceptance
**Goal:** release candidate with no critical defects.

- Run unit tests for all DSA and algorithms.
- Run integration tests: CRUD, conflicts, queue promotion, priorities, capacity.
- Test invalid input, duplicate IDs, missing/empty files, write failures, disconnected graphs.
- Test roles and unauthorized service calls.
- Fix critical defects, regression test, freeze.

**Deliverable:** tested release candidate.
**Exit:** [TESTING.md](TESTING.md) acceptance checklist passes.

### Phase 16 — Documentation & demonstration
**Goal:** submission-ready project.

- SRS, use-case/class diagrams, DSA diagrams, flowcharts.
- Per-structure complexity documentation.
- Test cases/results, user guide, install/run instructions.
- Demo data and rehearsal; every member can explain their work.

**Deliverable:** final submission and presentation.
**Exit:** builds on the presentation machine; demo data ready; all members can explain the DSA.

---

## 10-week schedule

| Week | Phases | Milestone |
|---|---|---|
| 1 | 1–2 | Solution setup, requirements, models |
| 2–3 | 3 | Custom DSA library and tests |
| 4 | 4–5 | Persistence and login |
| 5 | 6–7 | Dashboard and people management |
| 6 | 8 | Facilities and reservations |
| 7 | 9–10 | Complaints and events |
| 8 | 11 | Campus navigation |
| 9 | 12–13 | Undo/redo, reports, DSA Lab |
| 10 | 14–16 | Integration, testing, documentation, demo |

## Definition of done (every phase)

- Builds with zero errors; warnings reviewed.
- Relevant automated tests pass; manual smoke test done.
- No prohibited built-in collection or library sort/search added.
- Indexes and persistence remain consistent.
- Docs updated (`ROADMAP`, phase log, affected `.md`).
- Team review completed; one approver signs off.

## Scope control

If time runs short, complete Phases 1–11 plus the essential parts of 12–16. Keep the DSA Lab simple. Any scope change must be recorded in [docs/DECISIONS.md](docs/DECISIONS.md) and approved by all three members.
