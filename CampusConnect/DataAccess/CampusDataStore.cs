using System.Collections.Generic;
using CampusConnect.DataStructures;
using CampusConnect.Models;
using CampusConnect.Utilities;

namespace CampusConnect.DataAccess;

/// <summary>
/// Owns the authoritative in-memory collections for every entity and the
/// lookup indexes built from them.
///
/// Phase 4 keeps this class deliberately simple:
///   - load every .txt data file into a custom linked list,
///   - rebuild the hash table / BST indexes,
///   - save every list back to its .txt file.
///
/// Services in later phases will call these lists and indexes. Forms must not
/// use this class directly; they go through services.
/// </summary>
public sealed class CampusDataStore
{
    public CampusDataStore(string dataFolder)
    {
        if (string.IsNullOrWhiteSpace(dataFolder))
        {
            throw new ArgumentException("A data folder is required.", nameof(dataFolder));
        }

        DataFolder = dataFolder;
    }

    public string DataFolder { get; }

    // One authoritative collection per entity (ADR-006).
    public CustomLinkedList<User> Users { get; } = new CustomLinkedList<User>();

    public CustomLinkedList<Student> Students { get; } = new CustomLinkedList<Student>();

    public CustomLinkedList<Faculty> FacultyMembers { get; } = new CustomLinkedList<Faculty>();

    public CustomLinkedList<Department> Departments { get; } = new CustomLinkedList<Department>();

    public CustomLinkedList<Facility> Facilities { get; } = new CustomLinkedList<Facility>();

    public CustomLinkedList<Reservation> Reservations { get; } = new CustomLinkedList<Reservation>();

    public CustomLinkedList<Complaint> Complaints { get; } = new CustomLinkedList<Complaint>();

    public CustomLinkedList<Event> Events { get; } = new CustomLinkedList<Event>();

    public CustomLinkedList<EventRegistration> EventRegistrations { get; } =
        new CustomLinkedList<EventRegistration>();

    public CustomLinkedList<Activity> Activities { get; } = new CustomLinkedList<Activity>();

    public CustomLinkedList<CampusLocation> CampusLocations { get; } =
        new CustomLinkedList<CampusLocation>();

    public CustomLinkedList<CampusEdge> CampusEdges { get; } = new CustomLinkedList<CampusEdge>();

    // Indexes. They hold references to the same objects as the lists above.
    public CustomHashTable<string, User> UsersByUsername { get; private set; } =
        new CustomHashTable<string, User>();

    public CustomHashTable<string, User> UsersById { get; private set; } =
        new CustomHashTable<string, User>();

    public CustomHashTable<string, Student> StudentsByRegistrationNo { get; private set; } =
        new CustomHashTable<string, Student>();

    public CustomHashTable<string, Student> StudentsByUserId { get; private set; } =
        new CustomHashTable<string, Student>();

    public CustomHashTable<string, Faculty> FacultyById { get; private set; } =
        new CustomHashTable<string, Faculty>();

    public CustomHashTable<string, Faculty> FacultyByUserId { get; private set; } =
        new CustomHashTable<string, Faculty>();

    public CustomHashTable<string, Department> DepartmentsById { get; private set; } =
        new CustomHashTable<string, Department>();

    public CustomHashTable<string, Department> DepartmentsByName { get; private set; } =
        new CustomHashTable<string, Department>(comparer: StringComparer.OrdinalIgnoreCase);

    public CustomHashTable<string, Facility> FacilitiesById { get; private set; } =
        new CustomHashTable<string, Facility>();

    public CustomHashTable<string, Facility> FacilitiesByName { get; private set; } =
        new CustomHashTable<string, Facility>(comparer: StringComparer.OrdinalIgnoreCase);

    public CustomHashTable<string, Reservation> ReservationsById { get; private set; } =
        new CustomHashTable<string, Reservation>();

    public CustomHashTable<string, Complaint> ComplaintsById { get; private set; } =
        new CustomHashTable<string, Complaint>();

    public CustomBST<string> StudentRegistrationNumbers { get; private set; } =
        new CustomBST<string>();

    public CustomBST<string> FacultyIds { get; private set; } = new CustomBST<string>();

    public CustomBST<string> DepartmentNames { get; private set; } =
        new CustomBST<string>(StringComparer.OrdinalIgnoreCase);

    public CustomBST<string> FacilityNames { get; private set; } =
        new CustomBST<string>(StringComparer.OrdinalIgnoreCase);

    public CustomBST<Reservation> ReservationsByStartTime { get; private set; } =
        new CustomBST<Reservation>(new ReservationStartTimeComparer());

    /// <summary>Total rows skipped across all files during the last load.</summary>
    public int SkippedRowCount { get; private set; }

    /// <summary>Duplicate keys that were ignored while building the indexes.</summary>
    public int DuplicateIndexCount { get; private set; }

    /// <summary>Per-file load messages. Empty when every file loaded cleanly.</summary>
    public string[] Warnings { get; private set; } = Array.Empty<string>();

    public int TotalRecordCount
    {
        get
        {
            return Users.Count
                + Students.Count
                + FacultyMembers.Count
                + Departments.Count
                + Facilities.Count
                + Reservations.Count
                + Complaints.Count
                + Events.Count
                + EventRegistrations.Count
                + Activities.Count
                + CampusLocations.Count
                + CampusEdges.Count;
        }
    }

    public string LastLoadSummary
    {
        get
        {
            return "Loaded " + TotalRecordCount + " records; skipped "
                + SkippedRowCount + " bad rows; ignored "
                + DuplicateIndexCount + " duplicate keys.";
        }
    }

    /// <summary>
    /// Creates the data folder and any missing .txt data files (header row only),
    /// then loads everything. This is the method Program calls at startup.
    /// </summary>
    public static CampusDataStore Load(string dataFolder)
    {
        CampusDataStore store = new CampusDataStore(dataFolder);
        store.EnsureDataFiles();
        store.Reload();
        return store;
    }

    /// <summary>Creates missing files with their header row. Existing files are kept.</summary>
    public void EnsureDataFiles()
    {
        new UserRepository(DataFolder).EnsureFile();
        new StudentRepository(DataFolder).EnsureFile();
        new FacultyRepository(DataFolder).EnsureFile();
        new DepartmentRepository(DataFolder).EnsureFile();
        new FacilityRepository(DataFolder).EnsureFile();
        new ReservationRepository(DataFolder).EnsureFile();
        new ComplaintRepository(DataFolder).EnsureFile();
        new EventRepository(DataFolder).EnsureFile();
        new EventRegistrationRepository(DataFolder).EnsureFile();
        new ActivityRepository(DataFolder).EnsureFile();
        new CampusLocationRepository(DataFolder).EnsureFile();
        new CampusEdgeRepository(DataFolder).EnsureFile();
    }

    /// <summary>
    /// Loads every file into fresh collections and rebuilds all indexes.
    /// A broken file is reported in <see cref="Warnings"/>; the other files
    /// still load, so one bad file never stops the application.
    /// </summary>
    public void Reload()
    {
        ClearCollections();

        SkippedRowCount = 0;
        CustomLinkedList<string> warnings = new CustomLinkedList<string>();

        LoadUsers(warnings);
        LoadStudents(warnings);
        LoadFaculty(warnings);
        LoadDepartments(warnings);
        LoadFacilities(warnings);
        LoadReservations(warnings);
        LoadComplaints(warnings);
        LoadEvents(warnings);
        LoadEventRegistrations(warnings);
        LoadActivities(warnings);
        LoadCampusLocations(warnings);
        LoadCampusEdges(warnings);

        RebuildIndexes();

        Warnings = warnings.ToArray();
    }

    /// <summary>
    /// Saves every authoritative list to its .txt file.
    /// Each file is written atomically, so a crash cannot truncate the old file.
    /// </summary>
    public void SaveAll()
    {
        new UserRepository(DataFolder).SaveAll(Users.ToArray());
        new StudentRepository(DataFolder).SaveAll(Students.ToArray());
        new FacultyRepository(DataFolder).SaveAll(FacultyMembers.ToArray());
        new DepartmentRepository(DataFolder).SaveAll(Departments.ToArray());
        new FacilityRepository(DataFolder).SaveAll(Facilities.ToArray());
        new ReservationRepository(DataFolder).SaveAll(Reservations.ToArray());
        new ComplaintRepository(DataFolder).SaveAll(Complaints.ToArray());
        new EventRepository(DataFolder).SaveAll(Events.ToArray());
        new EventRegistrationRepository(DataFolder).SaveAll(EventRegistrations.ToArray());
        new ActivityRepository(DataFolder).SaveAll(Activities.ToArray());
        new CampusLocationRepository(DataFolder).SaveAll(CampusLocations.ToArray());
        new CampusEdgeRepository(DataFolder).SaveAll(CampusEdges.ToArray());
    }

    /// <summary>
    /// Rebuilds every lookup index from the authoritative lists.
    /// Duplicate keys are ignored and counted instead of crashing the load.
    /// </summary>
    public void RebuildIndexes()
    {
        UsersByUsername = new CustomHashTable<string, User>();
        UsersById = new CustomHashTable<string, User>();
        StudentsByRegistrationNo = new CustomHashTable<string, Student>();
        StudentsByUserId = new CustomHashTable<string, Student>();
        FacultyById = new CustomHashTable<string, Faculty>();
        FacultyByUserId = new CustomHashTable<string, Faculty>();
        DepartmentsById = new CustomHashTable<string, Department>();
        DepartmentsByName = new CustomHashTable<string, Department>(
            comparer: StringComparer.OrdinalIgnoreCase);
        FacilitiesById = new CustomHashTable<string, Facility>();
        FacilitiesByName = new CustomHashTable<string, Facility>(
            comparer: StringComparer.OrdinalIgnoreCase);
        ReservationsById = new CustomHashTable<string, Reservation>();
        ComplaintsById = new CustomHashTable<string, Complaint>();
        StudentRegistrationNumbers = new CustomBST<string>();
        FacultyIds = new CustomBST<string>();
        DepartmentNames = new CustomBST<string>(StringComparer.OrdinalIgnoreCase);
        FacilityNames = new CustomBST<string>(StringComparer.OrdinalIgnoreCase);
        ReservationsByStartTime = new CustomBST<Reservation>(
            new ReservationStartTimeComparer());

        int duplicateKeys = 0;

        User[] users = Users.ToArray();

        for (int i = 0; i < users.Length; i++)
        {
            // Usernames are compared case-insensitively (ADR-014), so the
            // index key is the trimmed lowercase form of the stored username.
            string key = UsernameNormalizer.Normalize(users[i].Username);

            if (key.Length == 0)
            {
                continue;
            }

            if (UsersByUsername.ContainsKey(key))
            {
                duplicateKeys++;
                continue;
            }

            UsersByUsername.Add(key, users[i]);
        }

        for (int i = 0; i < users.Length; i++)
        {
            string userId = users[i].UserId.Trim();

            if (userId.Length == 0)
            {
                continue;
            }

            if (UsersById.ContainsKey(userId))
            {
                duplicateKeys++;
                continue;
            }

            UsersById.Add(userId, users[i]);
        }

        Student[] students = Students.ToArray();

        for (int i = 0; i < students.Length; i++)
        {
            Student student = students[i];
            string key = student.RegistrationNo.Trim();

            if (key.Length == 0)
            {
                continue;
            }

            if (StudentsByRegistrationNo.ContainsKey(key))
            {
                duplicateKeys++;
                continue;
            }

            StudentsByRegistrationNo.Add(key, student);

            if (!StudentRegistrationNumbers.Insert(key))
            {
                duplicateKeys++;
            }
        }

        for (int i = 0; i < students.Length; i++)
        {
            string userId = students[i].UserId.Trim();

            if (userId.Length == 0)
            {
                continue;
            }

            if (StudentsByUserId.ContainsKey(userId))
            {
                duplicateKeys++;
                continue;
            }

            StudentsByUserId.Add(userId, students[i]);
        }

        Faculty[] facultyMembers = FacultyMembers.ToArray();

        for (int i = 0; i < facultyMembers.Length; i++)
        {
            Faculty faculty = facultyMembers[i];
            string key = faculty.FacultyId.Trim();

            if (key.Length == 0)
            {
                continue;
            }

            if (FacultyById.ContainsKey(key))
            {
                duplicateKeys++;
                continue;
            }

            FacultyById.Add(key, faculty);

            if (!FacultyIds.Insert(key))
            {
                duplicateKeys++;
            }
        }

        for (int i = 0; i < facultyMembers.Length; i++)
        {
            string userId = facultyMembers[i].UserId.Trim();

            if (userId.Length == 0)
            {
                continue;
            }

            if (FacultyByUserId.ContainsKey(userId))
            {
                duplicateKeys++;
                continue;
            }

            FacultyByUserId.Add(userId, facultyMembers[i]);
        }

        Department[] departments = Departments.ToArray();

        for (int i = 0; i < departments.Length; i++)
        {
            Department department = departments[i];
            string departmentId = department.DepartmentId.Trim();

            if (departmentId.Length == 0)
            {
                continue;
            }

            if (DepartmentsById.ContainsKey(departmentId))
            {
                duplicateKeys++;
                continue;
            }

            DepartmentsById.Add(departmentId, department);
        }

        for (int i = 0; i < departments.Length; i++)
        {
            Department department = departments[i];
            string nameKey = department.DepartmentName.Trim();

            if (nameKey.Length == 0)
            {
                continue;
            }

            if (DepartmentsByName.ContainsKey(nameKey))
            {
                duplicateKeys++;
                continue;
            }

            DepartmentsByName.Add(nameKey, department);

            if (!DepartmentNames.Insert(nameKey))
            {
                duplicateKeys++;
            }
        }

        Facility[] facilities = Facilities.ToArray();

        for (int i = 0; i < facilities.Length; i++)
        {
            string facilityId = facilities[i].FacilityId.Trim();

            if (facilityId.Length == 0)
            {
                continue;
            }

            if (FacilitiesById.ContainsKey(facilityId))
            {
                duplicateKeys++;
                continue;
            }

            FacilitiesById.Add(facilityId, facilities[i]);
        }

        for (int i = 0; i < facilities.Length; i++)
        {
            string nameKey = facilities[i].Name.Trim();

            if (nameKey.Length == 0)
            {
                continue;
            }

            if (FacilitiesByName.ContainsKey(nameKey))
            {
                duplicateKeys++;
                continue;
            }

            FacilitiesByName.Add(nameKey, facilities[i]);

            if (!FacilityNames.Insert(nameKey))
            {
                duplicateKeys++;
            }
        }

        Reservation[] reservations = Reservations.ToArray();

        for (int i = 0; i < reservations.Length; i++)
        {
            string key = reservations[i].ReservationId;

            if (key.Length == 0)
            {
                continue;
            }

            if (ReservationsById.ContainsKey(key))
            {
                duplicateKeys++;
                continue;
            }

            ReservationsById.Add(key, reservations[i]);

            // The BST orders reservations by start time then ID for date views.
            if (!ReservationsByStartTime.Insert(reservations[i]))
            {
                duplicateKeys++;
            }
        }

        Complaint[] complaints = Complaints.ToArray();

        for (int i = 0; i < complaints.Length; i++)
        {
            string key = complaints[i].ComplaintId;

            if (key.Length == 0)
            {
                continue;
            }

            if (ComplaintsById.ContainsKey(key))
            {
                duplicateKeys++;
                continue;
            }

            ComplaintsById.Add(key, complaints[i]);
        }

        DuplicateIndexCount = duplicateKeys;
    }

    private void LoadUsers(CustomLinkedList<string> warnings)
    {
        UserRepository repository = new UserRepository(DataFolder);

        try
        {
            AddRange(Users, repository.LoadAll());
            SkippedRowCount += repository.SkippedRowCount;
        }
        catch (StorageException exception)
        {
            warnings.AddLast(exception.Message);
        }
    }

    private void LoadStudents(CustomLinkedList<string> warnings)
    {
        StudentRepository repository = new StudentRepository(DataFolder);

        try
        {
            AddRange(Students, repository.LoadAll());
            SkippedRowCount += repository.SkippedRowCount;
        }
        catch (StorageException exception)
        {
            warnings.AddLast(exception.Message);
        }
    }

    private void LoadFaculty(CustomLinkedList<string> warnings)
    {
        FacultyRepository repository = new FacultyRepository(DataFolder);

        try
        {
            AddRange(FacultyMembers, repository.LoadAll());
            SkippedRowCount += repository.SkippedRowCount;
        }
        catch (StorageException exception)
        {
            warnings.AddLast(exception.Message);
        }
    }

    private void LoadDepartments(CustomLinkedList<string> warnings)
    {
        DepartmentRepository repository = new DepartmentRepository(DataFolder);

        try
        {
            AddRange(Departments, repository.LoadAll());
            SkippedRowCount += repository.SkippedRowCount;
        }
        catch (StorageException exception)
        {
            warnings.AddLast(exception.Message);
        }
    }

    private void LoadFacilities(CustomLinkedList<string> warnings)
    {
        FacilityRepository repository = new FacilityRepository(DataFolder);

        try
        {
            AddRange(Facilities, repository.LoadAll());
            SkippedRowCount += repository.SkippedRowCount;
        }
        catch (StorageException exception)
        {
            warnings.AddLast(exception.Message);
        }
    }

    private void LoadReservations(CustomLinkedList<string> warnings)
    {
        ReservationRepository repository = new ReservationRepository(DataFolder);

        try
        {
            AddRange(Reservations, repository.LoadAll());
            SkippedRowCount += repository.SkippedRowCount;
        }
        catch (StorageException exception)
        {
            warnings.AddLast(exception.Message);
        }
    }

    private void LoadComplaints(CustomLinkedList<string> warnings)
    {
        ComplaintRepository repository = new ComplaintRepository(DataFolder);

        try
        {
            AddRange(Complaints, repository.LoadAll());
            SkippedRowCount += repository.SkippedRowCount;
        }
        catch (StorageException exception)
        {
            warnings.AddLast(exception.Message);
        }
    }

    private void LoadEvents(CustomLinkedList<string> warnings)
    {
        EventRepository repository = new EventRepository(DataFolder);

        try
        {
            AddRange(Events, repository.LoadAll());
            SkippedRowCount += repository.SkippedRowCount;
        }
        catch (StorageException exception)
        {
            warnings.AddLast(exception.Message);
        }
    }

    private void LoadEventRegistrations(CustomLinkedList<string> warnings)
    {
        EventRegistrationRepository repository = new EventRegistrationRepository(DataFolder);

        try
        {
            AddRange(EventRegistrations, repository.LoadAll());
            SkippedRowCount += repository.SkippedRowCount;
        }
        catch (StorageException exception)
        {
            warnings.AddLast(exception.Message);
        }
    }

    private void LoadActivities(CustomLinkedList<string> warnings)
    {
        ActivityRepository repository = new ActivityRepository(DataFolder);

        try
        {
            AddRange(Activities, repository.LoadAll());
            SkippedRowCount += repository.SkippedRowCount;
        }
        catch (StorageException exception)
        {
            warnings.AddLast(exception.Message);
        }
    }

    private void LoadCampusLocations(CustomLinkedList<string> warnings)
    {
        CampusLocationRepository repository = new CampusLocationRepository(DataFolder);

        try
        {
            AddRange(CampusLocations, repository.LoadAll());
            SkippedRowCount += repository.SkippedRowCount;
        }
        catch (StorageException exception)
        {
            warnings.AddLast(exception.Message);
        }
    }

    private void LoadCampusEdges(CustomLinkedList<string> warnings)
    {
        CampusEdgeRepository repository = new CampusEdgeRepository(DataFolder);

        try
        {
            AddRange(CampusEdges, repository.LoadAll());
            SkippedRowCount += repository.SkippedRowCount;
        }
        catch (StorageException exception)
        {
            warnings.AddLast(exception.Message);
        }
    }

    private void ClearCollections()
    {
        Users.Clear();
        Students.Clear();
        FacultyMembers.Clear();
        Departments.Clear();
        Facilities.Clear();
        Reservations.Clear();
        Complaints.Clear();
        Events.Clear();
        EventRegistrations.Clear();
        Activities.Clear();
        CampusLocations.Clear();
        CampusEdges.Clear();
    }

    private static void AddRange<T>(CustomLinkedList<T> target, T[] items)
    {
        for (int i = 0; i < items.Length; i++)
        {
            target.AddLast(items[i]);
        }
    }

    /// <summary>
    /// Orders reservations by start time and then reservation ID so equal
    /// start times still have a deterministic position in the BST.
    /// </summary>
    private sealed class ReservationStartTimeComparer : IComparer<Reservation>
    {
        public int Compare(Reservation? first, Reservation? second)
        {
            if (ReferenceEquals(first, second))
            {
                return 0;
            }

            if (first is null)
            {
                return 1;
            }

            if (second is null)
            {
                return -1;
            }

            int byStart = first.StartTime.CompareTo(second.StartTime);

            if (byStart != 0)
            {
                return byStart;
            }

            return string.CompareOrdinal(first.ReservationId, second.ReservationId);
        }
    }
}
