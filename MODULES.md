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
| Submit complaints | ✅ | ✅ | ✅ |
| Assign/prioritize/resolve complaints | ✅ | assigned only | — |
| Manage events | ✅ | ✅ | — |
| Register for events | — | — | ✅ |
| Campus navigation | ✅ | ✅ | ✅ |
| Reports | ✅ | limited | — |
| DSA Lab | ✅ | ✅ (demo) | ✅ (demo) |
| Undo/redo own actions | ✅ | ✅ | ✅ |

Final role matrix is confirmed in Phase 5/6 and mirrored in `AuthenticationService`/each service.

---

## 1. Authentication (`LoginForm`)

**Purpose:** verify credentials and establish the session.

**Flow**
1. User enters username and password (show/hide toggle).
2. Normalize username (trim; case policy decided in Phase 5).
3. Look up user via the custom hash table.
4. Reject unknown, inactive or bad-password accounts with one generic message.
5. Verify PBKDF2 hash; on success create `LoginSession { UserId, Role, DisplayName }`.
6. Log the login activity.
7. Open `MainDashboard`; on logout close it and return to `LoginForm`.

**Rules**
- Never reveal whether the username or password was wrong.
- Inactive users cannot log in.
- Authorization is re-checked in every service call.
- Seed demo accounts for all three roles.

---

## 2. Dashboard & shell (`MainDashboard`)

**Purpose:** role-aware home and navigation container.

**Contents**
- Header with current user and role.
- Sidebar: Dashboard, Students, Faculty, Departments, Facilities & Reservations, Complaints, Events, Campus Navigation, Reports, DSA Lab, Logout.
- Statistic cards: total students, faculty, active facilities, today's reservations, open complaints, upcoming events.
- Content panel loading child forms/controls; no duplicate dashboard windows.

**Rules**
- Navigation items hide for unauthorized roles, but services still enforce access.
- Counts refresh after create/update/delete and on module close.
- Logout clears the session and returns to login.

---

## 3. Students, Faculty & Departments

**Screens:** `StudentForm`, `FacultyForm`, `DepartmentForm` (+ members view).

**Student/Faculty capabilities:** add, edit, deactivate/delete, search, sort, view details.

**Rules**
- Unique username, email, registration no. / faculty ID.
- Department must exist before assignment.
- Deactivation keeps history; hard delete only when no dependents (see [DATA_MODEL.md](DATA_MODEL.md#deletion-and-referential-integrity)).
- Search by ID uses hash table; sorted views use BST/sorting; alphabetical lookup may use the BST.
- Every mutation updates linked list, hash table, BST and persists.

**Department rules**
- Unique name.
- Cannot delete while students/faculty reference it.
- Members view lists faculty/students in that department (optional recursive hierarchy traversal).

**DSA:** linked list (primary), hash table (lookup), BST (ordered), search/sort.

---

## 4. Facilities & Reservations

**Screens:** `FacilityForm`, `ReservationForm`.

**Facility rules**
- Name unique; capacity > 0; location must exist; active flag controls bookability.
- Deactivate rather than delete if reservations exist.

**Reservation flow**
1. Choose facility, date, start and end time.
2. Validate: start < end, no past bookings (policy), facility active.
3. Check overlap against **Confirmed** reservations for that facility.
4. If free → create `Confirmed` reservation.
5. If conflicting → offer waiting list; create `Waitlisted` request with creation order.
6. Cancellation → mark `Cancelled`; if a slot frees, promote the earliest eligible waitlisted request to `Confirmed` (validate again first).

**Rules**
- Overlap test: `newStart < existingEnd && newEnd > existingStart`.
- Queue is strictly first-come-first-served by `CreatedAt` (then ID).
- Admin can override with an explicit reason; log the override.
- Undo is supported only for safe operations (e.g., cancel if no one was promoted; delete pending request).

**DSA:** queue (waitlist), linked list (records), hash table (ID lookup), BST/sort (date/facility views), stack (undo).

---

## 5. Complaints & Maintenance

**Screens:** `ComplaintForm` (submit/track), `ComplaintAdminForm` (triage).

**Student/Faculty flow**
- Submit category, description, priority; see own complaint history.
- Cannot edit after resolution (admin can reopen with a reason).

**Admin flow**
- View eligible complaints from a max heap, highest priority first.
- Assign to staff, move `Open → Assigned → InProgress → Resolved → Closed`.
- On priority/status change, update or rebuild the heap — never process stale entries.

**Priority rule**
- Order: `Critical > High > Medium > Low`.
- Stable tie-break: earlier `CreatedAt`, then lower sequence number.
- Only `Open`, `Assigned`, `InProgress` complaints are eligible for the processing heap.

**Rules**
- Submitted-by is taken from the session, not the form.
- Resolving requires an assignee and a resolution note (if added to the model, update [DATA_MODEL.md](DATA_MODEL.md)).
- History is append-only; do not hard-delete complaints.

**DSA:** max heap (priority), linked list (history), hash table (lookup), stack (undo of reversible changes), sort/search.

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
