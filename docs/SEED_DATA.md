# Seed Data & Demo Accounts

The committed CSV files in `CampusConnect/Data/` are the demo data set. They are copied next to the executable on build, so `CampusDataStore.Load` finds them at startup.

## Files

| File | Rows included |
|---|---|
| `users.csv` | 1 Admin, 1 Faculty, 1 Student account with PBKDF2 hashes |
| `students.csv` | 1 student (`STU-0001`) |
| `faculty.csv` | 1 faculty member (`FAC-0001`) |
| `departments.csv` | 2 departments (`DEP-0001`, `DEP-0002`) |
| `facilities.csv` | 3 active facilities |
| `reservations.csv` | 1 confirmed reservation |
| `complaints.csv` | 2 complaints (one with a comma in the description, one assigned) |
| `events.csv` | 1 published event |
| `event_registrations.csv` | 1 registered student |
| `activities.csv` | 1 login activity |
| `campus_locations.csv` | 2 locations with coordinates |
| `campus_edges.csv` | 1 walkway edge of 120.5 metres |

Total: **19 records** loaded at startup.

## Demo credentials

The login form arrives in Phase 5. The hashes below were generated with PBKDF2-HMAC-SHA256, 100,000 iterations, a random 16-byte salt and a 32-byte key, stored as `iterations.salt.hash`.

| Role | Username | Password |
|---|---|---|
| Admin | `admin` | `Admin@123` |
| Faculty | `faculty1` | `Faculty@123` |
| Student | `student1` | `Student@123` |

These are demo-only credentials. Change them for any real deployment.

## How seed loading works

1. `Program.Main` calls `CampusDataStore.Load(dataFolder)`.
2. `EnsureDataFiles` creates the folder and any missing CSV with only its header row.
3. Existing files are never overwritten by startup.
4. Broken rows are skipped and counted; broken CSV text is reported in `Warnings`.

## Reset local test data

From the repository root:

```powershell
git checkout -- CampusConnect/Data/
```

Then rebuild or run again. Runtime `.bak` and `.tmp` files are ignored by Git.

## Adding a row manually

- Keep the exact header order shown in `CampusConnect/Data/*.csv`.
- Wrap any field containing `,`, `"`, CR or LF in double quotes and double embedded quotes.
- Use ISO dates `yyyy-MM-ddTHH:mm:ss`, `true`/`false` booleans and exact enum names.
- Leave `AssignedTo` empty when a complaint is unassigned.
