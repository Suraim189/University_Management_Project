# CampusConnect

**Smart Campus Management & Navigation System** — a Data Structures & Algorithms semester project.

CampusConnect is a desktop application that brings university services into one interconnected system: people and departments, facilities and reservations, complaints, events, campus navigation, reports, and a DSA demonstration lab. The point is not to build isolated algorithm demos — every required data structure is used in a real workflow.

> **Current state:** Phases 1–8 are complete. Phase 9 (complaints & maintenance) is implemented and builds cleanly: Student submission/tracking, Faculty assignment processing, Admin triage, deterministic custom max-heap priority, persistence rollback and activity logging are wired into the dashboard. The native Windows solution build succeeds and all 272 existing tests pass. Phase 9 still needs a manual UI smoke test and team sign-off before Phase 10 starts. See [ROADMAP.md](ROADMAP.md).

---

## Project at a glance

| Item | Value |
|---|---|
| Language / UI | C# with Windows Forms (.NET) |
| Storage | `.txt` text files (no database) |
| Methodology | Waterfall — sequential phases with sign-off gates |
| Team | M. Umair (1187), Suraim (1201), Zain Ali (1214) |
| Scope | Single-computer desktop application; no network or multi-user editing |
| Difficulty | Medium, with broad DSA coverage |

The original proposal mentioned C++ with Qt. The **C# WinForms blueprint supersedes it** — see [ADR-001](docs/DECISIONS.md#adr-001--c-windows-forms-over-c-qt).

## Current build

The redesigned sign-in screen opens into a role-aware dashboard with live counts, recent activity and navigation:

![CampusConnect sign-in screen](docs/screenshots/phase6-login.png)

![CampusConnect admin dashboard](docs/screenshots/phase6-dashboard.png)

![CampusConnect student dashboard with role-filtered navigation](docs/screenshots/phase6-student-dashboard.png)

People management now opens real modules inside the dashboard shell:

![CampusConnect student management module](docs/screenshots/phase7-students-admin.png)

![CampusConnect department membership module](docs/screenshots/phase7-departments-admin.png)

Facilities and reservations open real modules with waiting-list and override feedback:

![CampusConnect facilities module](docs/screenshots/phase8-facilities-admin.png)

![CampusConnect reservation waiting list](docs/screenshots/phase8-reservations-waitlist.png)

## Features

- **Role-aware dashboard & shell** — sidebar, header, footer, live campus counts, recent activity, refresh and service-level authorization.
- **Authentication & roles** — Admin, Faculty and Student sign-in; logout returns to login and clears the session.
- **People management (Phase 7)** — students, faculty and departments with add, edit, delete/deactivate, search, sort and department membership views; indexes stay synchronized and every change persists to the `.txt` data files.
- **Facilities & reservations (Phase 8)** — Admin facility CRUD with unique names, capacity/location validation and activate/deactivate; booking requests with overlap rejection, FCFS waiting queue, promotion on cancellation, Admin override with a logged reason and safe undo.
- **Complaints & maintenance (Phase 9)** — Students submit Medium-priority complaints and track their own records; Faculty process only assigned work; Admin reprioritizes, assigns active Faculty and processes a deterministic custom max-heap ordered by priority, creation time and complaint ID.
- **Events & registrations** — capacity limits, waiting lists, score rankings.
- **Campus navigation** — weighted graph, DFS reachability, Dijkstra shortest path, Prim minimum spanning tree.
- **Undo / redo & activity history** — custom stacks and a persisted activity log.
- **Reports & DSA Lab** — custom sorting/searching, plus a safe visualizer for every required structure.
- **Persistence** — `.txt` data files reloaded and indexes rebuilt at startup; each file stores UTF-8 comma-separated rows with safe escaping.

## Required DSA coverage

| Topic | Custom implementation | Used by |
|---|---|---|
| Linked List | `CustomLinkedList<T>` | primary record collections, histories |
| Stack | `CustomStack<T>` | undo, redo, recent activity |
| Queue | `CustomQueue<T>` | reservation and event waiting lists |
| Recursion | recursive methods | DFS, tree traversals, department hierarchy |
| Binary Search Tree | `CustomBST<T>` | ordered student/faculty/facility indexes |
| Heap | `CustomMinHeap<T>`, `CustomMaxHeap<T>` | complaint priority, rankings, Dijkstra |
| Hash Table | `CustomHashTable<TKey,TValue>` | lookup by registration no., faculty ID, booking ID, complaint ID |
| Graph | `CustomGraph<TVertex>` | campus buildings and walkways |
| Searching | linear, binary | record lookup and reports |
| Sorting | bubble, selection, insertion, merge, quick | lists and reports |

**Hard rule:** no `List<T>`, `LinkedList<T>`, `Stack<T>`, `Queue<T>`, `Dictionary<TKey,TValue>`, `SortedDictionary<TKey,TValue>`, `PriorityQueue<T>`, LINQ `OrderBy`, or built-in sort/search may replace these implementations. Details in [DSA_GUIDE.md](DSA_GUIDE.md).

## Repository layout (target)

The application code will follow the blueprint's layered structure:

```text
CampusConnect.sln
├── CampusConnect/
│   ├── Forms/              WinForms screens and event handlers
│   ├── Models/             Plain entity classes and enums
│   ├── DataStructures/     Linked list, stack, queue, BST, heap, hash table, graph
│   ├── Algorithms/         Searching, sorting, DFS, Dijkstra, Prim
│   ├── Services/           Application rules, workflows, indexes
│   ├── DataAccess/         .txt repositories and FileManager
│   ├── Utilities/          Validation, ID generation, password hashing
│   ├── Resources/          Logo, icons, campus map
│   ├── Data/               Seed and runtime .txt data files
│   └── Program.cs          Entry point
└── CampusConnect.Tests/    Unit and integration tests
```

## Documentation index

| Document | What it covers |
|---|---|
| [ARCHITECTURE.md](ARCHITECTURE.md) | Layers, dependency rules, startup and request flows |
| [DATA_MODEL.md](DATA_MODEL.md) | Entities, enums, relationships, comma-separated text formats, validation |
| [DSA_GUIDE.md](DSA_GUIDE.md) | Class contracts, complexities, algorithm rules, edge cases |
| [MODULES.md](MODULES.md) | Per-module features, workflows, screens and business rules |
| [ROADMAP.md](ROADMAP.md) | 16 phases, gates, 10-week schedule, progress |
| [TESTING.md](TESTING.md) | Test strategy, case matrix, acceptance checklist |
| [CONTRIBUTING.md](CONTRIBUTING.md) | Branching, commits, review, coding standards |
| [AGENTS.md](AGENTS.md) | Rules for AI coding assistants working on this repo |
| [docs/SETUP.md](docs/SETUP.md) | Environment setup, build and run |
| [docs/AI_WORKFLOW.md](docs/AI_WORKFLOW.md) | Prompt templates for phase-by-phase AI work |
| [docs/DECISIONS.md](docs/DECISIONS.md) | Architecture decision records (ADRs) |
| [docs/TEAM.md](docs/TEAM.md) | Ownership, responsibilities, merge approval |
| [docs/DEMO_SCRIPT.md](docs/DEMO_SCRIPT.md) | Final demonstration walkthrough |
| [docs/PHASE_LOG.md](docs/PHASE_LOG.md) | Phase completion log template |
| [docs/FAQ.md](docs/FAQ.md) | Common questions and scope clarifications |
| [docs/GLOSSARY.md](docs/GLOSSARY.md) | Terminology |
| [CHANGELOG.md](CHANGELOG.md) | Change history |

## Quick start

> Requires Windows and the .NET 8 SDK. Run from the repository root; the current build opens the sign-in form.

```powershell
# Prerequisites: Windows, .NET 8 SDK, Visual Studio 2022 (or newer)
git clone <repository-url>
cd University_Management_Project
dotnet restore
dotnet build
dotnet test
dotnet run --project CampusConnect
```

`dotnet test` must run on Windows (the test project targets `net8.0-windows`). The current build opens `LoginForm`; successful sign-in opens `MainDashboard` with role-filtered navigation, live counts and recent activity. Students, Faculty and Departments open the real people-management modules; Facilities, Reservations and Complaints open their implemented modules. Students submit and track their own complaints, Faculty process assigned complaints, and Admin manages the priority queue and lifecycle. Signing out clears the session and returns to `LoginForm`. Modules scheduled for Phases 10–13 still open honest placeholders naming their phase and planned capabilities.

See [docs/SETUP.md](docs/SETUP.md) for full instructions and troubleshooting.

Demo accounts (seeded in Phase 4, used by the login form; do not reuse in production):

| Role | Username | Password |
|---|---|---|
| Admin | `admin` | `Admin@123` |
| Faculty | `faculty1` | `Faculty@123` |
| Student | `student1` | `Student@123` |

Passwords are stored as salted PBKDF2 hashes, never as plain text.

## Working rules

1. **Follow the phase order.** Do not start a phase until the previous one builds, passes tests and is reviewed.
2. **One source of truth per entity.** Indexes store IDs/references, never conflicting copies.
3. **Layers stay separate.** Forms never parse data files or run algorithms; services never touch controls.
4. **Validate before saving.** Every mutation updates all affected indexes or rolls back.
5. **Commit working code.** Never merge a branch that does not compile.
6. **Document as you go.** Update the relevant `.md` file with any design or scope change.

## Academic integrity

All required data structures and algorithms must be written by the team. AI assistants may be used for guidance, review and boilerplate UI, but every member must be able to explain the code they submit and its complexity. See [docs/TEAM.md](docs/TEAM.md) and [AGENTS.md](AGENTS.md).

## Source documents

- `CampusConnect_Complete_Implementation_Blueprint.docx` — **authoritative scope and phase guide**
- `CampusConnect_DSA_Project_Proposal.docx` — original proposal (superseded where it conflicts)
