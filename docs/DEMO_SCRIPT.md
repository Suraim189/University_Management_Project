# Final Demonstration Script

A rehearsed, ~15-minute end-to-end demo that proves every required topic. Rehearse on the presentation machine with the seeded `Data/` folder.

## Before the demo

- [ ] Build and run on the presentation laptop.
- [ ] Seed data loaded (`git checkout -- Data/` or copy the backup).
- [ ] Demo accounts verified: admin / faculty1 / student1.
- [ ] Campus graph has a known multi-hop shortest path and an unreachable pair.
- [ ] Complaints cover all four priorities, including an equal-priority tie.
- [ ] An event and a facility are ready to fill to capacity.
- [ ] Backup build + data folder on a USB drive.
- [ ] Close unrelated apps; set display scaling so dialog text is readable.

## Script

### 1. Login and roles (1 min)
- Launch → LoginForm.
- Show a failed login (generic error), then log in as **Admin**.
- Point out the role-aware sidebar and live dashboard counts.
- **Talking point:** credentials are PBKDF2 hashes; roles are enforced in services, not just hidden buttons.

### 2. People management (2 min)
- Add a student; show duplicate-ID/email rejection.
- Switch to **Students**, search by registration number.
- **Talking point:** hash table O(1) average lookup.
- Show the sorted view.
- **Talking point:** BST / custom sort, not `OrderBy`.
- Add a faculty member and view the department members.

### 3. Reservations and waitlist (2 min)
- Create a confirmed reservation for a facility.
- Attempt an overlapping booking → rejected, offered waitlist.
- Add a second waitlisted request to show FCFS order.
- Cancel the confirmed booking → earliest waitlisted request is promoted.
- **Talking point:** queue (FIFO), overlap rule, re-validation before promotion.

### 4. Complaints by priority (2 min)
- Submit complaints with Low, High and Critical priority (and two equal-priority ones).
- Open the admin triage view; show the max heap ordering.
- **Talking point:** stable tie-break by timestamp, then sequence; resolved items leave the heap.
- Assign and resolve the top complaint; refresh and show the next one.

### 5. Events and capacity (1.5 min)
- Create/serve an event with capacity 2.
- Register two students successfully; the third goes to the waiting list.
- Cancel one registration → the waitlisted student is promoted.
- Show a ranking if scores exist.
- **Talking point:** duplicate prevention, capacity rule, FCFS queue.

### 6. Campus navigation (2 min)
- Select source and destination; run Dijkstra → path + total distance.
- Run DFS → reachable locations (including a cycle, if present).
- Run Prim → MST (or forest) and total weight.
- Select an unreachable pair → clear "no route" message.
- **Talking point:** adjacency list, min heap inside Dijkstra, non-negative weights.

### 7. Undo / redo and activity (1 min)
- Perform a supported update (e.g., rename a pending reservation or edit a student).
- Undo → original value restored; redo → change reapplied.
- Open the activity history and show the audit trail.
- **Talking point:** custom stacks; new action clears redo; only reversible actions are offered.

### 8. Reports and DSA Lab (1.5 min)
- Open Reports: student/faculty counts, facility usage, complaint stats, event participation.
- Open DSA Lab: demonstrate linked list, stack, queue, BST traversal, heap extract, hash collision chain.
- **Talking point:** every required structure and algorithm is visible and used in the real app.

### 9. Persistence (1 min)
- Log out, close the app, reopen.
- Log in and show that data survived and indexes rebuilt.
- **Talking point:** text-file round-trip with escaping, atomic writes, startup index rebuild.

## Fallback plan

| Problem | Fallback |
|---|---|
| App won't start on the demo machine | Run the backup build from USB; if needed, demo from the dev machine |
| Data file corrupted | Restore `Data/` from the backup and restart |
| A live operation fails | Explain the expected behavior, show the passing test/known-good screenshot |
| Projector/UI scaling issue | Increase font size, maximize window, use the grid views |
| Running out of time | Prioritize steps 1, 3, 4, 6, 9 (roles, queue, heap, graph, persistence) |

## Likely questions

- **Why this structure here?** Point to the module's DSA row in [DSA_GUIDE.md](../DSA_GUIDE.md) and the complexity.
- **What is the worst case?** BST O(n) when skewed; hash table O(n) per bucket; quicksort O(n²); Dijkstra with a binary heap O((V+E) log V).
- **How do you keep indexes consistent?** One authoritative list; all indexes updated in the service mutation or rolled back.
- **How are passwords stored?** PBKDF2 with per-user salt; never plain text.
- **What is out of scope?** Multi-user/network, database, real map data, advanced self-balancing trees.
- **What would you improve?** AVL/red-black tree, transactions, async loading, better test coverage.
