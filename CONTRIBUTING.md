# Contributing

Team workflow for CampusConnect. The goal is simple: keep `main` buildable, keep the architecture clean, and keep every member able to explain the code.

## One-time setup

1. Install the toolchain in [docs/SETUP.md](docs/SETUP.md).
2. Clone the repository and verify `dotnet build` succeeds.
3. Read [ARCHITECTURE.md](ARCHITECTURE.md), [DATA_MODEL.md](DATA_MODEL.md) and [DSA_GUIDE.md](DSA_GUIDE.md) before coding.
4. Confirm your Git name/email:

```bash
git config user.name "Your Name"
git config user.email "you@example.com"
```

## Branching

- `main` is protected and always buildable.
- One working branch per member per task:
  `feature/<member>-<short-topic>` (e.g., `feature/suraim-complaint-heap`)
- Keep branches short-lived; merge early and often through reviewed pull requests.
- Never commit directly to `main`.
- Rebase or merge `main` into your branch before opening a PR to resolve conflicts locally.

## Commits

Use Conventional Commits:

```text
<type>(<scope>): <short summary>
```

Types: `feat`, `fix`, `refactor`, `test`, `docs`, `chore`, `build`.
Scopes: `linked-list`, `stack`, `queue`, `bst`, `heap`, `hash-table`, `graph`, `students`, `reservations`, `complaints`, `events`, `navigation`, `reports`, `undo`, `storage`, `ui`, `docs`.

Examples:

```text
feat(hash-table): add separate chaining and rehash
fix(reservations): promote earliest waitlisted request
test(dijkstra): cover unreachable destination
docs(architecture): document index synchronization
```

Rules:
- One logical change per commit; commit working code.
- Reference the phase in the body when useful (`Phase 8`).
- Do not commit commented-out code, debug output or secrets.

## Pull request checklist

Before requesting review:

- [ ] Solution builds with zero errors.
- [ ] `dotnet test` passes (once tests exist).
- [ ] No prohibited built-in collection or library sort/search was introduced.
- [ ] Layers respected (no comma-separated text parsing in Forms, no `MessageBox` in Services).
- [ ] Models are reused, not duplicated.
- [ ] Indexes and persistence updated for every mutation.
- [ ] Input validation and edge cases handled.
- [ ] Relevant `.md` file updated for design/scope changes.
- [ ] No personal test data committed in `Data/`.

PR description must state: what changed, why, files touched, how tested, and any limitation. At least one teammate must review and approve. The designated merge approver (see [docs/TEAM.md](docs/TEAM.md)) merges.

## Coding standards

- C# naming: `PascalCase` for types/methods/properties, `camelCase` for parameters/locals, `_camelCase` for private fields.
- One public type per file; file name matches the type.
- Enable nullable reference types; fix warnings rather than suppress them.
- Prefer `sealed` for concrete DSA classes unless inheritance is needed.
- Explicit access modifiers everywhere.
- Guard clauses at the top of public methods; throw meaningful exceptions.
- XML comments on public DSA/algorithm members and non-obvious logic.
- Dates: parse/format with `CultureInfo.InvariantCulture` and ISO 8601.
- No magic strings for roles/statuses — use enums.
- Keep methods focused; if it needs a scroll, split it.

## DSA rules (must pass review)

- Implement the required structures yourself. No `List<T>`, `LinkedList<T>`, `Stack<T>`, `Queue<T>`, `Dictionary<,>`, `SortedDictionary<,>`, `PriorityQueue<T>`, `HashSet<T>`, LINQ `OrderBy`, `Sort()`, `Array.Sort()`, `Array.BinarySearch`.
- Arrays, nodes, buckets and adjacency lists are hand-built.
- Do not expose internal nodes/arrays; return copies or read-only views.
- Document complexity for each public operation.
- Add tests for empty/single/duplicate/boundary cases.
- If you believe a built-in is unavoidable, ask the team first; record the exception in [docs/DECISIONS.md](docs/DECISIONS.md).

## Layering rules

| Layer | Allowed | Forbidden |
|---|---|---|
| Forms | controls, service calls, result display | algorithms, comma-separated text parsing, direct repositories |
| Services | validation, authorization, indexes, orchestration | `MessageBox`, control references |
| DataAccess | text-file read/write, atomic file ops | business rules |
| DataStructures | generic structures | WinForms/business types |
| Models | plain data | services/forms/UI |

## Data files

- `Data/*.txt` seed files are committed so everyone runs the same demo data.
- Runtime testing will modify them. Before committing, restore the seed:
  `git checkout -- Data/`
- If you intentionally change the seed, do it in a dedicated `chore(data): ...` commit and mention it in the PR.
- Never commit `.tmp`, `.bak`, logs, local databases or credentials.

## Documentation

Update docs in the **same PR** as the code when you change:

| Change | Update |
|---|---|
| Model fields, enums, file columns | [DATA_MODEL.md](DATA_MODEL.md) |
| Layers, folders, namespaces, flows | [ARCHITECTURE.md](ARCHITECTURE.md) |
| DSA API, complexity, edge cases | [DSA_GUIDE.md](DSA_GUIDE.md) |
| Feature rules, screens, workflows | [MODULES.md](MODULES.md) |
| Phase status, scope | [ROADMAP.md](ROADMAP.md), [docs/PHASE_LOG.md](docs/PHASE_LOG.md) |
| Architecture decision | [docs/DECISIONS.md](docs/DECISIONS.md) |
| Test coverage/cases | [TESTING.md](TESTING.md) |
| Setup/build steps | [docs/SETUP.md](docs/SETUP.md) |

## Definition of done

A task is done when it builds, tests pass, edge cases are handled, docs are updated, and a teammate has reviewed it. "Works on my machine" is not done.

## Escalation

- **Merge conflicts / architecture disagreement:** raise in the team chat; the merge approver decides after discussion and records the decision.
- **Blocked > 1 day:** tell the team instead of silently stalling.
- **Scope change:** propose it, get approval from all three members, record it in `DECISIONS.md`, then update the roadmap.

## Handover

Before a phase handover, provide: branch/commit, files added/changed, tests run and results, known issues, and updated docs. Keep the phase log current so anyone can resume work.
