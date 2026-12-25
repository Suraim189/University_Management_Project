# Changelog

All notable changes to CampusConnect are documented here. Format follows [Keep a Changelog](https://keepachangelog.com/en/1.1.0/); versioning follows [Semantic Versioning](https://semver.org/).

## [Unreleased]

### Added
- Phase 9 complaint workflow: `ComplaintService`, display/request/assignee DTOs and one role-aware `ComplaintForm` for Student submission/tracking, Faculty assigned-work processing and Admin triage.
- Deterministic `CustomMaxHeap<Complaint>` triage for unassigned `Open` complaints, ordered by priority descending, creation time ascending and complaint ID ascending.
- Complaint assignment to active Faculty, lifecycle validation (`Open → Assigned → InProgress → Resolved → Closed`), resolution-note activity logging and best-effort storage rollback.

### Changed
- Wired one shared `ComplaintService` through `Program` → `LoginForm` → `MainDashboard`; Complaints now opens the real Phase 9 form instead of a placeholder.
- Non-Admin dashboard feeds hide detailed complaint activities because resolution descriptions can contain private free-form notes.
- Switched all 12 persistent data files under `CampusConnect/Data/` to the `.txt` extension; files still contain UTF-8 comma-separated rows with RFC 4180-style quoting/escaping. Updated all repositories, startup loading, UI status labels, test fixtures, seed data and documentation to use `.txt`.

### Fixed
- Login screen now has keyboard-accessible minimize, maximize/restore and close controls, title-surface double-click maximize/restore, taskbar-safe multi-monitor maximization, DPI-scaled caption icons and a centralized responsive layout that prevents username/password/banner/button overlap. Compact mode hides nonessential brand/demo content and constrains the normal window to the current monitor working area.

### Verification
- `dotnet build CampusConnect.sln` succeeds with 0 warnings and 0 errors.
- Native Windows `dotnet test CampusConnect.sln --no-build` passes all 272 existing tests. Dedicated Phase 9 service tests and manual UI smoke testing remain at the phase gate.

### Planned
- Complete the Phase 9 manual UI/team sign-off gate.
- Phases 10–16: events, navigation, undo/redo, reports/DSA Lab, integration, testing and demo.

## [0.8.0] — 2026-12-23

### Added
- `FacilityService` — Admin facility CRUD, activate/deactivate and safe delete; all signed-in roles can list/search/sort/find facilities; unique case-insensitive names, existing location validation, positive capacity, auto/explicit IDs, activity logging, index sync and storage rollback.
- `ReservationService` — request/cancel reservations, future time validation, overlap rejection against `Confirmed` bookings, waitlist requests, FCFS waiting-list queue and revalidated promotion on cancellation, Admin conflict override with required/logged reason, safe stack-based undo, role/ownership visibility and storage rollback.
- Facility profiles/requests (`FacilityProfile`, `FacilityLocationOption`, `FacilityRequests.cs`) and reservation profiles/requests/results (`ReservationProfile`, `ReservationRequests.cs`, `ReservationResults.cs`).
- `CampusDataStore` indexes `FacilitiesById`, `FacilitiesByName`, `FacilityNames` BST and `ReservationsByStartTime` BST (`StartTime`, then `ReservationId`).
- `ActivityLogger.AppendBatch` to append linked audit rows with one text-file save.
- Real `FacilityForm` and `ReservationForm` modules with role-aware controls, validation/result banners, confirmation dialogs and FCFS waiting-list grid, wired into `MainDashboard`.
- 38 tests: `FacilityServiceTests` (14) and `ReservationServiceTests` (24).
- ADR-017 and Phase 8 screenshots under `docs/screenshots/phase8-*.png`.

### Changed
- `Program.cs`, `LoginForm` and `MainDashboard` construct/inject `FacilityService` and `ReservationService`; Facilities and Reservations navigation opens the Phase 8 forms instead of placeholders and refreshes dashboard footer counts after edits.
- `ActivityLogger` now supports multiple activity rows per save while retaining rollback on storage failure.
- Updated `ROADMAP.md`, `AGENTS.md`, `ARCHITECTURE.md`, `DATA_MODEL.md`, `DSA_GUIDE.md`, `MODULES.md`, `TESTING.md`, `README.md`, `CHANGELOG.md`, `docs/SETUP.md`, `docs/SEED_DATA.md`, `docs/PHASE_LOG.md` and `docs/DECISIONS.md` for Phase 8.

### Fixed
- Compact facility/reservation grids use tighter cell padding and tooltips so every column remains readable without losing full values.

## [0.7.0] — 2026-12-23

### Added
- `StudentService`, `FacultyService` and `DepartmentService` with service-level role authorization, field validation, duplicate checks (`username`, `email`, registration/faculty ID, case-insensitive department name), search/sort and safe delete rules.
- Typed `DuplicateException` (with `FieldName`), `ConflictException` and `NotFoundException` utilities.
- `ActivityLogger` to append and persist people/department activity rows with rollback on storage failure.
- `StudentProfile`, `FacultyProfile`, `DepartmentProfile`, `DepartmentMember`, `DepartmentMembers` and request DTOs (`PeopleRequests.cs`).
- `CampusDataStore` people/department indexes: `UsersById`, `StudentsByUserId`, `FacultyByUserId`, `DepartmentsById`, `DepartmentsByName` and the `DepartmentNames` BST.
- Real `StudentForm`, `FacultyForm` and `DepartmentForm` modules (including the department membership view) wired into `MainDashboard`; People navigation now opens these forms instead of placeholders.
- `ThemedComboBox` and `DataGridStyle` UI helpers.
- 48 tests: `StudentServiceTests` (19), `FacultyServiceTests` (16) and `DepartmentServiceTests` (13).
- ADR-016 and Phase 7 screenshots under `docs/screenshots/phase7-*.png`.

### Changed
- `Program.cs` constructs and injects the three Phase 7 services into `LoginForm` and `MainDashboard`; dashboard footer counts refresh when a module raises `DataChanged`.
- `MainDashboard` shows child forms inside the content host (`Visible = true`) and refreshes the footer/header after edits.
- `ROADMAP.md`, `AGENTS.md`, `ARCHITECTURE.md`, `DATA_MODEL.md`, `DSA_GUIDE.md`, `MODULES.md`, `TESTING.md`, `README.md`, `CHANGELOG.md`, `docs/SETUP.md`, `docs/SEED_DATA.md`, `docs/PHASE_LOG.md` and `docs/DECISIONS.md` updated for Phase 7.

### Fixed
- `StudentForm`, `FacultyForm` and `DepartmentForm` layout guards avoid a null-reference during constructor resize before child controls exist.
- `MainDashboard.ShowModule` explicitly sets the loaded child view visible so host forms appear immediately.

## [0.6.0] — 2026-12-20

### Added
- `Forms/UI/` presentation design system: `Theme`, GDI+ vector `Icons`/`IconKind`, `RoundedButton`, `IconButton`, `RoundedTextBox`, `CardPanel`, `GradientPanel`, `NavButton`, `StatCard`, `PillLabel`, `AvatarBadge`, `ToggleSwitch` and `MessageBanner`.
- `MainDashboard` shell (`Forms/MainDashboard.cs` + `.Designer.cs`) with role-aware sidebar navigation, header, footer, user card, logout, Refresh and a single content host so no duplicate dashboards open.
- `DashboardService` and `DashboardSummary` for authenticated live counts and recent activity ordered with `SortAlgorithms.MergeSort`.
- `DashboardHomeView` (greeting banner, six live statistic cards, recent activity, storage snapshot) and `ModulePlaceholderView` for modules scheduled in Phases 7–13.
- 11 `DashboardServiceTests` covering authorization, counts, eligible states, live list changes, activity ordering/tie-break, limits and empty data.
- ADR-015 and screenshots `docs/screenshots/phase6-login.png`, `phase6-dashboard.png` and `phase6-student-dashboard.png`.

### Changed
- Redesigned `LoginForm` as a borderless split-screen sign-in window with brand panel, custom window controls, password reveal, show-password toggle, inline error banner, demo-account fill buttons and startup data status; successful login opens `MainDashboard` and logout returns to the form.
- `Program.cs` creates `AuthorizationService` and `DashboardService` and passes them to `LoginForm`.
- Removed temporary `SessionForm` (replaced by `MainDashboard`).
- Updated `ROADMAP.md`, `AGENTS.md`, `ARCHITECTURE.md`, `MODULES.md`, `TESTING.md`, `README.md`, `docs/SETUP.md`, `docs/SEED_DATA.md`, `docs/PHASE_LOG.md` and `docs/DECISIONS.md`.

### Fixed
- Custom-painted buttons clear their own background before drawing rounded corners, avoiding stale double-buffer pixels under Wine.
- `CampusDataStoreTests.DuplicateIndexKeys_AreIgnoredAndCounted` no longer depends on hash-table enumeration order; it verifies the stored value with `TryGet`.
- Dashboard home layout adapts to the window height so the default window shows all cards without a scrollbar.

## [0.5.0] — 2026-12-18

### Added
- `PasswordHasher` — PBKDF2-HMAC-SHA256 with random 16-byte salt, 32-byte key, 100,000 iterations and fixed-time verification.
- `AuthenticationService` — case-insensitive user lookup, inactive-account rejection, generic login errors, current session and persisted `Login` activity with rollback on save failure.
- `LoginSession`, `LoginResult`, `AuthorizationService` and `AuthorizationException` for service-level role checks.
- `UsernameNormalizer` and `IdGenerator` utilities.
- `LoginForm` with show/hide password, Login/Exit controls, startup data status and generic error display.
- Temporary `SessionForm` showing display name, role and user ID with Log out until Phase 6.
- 55 new tests covering PBKDF2 hashing, malformed hashes, ID generation, username normalization, role authorization, login/logout, activity persistence/rollback and seeded demo accounts.
- ADR-014 and Phase 5 screenshot in `docs/screenshots/phase5-login.png`.

### Changed
- `Program.cs` launches `LoginForm`; `CampusDataStore` normalizes username index keys for case-insensitive login.
- Updated `ROADMAP.md`, `AGENTS.md`, `ARCHITECTURE.md`, `DATA_MODEL.md`, `MODULES.md`, `TESTING.md`, `README.md`, `docs/SETUP.md`, `docs/SEED_DATA.md`, `docs/PHASE_LOG.md` and `docs/DECISIONS.md`.

## [0.4.0] — 2026-12-18

### Added
- `CsvText` — RFC 4180 escaping and parser supporting quoted commas, quotes and line breaks.
- `FileManager` — atomic text-file writes through `.tmp` and `File.Replace` with `.bak` backup.
- `CsvTable`, `CsvFile`, `CsvRow` — table reading/writing and invariant parsing for ints, doubles, booleans, enums and ISO 8601 dates.
- 12 entity repositories under `CampusConnect/DataAccess/`.
- `CampusDataStore` — authoritative linked lists, hash-table indexes, BST indexes, startup loading, save-all and index rebuild.
- `StorageException` for readable persistence errors.
- Seed `CampusConnect/Data/*.txt` files for all 12 entities with PBKDF2 password hashes.
- 37 tests covering escaping/parsing, atomic writes, `.bak`, missing/malformed/invalid files, duplicate keys and full round-trip persistence.
- Beginner-friendly coding rules for AI assistants in `AGENTS.md` and `docs/AI_WORKFLOW.md`.

### Changed
- `Program.cs` loads text data on startup and `StartupForm` shows a storage summary.
- `ROADMAP.md`, `docs/PHASE_LOG.md`, `DATA_MODEL.md`, `docs/SETUP.md` and `README.md` updated for Phase 4.

## [0.3.0] — 2026-12-11

### Added
- Custom data structures in `CampusConnect/DataStructures/`: `CustomLinkedList<T>`, `CustomStack<T>`, `CustomQueue<T>`, `CustomBST<T>`, `CustomHashTable<TKey,TValue>`, `CustomMinHeap<T>`, `CustomMaxHeap<T>`, `CustomGraph<TVertex>`.
- Algorithms in `CampusConnect/Algorithms/`: linear and binary search; bubble, selection, insertion, merge and quick sort; recursive DFS, Dijkstra and Prim.
- `DijkstraResult<TVertex>`, `PrimResult<TVertex>` and `GraphEdge<TVertex>` result types.
- 51 xUnit tests for structures, algorithms, collisions, resizing, stability, disconnected graphs and invalid input.

### Changed
- `DSA_GUIDE.md` documents the implemented API surface and Phase 3 test status.

## [0.2.0] — 2026-12-11

### Added
- `CampusConnect.sln`, WinForms project targeting `net8.0-windows`, and the layered folder skeleton.
- Phase 1 startup form and application entry point.
- All entity models: `User`, `Student`, `Faculty`, `Department`, `Facility`, `Reservation`, `Complaint`, `Event`, `EventRegistration`, `Activity`, `CampusLocation`, `CampusEdge`.
- Enums: `Role`, `ReservationStatus`, `ComplaintStatus`, `Priority`, `EventStatus`, `RegistrationStatus`.
- `ValidationHelper` and `ValidationException` covering required text, email, phone, capacity, ranges, dates, enums and PBKDF2 hash format.
- `CampusConnect.Tests` with model-construction and validation tests (32 tests).
- `global.json`, `.editorconfig` and `.gitignore` updates.

### Changed
- Roadmap, phase log, setup guide and ADRs updated to reflect Phases 1–2.

## [0.1.0] — 2026-12-11

### Added
- `README.md` — project overview, features, DSA coverage, documentation index.
- `ARCHITECTURE.md` — layers, dependency rules, startup/request flows, index synchronization, persistence and security.
- `DATA_MODEL.md` — entities, enums, relationships, validation, text file schema and sample rows.
- `DSA_GUIDE.md` — class/API contracts, complexities, algorithm rules, edge cases, viva checklist.
- `MODULES.md` — per-module features, workflows, screens and business rules.
- `ROADMAP.md` — 16-phase waterfall plan, gates, 10-week schedule, definition of done.
- `TESTING.md` — test strategy, DSA/module matrices, failure cases, acceptance checklist.
- `CONTRIBUTING.md` — branching, commits, PR checklist, coding standards, data/doc rules.
- `AGENTS.md` — rules and workflow for AI coding assistants.
- `docs/SETUP.md` — prerequisites, build/run, tests, data reset, troubleshooting.
- `docs/AI_WORKFLOW.md` — master, per-class, review and test prompt templates.
- `docs/DECISIONS.md` — ADRs 001–012.
- `docs/TEAM.md` — ownership, roles, viva prep and handover.
- `docs/DEMO_SCRIPT.md` — final demonstration walkthrough and fallback plan.
- `docs/PHASE_LOG.md` — phase log and gate checklist.
- `docs/FAQ.md` — common questions and scope clarifications.
- `docs/GLOSSARY.md` — terminology.
- `.gitignore` — .NET/Visual Studio build and local artifacts.
