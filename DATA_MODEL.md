# Data Model & Storage

All entities are plain C# classes in `CampusConnect.Models`. They have no UI or persistence logic. Persistence is one `.txt` text data file per entity under `Data/`. Each `.txt` file stores UTF-8 comma-separated rows with RFC 4180-style quoting; the helper class names `CsvText`, `CsvFile`, `CsvTable` and `CsvRow` refer to that format.

> Enum value names below are the baseline. Final values are frozen in Phase 2 and re-exported in seed data. If a value changes, update this document in the same commit.

## Entities

### `User` (base identity)

| Field | Type | Rules |
|---|---|---|
| `UserId` | `string` | Primary key, unique, stable |
| `Username` | `string` | Required, unique, 3–30 chars; looked up trimmed and case-insensitively |
| `PasswordHash` | `string` | Required, `iterations.salt.hash` (PBKDF2) |
| `Role` | `Role` | Required |
| `IsActive` | `bool` | Inactive users cannot log in |

`Username` uniqueness and lookup are case-insensitive after trimming (`UsernameNormalizer`, ADR-014); the stored spelling is kept for display.

### `Student : User`

| Field | Type | Rules |
|---|---|---|
| `RegistrationNo` | `string` | Required, unique, used as hash key |
| `FullName` | `string` | Required |
| `DepartmentId` | `string` | Must reference an existing department |
| `Semester` | `int` | 1–12 |
| `Email` | `string` | Required, valid format, unique |
| `Phone` | `string` | Optional, valid format |

### `Faculty : User`

| Field | Type | Rules |
|---|---|---|
| `FacultyId` | `string` | Required, unique |
| `FullName` | `string` | Required |
| `DepartmentId` | `string` | Must reference an existing department |
| `Designation` | `string` | e.g., Lecturer, Assistant Professor |
| `Email` | `string` | Required, valid format |
| `Phone` | `string` | Optional |

### `Department`

| Field | Type | Rules |
|---|---|---|
| `DepartmentId` | `string` | Primary key |
| `DepartmentName` | `string` | Required, unique |
| `Description` | `string` | Optional |

### `Facility`

| Field | Type | Rules |
|---|---|---|
| `FacilityId` | `string` | Primary key |
| `Name` | `string` | Required, unique |
| `Type` | `string` | Lab, Classroom, Seminar Hall, etc. |
| `LocationId` | `string` | Must reference a campus location |
| `Capacity` | `int` | > 0 |
| `IsActive` | `bool` | Inactive facilities cannot be booked |

### `Reservation`

| Field | Type | Rules |
|---|---|---|
| `ReservationId` | `string` | Primary key |
| `UserId` | `string` | Must reference a user |
| `FacilityId` | `string` | Must reference an active facility |
| `StartTime` | `DateTime` | Required, before `EndTime` |
| `EndTime` | `DateTime` | Required, after `StartTime` |
| `Status` | `ReservationStatus` | Default `Pending` or `Confirmed` |
| `CreatedAt` | `DateTime` | Set by service |

### `Complaint`

| Field | Type | Rules |
|---|---|---|
| `ComplaintId` | `string` | Primary key |
| `SubmittedByUserId` | `string` | Must reference a user |
| `Category` | `string` | Electrical, Plumbing, IT, Furniture, Other |
| `Description` | `string` | Required, 10–1000 chars |
| `Priority` | `Priority` | Required |
| `Status` | `ComplaintStatus` | Default `Open` |
| `AssignedTo` | `string?` | User/faculty ID, optional until assigned |
| `CreatedAt` | `DateTime` | Used for stable tie-break, set by service |

### `Event`

| Field | Type | Rules |
|---|---|---|
| `EventId` | `string` | Primary key |
| `EventName` | `string` | Required |
| `Description` | `string` | Optional |
| `StartTime` | `DateTime` | Required |
| `Capacity` | `int` | > 0 |
| `Status` | `EventStatus` | Default `Draft` |

### `EventRegistration`

| Field | Type | Rules |
|---|---|---|
| `RegistrationId` | `string` | Primary key |
| `EventId` | `string` | Must reference an event |
| `StudentId` | `string` | Must reference a student |
| `Status` | `RegistrationStatus` | `Registered`, `Waitlisted`, `Cancelled`, `Attended` |
| `RegisteredAt` | `DateTime` | Used for queue order and tie-break |

Unique rule: one active registration per `(EventId, StudentId)`.

### `Activity`

| Field | Type | Rules |
|---|---|---|
| `ActivityId` | `string` | Primary key |
| `UserId` | `string` | Actor |
| `ActionType` | `string` | e.g., `Login`, `StudentAdded`, `ComplaintResolved` |
| `Description` | `string` | Human-readable summary |
| `Timestamp` | `DateTime` | UTC or agreed local convention |

### `CampusLocation`

| Field | Type | Rules |
|---|---|---|
| `LocationId` | `string` | Primary key |
| `Name` | `string` | Required, unique |
| `X` | `double` | Map coordinate, ≥ 0 |
| `Y` | `double` | Map coordinate, ≥ 0 |
| `Description` | `string` | Optional |

### `CampusEdge`

| Field | Type | Rules |
|---|---|---|
| `FromLocationId` | `string` | Must reference a location |
| `ToLocationId` | `string` | Must reference a location, ≠ From |
| `Distance` | `double` | > 0, non-negative (Dijkstra requirement) |

Edges are undirected by default (walkways). Duplicate edges between the same pair must be rejected or overwritten consistently.

## Enums

```csharp
public enum Role { Admin, Faculty, Student }

public enum ReservationStatus { Pending, Confirmed, Waitlisted, Cancelled, Completed }

public enum ComplaintStatus { Open, Assigned, InProgress, Resolved, Closed }

public enum Priority { Low = 1, Medium = 2, High = 3, Critical = 4 }

public enum EventStatus { Draft, Published, Ongoing, Completed, Cancelled }

public enum RegistrationStatus { Registered, Waitlisted, Cancelled, Attended }
```

Priority order for the max heap: `Critical > High > Medium > Low`. Equal priority → earlier `CreatedAt` first → lower sequence number first.

## Relationships

```text
Department 1 ──── N Student
Department 1 ──── N Faculty
User 1 ──── 0..1 Student        (shared login identity)
User 1 ──── 0..1 Faculty
CampusLocation 1 ──── N Facility
User 1 ──── N Reservation      N ──── 1 Facility
User 1 ──── N Complaint        (AssignedTo → User/Faculty, optional)
Event 1 ──── N EventRegistration N ──── 1 Student
CampusLocation N ──── N CampusLocation   (weighted undirected edges)
```

Every foreign-key-like field is validated **before** saving. Services also validate on load and report orphan rows.

## ID conventions

Use a prefix plus zero-padded number, e.g. `STU-0001`. IDs are generated by `IdGenerator` in `Utilities/` using the last loaded number plus one, or a GUID fallback for imports.

| Entity | Prefix | Example |
|---|---|---|
| User | `USR` | `USR-0001` |
| Student | `STU` | `STU-0001` |
| Faculty | `FAC` | `FAC-0001` |
| Department | `DEP` | `DEP-0001` |
| Facility | `FCL` | `FCL-0001` |
| Reservation | `RSV` | `RSV-0001` |
| Complaint | `CMP` | `CMP-0001` |
| Event | `EVT` | `EVT-0001` |
| Registration | `REG` | `REG-0001` |
| Activity | `ACT` | `ACT-0001` |
| Location | `LOC` | `LOC-0001` |

IDs are never reused after deletion. Keep them stable across edits.

## Validation rules

| Rule | Applied to |
|---|---|
| Required text is non-empty after trim | all string fields marked required |
| Email matches a practical pattern and is unique | Student, Faculty |
| Capacity > 0 | Facility, Event |
| Start < End | Reservation, Event |
| No overlapping **Confirmed** reservations for the same facility | Reservation |
| A student cannot register twice for the same event | EventRegistration |
| Event capacity counts `Registered`/`Attended`, not `Cancelled`/`Waitlisted` | EventRegistration |
| Non-negative, non-zero distance | CampusEdge |
| Referenced records exist and are active | Reservation, Complaint, EventRegistration, Facility |
| Username, registration no., faculty ID, emails unique | User / Student / Faculty |
| Password hash format valid | User |

Validation lives in `ValidationHelper` and in services. UI validation is for fast feedback only, never the sole check.

## Text file format (`.txt`)

- File extension: `.txt` for every entity data file.
- Encoding: UTF-8 (no BOM preferred; be tolerant when reading).
- Header row required, exact column order defined below.
- Delimiter: comma.
- Escaping (RFC 4180): a field containing `,`, `"`, `\r` or `\n` is wrapped in double quotes; embedded `"` is doubled (`""`).
- `DateTime`: ISO 8601 `yyyy-MM-ddTHH:mm:ss` (local agreed convention; document if UTC).
- `bool`: `true` / `false`.
- Enums: exact enum names.
- Empty optional value: empty field, not the literal `"null"`.
- Never split a line on commas without the escaping-aware parser.

### File map

| File | Entity |
|---|---|
| `Data/users.txt` | User |
| `Data/students.txt` | Student |
| `Data/faculty.txt` | Faculty |
| `Data/departments.txt` | Department |
| `Data/facilities.txt` | Facility |
| `Data/reservations.txt` | Reservation |
| `Data/complaints.txt` | Complaint |
| `Data/events.txt` | Event |
| `Data/event_registrations.txt` | EventRegistration |
| `Data/activities.txt` | Activity |
| `Data/campus_locations.txt` | CampusLocation |
| `Data/campus_edges.txt` | CampusEdge |

### Sample rows

```text
# users.txt
UserId,Username,PasswordHash,Role,IsActive
USR-0001,admin,100000.c2FsdA==.aGFzaA==,Admin,true
USR-0002,student1,100000.c2FsdA==.aGFzaA==,Student,true
```

Note: the password hashes above are illustrative placeholders, not valid PBKDF2 output.

```text
# students.txt
UserId,RegistrationNo,FullName,DepartmentId,Semester,Email,Phone
USR-0002,STU-0001,Suraim,DEM-0001,5,suraim@example.edu,03001234567
```

`students.txt` and `faculty.txt` contain role-specific fields only; login fields live in `users.txt` and are joined by `UserId`.

```text
# reservations.txt
ReservationId,UserId,FacilityId,StartTime,EndTime,Status,CreatedAt
RSV-0001,USR-0002,FCL-0001,2026-04-10T09:00:00,2026-04-10T11:00:00,Confirmed,2026-04-01T08:30:00
```

```text
# complaints.txt
ComplaintId,SubmittedByUserId,Category,Description,Priority,Status,AssignedTo,CreatedAt
CMP-0001,USR-0002,Electrical,"Fan not working, room 204",High,Open,,2026-04-01T10:00:00
```

```text
# campus_edges.txt
FromLocationId,ToLocationId,Distance
LOC-0001,LOC-0002,120.5
```

Note: the `#` lines above are explanatory comments for this document only — **text data files contain no comment lines**.

## Index and loading strategy

At startup, after loading the authoritative linked list per entity:

| Index | Key | Built from |
|---|---|---|
| Hash table (students) | `RegistrationNo` → `Student` | all students |
| Hash table (faculty) | `FacultyId` → `Faculty` | all faculty |
| Hash table (users) | `Username` → `User` | all users |
| Hash table (facilities) | `FacilityId` → `Facility`; case-insensitive `Name` → `Facility` | all facilities |
| Hash table (reservations) | `ReservationId` → `Reservation` | all reservations |
| Hash table (complaints) | `ComplaintId` → `Complaint` | all complaints |
| BST (students/faculty) | name or registration no. | eligible records |
| BST (facility names) | case-insensitive `Name` | all facilities |
| BST (reservation start times) | `(StartTime, ReservationId)` | all reservations (deterministic tie-break) |
| Max heap (complaints) | `(Priority, CreatedAt, sequence)` | eligible open complaints |
| Queue (reservations / events) | `CreatedAt` then ID / `RegisteredAt` | reservations: Waitlisted requests for one facility, built on demand by `ReservationService`; event waitlists later |
| Min heap (graph) | distance | Dijkstra runtime |

After every mutation, update the linked list plus all affected indexes. See [ARCHITECTURE.md](ARCHITECTURE.md#in-memory-index-synchronization).

> **Phase 4 status (2026-12-18):** `DataAccess/CampusDataStore` implements all entity files, the five hash-table indexes and the two BST indexes listed above. Sorted reservation trees, the complaint max heap and reservation/event waitlist queues are derived views with business rules, so they are built by their services in Phases 8–10 instead of at startup.
>
> **Phase 7 status (2026-12-23):** people/department services use additional synchronized indexes: `UsersById`, `StudentsByUserId`, `FacultyByUserId`, `DepartmentsById`, `DepartmentsByName` (case-insensitive name lookup) and `DepartmentNames` (case-insensitive `CustomBST<string>` for ordered department names), all rebuilt in `RebuildIndexes()`. Student/faculty `IsActive` is persisted in `users.txt`; `students.txt` and `faculty.txt` store role-specific fields only, so status changes always save both `users.txt` and the profile file.
>
> **Phase 8 status (2026-12-23):** `CampusDataStore` now also maintains `FacilitiesById`, `FacilitiesByName` (case-insensitive), `FacilityNames` (`CustomBST<string>`, case-insensitive), and `ReservationsByStartTime` (`CustomBST<Reservation>` ordered by `StartTime` then `ReservationId`) in `RebuildIndexes()`. The reservation waiting queue is a derived view, not stored in the data store: `ReservationService` collects `Waitlisted` requests for one facility, sorts them by `(CreatedAt, ReservationId)` and builds a `CustomQueue<Reservation>` for display and promotion. Facility names are unique case-insensitively; facilities with any referencing reservation (any status) cannot be deleted and should be deactivated instead.

## Deletion and referential integrity

| Action | Policy |
|---|---|
| Delete a student/faculty | Prefer **deactivate** (`IsActive = false`); keep historical reservations/complaints/registrations |
| Delete a department | Block if students or faculty reference it; require reassignment first |
| Delete a facility | Block if any reservation (any status) references it; prefer deactivation |
| Delete an event | Block if registrations exist; cancel event instead |
| Delete a reservation | Only `Waitlisted` requests may be deleted by owner/Admin; `Confirmed`/`Pending` bookings must be cancelled; deleting a waitlisted request is undoable |
| Delete a complaint | Not allowed; close/resolve instead |
| Delete a location | Block if a facility or edge references it |

Hard deletes are reserved for safe cases (e.g., a pending reservation with no dependents). Every blocked delete must explain why.

## Seed data

- Seed at least one department, one admin, one faculty, one student, three facilities, two locations with an edge, one event and a few sample complaints.
- Seed data lives in `Data/` and is committed. Runtime testing may modify it — restore with `git checkout -- Data/` before committing (see [CONTRIBUTING.md](CONTRIBUTING.md)).
- Passwords in seed data are real PBKDF2 hashes of the documented demo passwords, never plain text.
