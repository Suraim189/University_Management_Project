using System.IO;
using CampusConnect.DataAccess;
using CampusConnect.Models;
using CampusConnect.Services;
using CampusConnect.Utilities;
using Xunit;

namespace CampusConnect.Tests;

public sealed class FacilityServiceTests
{
    [Fact]
    public void Constructor_NullArguments_ThrowArgumentNullException()
    {
        CampusDataStore store = new CampusDataStore(Path.Combine(Path.GetTempPath(), "Unused"));

        Assert.Throws<ArgumentNullException>(
            () => new FacilityService(null!, new AuthorizationService()));
        Assert.Throws<ArgumentNullException>(
            () => new FacilityService(store, null!));
    }

    [Fact]
    public void Mutations_NonAdminRoles_ThrowAuthorizationException()
    {
        string folder = CreateTempFolder();

        try
        {
            CampusDataStore store = CreateStore(folder);
            FacilityService service = CreateService(store);
            FacilityCreateRequest request = CreateRequest();
            FacilityUpdateRequest update = new FacilityUpdateRequest();
            update.Name = "Updated Lab";
            update.Type = "Lab";
            update.LocationId = "LOC-0001";
            update.Capacity = 30;

            Assert.Throws<AuthorizationException>(
                () => service.CreateFacility(CreateSession(Role.Faculty), request));
            Assert.Throws<AuthorizationException>(
                () => service.UpdateFacility(
                    CreateSession(Role.Student),
                    "FCL-0001",
                    update));
            Assert.Throws<AuthorizationException>(
                () => service.SetFacilityActive(CreateSession(Role.Faculty), "FCL-0001", false));
            Assert.Throws<AuthorizationException>(
                () => service.DeleteFacility(CreateSession(Role.Student), "FCL-0001"));
            Assert.Throws<AuthorizationException>(
                () => service.GetLocations(CreateSession(Role.Faculty)));
            Assert.Equal(1, store.Facilities.Count);
        }
        finally
        {
            DeleteTempFolder(folder);
        }
    }

    [Fact]
    public void GetFacilities_AllSignedInRolesAllowed_NullDenied()
    {
        string folder = CreateTempFolder();

        try
        {
            CampusDataStore store = CreateStore(folder);
            FacilityService service = CreateService(store);

            Assert.Single(service.GetFacilities(
                CreateSession(Role.Student),
                null,
                FacilitySortField.Name,
                false));
            Assert.Single(service.GetFacilities(
                CreateSession(Role.Faculty),
                null,
                FacilitySortField.FacilityId,
                false));
            Assert.Single(service.GetFacilities(
                CreateSession(Role.Admin),
                null,
                FacilitySortField.Capacity,
                false));
            Assert.Throws<AuthorizationException>(
                () => service.GetFacilities(null, null, FacilitySortField.Name, false));
        }
        finally
        {
            DeleteTempFolder(folder);
        }
    }

    [Fact]
    public void CreateFacility_Admin_CreatesRecordIndexesFileAndActivity()
    {
        string folder = CreateTempFolder();

        try
        {
            CampusDataStore store = CreateStore(folder);
            FacilityService service = CreateService(store);
            FacilityCreateRequest request = CreateRequest();

            FacilityProfile profile = service.CreateFacility(
                CreateSession(Role.Admin),
                request);

            Assert.Equal("FCL-0002", profile.FacilityId);
            Assert.Equal("Physics Lab", profile.Name);
            Assert.Equal("Lab", profile.Type);
            Assert.Equal("Main Academic Block", profile.LocationName);
            Assert.Equal(30, profile.Capacity);
            Assert.True(profile.IsActive);
            Assert.Equal(0, profile.ReservationCount);
            Assert.Equal(2, store.Facilities.Count);
            Assert.True(store.FacilitiesById.ContainsKey("FCL-0002"));
            Assert.True(store.FacilitiesByName.ContainsKey("physics lab"));
            Assert.True(store.FacilityNames.Contains("Physics Lab"));
            Assert.Equal("FacilityAdded", store.Activities.GetAt(0).ActionType);

            CampusDataStore reloaded = CampusDataStore.Load(folder);
            Assert.Equal(2, reloaded.Facilities.Count);
            Assert.True(reloaded.FacilitiesById.TryGet("FCL-0002", out Facility saved));
            Assert.Equal("Physics Lab", saved.Name);
            Assert.True(reloaded.FacilitiesByName.ContainsKey("PHYSICS LAB"));
            Assert.True(reloaded.FacilityNames.Contains("Physics Lab"));
        }
        finally
        {
            DeleteTempFolder(folder);
        }
    }

    [Fact]
    public void CreateFacility_DuplicateNameDifferentCase_ThrowsDuplicateException()
    {
        string folder = CreateTempFolder();

        try
        {
            CampusDataStore store = CreateStore(folder);
            FacilityService service = CreateService(store);
            FacilityCreateRequest request = CreateRequest();
            request.Name = "cs lab 1";

            DuplicateException exception = Assert.Throws<DuplicateException>(
                () => service.CreateFacility(CreateSession(Role.Admin), request));

            Assert.Equal("Name", exception.FieldName);
            Assert.Equal(1, store.Facilities.Count);
        }
        finally
        {
            DeleteTempFolder(folder);
        }
    }

    [Fact]
    public void CreateFacility_DuplicateId_ThrowsDuplicateException()
    {
        string folder = CreateTempFolder();

        try
        {
            CampusDataStore store = CreateStore(folder);
            FacilityService service = CreateService(store);
            FacilityCreateRequest request = CreateRequest();
            request.FacilityId = "FCL-0001";

            DuplicateException exception = Assert.Throws<DuplicateException>(
                () => service.CreateFacility(CreateSession(Role.Admin), request));

            Assert.Equal("FacilityId", exception.FieldName);
            Assert.Equal(1, store.Facilities.Count);
        }
        finally
        {
            DeleteTempFolder(folder);
        }
    }

    [Fact]
    public void CreateFacility_InvalidCapacityOrLocation_ThrowsValidationException()
    {
        string folder = CreateTempFolder();

        try
        {
            CampusDataStore store = CreateStore(folder);
            FacilityService service = CreateService(store);
            LoginSession admin = CreateSession(Role.Admin);
            FacilityCreateRequest zeroCapacity = CreateRequest();
            zeroCapacity.Capacity = 0;
            FacilityCreateRequest missingLocation = CreateRequest();
            missingLocation.LocationId = "LOC-9999";
            FacilityCreateRequest blankName = CreateRequest();
            blankName.Name = " ";

            ValidationException capacityError = Assert.Throws<ValidationException>(
                () => service.CreateFacility(admin, zeroCapacity));
            ValidationException locationError = Assert.Throws<ValidationException>(
                () => service.CreateFacility(admin, missingLocation));
            ValidationException nameError = Assert.Throws<ValidationException>(
                () => service.CreateFacility(admin, blankName));

            Assert.Equal("Capacity", capacityError.FieldName);
            Assert.Equal("LocationId", locationError.FieldName);
            Assert.Equal("Name", nameError.FieldName);
            Assert.Equal(1, store.Facilities.Count);
        }
        finally
        {
            DeleteTempFolder(folder);
        }
    }

    [Fact]
    public void UpdateFacility_Admin_UpdatesFieldsIndexesFileAndActivity()
    {
        string folder = CreateTempFolder();

        try
        {
            CampusDataStore store = CreateStore(folder);
            FacilityService service = CreateService(store);
            FacilityUpdateRequest request = new FacilityUpdateRequest();
            request.Name = "Physics Lab";
            request.Type = "Laboratory";
            request.LocationId = "LOC-0002";
            request.Capacity = 45;

            FacilityProfile profile = service.UpdateFacility(
                CreateSession(Role.Admin),
                "FCL-0001",
                request);

            Assert.Equal("FCL-0001", profile.FacilityId);
            Assert.Equal("Physics Lab", profile.Name);
            Assert.Equal("Central Library", profile.LocationName);
            Assert.Equal(45, profile.Capacity);
            Assert.False(store.FacilitiesByName.ContainsKey("cs lab 1"));
            Assert.True(store.FacilitiesByName.ContainsKey("physics lab"));
            Assert.Equal("FacilityUpdated", store.Activities.GetAt(0).ActionType);

            CampusDataStore reloaded = CampusDataStore.Load(folder);
            Assert.True(reloaded.FacilitiesById.TryGet("FCL-0001", out Facility saved));
            Assert.Equal("Physics Lab", saved.Name);
            Assert.Equal(1, reloaded.Facilities.Count);
        }
        finally
        {
            DeleteTempFolder(folder);
        }
    }

    [Fact]
    public void UpdateFacility_DuplicateNameOrMissingFacility_ThrowsTypedErrors()
    {
        string folder = CreateTempFolder();

        try
        {
            CampusDataStore store = CreateStore(folder);
            FacilityService service = CreateService(store);
            FacilityCreateRequest second = CreateRequest();
            service.CreateFacility(CreateSession(Role.Admin), second);
            FacilityUpdateRequest duplicateName = new FacilityUpdateRequest();
            duplicateName.Name = "cs lab 1";
            duplicateName.Type = "Lab";
            duplicateName.LocationId = "LOC-0001";
            duplicateName.Capacity = 20;
            FacilityUpdateRequest valid = new FacilityUpdateRequest();
            valid.Name = "Temporary";
            valid.Type = "Lab";
            valid.LocationId = "LOC-0001";
            valid.Capacity = 20;

            DuplicateException duplicateError = Assert.Throws<DuplicateException>(
                () => service.UpdateFacility(
                    CreateSession(Role.Admin),
                    "FCL-0002",
                    duplicateName));
            Assert.Equal("Name", duplicateError.FieldName);
            Assert.Throws<NotFoundException>(
                () => service.UpdateFacility(
                    CreateSession(Role.Admin),
                    "FCL-9999",
                    valid));
        }
        finally
        {
            DeleteTempFolder(folder);
        }
    }

    [Fact]
    public void SetFacilityActive_DeactivateAndActivate_PersistsAndLogs()
    {
        string folder = CreateTempFolder();

        try
        {
            CampusDataStore store = CreateStore(folder);
            FacilityService service = CreateService(store);
            LoginSession admin = CreateSession(Role.Admin);

            FacilityProfile inactive = service.DeactivateFacility(admin, "FCL-0001");
            Assert.False(inactive.IsActive);
            Assert.Equal("FacilityDeactivated", store.Activities.GetAt(0).ActionType);

            CampusDataStore reloaded = CampusDataStore.Load(folder);
            Assert.False(reloaded.FacilitiesById.TryGet("FCL-0001", out Facility saved)
                && saved.IsActive);

            FacilityService reloadedService = CreateService(reloaded);
            FacilityProfile active = reloadedService.ActivateFacility(admin, "FCL-0001");
            Assert.True(active.IsActive);
            Assert.Equal("FacilityActivated", reloaded.Activities.GetAt(1).ActionType);
        }
        finally
        {
            DeleteTempFolder(folder);
        }
    }

    [Fact]
    public void DeleteFacility_NoReservations_RemovesRecordIndexesFileAndLogs()
    {
        string folder = CreateTempFolder();

        try
        {
            CampusDataStore store = CreateStore(folder);
            FacilityService service = CreateService(store);

            service.DeleteFacility(CreateSession(Role.Admin), "FCL-0001");

            Assert.Equal(0, store.Facilities.Count);
            Assert.False(store.FacilitiesById.ContainsKey("FCL-0001"));
            Assert.False(store.FacilitiesByName.ContainsKey("cs lab 1"));
            Assert.False(store.FacilityNames.Contains("CS Lab 1"));
            Assert.Equal("FacilityDeleted", store.Activities.GetAt(0).ActionType);
            Assert.Empty(new FacilityRepository(folder).LoadAll());
        }
        finally
        {
            DeleteTempFolder(folder);
        }
    }

    [Fact]
    public void DeleteFacility_WithAnyReservation_ThrowsConflictExceptionAndKeepsRecord()
    {
        string folder = CreateTempFolder();

        try
        {
            CampusDataStore store = CreateStore(folder);
            FacilityService service = CreateService(store);
            store.Reservations.AddLast(new Reservation
            {
                ReservationId = "RSV-0001",
                UserId = "USR-0002",
                FacilityId = "FCL-0001",
                StartTime = DateTime.Now.AddDays(2),
                EndTime = DateTime.Now.AddDays(2).AddHours(1),
                Status = ReservationStatus.Cancelled
            });
            store.RebuildIndexes();

            ConflictException exception = Assert.Throws<ConflictException>(
                () => service.DeleteFacility(CreateSession(Role.Admin), "FCL-0001"));

            Assert.Contains("Deactivate", exception.Message);
            Assert.Equal(1, store.Facilities.Count);
            Assert.True(store.FacilitiesById.ContainsKey("FCL-0001"));
        }
        finally
        {
            DeleteTempFolder(folder);
        }
    }

    [Fact]
    public void GetFacilities_SearchSortAndNameBst_ReturnsExpectedRows()
    {
        string folder = CreateTempFolder();

        try
        {
            CampusDataStore store = CreateStore(folder);
            FacilityService service = CreateService(store);
            LoginSession admin = CreateSession(Role.Admin);
            FacilityCreateRequest second = CreateRequest();
            second.Name = "Seminar Hall";
            second.Type = "Seminar Hall";
            second.LocationId = "LOC-0002";
            second.Capacity = 120;
            service.CreateFacility(admin, second);

            FacilityProfile[] byName = service.GetFacilities(
                admin,
                null,
                FacilitySortField.Name,
                false);
            FacilityProfile[] descending = service.GetFacilities(
                admin,
                null,
                FacilitySortField.Name,
                true);
            FacilityProfile[] byCapacity = service.GetFacilities(
                admin,
                null,
                FacilitySortField.Capacity,
                false);
            FacilityProfile[] exactId = service.GetFacilities(
                admin,
                "FCL-0002",
                FacilitySortField.Name,
                false);
            FacilityProfile[] exactName = service.GetFacilities(
                admin,
                "seminar hall",
                FacilitySortField.Name,
                false);
            FacilityProfile[] byLocationText = service.GetFacilities(
                admin,
                "Central Library",
                FacilitySortField.Name,
                false);

            Assert.Equal("CS Lab 1", byName[0].Name);
            Assert.Equal("Seminar Hall", byName[1].Name);
            Assert.Equal("Seminar Hall", descending[0].Name);
            Assert.Equal("CS Lab 1", byCapacity[0].Name);
            Assert.Single(exactId);
            Assert.Equal("Seminar Hall", exactId[0].Name);
            Assert.Single(exactName);
            Assert.Single(byLocationText);
            Assert.Equal("FCL-0002", byLocationText[0].FacilityId);
            Assert.Equal("FCL-0002", service.FindByFacilityId(admin, "FCL-0002")!.FacilityId);
            Assert.Null(service.FindByFacilityId(admin, "FCL-9999"));
        }
        finally
        {
            DeleteTempFolder(folder);
        }
    }

    [Fact]
    public void CreateFacility_ActivitySaveFailure_RollsBackMemoryIndexesAndFile()
    {
        string folder = CreateTempFolder();

        try
        {
            CampusDataStore store = CreateStore(folder);
            FacilityService service = CreateService(store);
            string activitiesPath = Path.Combine(folder, ActivityRepository.FileName);
            File.Delete(activitiesPath);
            Directory.CreateDirectory(activitiesPath);

            Assert.Throws<StorageException>(
                () => service.CreateFacility(CreateSession(Role.Admin), CreateRequest()));

            Assert.Equal(1, store.Facilities.Count);
            Assert.False(store.FacilitiesById.ContainsKey("FCL-0002"));
            Assert.False(store.FacilitiesByName.ContainsKey("physics lab"));
            Assert.False(store.FacilityNames.Contains("Physics Lab"));
            Assert.Equal(0, store.Activities.Count);
            Assert.Single(new FacilityRepository(folder).LoadAll());
        }
        finally
        {
            DeleteTempFolder(folder);
        }
    }

    private static FacilityService CreateService(CampusDataStore store)
    {
        return new FacilityService(store, new AuthorizationService());
    }

    private static LoginSession CreateSession(Role role)
    {
        return new LoginSession("USR-0100", "test" + role, role, "Test User");
    }

    private static FacilityCreateRequest CreateRequest()
    {
        FacilityCreateRequest request = new FacilityCreateRequest();
        request.Name = "Physics Lab";
        request.Type = "Lab";
        request.LocationId = "LOC-0001";
        request.Capacity = 30;
        request.IsActive = true;
        return request;
    }

    private static CampusDataStore CreateStore(string folder)
    {
        CampusDataStore store = CampusDataStore.Load(folder);
        store.CampusLocations.AddLast(new CampusLocation
        {
            LocationId = "LOC-0001",
            Name = "Main Academic Block",
            X = 10,
            Y = 20
        });
        store.CampusLocations.AddLast(new CampusLocation
        {
            LocationId = "LOC-0002",
            Name = "Central Library",
            X = 60,
            Y = 80
        });
        store.Facilities.AddLast(new Facility
        {
            FacilityId = "FCL-0001",
            Name = "CS Lab 1",
            Type = "Lab",
            LocationId = "LOC-0001",
            Capacity = 40,
            IsActive = true
        });
        store.SaveAll();
        store.RebuildIndexes();
        return store;
    }

    private static string CreateTempFolder()
    {
        string folder = Path.Combine(
            Path.GetTempPath(),
            "CampusConnectFacilityTests",
            Guid.NewGuid().ToString("N"));

        Directory.CreateDirectory(folder);
        return folder;
    }

    private static void DeleteTempFolder(string folder)
    {
        if (Directory.Exists(folder))
        {
            Directory.Delete(folder, recursive: true);
        }
    }
}
