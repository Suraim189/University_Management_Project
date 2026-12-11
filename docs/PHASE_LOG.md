# Phase Log

Running record of completed phases. Update at every gate: what was done, files added/changed, tests run, known issues, next step. This is your audit trail and handover note.

## Log

| Date | Phase | Status | Summary | Tests | Known issues |
|---|---|---|---|---|---|
| 2026-12-11 | 0 — Documentation scaffold | ✅ | Added README, architecture, data model, DSA guide, modules, roadmap, testing, contributing, AI workflow, ADRs, team, demo, FAQ, glossary | N/A (docs only) | None |
| 2026-12-11 | 1 — Setup | ✅ | Created `CampusConnect.sln`, WinForms project, folder/layer skeleton, `global.json`, `.editorconfig`; startup form launches | `dotnet build` → 0 warnings, 0 errors | None |
| 2026-12-11 | 2 — Models | ✅ | Implemented 12 entities, 6 enums, `ValidationHelper`/`ValidationException`, xUnit test project | `dotnet build` clean; 32/32 tests pass (net8.0 core harness) | Run `dotnet test` on Windows once |
| 2026-12-11 | 3 — DSA library | ✅ | Implemented 8 custom structures, 5 sorts, 2 searches, DFS/Dijkstra/Prim; 51 new xUnit tests | `dotnet build` → 0 warnings, 0 errors; 83/83 tests pass (net8.0 core harness) | Run `dotnet test` on Windows once |
| | 4 — Storage | ⬜ | | | |
| | 5 — Auth | ⬜ | | | |
| | 6 — Dashboard | ⬜ | | | |
| | 7 — People | ⬜ | | | |
| | 8 — Reservations | ⬜ | | | |
| | 9 — Complaints | ⬜ | | | |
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
- **Follow-up:** run `dotnet test` on Windows; Phase 4 must not modify these structures' public contracts without updating this log.
- **Exit condition:** all DSA tests pass; code review confirms no prohibited built-in collection or library sort/search.

## Entry template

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
