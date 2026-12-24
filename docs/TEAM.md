# Team & Ownership

## Members

| Member | Roll no. | Primary ownership |
|---|---|---|
| M. Umair | 1187 | Models & people management; Linked List, BST, Hash Table; Student/Faculty/Department forms |
| Suraim | 1201 | Stack, Queue, Heap; Reservation, Complaint and Event modules |
| Zain Ali | 1214 | Graph, DFS, Dijkstra, Prim; Campus Navigation; file/startup integration and dashboard support |

Everyone shares architecture, integration, testing, documentation and viva preparation.

## Ownership matrix

| Area | Lead | Reviewers |
|---|---|---|
| Models, enums, validation | M. Umair | Suraim, Zain Ali |
| LinkedList, BST, HashTable | M. Umair | Suraim |
| Stack, Queue, Heap | Suraim | Zain Ali |
| Graph, DFS, Dijkstra, Prim | Zain Ali | M. Umair |
| Searching & sorting algorithms | Shared | All |
| text-file repositories, FileManager, startup loading | Zain Ali | M. Umair |
| Authentication & LoginForm | TBD (Phase 5) | All |
| Dashboard shell | Zain Ali | Suraim |
| Students/Faculty/Departments | M. Umair | Suraim |
| Facilities & Reservations | Suraim | Zain Ali |
| Complaints | Suraim | M. Umair |
| Events & Registrations | Suraim | Zain Ali |
| Campus Navigation | Zain Ali | M. Umair |
| Undo/redo & activity | TBD (Phase 12) | All |
| Reports & DSA Lab | TBD (Phase 13) | All |
| Integration & release testing | All | All |
| Documentation & demo | All | All |

Fill TBDs at the Phase 1 kickoff and update [ROADMAP.md](../ROADMAP.md).

## Shared model rule

All three members must review any change to a shared model (`User`, `Student`, `Faculty`, `Department`, `Facility`, `Reservation`, `Complaint`, `Event`, `EventRegistration`, `Activity`, `CampusLocation`, `CampusEdge`) **before** it is merged. No one creates a private duplicate.

The lead for a phase opens the PR; at least one other member reviews it. The designated **merge approver** merges to `main`.

## Roles to assign in Phase 1

| Role | Responsibility | Assigned to |
|---|---|---|
| Merge approver | Final merge to `main`, scope/architecture tie-breaker | TBD |
| Repository owner | Branch protection, releases, backup | TBD |
| Test coordinator | Keeps `TESTING.md` and test data current | TBD |
| Documentation coordinator | Keeps `.md` files and phase log current | TBD |
| Demo lead | Rehearses and runs the final demo | TBD |

## Communication

- Agree a fixed weekly sync plus an async channel for blockers.
- Report blockers within one day; do not stall silently.
- Every phase gate needs all three members' review before the next phase starts.
- Decisions that affect everyone go into [DECISIONS.md](DECISIONS.md), not just chat.
- Keep commits small and messages meaningful so others can follow the work.

## Viva preparation

Each member must be able to explain:

1. The overall architecture and data flow (login → service → index → .txt files).
2. Their owned structures/algorithms, complexities and edge cases.
3. How their module connects to at least two other modules.
4. One hard bug they fixed and how they diagnosed it.
5. Where the custom DSA is used in the live application (not just the lab).

Prepare a personal 2-minute explanation of your area and a 5-minute end-to-end walkthrough as a team.

## Handover checklist

When handing off a phase or task:

- [ ] Branch and commit hash shared.
- [ ] Files added/changed listed.
- [ ] Build/test commands and results (exact) shared.
- [ ] Known issues and limitations listed.
- [ ] Relevant docs and [PHASE_LOG.md](PHASE_LOG.md) updated.
- [ ] Next step agreed.

## Conflict resolution

1. Discuss with evidence (requirements, blueprint, tests).
2. If unresolved, the merge approver decides and records the decision.
3. If it changes scope or architecture, write an ADR and notify everyone.
4. Never leave `main` broken while a disagreement is open — revert to the last good commit if needed.
