# Setup & Run Guide

CampusConnect is a Windows Forms desktop application. Development is expected on Windows with Visual Studio; building on Linux/macOS is not supported by WinForms.

## Prerequisites

| Tool | Version | Notes |
|---|---|---|
| Windows | 10/11 | WinForms target |
| Visual Studio 2022+ | with **.NET desktop development** workload | Recommended IDE |
| .NET SDK | 8.0 LTS (confirmed) | Confirm target in [DECISIONS.md](DECISIONS.md) |
| Git | any recent | Version control |
| (optional) VS Code | latest | With C# Dev Kit |

Confirm the target framework with the team before Phase 1 and use the same target on every machine.

## Clone

```powershell
git clone <repository-url>
cd University_Management_Project
```

## Open / build

### Visual Studio

1. Open `CampusConnect.sln` (created in Phase 1).
2. Set `CampusConnect` as the startup project.
3. Build → Build Solution (`Ctrl+Shift+B`).
4. Run (`F5`).

### CLI

```powershell
dotnet restore
dotnet build
dotnet run --project CampusConnect
```

Expected result (Phase 9 implementation): `LoginForm` appears. Sign in with a demo account below; successful login opens the role-aware `MainDashboard` with live counts and recent activity. Students, Faculty and Departments open the real Phase 7 modules. Facilities and Reservations open the Phase 8 management/booking modules. Complaints opens the Phase 9 role-aware desk: Students submit/track their own complaints, Faculty process assigned complaints, and Admin uses the priority queue and lifecycle controls. Modules planned for Phases 10–13 show honest placeholders. Signing out returns to `LoginForm`.

## Tests

```powershell
dotnet test
```

The test project (`CampusConnect.Tests`) contains model/validation tests (Phase 2), DSA tests (Phase 3), text-storage tests (Phase 4), authentication/authorization tests (Phase 5), dashboard service tests (Phase 6), people/department service tests (Phase 7) and facility/reservation service tests (Phase 8) — **272 tests** in total. Native Windows execution currently passes 272/272. Dedicated Phase 9 complaint-service tests remain part of the Phase 9 gate.

## Data files

- Source files live in `CampusConnect/Data/*.txt`; the project copies them next to the executable (`bin/.../Data/`).
- The app uses `Path.Combine(AppContext.BaseDirectory, "Data")` at startup.
- Seed data is committed (see [SEED_DATA.md](SEED_DATA.md) for the contents and demo accounts).
- Every data file uses the `.txt` extension and stores UTF-8 comma-separated rows with RFC 4180-style quoting and escaping.
- The app creates missing folders/files with header rows on first run.
- Saves are atomic: `file.tmp` → flush → replace, keeping the previous file as `file.bak`.
- To reset local test data to the committed seed:

```powershell
git checkout -- CampusConnect/Data/
```

- Back up or copy `CampusConnect/Data/` before destructive demo tests.

## Demo credentials

Used by the login form (hashes seeded in Phase 4); documented in [README.md](../README.md#quick-start).

| Role | Username | Password |
|---|---|---|
| Admin | `admin` | `Admin@123` |
| Faculty | `faculty1` | `Faculty@123` |
| Student | `student1` | `Student@123` |

Change these for any non-demo use. They are stored as PBKDF2 hashes.

## First-run checklist (through Phase 9)

- [ ] `dotnet build` succeeds with 0 errors.
- [ ] Application launches to the split-screen `LoginForm`.
- [ ] `Data/` exists and seed files load.
- [ ] Login works for all three demo roles; wrong password and inactive users are rejected with one generic message; logout returns to login.
- [ ] Admin sidebar shows all entries; Faculty hides Facilities; Student hides Students, Faculty, Departments, Facilities and Reports.
- [ ] Dashboard counts match the data and Recent activity lists newest first; Refresh reloads them.
- [ ] Admin can add/edit/deactivate/delete students, faculty and departments; Faculty sees read-only directories and department membership; validation and duplicate/conflict errors are clear.
- [ ] Department membership shows separate Students/Faculty lists and empty-state messaging; blocked deletes explain why.
- [ ] Admin can add, edit, activate/deactivate and safely delete facilities; duplicate names, missing locations and non-positive capacities show clear validation messages, and facilities with any reservation cannot be deleted.
- [ ] All roles can request future reservations; overlapping Confirmed bookings are rejected, waitlist requests appear in FCFS order, cancelling a Confirmed booking promotes the earliest eligible request, and Admin override requires/logs a reason.
- [ ] Safe undo works for a cancellation with no promotion and for deleting a Waitlisted request, and refuses actions that would conflict or book an inactive facility.
- [ ] Student can submit a complaint and sees only their own records; new rows are Medium/Open/unassigned.
- [ ] Admin triage shows unassigned Open complaints by priority, then earlier creation time and lower complaint ID; Admin can assign an active Faculty member and change priority.
- [ ] Assigned Faculty sees only assigned work, can start then resolve it with a required note; Admin can close a resolved complaint.
- [ ] Modules scheduled for Phases 10–13 open placeholders naming their planned phase and capabilities.
- [ ] Restart preserves test changes.

## Troubleshooting

| Symptom | Likely cause | Fix |
|---|---|---|
| `NETSDK1100` / Windows targeting error | Building on non-Windows | Use Windows, or enable Windows targeting only for compilation experiments (not for running) |
| Missing workload | .NET desktop workload not installed | Visual Studio Installer → add **.NET desktop development** |
| `dotnet` not recognized | SDK not on PATH | Reinstall SDK, reopen terminal |
| Designer fails to load a form | Build errors or partial classes mismatch | Build first; check `.Designer.cs` and constructor |
| Data not persisting | Wrong working directory / file path | Resolve `Data/` relative to the executable in Phase 4; verify write permissions |
| .txt parse exception | Unescaped comma/quote/newline | Use the escaping-aware writer; validate with a round-trip test |
| Login fails for seed account | Hash/salt mismatch or user not seeded | Regenerate seed hashes with the same PBKDF2 settings |
| Tests can't reference WinForms project | Target framework mismatch | Reference a `net8.0-windows` test project or extract `CampusConnect.Core` (record decision) |

## Presentation machine

Before the final demo:

1. Build and run on the presentation laptop, not just a dev machine.
2. Confirm the .NET desktop runtime/SDK is installed.
3. Copy the seeded `Data/` folder.
4. Run the [demo script](DEMO_SCRIPT.md) end to end.
5. Keep a backup build and data folder on a USB drive.
