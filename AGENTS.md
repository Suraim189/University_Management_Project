# AGENTS.md

Instructions for AI coding assistants (and humans acting as one) working on CampusConnect. Read this file, then the blueprint `CampusConnect_Complete_Implementation_Blueprint.docx`, before proposing or writing code.

## Repository state

- **Phases 1–3 are implemented:** solution/project skeleton, startup form, all entity models/enums, validation helper, the full custom DSA library and 83 xUnit tests.
- **Phase 4 is implemented:** text file storage (`DataAccess/`), RFC 4180-safe reader/writer, atomic writes + `.bak`, startup loading (`Program.cs`), seed `Data/*.txt` and 37 more tests.
- **Phase 5 is implemented:** PBKDF2 `PasswordHasher`, `AuthenticationService`/`LoginSession`/`AuthorizationService`, `LoginForm`, login activity logging and 55 more tests.
- **Phase 6 is implemented:** `Forms/UI/` custom design system, redesigned `LoginForm`, role-aware `MainDashboard` shell, `DashboardService`/`DashboardSummary`, `DashboardHomeView`, `ModulePlaceholderView` and 11 more tests. Temporary `SessionForm` was removed.
- **Phase 7 is implemented:** `StudentService`, `FacultyService`, `DepartmentService`, typed duplicate/conflict/not-found exceptions, `ActivityLogger`, expanded people/department indexes in `CampusDataStore`, real `StudentForm`/`FacultyForm`/`DepartmentForm` (including department membership views) wired into `MainDashboard`, and 48 more tests (234 total).
- **Phase 8 is implemented:** `FacilityService` and `ReservationService` (Facility CRUD, FCFS waiting queue and promotion with revalidation, Admin conflict override with logged reason, safe stack-based undo, reservation start-time views), expanded facility/reservation indexes in `CampusDataStore`, batched `ActivityLogger`, real `FacilityForm`/`ReservationForm` wired into `MainDashboard`, and 38 more tests (272 total).
- **Phase 9 is implemented and awaiting gate sign-off:** `ComplaintService`, complaint DTOs, role-aware `ComplaintForm`, Student submission/tracking, Faculty assigned-work processing, Admin priority/assignment/lifecycle controls, deterministic custom max-heap triage, persistence rollback and activity logging are wired into `MainDashboard`. The Windows build is clean and all 272 existing tests pass; a manual UI smoke test and dedicated Phase 9 service tests remain.
- `dotnet build` and native Windows `dotnet test` succeed (272/272).
- Complete the **Phase 9 gate review** in [ROADMAP.md](ROADMAP.md), then continue with Phase 10 (events & registrations).
- Do not invent existing files or commands. If a dependency file is missing, ask for it or generate it explicitly as part of the requested task.

## Source of truth

Priority order when documents conflict:

1. `CampusConnect_Complete_Implementation_Blueprint.docx` (scope, phases, architecture)
2. This repository's `.md` files (agreed distillation)
3. `CampusConnect_DSA_Project_Proposal.docx` (older; C++/Qt is superseded)

If a requested change contradicts the blueprint, say so, explain the impact, and ask for approval before proceeding.

## Non-negotiable engineering rules

1. **C# + Windows Forms (.NET)** — not C++, not Qt, not WPF unless the team approves a decision record.
2. **Layered architecture.** Forms → Services → DataStructures/Algorithms + DataAccess → Models. No layer skipping.
3. **Hand-write all required DSA.** Never use `List<T>`, `LinkedList<T>`, `Stack<T>`, `Queue<T>`, `Dictionary<TKey,TValue>`, `SortedDictionary<TKey,TValue>`, `PriorityQueue<T>`, `HashSet<T>`, `SortedSet<T>`, LINQ `OrderBy`, `Sort()`, `Array.Sort()` or `Array.BinarySearch` to implement required structures/algorithms.
4. **One authoritative collection per entity.** Indexes hold IDs/references. Update every index on every mutation or roll back.
5. **Persist via the DataAccess layer only.** RFC 4180-safe comma-separated text, atomic writes. Forms never touch files.
6. **Services enforce authorization and validation.** Forms may hide controls, but that is not security.
7. **No `MessageBox` in services, no algorithms in forms.**
8. **Passwords are PBKDF2 hashes**, never plain text.
9. **Complete, compilable code** with exact file paths and namespaces. No pseudocode unless explicitly requested.
10. **Phase gating.** Do not jump ahead. Finish the current phase, make it build, test it, then stop for review.

## Workflow for every task

1. Restate the task and which phase it belongs to.
2. List files to create/modify and their layer/namespace.
3. Check for missing dependencies; ask instead of guessing.
4. Implement only the requested scope.
5. Add input validation, error handling and edge cases.
6. Add or update tests for DSA/services.
7. Run build/tests if possible and report exact results.
8. Provide a short demo/test procedure with expected output.
9. Update affected documentation (`DATA_MODEL.md`, `DSA_GUIDE.md`, `ARCHITECTURE.md`, `ROADMAP.md`, `docs/PHASE_LOG.md`).
10. State any limitation or deviation explicitly.

## Coding conventions

- Root namespace `CampusConnect`; folders map to `CampusConnect.Forms`, `.Models`, `.DataStructures`, `.Algorithms`, `.Services`, `.DataAccess`, `.Utilities`.
- Nullable reference types enabled; no suppressed warnings without a comment.
- `sealed` concrete DSA classes; explicit access modifiers; guard clauses.
- Enums instead of magic strings for roles/statuses.
- ISO 8601 dates with `InvariantCulture`.
- Document complexity on public DSA methods.
- Return safe copies/read-only views, never internal nodes or mutable arrays.
- Keep interfaces small and stable; coordinate shared model changes with the team.

### Beginner-friendly code rules (mandatory for AI-generated code)

These rules override the urge to write short or clever code. CampusConnect is a course project that every teammate must be able to explain in the viva.

1. **Clarity over cleverness.** Write code a first-year student can trace line by line. Prefer explicit `for` loops and `if` statements over one-liners, nested ternaries, LINQ, recursion tricks or reflection.
2. **Write more lines, not denser lines.** Put one statement per line. Split methods that grow past about 40 lines into small helpers with plain names (`LoadUsers`, `ParseRow`, `AddRange`).
3. **Name things fully.** Use descriptive English names; avoid abbreviations except `Id`, `Csv` and similar. Use explicit types (`User user = ...`) instead of `var` in teaching code.
4. **Explain the non-obvious.** Every public class and method gets an XML doc comment. Add a short comment above escaping, date parsing, atomic writes, index rebuilds and any bit of syntax a beginner may not know the first time it appears in a file. Comments explain *why*, not "increment i".
5. **Keep control flow flat.** Use guard clauses at the top of a method, prefer `continue` in row loops, and avoid more than three levels of nesting.
6. **Do not invent abstractions.** No generic base classes, interfaces, delegates, extension methods or factories unless the blueprint asks for them or they remove real duplication. Two similar simple methods are better than one hard-to-read clever one.
7. **No magic values.** Repeated values (file names, headers, formats, limits) live in named constants. In a short text-file reader, literal column indexes are acceptable when the header array is right above the code.
8. **Fail loudly and clearly.** Error messages say what failed, which file/field/value was involved, and what the user or developer can do. Catch only expected exception types; clean up in `finally`; never swallow an error silently.
9. **Readable tests.** Use Arrange–Act–Assert with a blank line between parts. One behaviour per test. Name tests `Thing_Scenario_ExpectedResult`. Test names and failure messages must be understandable without reading the production code.
10. **Use the project's custom structures.** Even when a built-in collection looks simpler, use `CustomLinkedList<T>`, `CustomHashTable<,>` and friends for project data. Built-ins are only allowed for plumbing as described in [DSA_GUIDE.md](DSA_GUIDE.md).
11. **Teach the language.** When introducing a C# feature that has not appeared in the project yet (pattern matching, `File.Replace`, tuple deconstruction, etc.), add a one-line comment or a short note in the phase log explaining it.

If a rule conflicts with making something work, prefer the readable solution and record the trade-off in [docs/PHASE_LOG.md](docs/PHASE_LOG.md).

## Build/test commands

Use exactly these once the solution exists (do not assume alternatives):

```powershell
dotnet restore
dotnet build
dotnet test
dotnet run --project CampusConnect
```

If a command does not exist yet, say so rather than inventing output.

## What not to do

- Do not create duplicate `Student`, `User`, `Reservation` or other models.
- Do not replace custom DSA with built-ins "for simplicity".
- Do not rewrite unrelated files or reformat the whole repo.
- Do not create a second architecture or move files without a decision record.
- Do not commit data files containing personal/test records, secrets or build output.
- Do not claim tests pass unless you actually ran them.
- Do not silently omit requirements; list gaps.

## Definition of done

Code compiles, tests pass, edge cases handled, no prohibited built-ins, indexes/persistence consistent, docs updated, and the change is reviewable by a teammate. If you cannot verify something, say so explicitly.

## Useful context files

- [ARCHITECTURE.md](ARCHITECTURE.md) — layers, folders, flows
- [DATA_MODEL.md](DATA_MODEL.md) — entities, enums, text file schema
- [DSA_GUIDE.md](DSA_GUIDE.md) — APIs, complexities, rules
- [MODULES.md](MODULES.md) — workflows and business rules
- [ROADMAP.md](ROADMAP.md) — phase plan and gates
- [TESTING.md](TESTING.md) — test matrix
- [CONTRIBUTING.md](CONTRIBUTING.md) — workflow and standards
- [docs/AI_WORKFLOW.md](docs/AI_WORKFLOW.md) — ready-to-use prompt templates
