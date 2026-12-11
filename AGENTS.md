# AGENTS.md

Instructions for AI coding assistants (and humans acting as one) working on CampusConnect. Read this file, then the blueprint `CampusConnect_Complete_Implementation_Blueprint.docx`, before proposing or writing code.

## Repository state

- **Phases 1–2 are implemented:** solution/project skeleton, startup form, all entity models/enums, validation helper and xUnit tests.
- `dotnet build` succeeds. `dotnet test` must run on Windows (the test project targets `net8.0-windows`).
- Implementation continues at **Phase 3 (custom DSA library)** in [ROADMAP.md](ROADMAP.md).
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
5. **Persist via the DataAccess layer only.** RFC 4180-safe CSV, atomic writes. Forms never touch files.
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
- [DATA_MODEL.md](DATA_MODEL.md) — entities, enums, CSV schema
- [DSA_GUIDE.md](DSA_GUIDE.md) — APIs, complexities, rules
- [MODULES.md](MODULES.md) — workflows and business rules
- [ROADMAP.md](ROADMAP.md) — phase plan and gates
- [TESTING.md](TESTING.md) — test matrix
- [CONTRIBUTING.md](CONTRIBUTING.md) — workflow and standards
- [docs/AI_WORKFLOW.md](docs/AI_WORKFLOW.md) — ready-to-use prompt templates
