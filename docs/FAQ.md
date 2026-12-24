# FAQ

### Is the project C++/Qt or C# WinForms?
C# WinForms. The original proposal said C++/Qt, but the implementation blueprint supersedes it. See [ADR-001](DECISIONS.md#adr-001--c-windows-forms-over-c-qt).

### Can we use `List<T>` or `Dictionary<,>` to save time?
No, not for the required data structures or algorithms. They must be hand-written and demonstrable. Built-ins are allowed only for non-DSA plumbing and only with team approval recorded in [DECISIONS.md](DECISIONS.md).

### Can we use LINQ or `Array.Sort()` for reports?
No. Reports must use the custom sorting/searching algorithms (or BST traversal) so the required topics are genuinely used. LINQ is fine for unrelated UI conveniences, never for required operations.

### Where is data stored? Can we switch to a database?
One `.txt` text file per entity in `Data/`. A database is out of scope (`ADR-002`). Plain text keeps the project inspectable and matches the blueprint.

### How do I reset the demo data?
```bash
git checkout -- Data/
```
Or restore your backup of `Data/`. See [SETUP.md](SETUP.md#data-files).

### Why did my changes disappear after restart?
Likely a write failure, wrong working directory, or missing save call. Check that the service persists after mutation and that `Data/` resolves to a writable location. See [ARCHITECTURE.md](../ARCHITECTURE.md#persistence).

### Can multiple users use it at the same time?
No. It is a single-computer desktop app; concurrent editing and networking are out of scope (`ADR-002`). Roles are still enforced.

### Which operations support undo/redo?
Only the explicitly registered reversible actions — typically add/update/delete of people, facilities and pending reservations, and safe cancellations. Never claim support for an action without a tested inverse. See [MODULES.md](../MODULES.md#8-undo-redo--activity-history).

### Why is there a separate test project?
To test DSA and services automatically without clicking through the UI. If referencing WinForms causes trouble, extract a `CampusConnect.Core` library (`ADR-010`).

### What if a built-in collection seems unavoidable?
Ask the team first. If approved, document the exception and the reason in [DECISIONS.md](DECISIONS.md). Do not silently use it.

### How do I add a new module?
1. Add entity/fields to [DATA_MODEL.md](../DATA_MODEL.md) and models.
2. Define the service contract and business rules in [MODULES.md](../MODULES.md).
3. Add repository read/write and seed data.
4. Build indexes/queues/heaps from records.
5. Add the form and dashboard navigation.
6. Add tests and update the roadmap/log.

### What are the demo credentials?
`admin` / `Admin@123`, `faculty1` / `Faculty@123`, `student1` / `Student@123` (seeded in Phase 5). They are demo-only; hashes are stored, not plain text.

### Can it run on Linux or macOS?
Not natively — WinForms is Windows-only. Development and demos require Windows.

### Do we need a real campus map?
No. Use sample locations with `X`/`Y` coordinates. The graph is the source of truth; drawing is optional.

### What happens if a text data file is missing or corrupt?
Missing files are created or treated as empty; malformed rows are skipped, counted and reported. The app must not crash. See [DATA_MODEL.md](../DATA_MODEL.md) and [TESTING.md](../TESTING.md#persistence-and-failure-cases).

### Why are there both a linked list and a hash table for the same records?
The linked list is the authoritative collection; the hash table is an index for fast lookup by ID. Indexes hold references/IDs, never duplicate records. See `ADR-006`.

### How are passwords reset?
There is no reset flow in scope. Regenerate the PBKDF2 hash with the same parameters and update the seed/user record.

### Can we use AI to write code?
Yes, for guidance, review and boilerplate, but never generate the whole app at once and never submit code you cannot explain. Follow [AI_WORKFLOW.md](AI_WORKFLOW.md) and [AGENTS.md](../AGENTS.md).

### Where do I record a decision or scope change?
[docs/DECISIONS.md](DECISIONS.md) for architecture decisions; [ROADMAP.md](../ROADMAP.md) and [docs/PHASE_LOG.md](PHASE_LOG.md) for progress/scope.
