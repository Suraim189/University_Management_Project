# Seed Data & Demo Accounts

The committed `.txt` text data files in `CampusConnect/Data/` are the demo data set. Each file stores UTF-8 comma-separated rows with RFC 4180-style quoting and escaping. They are copied next to the executable on build, so `CampusDataStore.Load` finds them at startup.

## Files

| File | Rows included |
|---|---|
| `users.txt` | 1 Admin, 1 Faculty, 1 Student account with PBKDF2 hashes |
| `students.txt` | 1 student (`STU-0001`) |
| `faculty.txt` | 1 faculty member (`FAC-0001`) |
| `departments.txt` | 2 departments (`DEP-0001`, `DEP-0002`) |
| `facilities.txt` | 3 active facilities |
| `reservations.txt` | 1 confirmed reservation |
| `complaints.txt` | 2 complaints (one with a comma in the description, one assigned) |
| `events.txt` | 1 published event |
| `event_registrations.txt` | 1 registered student |
| `activities.txt` | 1 login activity |
| `campus_locations.txt` | 2 locations with coordinates |
| `campus_edges.txt` | 1 walkway edge of 120.5 metres |

Total: **19 records** loaded at startup.

Phase 7 uses the seeded `users.txt`, `students.txt`, `faculty.txt` and `departments.txt` records for the people and department modules. Adding, editing, deactivating or deleting people/departments writes back to those files plus `activities.txt`; restore the full seed set with `git checkout -- CampusConnect/Data/`. Student and faculty active status is read from `users.txt` (`IsActive`).

Phase 8 uses the seeded `facilities.txt` (`FCL-0001`–`FCL-0003`), `campus_locations.txt` and `reservations.txt` (`RSV-0001`, Confirmed) records for facility management and reservations. Facility edits write `facilities.txt`; booking, cancellation, waitlist and undo changes write `reservations.txt`; both append audit rows to `activities.txt`. The seeded reservation is in the past relative to the current clock, so new requests must use future start/end times. Restore runtime data with `git checkout -- CampusConnect/Data/`.

## Demo credentials

`LoginForm` signs in with these accounts. The hashes below were generated with PBKDF2-HMAC-SHA256, 100,000 iterations, a random 16-byte salt and a 32-byte key, stored as `iterations.salt.hash`. Successful logins append `Login` rows to the runtime `activities.txt`.

| Role | Username | Password |
|---|---|---|
| Admin | `admin` | `Admin@123` |
| Faculty | `faculty1` | `Faculty@123` |
| Student | `student1` | `Student@123` |

These are demo-only credentials. Change them for any real deployment. `AuthenticationServiceTests.SeedData_AllDemoAccounts_CanLogin` verifies all three committed hashes.

## How seed loading works

1. `Program.Main` calls `CampusDataStore.Load(dataFolder)`.
2. `EnsureDataFiles` creates the folder and any missing `.txt` file with only its header row.
3. Existing files are never overwritten by startup.
4. Broken rows are skipped and counted; broken comma-separated text is reported in `Warnings`.

## Reset local test data

From the repository root:

```powershell
git checkout -- CampusConnect/Data/
```

Then rebuild or run again. Runtime `.bak` and `.tmp` files are ignored by Git.

## Adding a row manually

- Keep the exact header order shown in `CampusConnect/Data/*.txt`.
- Wrap any field containing `,`, `"`, CR or LF in double quotes and double embedded quotes.
- Use ISO dates `yyyy-MM-ddTHH:mm:ss`, `true`/`false` booleans and exact enum names.
- Leave `AssignedTo` empty when a complaint is unassigned.
