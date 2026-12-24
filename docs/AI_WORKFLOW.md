# Working with an AI Coding Assistant

The blueprint is designed to be fed to an AI assistant **one phase or one class at a time**. This file provides ready-to-use prompts and the context to attach.

## Ground rules

- Never ask for the whole application in one response.
- Always attach or paste the blueprint plus the relevant `.md` files.
- Ask for one task per prompt; review and test before continuing.
- Paste existing code instead of letting the assistant guess it.
- Reject any output that uses prohibited built-in collections for required DSA.
- Keep the assistant's output in the agreed layers and namespaces.
- Require **beginner-friendly code**: clear, explicit and a little longer instead of short and clever. See the mandatory rules in [AGENTS.md](../AGENTS.md#beginner-friendly-code-rules-mandatory-for-ai-generated-code).

## Beginner-friendly output rules

Paste these into any prompt, or refer to the section in `AGENTS.md`:

```text
Write code that a first-year student can trace line by line.
- Prefer explicit loops and if statements over one-liners, nested ternaries or LINQ.
- Use more lines when that makes each step readable; one statement per line.
- Split long methods into small helpers with plain English names (LoadUsers, ParseRow).
- Use explicit types and descriptive names. Avoid abbreviations.
- Add an XML doc comment on every public class/method and a short "why" comment on
  escaping, parsing, atomic writes and indexes. Explain new C# syntax the first time it appears.
- Keep nesting shallow with guard clauses and early continue.
- Do not invent generic base classes, interfaces, delegates or factories; simple duplicated
  code is acceptable for this course project.
- Error messages must say what failed, which file/field/value was involved and what to do next.
- Tests use Arrange-Act-Assert, one behaviour per test, and readable names like
  Method_Scenario_ExpectedResult.
- Custom DSA classes must still be used instead of built-in collections.
```

## Context pack for every request

```text
1. CampusConnect_Complete_Implementation_Blueprint.docx (or its relevant section)
2. AGENTS.md
3. ARCHITECTURE.md
4. DATA_MODEL.md (if models/data are involved)
5. DSA_GUIDE.md (if structures/algorithms are involved)
6. Current phase entry from ROADMAP.md
7. Existing files relevant to the task (full contents)
```

## Master instruction prompt

```text
You are the senior C# Windows Forms developer for our CampusConnect DSA project.
Follow the attached CampusConnect Implementation Blueprint as the source of truth.

Rules:
1. Use C# Windows Forms and the .NET target already selected in the project.
2. Follow the folder structure, models, architecture and phase order in the blueprint.
3. Implement required DSA manually. Do not replace them with List<T>, Dictionary<TKey,TValue>,
   Stack<T>, Queue<T>, LinkedList<T>, PriorityQueue<T>, LINQ sorting or built-in search methods.
4. Keep Forms, Models, DataStructures, Algorithms, Services and DataAccess separate.
5. Do not invent new model properties or rename agreed classes without explaining the change.
6. Provide complete compilable code, exact file paths, namespace declarations and required project references.
7. Explain where each file belongs and how it connects to existing files.
8. Include input validation, error handling and edge cases.
9. Include a small test/demo procedure and expected output for every class or feature.
10. Do not move to the next phase until the current phase builds and passes its tests.
11. If an existing file is needed but has not been provided, ask for it instead of guessing its contents.
12. Do not silently omit requirements. List any limitation before proposing a workaround.

Current phase/task: [INSERT PHASE AND TASK]
Existing files/code: [PASTE OR ATTACH RELEVANT FILES]

Now implement only this task.
```

## Prompt to request one class

```text
Implement [CLASS NAME] for CampusConnect.

Return:
- Purpose and responsibilities
- Exact file path and namespace
- Complete C# code (not pseudocode)
- Public methods and their time complexity
- How this class connects to existing classes
- At least five test cases, including edge cases
- Build/run instructions

Follow the blueprint and do not use prohibited built-in collections for core DSA.
```

## Prompt to review a completed phase

```text
Review the attached/current CampusConnect code against blueprint phase [NUMBER].

Do not rewrite everything immediately. First:
1. Identify missing requirements.
2. Identify compile errors and design inconsistencies.
3. Check prohibited built-in DSA usage.
4. Check data/index synchronization and edge cases.
5. Give a prioritized fix list with exact file names.

Then provide corrected complete files only for the issues we approve.
```

## Prompt to write tests

```text
Write tests for [CLASS/MODULE] in CampusConnect.Tests using xUnit.

Cover: empty, single item, duplicates, boundary values, invalid input, and [module-specific cases].
Do not change production code unless a test exposes a bug; if so, explain the bug and the smallest fix.

Return complete test files, exact paths and the command to run them.
```

## Prompt to verify data/index consistency

```text
Audit every mutation path for [ENTITY] in the current code.

For add, update and delete:
- Which authoritative collection is updated first?
- Which indexes (linked list, hash table, BST, heap, queue) are updated?
- What happens if validation or file persistence fails?
- Is the activity/undo action recorded consistently?

List gaps with file names and a minimal fix for each.
```

## Review checklist for AI output

- [ ] Complete files with correct paths/namespaces, no placeholders.
- [ ] Compiles (or exact errors reported).
- [ ] No prohibited built-ins for DSA.
- [ ] Layers respected; no UI in services, no algorithms in forms.
- [ ] Validation, authorization, error handling present.
- [ ] All indexes updated on mutation, rollback on failure.
- [ ] Edge cases covered and tests included.
- [ ] Code is beginner-friendly: explicit loops, clear names, small methods, helpful comments.
- [ ] Docs updated.
- [ ] Limitations stated honestly.

## Anti-patterns to reject

- "Here is the entire app" mega-answers.
- `List<T>`/`Dictionary<,>` hidden inside a "custom" structure.
- `OrderBy` used for report sorting.
- Services showing `MessageBox`.
- Forms reading/writing data files.
- Duplicate model definitions or renamed fields without approval.
- Silent data loss or swallowed exceptions.
- Claimed test results without running tests.

## Keep the phase log

After each AI-assisted task, record what was generated, what was changed, what was tested and what remains in [PHASE_LOG.md](PHASE_LOG.md). This is your audit trail for the viva and for teammates who pick up the work.
