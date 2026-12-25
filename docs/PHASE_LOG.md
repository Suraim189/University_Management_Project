# Phase Log

Running record of completed phases. Update at every gate: what was done, files added/changed, tests run, known issues, next step. This is your audit trail and handover note.

## Log

| Date | Phase | Status | Summary | Tests | Known issues |
|---|---|---|---|---|---|
| 2026-12-11 | 0 — Documentation scaffold | ✅ | Added README, architecture, data model, DSA guide, modules, roadmap, testing, contributing, AI workflow, ADRs, team, demo, FAQ, glossary | N/A (docs only) | None |
| 2026-12-11 | 1 — Setup | ✅ | Created `CampusConnect.sln`, WinForms project, folder/layer skeleton, `global.json`, `.editorconfig`; startup form launches | `dotnet build` → 0 warnings, 0 errors | None |
| 2026-12-11 | 2 — Models | ✅ | Implemented 12 entities, 6 enums, `ValidationHelper`/`ValidationException`, xUnit test project | `dotnet build` clean; 32/32 tests pass (net8.0 core harness) | Run `dotnet test` on Windows once |
| 2026-12-11 | 3 — DSA library | ✅ | Implemented 8 custom structures, 5 sorts, 2 searches, DFS/Dijkstra/Prim; 51 new xUnit tests | `dotnet build` → 0 warnings, 0 errors; 83/83 tests pass (net8.0 core harness) | Run `dotnet test` on Windows once |
| 2026-12-18 | 4 — File storage & startup loading | ✅ | Implemented 12 text-file repositories, RFC 4180 parser/writer, atomic `.tmp`→replace + `.bak`, `CampusDataStore` with hash/BST indexes, seed text data files, startup loading; 37 new tests | `dotnet build` → 0 warnings, 0 errors; 120/120 tests pass (net8.0 core harness) | Run `dotnet test` on Windows once |
| 2026-12-18 | 5 — Login, authentication & roles | ✅ | Implemented PBKDF2 hashing, user lookup, login/session/authorization services, LoginForm, temporary SessionForm and login activity logging; 55 new tests | `dotnet build` → 0 warnings, 0 errors; 175/175 tests pass (net8.0 core harness) | Run `dotnet test` on Windows once; Phase 6 replaces SessionForm with MainDashboard |
| 2026-12-20 | 6 — Dashboard & navigation shell | ✅ | Implemented custom `Forms/UI/` design system, redesigned `LoginForm`, role-aware `MainDashboard`, `DashboardService`/`DashboardSummary`, `DashboardHomeView`, `ModulePlaceholderView` and 11 tests; removed `SessionForm` | `dotnet build` → 0 warnings, 0 errors; 186/186 tests pass (net8.0 core harness, repeated runs) | Run `dotnet test` on Windows once; modules scheduled for Phases 7–13 show placeholders; interactive mouse/keyboard check under Wine limited |
| 2026-12-23 | 7 — Students, faculty & departments | ✅ | Implemented `StudentService`, `FacultyService`, `DepartmentService`, typed exceptions, `ActivityLogger`, expanded people/department indexes, real `StudentForm`/`FacultyForm`/`DepartmentForm` modules with membership view and 48 tests | `dotnet build` → 0 warnings, 0 errors; 234/234 tests pass (`net8.0` core harness) | Run `dotnet test` on Windows once; WinForms interactive automation under Wine limited; student/faculty status lives in `users.txt` |
| 2026-12-23 | 8 — Facilities & reservations | ✅ | Implemented `FacilityService`, `ReservationService` (FCFS queue, revalidated promotion, Admin override, safe stack undo), facility/reservation indexes, batched `ActivityLogger`, real `FacilityForm`/`ReservationForm` modules and 38 tests | `dotnet build` → 0 warnings, 0 errors; 272/272 tests pass (`net8.0` core harness); Wine UI preview checks passed | Run `dotnet test` on Windows once; interactive keyboard/mouse smoke test still recommended; reservation undo stack is in memory per service instance |
| 2026-12-24 | Storage maintenance — `.txt` data files | ✅ | Switched all 12 data files to `.txt`; updated repositories, UI labels, tests, seed data and docs while keeping RFC 4180-safe comma-separated contents | `dotnet build` → 0 warnings, 0 errors; 272/272 tests pass (`net8.0` core harness) | Run `dotnet test` on Windows once |
| 2026-12-24 | 9 — Complaints | 🟨 | Implemented role-scoped `ComplaintService`, deterministic max-heap triage, active-Faculty assignment/lifecycle rules, one role-aware `ComplaintForm`, activity privacy filter and dashboard wiring | `dotnet build` → 0 warnings, 0 errors; native Windows `dotnet test` → 272/272 existing tests pass | Dedicated Phase 9 service tests and manual Windows UI/team sign-off remain |
| | 10 — Events | ⬜ | | | |
| | 11 — Navigation | ⬜ | | | |
| | 12 — Undo/Activity | ⬜ | | | |
| | 13 — Reports/Lab | ⬜ | | | |
| | 14 — Integration | ⬜ | | | |
| | 15 — Testing | ⬜ | | | |
| | 16 — Docs/Demo | ⬜ | | | |

## Completed phase details

### Phase 1 — Setup
- **Date:** 2026-12-11
- **Status:** ✅ done
- **Added:** `CampusConnect.sln`, `CampusConnect/CampusConnect.csproj`, `Program.cs`, `Forms/StartupForm.*`, folder skeleton (`Models`, `DataStructures`, `Algorithms`, `Services`, `DataAccess`, `Utilities`, `Resources`, `Data`), `CampusConnect.Tests/`, `global.json`, `.editorconfig`.
- **Target:** `net8.0-windows`, nullable enabled, `EnableWindowsTargeting` for compile checks.
- **Verification:** `dotnet build CampusConnect.sln` → 0 warnings, 0 errors.
- **Exit condition:** solution builds; startup form is the launch target.

### Phase 2 — Models & validation
- **Date:** 2026-12-11
- **Status:** ✅ done
- **Added:** `User`, `Student`, `Faculty`, `Department`, `Facility`, `Reservation`, `Complaint`, `Event`, `EventRegistration`, `Activity`, `CampusLocation`, `CampusEdge`; enums `Role`, `ReservationStatus`, `ComplaintStatus`, `Priority`, `EventStatus`, `RegistrationStatus`; `ValidationHelper`, `ValidationException`; model/validation tests.
- **Verification:** `dotnet build` clean; 32 tests passed through a `net8.0` harness that links the models/utilities (the `net8.0-windows` test host cannot run on Linux).
- **Follow-up:** run `dotnet test` on the Windows development machine.
- **Exit condition:** models compile, no Form dependency, validation rules match [DATA_MODEL.md](../DATA_MODEL.md).

### Phase 3 — Custom DSA library
- **Date:** 2026-12-11
- **Status:** ✅ done
- **Added:** `DataStructures/CustomLinkedList.cs`, `CustomStack.cs`, `CustomQueue.cs`, `CustomBST.cs`, `CustomHashTable.cs`, `CustomMinHeap.cs`, `CustomMaxHeap.cs`, `CustomGraph.cs`; `Algorithms/SearchAlgorithms.cs`, `SortAlgorithms.cs`, `GraphAlgorithms.cs`, `GraphResults.cs`.
- **Tests:** `CustomLinkedListTests`, `CustomStackQueueTests`, `CustomBSTTests`, `CustomHashTableTests`, `CustomHeapTests`, `CustomGraphTests`, `SearchSortTests`, `GraphAlgorithmsTests` — 51 test cases covering empty, single-item, duplicate, collision, resize, boundary, invalid-input, stability, disconnected and unreachable cases.
- **Verification:** `dotnet build CampusConnect.sln` → 0 warnings, 0 errors. Full suite → 83 passed, 0 failed (32 Phase 2 + 51 Phase 3) through the `net8.0` harness.
- **Implementation notes:**
  - Hash table uses separate chaining over `CustomLinkedList<Entry>` and rehashes above a 0.75 load factor to the next prime.
  - BST deletes handle leaf, one-child and two-child nodes via the in-order successor; duplicate inserts return `false`.
  - Dijkstra and Prim run on the custom min heap; Dijkstra returns an explicit unreachable result instead of throwing.
  - Graph rejects self-loops and non-positive/non-finite weights; undirected edges are stored in both directions but counted once.
  - Quick sort uses median-of-three and insertion sort for partitions under 16 elements.
  - No `List<T>`, `Dictionary<,>`, `PriorityQueue<T>` or built-in sort/search was used; only arrays, `IComparer<T>` and comparer interfaces.
- **Follow-up:** run `dotnet test` on Windows; Phase 5 must not modify these structures' public contracts without updating this log.
- **Exit condition:** all DSA tests pass; code review confirms no prohibited built-in collection or library sort/search.

### Phase 4 — File storage & startup loading
- **Date:** 2026-12-18
- **Status:** ✅ done
- **Added:**
  - `Utilities/StorageException.cs` — typed read/write failure with human-readable message.
  - `Utilities/CsvText.cs` — hand-written RFC 4180 escaping and a character-by-character parser (quoted commas, doubled quotes, quoted line breaks, BOM, CRLF/LF).
  - `DataAccess/FileManager.cs` — atomic save (`file.tmp` → flush to disk → `File.Replace` with `file.bak`), safe read, missing-file handling, folder creation.
  - `DataAccess/CsvTable.cs`, `CsvFile.cs`, `CsvRow.cs` — table model, header/row read/write, invariant conversions for int/double/bool/DateTime/enum with optional text support.
  - 12 repositories: `UserRepository`, `StudentRepository`, `FacultyRepository`, `DepartmentRepository`, `FacilityRepository`, `ReservationRepository`, `ComplaintRepository`, `EventRepository`, `EventRegistrationRepository`, `ActivityRepository`, `CampusLocationRepository`, `CampusEdgeRepository`.
  - `DataAccess/CampusDataStore.cs` — authoritative `CustomLinkedList<T>` per entity, hash indexes (users by username, students by registration no., faculty by ID, reservations by ID, complaints by ID), BST indexes (student registration numbers, faculty IDs), `Load`, `Reload`, `EnsureDataFiles`, `SaveAll`, `RebuildIndexes`.
  - `CampusConnect/Data/*.txt` — all 12 seed files with real PBKDF2 hashes for the documented demo passwords.
  - `CampusConnect.Tests/CsvTextTests.cs` (15), `FileManagerTests.cs` (8), `CsvRowTests.cs` (7), `CampusDataStoreTests.cs` (7).
- **Changed:** `Program.cs` loads `CampusDataStore` from `AppContext.BaseDirectory/Data` at startup and passes a storage summary to `StartupForm`; `StartupForm` shows record/skip/duplicate counts or the load error.
- **Verification:** `dotnet build CampusConnect.sln` → 0 warnings, 0 errors. Full suite → 120 passed, 0 failed (83 previous + 37 new) through the `net8.0` harness. Visual check: published `win-x64` build launched under Wine; the startup form showed "Loaded 19 records; skipped 0 bad rows; ignored 0 duplicate keys." (see `docs/screenshots/phase4-startup.png`).
- **Implementation notes:**
  - Malformed rows and wrong column counts are skipped and counted; invalid comma-separated text in one file is reported in `Warnings` and the other files still load.
  - Duplicate index keys are ignored and counted rather than crashing startup.
  - Phase 4 indexes are lookup indexes only. Sorted BST views for reservations and the complaint max-heap / waitlist queues are built by their services in Phases 7–10, so they stay in sync with business rules.
  - `Data/` is copied next to the executable by the `.csproj`; reset with `git checkout -- Data/`.
- **Follow-up:** run `dotnet test` on Windows; Phase 5 adds `LoginForm`, `AuthenticationService`, `PasswordHasher` and session roles. Services must own the mutation → index update → atomic save → rollback sequence.
- **Exit condition:** restart preserves data; missing files do not crash; indexes rebuild at startup. ✅

### Phase 5 — Login, authentication & roles
- **Date:** 2026-12-18
- **Status:** ✅ done
- **Added:**
  - `Utilities/PasswordHasher.cs` — PBKDF2-HMAC-SHA256 (`Rfc2898DeriveBytes.Pbkdf2`), random 16-byte salt, 32-byte key, 100,000 iterations, `iterations.salt.hash` Base64 format and fixed-time verification.
  - `Utilities/AuthorizationException.cs` — typed service-level access denial.
  - `Utilities/UsernameNormalizer.cs` — trim + invariant lowercase lookup key; original spelling is kept for display.
  - `Utilities/IdGenerator.cs` — next-zero-padded-ID helper (e.g., `ACT-0002`) used for login activity.
  - `Services/LoginSession.cs` — immutable session with `UserId`, `Username`, `Role`, `DisplayName`, `SignedInAt`; never contains password data.
  - `Services/LoginResult.cs` — success/session or generic failure message result.
  - `Services/AuthenticationService.cs` — user hash-table lookup, active-account check, PBKDF2 verification, generic failure messages, login activity append/save with rollback, current-session storage and logout.
  - `Services/AuthorizationService.cs` — `RequireAuthenticated`, `RequireRole` and `RequireAnyRole` checks for every future service.
  - `Forms/LoginForm.cs` + `.Designer.cs` — username, masked password, show/hide checkbox, Login, Exit, generic error label, startup data status and focus/Enter/Esc behavior.
  - `Forms/SessionForm.cs` + `.Designer.cs` — temporary post-login window showing display name, role and user ID with Log out; Phase 6 replaces it with `MainDashboard`.
  - `CampusConnect.Tests/PasswordHasherTests.cs` (15 cases), `IdGeneratorTests.cs` (6), `UsernameNormalizerTests.cs` (6), `AuthorizationServiceTests.cs` (13), `AuthenticationServiceTests.cs` (15) — 55 new cases.
  - `docs/screenshots/phase5-login.png` — rendered login form.
- **Changed:**
  - `Program.cs` now loads `CampusDataStore`, creates `AuthenticationService` and runs `LoginForm` instead of `StartupForm`; startup load warnings/errors are shown in the form's status area.
  - `DataAccess/CampusDataStore.cs` indexes users by normalized lowercase username (case-insensitive login); the stored username casing is preserved.
  - Docs updated: `ROADMAP.md`, `AGENTS.md`, `ARCHITECTURE.md`, `DATA_MODEL.md`, `MODULES.md`, `TESTING.md`, `README.md`, `CHANGELOG.md`, `docs/SETUP.md`, `docs/SEED_DATA.md`, `docs/DECISIONS.md` (ADR-014).
- **Verification:** `dotnet build CampusConnect.sln` → 0 warnings, 0 errors. Full suite → 175 passed, 0 failed (120 previous + 55 new) through the `net8.0` harness. Seed demo accounts `admin`/`Admin@123`, `faculty1`/`Faculty@123`, `student1`/`Student@123` verified against committed hashes by `SeedData_AllDemoAccounts_CanLogin`. Visual check: published `win-x64` build launched under Wine and displayed the login form with "Data loaded" status (see `docs/screenshots/phase5-login.png`).
- **Implementation notes:**
  - Unknown username, inactive account and wrong password all return the same `"Invalid username or password."` message; blank fields return `"Enter your username and password."`.
  - Admin display name falls back to the stored username; Student/Faculty display names come from their profile `FullName` joined by `UserId` (fallback username).
  - Successful login appends a `Login` activity (no password in description) and saves `activities.txt` atomically; if the save fails the appended activity is removed and login fails with `StorageException`.
  - Authorization checks throw `AuthorizationException` from services; `LoginForm` only hides session navigation for Phase 6 later.
  - `StartupForm` files remain in the repo as historical Phase 1/4 UI but are no longer launched.
  - WinForms keyboard automation under Wine did not target the form reliably on this Linux host; interactive form behavior is covered by service tests, and a manual Windows run is still part of the checklist.
- **Follow-up:** run `dotnet test` on Windows; Phase 6 replaces `SessionForm` with the role-aware `MainDashboard` and adds `DashboardService`.
- **Exit condition:** valid logins work for all three roles; invalid/inactive users are rejected with a generic message; role checks are enforced in services. ✅

### Phase 6 — Dashboard & navigation shell
- **Date:** 2026-12-20
- **Status:** ✅ done
- **Added:**
  - `Forms/UI/Theme.cs`, `Icons.cs` (with `IconKind`) — shared colours, fonts, rounded rectangle helpers, GDI+ vector icons and initials helper.
  - `Forms/UI/` custom-painted controls — `RoundedButton`, `IconButton`, `RoundedTextBox`, `CardPanel`, `GradientPanel`, `NavButton`, `StatCard`, `PillLabel`, `AvatarBadge`, `ToggleSwitch`, `MessageBanner`.
  - `Services/DashboardSummary.cs` — point-in-time counts for the dashboard.
  - `Services/DashboardService.cs` — `GetSummary` (O(n)) and `GetRecentActivity` (newest first via `SortAlgorithms.MergeSort`, ActivityId tie-break); both require an authenticated session through `AuthorizationService`.
  - `Forms/MainDashboard.cs` + `.Designer.cs` — role-aware shell with sidebar, header, footer, user card, logout, Refresh and a single content host.
  - `Forms/Views/DashboardHomeView.cs` — greeting banner, six live statistic cards, recent activity rows and storage snapshot; adapts bottom-card height to the window so the default layout fits without a scrollbar.
  - `Forms/Views/ModulePlaceholderView.cs` — honest placeholder for Phases 7–13 modules listing the scheduled phase and planned capabilities.
  - `CampusConnect.Tests/DashboardServiceTests.cs` — 11 cases covering null guards, session requirement for all roles, empty/live counts, eligible states, list mutation updates, recent activity ordering/ties/limits and empty activity.
  - `docs/screenshots/phase6-login.png`, `phase6-dashboard.png`, `phase6-student-dashboard.png` — visual checks of login, admin shell and student role-filtered navigation.
- **Changed:**
  - `Forms/LoginForm.cs` + `.Designer.cs` — redesigned borderless split-screen login with brand panel, custom close/minimize controls, password reveal, show-password toggle, inline error banner, demo-account fill buttons and startup status; successful login opens `MainDashboard` and logout re-shows the form.
  - `Program.cs` — creates `AuthorizationService` and `DashboardService` and passes both to `LoginForm`.
  - `CampusConnect.Tests/CampusDataStoreTests.cs` — `DuplicateIndexKeys_AreIgnoredAndCounted` now checks the stored value with `UsersByUsername.TryGet` instead of assuming hash-table enumeration order.
  - Removed `Forms/SessionForm.cs` + `.Designer.cs`; replaced by `MainDashboard`.
  - Docs updated: `ROADMAP.md`, `AGENTS.md`, `ARCHITECTURE.md`, `MODULES.md`, `TESTING.md`, `README.md`, `CHANGELOG.md`, `docs/SETUP.md`, `docs/SEED_DATA.md`, `docs/DECISIONS.md` (ADR-015) and this log.
- **Verification:** `dotnet build CampusConnect.sln` → 0 warnings, 0 errors. Full suite → 186 passed, 0 failed (175 previous + 11 new) through the `net8.0` core harness; repeated runs stayed 186/186 after fixing the hash-order-dependent seed test assertion. Visual checks under Wine via published preview hosts: redesigned login rendered cleanly; admin dashboard showed seed counts 1 student, 1 faculty, 3/3 active facilities, 1 reservation today, 2 open complaints, 1 upcoming event, 19 records and recent login activity; student dashboard hid Students/Faculty/Departments/Facilities/Reports and showed Suraim Ahmad / Student. `dotnet test` still needs a final run on Windows because the test project targets `net8.0-windows`.
- **Implementation notes:**
  - Role visibility in `MainDashboard`: all roles see Dashboard, Reservations, Complaints, Events, Campus Navigation and DSA Lab; Admin/Faculty add Students, Faculty, Departments and Reports; Admin adds Facilities. Services stay authoritative.
  - `RoundedButton` clears the full client area with the nearest solid parent colour inside `OnPaint` because `ButtonBase` marks the control opaque; this removed stale blue double-buffer corners under Wine. `OnPaintBackground` performs the same clear for hosts that call it.
  - `DashboardHomeView` uses guard flags (`_isReady`) because child fields are not ready while the constructor lays out controls; bottom card height is clamped between 280 px and 360 px.
  - No DSA or business algorithm was added to Forms; `DashboardService` reuses the existing `SortAlgorithms.MergeSort`.
  - WinForms mouse/keyboard automation under Wine remained unreliable, so click-through (typing credentials, clicking nav items, logout) is covered by service tests and visual/structural checks; a manual Windows smoke test is still required.
- **Follow-up:** run `dotnet test` and the first-run checklist in `docs/SETUP.md` on Windows; Phase 7 implements the Students, Faculty and Departments modules inside `MainDashboard` using the `ModulePlaceholderView` slot.
- **Exit condition:** login opens the correct role-aware dashboard; navigation and logout work; dashboard counts come from `DashboardService`; build is clean and all 186 tests pass. ✅

### Phase 7 — Students, faculty & departments
- **Date:** 2026-12-23
- **Status:** ✅ done
- **Added:**
  - `Services/StudentProfile.cs`, `FacultyProfile.cs`, `DepartmentProfile.cs`, `DepartmentMember.cs`, `DepartmentMembers.cs` — safe view copies for forms (including department member counts and separate student/faculty member lists).
  - `Services/PeopleRequests.cs` — explicit create/update request DTOs for students, faculty and departments.
  - `Services/StudentService.cs` — Admin CRUD, activate/deactivate and guarded hard delete; Admin+Faculty directory search/sort; Student own-profile read; validation, duplicate checks, index sync, persistence and rollback.
  - `Services/FacultyService.cs` — Faculty equivalent with faculty ID/designation rules and own-profile read for Faculty sessions.
  - `Services/DepartmentService.cs` — Admin CRUD, Admin+Faculty list/search/sort, membership view and delete blocked while students/faculty reference the department.
  - `Services/ActivityLogger.cs` — appends a people/department audit row to `Activities` and persists `activities.txt`, removing the appended row if saving fails.
  - `Utilities/DuplicateException.cs` (with `FieldName`), `ConflictException.cs` and `NotFoundException.cs` — typed service errors for forms.
  - Real `Forms/StudentForm.cs`, `Forms/FacultyForm.cs` and `Forms/DepartmentForm.cs` — add/edit/delete/deactivate/search/sort views, inline validation banner, role-aware read-only mode for Faculty, and one grid with Students/Faculty selector for department members.
  - `Forms/UI/ThemedComboBox.cs` and `Forms/UI/DataGridStyle.cs` — consistent Phase 7 UI helpers.
  - `CampusConnect.Tests/StudentServiceTests.cs` (19), `FacultyServiceTests.cs` (16), `DepartmentServiceTests.cs` (13) — 48 new cases.
  - `docs/screenshots/phase7-*.png` — Wine visual checks of admin/faculty views, validation, inactive state, membership selector and department creation.
- **Changed:**
  - `DataAccess/CampusDataStore.cs` — expanded indexes to `UsersById`, `StudentsByUserId`, `FacultyByUserId`, `DepartmentsById`, `DepartmentsByName` (case-insensitive) and the `DepartmentNames` BST; `RebuildIndexes()` maintains all of them.
  - `Program.cs`, `Forms/LoginForm.cs`, `Forms/MainDashboard.cs` — construct and inject the three services; `ShowModule` loads real forms instead of placeholders for Students/Faculty/Departments and sets the loaded child visible; `DataChanged` refreshes the dashboard footer.
  - `Forms/StudentForm.cs`, `FacultyForm.cs`, `DepartmentForm.cs` — layout guards skip arrangement until child cards exist, fixing constructor-time resize null references.
  - Docs updated: `ROADMAP.md`, `AGENTS.md`, `ARCHITECTURE.md`, `DATA_MODEL.md`, `DSA_GUIDE.md`, `MODULES.md`, `TESTING.md`, `README.md`, `CHANGELOG.md`, `docs/SETUP.md`, `docs/SEED_DATA.md`, `docs/DECISIONS.md` (ADR-016) and this log.
- **Verification:** `dotnet build CampusConnect.sln` → 0 warnings, 0 errors. Full suite → 234 passed, 0 failed (186 previous + 48 new) through the `/tmp/opencode/CoreVerify` `net8.0` harness. Visual checks under Wine via a published preview host verified admin and faculty navigation, seeded student/faculty/department grids, read-only faculty forms, validation banner, edit without password change, deactivate/reactivate status refresh, department membership switching, empty-department state, department creation, footer refresh and remaining Phases 8–13 placeholders. `dotnet test` still needs a final run on Windows because the test project targets `net8.0-windows`.
- **Implementation notes:**
  - Search: exact registration/faculty ID uses the hash table; unfiltered sort by registration/faculty ID walks the BST; other columns use `SortAlgorithms.MergeSort` with deterministic ID tie-breaks.
  - Emails are unique across both students and faculty. Usernames are unique case-insensitively through `UsersByUsername`; department names are unique case-insensitively through `DepartmentsByName`.
  - Hard delete of a student/faculty is blocked by reservations, complaints or event registrations (`ConflictException`); deactivation keeps history and blocks login. Department deletion is blocked while any student or faculty belongs to it.
  - Student/faculty `IsActive` is persisted only in `users.txt` (role profile files have no active column), so status changes save both files; rollback restores memory, indexes and files on `StorageException`.
  - Student own-profile read and Faculty own-profile read are enforced in services; dedicated self-profile screens are outside Phase 7 scope.
  - `StudentForm`/`FacultyForm`/`DepartmentForm` are custom-built WinForms controls following the existing `Forms/UI` design system; Forms call services only and contain no business algorithms.
  - WinForms mouse/keyboard automation under Wine remained unreliable, so UI checks used direct control clicks and screenshots; a manual Windows smoke test is still required.
- **Follow-up:** run `dotnet test` and the Phase 7 UI checklist on Windows; Phase 8 implements facilities and reservations inside the same `MainDashboard` content host.
- **Exit condition:** people/department CRUD, search, sort, membership, duplicate/delete rules, persistence and index synchronization work and are covered by tests; build is clean and all 234 tests pass. ✅

### Phase 8 — Facilities & reservations
- **Date:** 2026-12-23
- **Status:** ✅ done
- **Added:**
  - `Services/FacilityService.cs` — Admin create/update/activate/deactivate/delete and location choices; all signed-in roles list/search/sort/find facilities; validation for unique case-insensitive name, existing location, positive capacity, explicit/auto IDs; guarded delete blocked while any reservation references the facility; synchronized indexes, text-file save and rollback.
  - `Services/ReservationService.cs` — authenticated list/search/sort/find/create/cancel/delete-waitlisted/waiting-list/undo; owner-or-Admin visibility and management; validation for future time ranges and active existing facility; overlap rejection against `Confirmed` reservations; optional `Waitlisted` request; Admin-only override with required/logged reason; FCFS promotion on cancellation; safe `CustomStack` undo; synchronized indexes, text-file save and rollback.
  - `Services/FacilityProfile.cs`, `FacilityLocationOption.cs`, `FacilityRequests.cs` and `Services/ReservationProfile.cs`, `ReservationRequests.cs`, `ReservationResults.cs` — safe read-only view profiles, location choices and request/result DTOs for forms.
  - `Forms/FacilityForm.cs` and `Forms/ReservationForm.cs` — real Phase 8 modules hosted in the existing `MainDashboard` content host: facility list/search/sort, Admin editor, activate/deactivate/delete confirmation and banner feedback; reservation list/search/sort, booking request form, FCFS waiting-list grid, cancel/delete/undo actions, Admin override controls and role-aware banner messages.
  - `CampusDataStore` indexes `FacilitiesById`, `FacilitiesByName` (case-insensitive), `FacilityNames` (`CustomBST<string>`) and `ReservationsByStartTime` (`CustomBST<Reservation>` ordered by `StartTime` then `ReservationId`).
  - `CampusConnect.Tests/FacilityServiceTests.cs` (14) and `ReservationServiceTests.cs` (24) — 38 new cases; `CampusDataStoreTests` extended to assert the new indexes rebuild from seed data.
  - `docs/screenshots/phase8-*.png` — Wine visual checks of facility, validation, waitlist, undo and Admin override screens.
- **Changed:**
  - `Services/ActivityLogger.cs` — `AppendBatch` appends linked activity rows (e.g., cancellation + promotion) with one `activities.txt` save and reverse-order removal on failure; `Append` delegates to it.
  - `Program.cs`, `Forms/LoginForm.cs`, `Forms/MainDashboard.cs` — construct and inject `FacilityService`/`ReservationService`; Facilities and Reservations navigation opens the real forms and refreshes the dashboard footer after `DataChanged`.
  - Docs updated: `ROADMAP.md`, `AGENTS.md`, `ARCHITECTURE.md`, `DATA_MODEL.md`, `DSA_GUIDE.md`, `MODULES.md`, `TESTING.md`, `README.md`, `CHANGELOG.md`, `docs/SETUP.md`, `docs/SEED_DATA.md`, `docs/DECISIONS.md` (ADR-017) and this log.
- **Verification:** `dotnet build CampusConnect.sln` → 0 warnings, 0 errors. Full suite → 272 passed, 0 failed (234 previous + 38 new) through the `/tmp/opencode/CoreVerify` `net8.0` harness. A published `win-x64` preview host under Wine ran end-to-end UI checks: Admin navigation (Facilities/Reservations forms), facility add with generated ID, duplicate-name validation banner, deactivate toggle, student role-filtered navigation and own reservation rows, free-slot booking, conflict rejection, waitlist creation, safe undo back to `Waitlisted`, Admin override requiring a reason and saving a logged override, plus screenshots. `dotnet test` still needs a final run on Windows because the test project targets `net8.0-windows`.
- **Implementation notes:**
  - Facility name matching is case-insensitive through `FacilitiesByName`; `FacilityNames` supplies ordered name views. Facility deletion is blocked by any referencing reservation regardless of status, so history stays intact via deactivation.
  - Overlap uses half-open intervals: `newStart < existingEnd && newEnd > existingStart`; `end == start` back-to-back bookings are allowed. Only `Confirmed` reservations block a facility.
  - The FCFS waiting queue is a derived view built on demand for one facility from `Waitlisted` reservations sorted by `(CreatedAt, ReservationId)` and loaded into a `CustomQueue<Reservation>`. Promotion dequeues until the earliest eligible request passes revalidation: future valid slot, active existing facility and no new overlap.
  - Cancelling a `Confirmed` reservation can modify two records (cancelled + promoted) and logs both audit rows in one batch; storage failure restores both statuses, indexes and the text data files.
  - Admin override requires `AllowAdminOverride`, Admin role and a non-blank reason, logs `ReservationOverride`, and cannot bypass missing/inactive facilities or invalid/past time ranges.
  - Undo is stack-based and only pushed for safe operations: cancellation with no promotion (including a `Waitlisted` request) and deletion of a `Waitlisted` request. Undo revalidates conflicts, future start and active facility; the stack is in-memory per `ReservationService` instance and LIFO (not persisted across restart). Cancel-with-promotion is intentionally not undoable to avoid demoting the promoted request.
  - `ReservationForm` accepts `yyyy-MM-dd HH:mm` text fields parsed with `InvariantCulture`; compact grids use tooltips for full values and messages.
  - WinForms interactive automation under Wine remained limited; forms are verified through the published preview checks/screenshots and a manual Windows smoke test is still recommended.
- **Follow-up:** run `dotnet test` and the Phase 8 UI checklist on Windows; Phase 9 implements complaints and maintenance modules inside the same `MainDashboard` content host.
- **Exit condition:** conflict rejection, FCFS waitlist order, eligible promotion, Admin override logging, safe undo, persistence, index sync and role authorization are covered by tests; build is clean and all 272 tests pass. ✅

### Storage maintenance — `.txt` data files
- **Date:** 2026-12-24
- **Status:** ✅ done
- **Changed:** All 12 data files under `CampusConnect/Data/` now use `.txt`; every repository `FileName`, `CsvFile`/`FileManager` documentation, startup UI status text, test fixture paths and project docs were updated.
- **Implementation notes:**
  - `.txt` files keep the existing UTF-8 comma-separated rows with RFC 4180-style quoting/escaping, so `CsvText`, `CsvFile`, `CsvTable` and `CsvRow` keep their names and behaviour.
  - Startup creates any missing `.txt` file with its header row; only `.txt` files are read.
- **Verification:** `dotnet build CampusConnect.sln` → 0 warnings, 0 errors; 272/272 tests pass through `/tmp/opencode/CoreVerify` (`net8.0` core harness because the test project targets `net8.0-windows`).
- **Follow-up:** run `dotnet test` on Windows once.

```md
### Phase N — Name
- **Date:** YYYY-MM-DD
- **Owner:** name
- **Branch / commit:** branch @ hash
- **Status:** ✅ done / 🟨 partial / ⛔ blocked

**Completed**
- ...

**Files added**
- `path` — purpose

**Files changed**
- `path` — what changed

**Tests run**
- `dotnet build` → 0 errors, N warnings
- `dotnet test` → N passed, 0 failed
- Manual: ...

**Known issues / limitations**
- ...

**Decisions made**
- ADR-XXX (if any)

**Next step**
- ...
```

## Gate checklist

- [ ] Build succeeds with zero errors.
- [ ] Tests pass (or a documented reason they don't apply yet).
- [ ] No prohibited built-in collections added.
- [ ] Indexes/persistence consistent.
- [ ] Docs updated (`ROADMAP.md`, affected `.md`).
- [ ] Team review completed.
- [ ] `main` merged and tagged (if a milestone).

### Phase 9 — Complaints & maintenance (implementation complete; gate pending)
- **Date:** 2026-12-24
- **Status:** 🟨 implemented; manual Windows UI smoke test and team sign-off pending.
- **Added:**
  - `Services/ComplaintService.cs` — role-scoped list/find operations, Student submission, Admin priority and active-Faculty assignment, Faculty/Admin progression, Admin close, deterministic custom max-heap triage, activity logging and storage rollback.
  - `Services/ComplaintProfile.cs`, `ComplaintRequests.cs`, `ComplaintAssigneeOption.cs` — safe display and input DTOs.
  - `Forms/ComplaintForm.cs` — one role-aware semester-sized screen: Student submission/tracking, Faculty assigned work, and Admin priority queue/lifecycle controls.
- **Changed:**
  - `Program.cs`, `Forms/LoginForm.cs`, `Forms/MainDashboard.cs` construct and inject one shared `ComplaintService`; Complaints now opens the real form instead of a placeholder.
  - `DashboardService.GetRecentActivity` hides detailed `Complaint*` activity descriptions from non-Admin roles because resolution notes are free-form and direct complaint access is role-scoped.
  - Architecture, module, DSA, testing, roadmap, README, changelog and AI handover documentation now describe the agreed Phase 9 semester scope.
- **Rules:** Student submissions are always `Medium`, `Open` and unassigned. Only unassigned `Open` complaints enter the max heap. Extraction order is priority descending, `CreatedAt` ascending, then ordinal `ComplaintId` ascending. Assignment persists an active Faculty account's `UserId`; legacy `FacultyId` values remain readable. Start/resolve requires an active resolvable Faculty assignee. Resolution notes are persisted in the `ComplaintResolved` activity description without changing the complaint schema.
- **Verification:** `dotnet build CampusConnect.sln` succeeded with 0 warnings and 0 errors. Native Windows `dotnet test CampusConnect.sln --no-build` passed 272/272 existing tests. `git diff --check` passed. A behavioral review found and prompted fixes for activity disclosure, cross-selection resolution drafts and invalid persisted assignees.
- **Known limitations:** no dedicated Phase 9 automated service tests were added in this implementation; the custom WinForms screen still needs a manual Admin/Faculty/Student click-through on Windows. General complaint undo/redo remains explicitly deferred to Phase 12.
- **Gate:** after manual UI/team review, mark Phase 9 ✅ and begin the simplified Phase 10 event module.