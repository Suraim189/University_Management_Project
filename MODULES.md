# Modules & Business Rules

Each module is a vertical slice: a Form (or user control), a Service, repository access, and the DSA indexes it owns. Forms are presentation only. All rules below are enforced in services.

## Role summary

| Capability | Admin | Faculty | Student |
|---|---|---|---|
| Login / logout | ✅ | ✅ | ✅ |
| Dashboard | ✅ | ✅ | ✅ |
| Manage students/faculty/departments | ✅ | view | view own |
| Manage facilities | ✅ | — | — |
| Make/cancel reservations | ✅ | ✅ | ✅ |
| View all reservations | ✅ | ✅ | own |
| Submit complaints | — | — | ✅ |
| Assign/prioritize/resolve complaints | ✅ | assigned start/resolve | — |
| Manage events | ✅ | ✅ | — |
| Register for events | — | — | ✅ |
| Campus navigation | ✅ | ✅ | ✅ |
| Reports | ✅ | limited | — |
| DSA Lab | ✅ | ✅ (demo) | ✅ (demo) |
| Undo/redo own actions | ✅ | ✅ | ✅ |

Final role matrix is confirmed in Phase 5/6 and mirrored in `AuthenticationService`/each service.

---

## 1. Authentication (`LoginForm`)

**Status:** implemented in Phase 5; the redesigned split-screen login form and dashboard handoff are Phase 6.

**Purpose:** verify credentials and establish the session.

**Flow**
1. User enters username and password (show/hide toggle or switch).
2. Normalize username (trim; compare case-insensitively using invariant lowercase, keeping stored spelling for display — ADR-014).
3. Look up user via the custom hash table.
4. Reject unknown, inactive or bad-password accounts with one generic message.
5. Verify PBKDF2 hash; on success create `LoginSession { UserId, Role, DisplayName }`.
6. Log the login activity.
7. Open `MainDashboard` for the session (only one dashboard may be open); on logout close it, clear the session and return to `LoginForm`. Closing the dashboard with X exits the application.

**Rules**
- Never reveal whether the username or password was wrong; return the same generic message for unknown, inactive and wrong-password accounts.
- Inactive users cannot log in.
- Authorization is re-checked in every service call.
- Seed demo accounts for all three roles; the login form's demo buttons only fill the username/password boxes.

---

## 2. Dashboard & shell (`MainDashboard`)

**Status:** implemented through Phase 9. Dashboard counts and recent activity come from `DashboardService`. Students, Faculty and Departments open their Phase 7 forms; Facilities and Reservations open their Phase 8 forms; Complaints opens the role-aware Phase 9 form. Modules scheduled for Phases 10–13 open `ModulePlaceholderView`, which states the phase and planned capabilities without pretending to work.

**Purpose:** role-aware home and navigation container.

**Contents**
- Sidebar with brand header, role-filtered navigation entries, user avatar/name/role card and sign-out button.
- Header with current module title/subtitle, date and Refresh button.
- Footer with text data status, record count and signed-in user/time.
- Dashboard home: greeting banner, six live statistic cards (students, faculty, active facilities, today's reservations, open complaints, upcoming events), recent activity and system snapshot.
- Content panel loading child forms/controls; no duplicate dashboard windows.

**Role-aware navigation (visibility only; services enforce access)**
- All roles: Dashboard, Reservations, Complaints, Events, Campus Navigation, DSA Lab.
- Admin and Faculty: Students, Faculty, Departments, Reports.
- Admin only: Facilities.

**Rules**
- Navigation items hide for unauthorized roles, but services still enforce access.
- Counts refresh after create/update/delete and when Refresh is pressed or a module changes; recent activity is ordered newest first with ActivityId tie-break through `SortAlgorithms.MergeSort`.
- Logout clears the session and returns to login; closing the dashboard with X also clears the session and exits.

---

## 3. Students, Faculty & Departments

**Status:** implemented in Phase 7.

**Screens:** `StudentForm`, `FacultyForm`, `DepartmentForm` (+ members view).

**Access:** Admin manages students, faculty and departments. Admin and Faculty may search/sort the student and faculty directories and view department membership. A Student or Faculty account may read only its own profile through `GetOwnProfile` (profile read is service-level; personal-profile screens are not part of Phase 7).

**Student/Faculty capabilities:** add, edit, deactivate/activate, hard delete when safe, search, sort, view details.

**Rules**
- Unique username, email, registration no. / faculty ID. Username comparison is case-insensitive; email uniqueness is checked across both students and faculty.
- Department must exist before assignment; semester must be 1–12; password required on create (8–128 chars) and optional on update (blank keeps the old hash).
- IDs are auto-generated when omitted and never change on edit.
- Deactivation keeps history and blocks login; hard delete is allowed only when no reservation, complaint or event registration references the account, otherwise `ConflictException` explains why and suggests deactivation.
- Exact registration/faculty ID search uses the hash table; unfiltered ordering by ID walks the BST; other views/sorts use custom `SortAlgorithms.MergeSort` (tie-break by ID).
- Every mutation updates the linked lists, rebuilds all indexes, persists `users.txt` plus `students.txt`/`faculty.txt`, logs an activity and rolls back memory/indexes/files on a storage failure.

**Department rules**
- Unique name (case-insensitive) and stable IDs.
- Cannot delete while students or faculty reference it; the conflict message reports current counts.
- Members view separates students and faculty for the selected department, sorted by full name then member ID via custom merge sort; empty departments show an honest empty state.
- Every mutation rebuilds `DepartmentsById`, `DepartmentsByName` and the `DepartmentNames` BST, persists `departments.txt`, logs an activity and rolls back on failure.

**DSA:** linked list (primary), hash table (lookup), BST (ordered), custom search/sort.

---

## 4. Facilities & Reservations

**Status:** implemented in Phase 8.

**Screens:** `FacilityForm`, `ReservationForm`.

**Access:** Admin manages facilities (create/edit/activate/deactivate/safe delete). Every signed-in role may read the facility list and request/cancel/manage their own reservations; Admin sees all reservations, may cancel any reservation and may override a conflict with a required reason.

**Facility rules**
- Name unique (case-insensitive, max 150 chars), type required, capacity > 0, location must exist in `campus_locations.txt`.
- Explicit Facility IDs are allowed on create when unique; blank IDs auto-generate (`FCL-####`) and IDs never change on edit.
- Active flag controls bookability: inactive facilities cannot be booked, even by Admin override.
- Deactivate rather than delete if any reservation references the facility; hard delete is blocked with `ConflictException` while any reservation (any status) references it.
- Forms provide search, sort/direction, banner feedback and Admin-only editing controls; every mutation logs an activity and rolls back memory/indexes/files on storage failure.

**Reservation flow**
1. Choose facility, start and end in `yyyy-MM-dd HH:mm` (future start, `start < end`; default times rejected).
2. Check the facility exists, is active, then check overlap against **Confirmed** reservations for that facility using half-open intervals (`newStart < existingEnd && newEnd > existingStart`); back-to-back bookings (`end == start`) are allowed.
3. If free → create a `Confirmed` reservation.
4. If conflicting and `JoinWaitlist` is selected → create a `Waitlisted` request with `CreatedAt` order.
5. If conflicting and an Admin enables override → require a non-blank reason, save as `Confirmed`, and log a `ReservationOverride` activity containing the conflict/reservation and reason.
6. Cancellation → mark `Cancelled`; cancelling a `Confirmed` booking builds a FCFS queue for that facility and promotes the earliest **eligible** `Waitlisted` request after revalidation (future slot, active facility, still no overlap), skipping ineligible requests.
7. Cancellation and promotion run as one transaction with two audit rows; a storage failure restores both statuses, indexes and the text data files.

**Waitlist & undo rules**
- Queue order is strictly first-come, first-served by `CreatedAt`, then `ReservationId`; the grid shows the FCFS position for the selected facility.
- Only `Waitlisted` requests can be deleted; `Confirmed`/`Pending` bookings must be cancelled instead.
- Stack-based undo supports only safe operations: cancelling when nobody was promoted (including cancelling a `Waitlisted` request) and deleting a `Waitlisted` request. Undo revalidates facility active status, future start time and conflicts before restoring; it rejects unsafe restores with `ConflictException`.
- Undo entries live in the `ReservationService` instance stack (not persisted across restart); Admin may undo any entry, other users only their own, and LIFO ordering means only the latest entry is offered. Cancelling when a promotion happened is not pushed on the undo stack.
- Admin/Faculty/Student visibility: Admin sees/cancels all rows; Faculty and Student see/cancel/delete/undo only their own.

**DSA:** queue (waitlist), linked list (records and result lists), hash table (ID/name lookup), BST/sort (facility names, reservation start-time views and grid sorting), stack (undo).

---

## 5. Complaints & Maintenance

**Screen:** one role-aware `ComplaintForm` keeps the semester project compact while `ComplaintService` enforces every role and lifecycle rule.

**Student flow**
- Submit category and description; the service creates a `Medium`, `Open`, unassigned complaint using the session user ID.
- Search, sort and track only complaints submitted by that Student.

**Faculty flow**
- View only complaints assigned to the current Faculty account.
- Move assigned work `Assigned → InProgress → Resolved`; resolution requires a note.

**Admin flow**
- View all complaints and the eligible max-heap triage queue.
- Change active complaint priority, assign/reassign an active Faculty member, start or resolve work, and move `Resolved → Closed`.
- Reopening, deleting and unassigning complaints are outside the semester scope.

**Priority rule**
- Only unassigned `Open` complaints enter the max heap.
- Extraction order is `Critical > High > Medium > Low`; ties use earlier `CreatedAt`, then ascending ordinal `ComplaintId`.
- Rebuild the derived heap after every priority, status or assignment mutation so it never contains stale entries.

**Rules**
- Submitted-by is taken from the session, not the form.
- Assignment stores the Faculty account's `UserId`; legacy rows containing `FacultyId` remain readable.
- Starting/resolving requires a resolvable active Faculty assignee. The resolution note is persisted in the append-only `ComplaintResolved` activity description, not a new model field.
- Detailed complaint activity is shown only to Admin on the shared dashboard to avoid exposing other users' complaint details.
- History is append-only; complaints are never hard-deleted.

**DSA:** max heap (triage), linked list (authoritative records/history), hash table (ID lookup), merge sort/search (role-scoped grids). General undo remains Phase 12.

---

## 6. Events & Registrations

**Screens:** `EventForm`, `EventRegistrationForm`.

**Event rules**
- Capacity > 0; start time valid; status controls registration.
- Only `Published` events accept registrations.
- Editing capacity below current registrations is blocked.

**Registration flow**
1. Student selects event.
2. Reject duplicate active registration.
3. If seats remain → `Registered`; else → `Waitlisted` in arrival order.
4. Cancellation frees a seat; promote the earliest `Waitlisted` student.
5. Attendance may be marked `Attended`.

**Rankings**
- If the event has scores, use a max heap to rank participants; tie-break by registration time then student ID.
- Rankings are separate from registration status.

**Reports**
- Participant list, waitlist, capacity usage, ranking table.

**DSA:** queue (waitlist), linked list (records), hash table (lookup), heap (ranking), sort/search.

---

## 7. Campus Navigation

**Screen:** `CampusNavigationForm`.

**Flow**
1. Load locations and weighted undirected edges into the custom graph.
2. Select source and destination.
3. Run Dijkstra; display path, total distance, or "no route".
4. Run DFS to show reachable locations.
5. Run Prim to show the minimum spanning tree (or forest) and total weight.
6. Optionally draw the path on a campus map using `X`/`Y` coordinates; the graph remains the source of truth.

**Rules**
- Distances must be > 0 (non-negative); negative values are rejected.
- Disconnected graphs return a clear unreachable result, not a crash.
- Self-loops and duplicate edges follow a documented policy (reject by default).
- Algorithm results are testable independently of the drawing.

**DSA:** graph (adjacency list), DFS (recursive), Dijkstra (min heap), Prim (min heap).

---

## 8. Undo, Redo & Activity History

**Screens:** `ActivityHistoryForm`; undo/redo buttons in supported modules.

**Action model**
- `ActionType`, target entity/ID, and the data needed to reverse/reapply (before/after snapshots).
- `UndoService` holds custom undo and redo stacks.
- After undo, push the inverse to redo. A new action clears redo.

**Supported reversible operations (start small)**
- Add / update / delete of people, facilities and pending reservations.
- Complaint priority/assignment changes.
- Not supported: password changes, logins, completed financial-like actions, anything with external side effects.

**Rules**
- Never claim an operation is undoable unless its inverse is implemented and tested.
- Undo must restore data **and** all indexes, then persist.
- Activity history is append-only and persisted; display with filters.

**DSA:** stack (undo/redo), linked list (history), hash table (lookup).

---

## 9. Reports

**Screen:** `ReportsForm`.

**Reports**
- Student and faculty counts by department.
- Facility usage and reservation history.
- Complaint counts by status/priority and resolution time.
- Event participation and capacity usage.
- Sortable/searchable tables using custom algorithms.

**Rules**
- Reports read from services; they never mutate data.
- Use custom sort/search, not LINQ ordering or built-in sort.
- Large reports stay responsive (single pass aggregation, no per-row file I/O).

**DSA:** sorting, searching, BST traversal, linked-list traversal.

---

## 10. DSA Performance Lab

**Screen:** `DSAVisualizerForm` with tabs per structure.

**Tabs**
- Linked list: add/remove/search and show node order.
- Stack / queue: push/pop/enqueue/dequeue with state.
- BST: insert/delete/search and show traversals.
- Heap: insert/extract and show heap array/tree.
- Hash table: insert/search/delete and show bucket chains plus a collision example.
- Graph: load sample campus graph, run DFS/Dijkstra/Prim and show results.
- Sorting/searching: run each algorithm on sample data, show step/operation counts.

**Rules**
- Use sample or copied data only; never touch live repositories.
- Demonstrate every required topic.
- Keep it simple and readable; it is a demo tool, not a second product.

---

## Cross-module integration checks

- IDs used by reservations, complaints and registrations resolve to existing records.
- Dashboard counts update after every mutation.
- Indexes stay synchronized after edits and deletes.
- Role checks pass on every service operation.
- All workflows persist after restart.
- Deleting/deactivating a referenced record is blocked with a clear reason.
