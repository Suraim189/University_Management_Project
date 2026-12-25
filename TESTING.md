# Testing & Acceptance

Testing is a phase gate, not an afterthought. Every required DSA and every module workflow must be verified before integration and again before the final demo.

## Test levels

| Level | Scope | Where |
|---|---|---|
| Unit | One structure/algorithm/service method | `CampusConnect.Tests/` (xUnit) |
| Integration | Service + repository + indexes together | `CampusConnect.Tests/` |
| Persistence | text-file round-trip, malformed rows, missing files, write failure | `CampusConnect.Tests/` + manual |
| UI smoke | Forms open, validation messages, role-based navigation | Manual checklist |
| Acceptance | Full end-to-end campus scenario | Manual + demo |

Recommended test project: `CampusConnect.Tests` referencing the application project. Run with:

```powershell
dotnet test
```

If the WinForms project cannot be referenced cleanly by the test runner, extract the non-UI code into a `CampusConnect.Core` class library and reference that — record the decision in [docs/DECISIONS.md](docs/DECISIONS.md).

## DSA test matrix

> **Implemented and green (Phase 3):** 51 automated test cases cover the structures and algorithms below. Tests live in `CampusConnect.Tests/`.

### Linked list
- Add first / add last / insert at head, middle, tail, invalid index.
- Remove existing, missing, first, last, only element.
- Find/update existing and missing values.
- Empty list `Count`, `ToArray`, exceptions.
- Duplicate values behavior is documented.

### Stack
- Push/pop/peek sequence; LIFO order.
- Pop/peek on empty throws.
- Clear resets count.

### Queue
- Enqueue/dequeue/peek; FIFO order.
- Many enqueues and dequeue all; wrap-around/reuse if array-backed.
- Dequeue/peek on empty throws.

### BST
- Insert/search/contains; empty tree.
- Traversals on empty, single node, skewed tree, balanced tree.
- Delete leaf, node with one left child, one right child, two children (root included).
- Duplicate key policy.
- Sorted insertion produces correct (if O(n)) behavior.

### Hash table
- Add/get/update/remove/contains.
- Duplicate key rejected.
- Forced collisions (same hash) handled by chaining.
- Resize/rehash preserves all entries.
- Missing key returns `false`, not an exception (unless documented).
- Null key rejected; load factor stays within bounds.

### Heaps
- Insert/extract order for min and max.
- Peek on empty and extract-until-empty.
- Duplicate priorities use the stable tie-break.
- Rebuilding after priority/status change yields correct root.
- Build-from-array produces a valid heap.

### Graph / algorithms
- Empty graph; one vertex; two disconnected components.
- Add/remove edges; duplicate edges; self-loops; negative weight rejected.
- DFS order and reachability; no infinite recursion with cycles.
- Dijkstra: direct path, multi-hop, unreachable destination, equal-cost paths (document tie policy), non-negative weights.
- Prim: connected graph MST weight; disconnected forest behavior.
- Searching: key at start/middle/end/missing; binary search only on sorted data.
- Sorting: empty, one, duplicates, already sorted, reverse sorted, random; stability where claimed.

## Module test matrix

> **Implemented and green (Phase 6):** 11 automated tests in `DashboardServiceTests` cover dashboard authorization, empty-store counts, eligible-state counting, live list changes, all-role access, activity ordering with timestamp ties, limits and empty activity.

> **Implemented and green (Phase 7):** 48 automated tests cover people and department rules: `StudentServiceTests` (19), `FacultyServiceTests` (16) and `DepartmentServiceTests` (13). They cover role authorization, validation, duplicate checks, search/sort/BST ordering, department membership, safe delete/conflict rules, activity logging, index synchronization and persistence rollback. **Total suite after Phase 7: 234 tests** (runnable on Linux through the `net8.0` core harness; Windows `dotnet test` remains a final check).

> **Implemented and green (Phase 8):** 38 automated tests cover facility and reservation rules: `FacilityServiceTests` (14) and `ReservationServiceTests` (24). They cover role/session authorization, facility validation/duplicate checks/search/sort/BST ordering/delete rules/activity rollback, future time validation, exact/partial overlap rejection with allowed back-to-back boundaries, waitlist creation, Admin override role/reason/logging, FCFS promotion by `CreatedAt`/ID, skipping ineligible waitlisted requests, safe stack undo and revalidation conflicts/inactive/past slots, owner/Admin cancel and visibility, waiting-list queue order, index sync and storage rollback. **Total suite after Phase 8: 272 tests** (runnable on Linux through the `net8.0` core harness; Windows `dotnet test` remains a final check).

| Module | Cases |
|---|---|
| Authentication | Valid/invalid password, unknown user, inactive user, role session, logout |
| Dashboard & shell | Unauthenticated calls rejected; counts match live lists and only eligible states; counts update after list mutation; recent activity newest-first with deterministic tie-break; limit validation; role-filtered navigation and logout checked manually in the UI smoke run |
| People (implemented Phase 7) | Add/edit/deactivate, duplicate ID/email, search by ID, sorted view, delete blocked by references, role checks, storage rollback |
| Departments (implemented Phase 7) | Add/edit, duplicate name (case-insensitive), delete with members blocked, Student/Faculty member lists, role checks |
| Facilities (implemented Phase 8) | CRUD, duplicate name/ID, capacity > 0, location exists, inactive cannot be booked, delete blocked by any reservation, search/sort/BST ordering, role checks, activity logging, storage rollback |
| Reservations (implemented Phase 8) | Free slot, exact/partial overlap rejected, back-to-back boundary (`end == start` allowed), future validation, missing/inactive facility rejected, waitlist order, Admin override role/reason/logging, FCFS promotion/skip ineligible/no eligible, cancel/delete/visibility/ownership, stack undo revalidation, storage rollback |
| Complaints (implemented Phase 9; dedicated service tests pending) | Student Medium/Open submission and owner visibility; Faculty assigned-only visibility/start/resolve; Admin priority order, `(Priority desc, CreatedAt asc, ComplaintId asc)` tie-break, active-Faculty assignment/reassignment, close; heap excludes assigned/resolved rows; stale heap entries are not processed; activity privacy and storage rollback |
| Events | Capacity 1, fill capacity, waitlist, cancel + promotion, duplicate registration, ranking order |
| Navigation | Known small graph path/distance, unreachable pair, DFS visited set, Prim total |
| Undo/redo | Add → undo → redo; update → undo; delete → undo; new action clears redo; unsupported action rejected |
| Persistence | Save/reload each entity; comma/quote/newline in text; missing file; empty file; corrupt row skipped; read-only file reports error |
| Reports | Counts match services; sorting/searching correct |
| DSA Lab | Each structure demonstrates insert/delete/search; graph algorithms visible; live data untouched |

## Persistence and failure cases

> **Implemented and green (Phase 4):** 37 automated tests cover escaping/parsing, atomic writes, `.bak` backups, missing files, malformed rows, invalid comma-separated text, duplicate index keys and round-trip persistence for all 12 entities (`CsvTextTests`, `FileManagerTests`, `CsvRowTests`, `CampusDataStoreTests`).

- Text containing `,`, `"`, CR/LF round-trips correctly.
- A row with too few/many columns is skipped and counted; the app still starts.
- Missing `Data/` or a missing file is created or handled without crashing.
- A failed write does not truncate the previous good file; `.tmp` is cleaned up.
- Read-only or locked file produces a clear `StorageException`, no silent data loss.
- Orphan foreign keys are reported on load, not silently accepted.
- DateTime and enum values parse consistently across machines/cultures (`InvariantCulture`).

## Security tests

> **Implemented and green (Phase 5):** 55 new automated tests cover PBKDF2 hashing and malformed hashes, ID generation, username normalization, `AuthorizationService` role checks, valid/invalid/unknown/inactive logins, login activity persistence and rollback, and all three seeded demo accounts (`PasswordHasherTests`, `IdGeneratorTests`, `UsernameNormalizerTests`, `AuthorizationServiceTests`, `AuthenticationServiceTests`).

**Total suite after Phase 8:** 272 tests (32 models + 51 DSA + 37 storage + 55 authentication + 11 dashboard + 48 people/departments + 38 facilities/reservations). Run `dotnet test` on Windows; on Linux the core suite is run through a `net8.0` harness because the test project targets `net8.0-windows`.

- Password hash is never stored or logged in plain text.
- Inactive users cannot log in.
- Students cannot call admin-only service methods (test services directly, not just hidden UI).
- A user cannot cancel another user's reservation unless admin.
- Submitted-by/actor IDs come from the session, not form input.

## Manual acceptance scenario

Run this end-to-end on a clean data set before the final demo:

1. Launch → LoginForm appears; invalid login rejected.
2. Log in as Admin → dashboard with live counts.
3. Add a student; search by registration number; sorted view correct.
4. Add a faculty member and a department assignment.
5. Create a facility reservation; create a conflicting one → waitlist. Cancel the confirmed booking → first eligible waitlisted request promoted; verify Admin override requires a reason and logs it.
6. Submit complaints with different priorities; process the highest-priority eligible one.
8. Create an event, fill capacity, register one more → waitlist; cancel and promote.
9. Find a campus route with Dijkstra; show DFS and Prim results.
10. Perform a supported update, undo it, redo it.
11. Open reports and the DSA Lab; demonstrate every required structure.
12. Log out, close, reopen → all data persisted; indexes rebuilt.
13. Log in as Student and Faculty → verify allowed/denied actions.

## Acceptance checklist

Copy from the blueprint and tick at Phase 15:

- [ ] Application launches and displays LoginForm.
- [ ] Admin, Faculty and Student roles have appropriate access.
- [ ] Student, Faculty and Department CRUD work and persist.
- [ ] Custom Linked List, Stack, Queue, BST, Heap, Hash Table and Graph are implemented and demonstrated.
- [ ] Recursive algorithms, searching and sorting are implemented and demonstrated.
- [ ] Reservations prevent time conflicts and use a working waiting queue.
- [ ] Complaints are processed by priority with a defined tie-break rule.
- [ ] Events enforce capacity and maintain registration waiting lists.
- [ ] Dijkstra returns a correct shortest path; DFS and Prim work on test graphs.
- [ ] Undo/redo works for explicitly reversible operations.
- [ ] Files reload correctly after close/reopen.
- [ ] All indexes are synchronized after add, update, delete and startup load.
- [ ] Reports and the DSA Performance Lab are usable.
- [ ] All three members can explain their code and algorithm complexities.

## Regression rule

When a defect is fixed, add a test that fails before the fix. Re-run the full suite before every merge to `main` and before the final freeze.

## Bug report template

```md
### Summary
One-line description.

### Environment
Phase / branch / commit, .NET version, OS.

### Steps to reproduce
1.
2.
3.

### Expected
...

### Actual
...

### Evidence
Screenshot/log/stack trace (no passwords).

### Suspected area
Forms / Services / DataStructures / DataAccess / Models.

### Severity
Critical / High / Medium / Low.
```

## Test data

- Keep a known-good seed set in `Data/` (committed) for demos.
- Create a separate scratch copy for destructive tests; restore with `git checkout -- Data/` afterward.
- Include a campus graph with at least 5 locations, a disconnected pair, and a multi-hop shortest path with a known distance.
- Include complaint priorities covering all four levels and equal-priority ties.
