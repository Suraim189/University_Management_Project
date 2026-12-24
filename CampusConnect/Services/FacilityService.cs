using CampusConnect.Algorithms;
using CampusConnect.DataAccess;
using CampusConnect.DataStructures;
using CampusConnect.Models;
using CampusConnect.Utilities;

namespace CampusConnect.Services;

/// <summary>Columns that the facility list can be sorted by.</summary>
public enum FacilitySortField
{
    FacilityId,
    Name,
    Type,
    Location,
    Capacity
}

/// <summary>
/// Facility management rules: authorization, validation, unique names,
/// capacity and location checks, linked-list mutations, synchronized indexes,
/// text-file persistence and activity logging. Admin accounts manage facilities;
/// every signed-in role may read the facility directory for booking.
/// </summary>
public sealed class FacilityService
{
    private const string FacilityPrefix = "FCL";

    private readonly CampusDataStore _store;
    private readonly AuthorizationService _authorization;

    public FacilityService(CampusDataStore store, AuthorizationService authorization)
    {
        if (store is null)
        {
            throw new ArgumentNullException(nameof(store));
        }

        if (authorization is null)
        {
            throw new ArgumentNullException(nameof(authorization));
        }

        _store = store;
        _authorization = authorization;
    }

    /// <summary>
    /// Returns a filtered, sorted copy of facilities. Exact ID and name
    /// searches use hash tables; unfiltered name sorting walks the facility
    /// name BST. Complexity: O(n) copy plus O(n log n) sorting when needed.
    /// </summary>
    public FacilityProfile[] GetFacilities(
        LoginSession? session,
        string? searchText,
        FacilitySortField sortBy,
        bool descending)
    {
        _authorization.RequireAuthenticated(session);

        string trimmedSearch = searchText is null ? string.Empty : searchText.Trim();

        if (trimmedSearch.Length == 0)
        {
            if (sortBy == FacilitySortField.Name)
            {
                return BuildProfilesFromNameIndex(descending);
            }

            FacilityProfile[] allProfiles = BuildAllProfiles();
            SortProfiles(allProfiles, sortBy, descending);
            return allProfiles;
        }

        if (_store.FacilitiesById.TryGet(trimmedSearch, out Facility exactById))
        {
            return new FacilityProfile[] { CreateProfile(exactById) };
        }

        if (_store.FacilitiesByName.TryGet(trimmedSearch, out Facility exactByName))
        {
            return new FacilityProfile[] { CreateProfile(exactByName) };
        }

        FacilityProfile[] profiles = BuildAllProfiles();
        CustomLinkedList<FacilityProfile> matches = new CustomLinkedList<FacilityProfile>();

        for (int i = 0; i < profiles.Length; i++)
        {
            if (MatchesSearch(profiles[i], trimmedSearch))
            {
                matches.AddLast(profiles[i]);
            }
        }

        FacilityProfile[] result = matches.ToArray();
        SortProfiles(result, sortBy, descending);
        return result;
    }

    /// <summary>Finds one facility by exact ID using the hash table. Average O(1).</summary>
    public FacilityProfile? FindByFacilityId(LoginSession? session, string? facilityId)
    {
        _authorization.RequireAuthenticated(session);

        string key = ValidationHelper.RequireText(facilityId, "FacilityId", maxLength: 40);

        if (!_store.FacilitiesById.TryGet(key, out Facility facility))
        {
            return null;
        }

        return CreateProfile(facility);
    }

    /// <summary>Returns campus locations that a facility editor can select.</summary>
    public FacilityLocationOption[] GetLocations(LoginSession? session)
    {
        _authorization.RequireRole(session, Role.Admin);

        CampusLocation[] locations = _store.CampusLocations.ToArray();
        FacilityLocationOption[] options = new FacilityLocationOption[locations.Length];

        for (int i = 0; i < locations.Length; i++)
        {
            FacilityLocationOption option = new FacilityLocationOption();
            option.LocationId = locations[i].LocationId;
            option.Name = locations[i].Name;
            options[i] = option;
        }

        SortAlgorithms.MergeSort(options, new LocationOptionComparer());
        return options;
    }

    /// <summary>
    /// Creates a facility after validation, index rebuild, text file save and
    /// activity log. Rolls back memory, indexes and the file on save failure.
    /// </summary>
    public FacilityProfile CreateFacility(
        LoginSession? session,
        FacilityCreateRequest request)
    {
        _authorization.RequireRole(session, Role.Admin);

        if (request is null)
        {
            throw new ArgumentNullException(nameof(request));
        }

        string name = ValidateName(request.Name);
        EnsureUniqueName(name, excludedFacilityId: null);
        string type = ValidateType(request.Type);
        string locationId = ValidateLocation(request.LocationId);
        ValidationHelper.RequirePositive(request.Capacity, "Capacity");
        string facilityId = ResolveFacilityIdForCreate(request.FacilityId);

        Facility facility = new Facility
        {
            FacilityId = facilityId,
            Name = name,
            Type = type,
            LocationId = locationId,
            Capacity = request.Capacity,
            IsActive = request.IsActive
        };

        _store.Facilities.AddLast(facility);
        _store.RebuildIndexes();

        try
        {
            SaveFacilityFile();
            ActivityLogger.Append(
                _store,
                session!.UserId,
                "FacilityAdded",
                "Added facility " + name + " (" + facilityId + ")");
        }
        catch (StorageException exception)
        {
            _store.Facilities.Remove(facility);
            _store.RebuildIndexes();
            RestoreFacilityFile(exception);
            throw;
        }

        return CreateProfile(facility);
    }

    /// <summary>Updates a facility's editable fields; the ID stays stable.</summary>
    public FacilityProfile UpdateFacility(
        LoginSession? session,
        string? facilityId,
        FacilityUpdateRequest request)
    {
        _authorization.RequireRole(session, Role.Admin);

        if (request is null)
        {
            throw new ArgumentNullException(nameof(request));
        }

        Facility facility = FindRequiredFacility(facilityId);
        string name = ValidateName(request.Name);
        EnsureUniqueName(name, facility.FacilityId);
        string type = ValidateType(request.Type);
        string locationId = ValidateLocation(request.LocationId);
        ValidationHelper.RequirePositive(request.Capacity, "Capacity");

        string oldName = facility.Name;
        string oldType = facility.Type;
        string oldLocationId = facility.LocationId;
        int oldCapacity = facility.Capacity;

        facility.Name = name;
        facility.Type = type;
        facility.LocationId = locationId;
        facility.Capacity = request.Capacity;
        _store.RebuildIndexes();

        try
        {
            SaveFacilityFile();
            ActivityLogger.Append(
                _store,
                session!.UserId,
                "FacilityUpdated",
                "Updated facility " + name + " (" + facility.FacilityId + ")");
        }
        catch (StorageException exception)
        {
            facility.Name = oldName;
            facility.Type = oldType;
            facility.LocationId = oldLocationId;
            facility.Capacity = oldCapacity;
            _store.RebuildIndexes();
            RestoreFacilityFile(exception);
            throw;
        }

        return CreateProfile(facility);
    }

    /// <summary>Activates or deactivates a facility without deleting history.</summary>
    public FacilityProfile SetFacilityActive(
        LoginSession? session,
        string? facilityId,
        bool isActive)
    {
        _authorization.RequireRole(session, Role.Admin);

        Facility facility = FindRequiredFacility(facilityId);

        if (facility.IsActive == isActive)
        {
            return CreateProfile(facility);
        }

        bool oldIsActive = facility.IsActive;
        facility.IsActive = isActive;
        _store.RebuildIndexes();

        try
        {
            SaveFacilityFile();

            string actionType = isActive ? "FacilityActivated" : "FacilityDeactivated";
            string word = isActive ? "Activated" : "Deactivated";
            ActivityLogger.Append(
                _store,
                session!.UserId,
                actionType,
                word + " facility " + facility.Name + " (" + facility.FacilityId + ")");
        }
        catch (StorageException exception)
        {
            facility.IsActive = oldIsActive;
            _store.RebuildIndexes();
            RestoreFacilityFile(exception);
            throw;
        }

        return CreateProfile(facility);
    }

    /// <summary>Convenience wrapper for <see cref="SetFacilityActive"/>.</summary>
    public FacilityProfile DeactivateFacility(LoginSession? session, string? facilityId)
    {
        return SetFacilityActive(session, facilityId, false);
    }

    /// <summary>Convenience wrapper for <see cref="SetFacilityActive"/>.</summary>
    public FacilityProfile ActivateFacility(LoginSession? session, string? facilityId)
    {
        return SetFacilityActive(session, facilityId, true);
    }

    /// <summary>
    /// Hard-deletes a facility only when no reservation references it.
    /// Otherwise ConflictException recommends deactivation instead.
    /// </summary>
    public void DeleteFacility(LoginSession? session, string? facilityId)
    {
        _authorization.RequireRole(session, Role.Admin);

        Facility facility = FindRequiredFacility(facilityId);
        EnsureFacilityCanBeDeleted(facility);
        int facilityIndex = _store.Facilities.IndexOf(facility);

        _store.Facilities.Remove(facility);
        _store.RebuildIndexes();

        try
        {
            SaveFacilityFile();
            ActivityLogger.Append(
                _store,
                session!.UserId,
                "FacilityDeleted",
                "Deleted facility " + facility.Name + " (" + facility.FacilityId + ")");
        }
        catch (StorageException exception)
        {
            if (facilityIndex >= 0)
            {
                _store.Facilities.InsertAt(facilityIndex, facility);
            }

            _store.RebuildIndexes();
            RestoreFacilityFile(exception);
            throw;
        }
    }

    private Facility FindRequiredFacility(string? facilityId)
    {
        string key = ValidationHelper.RequireText(
            facilityId,
            "FacilityId",
            maxLength: 40);

        if (!_store.FacilitiesById.TryGet(key, out Facility facility))
        {
            throw new NotFoundException("Facility '" + key + "' was not found.");
        }

        return facility;
    }

    private static string ValidateName(string? value)
    {
        return ValidationHelper.RequireText(value, "Name", maxLength: 150);
    }

    private static string ValidateType(string? value)
    {
        return ValidationHelper.RequireText(value, "Type", maxLength: 100);
    }

    private string ValidateLocation(string? locationId)
    {
        string key = ValidationHelper.RequireText(
            locationId,
            "LocationId",
            maxLength: 40);
        CampusLocation[] locations = _store.CampusLocations.ToArray();

        for (int i = 0; i < locations.Length; i++)
        {
            if (locations[i].LocationId == key)
            {
                return key;
            }
        }

        throw new ValidationException(
            "LocationId",
            "Select an existing campus location.");
    }

    private void EnsureUniqueName(string name, string? excludedFacilityId)
    {
        if (_store.FacilitiesByName.TryGet(name, out Facility existing)
            && existing.FacilityId != excludedFacilityId)
        {
            throw new DuplicateException(
                "Name",
                "A facility named '" + name + "' already exists.");
        }
    }

    private string ResolveFacilityIdForCreate(string? requestedFacilityId)
    {
        if (!string.IsNullOrWhiteSpace(requestedFacilityId))
        {
            string explicitId = ValidationHelper.RequireText(
                requestedFacilityId,
                "FacilityId",
                maxLength: 40);

            if (_store.FacilitiesById.ContainsKey(explicitId))
            {
                throw new DuplicateException(
                    "FacilityId",
                    "Facility ID '" + explicitId + "' already exists.");
            }

            return explicitId;
        }

        Facility[] facilities = _store.Facilities.ToArray();
        string[] existingIds = new string[facilities.Length];

        for (int i = 0; i < facilities.Length; i++)
        {
            existingIds[i] = facilities[i].FacilityId;
        }

        return IdGenerator.NextId(FacilityPrefix, existingIds);
    }

    private void EnsureFacilityCanBeDeleted(Facility facility)
    {
        Reservation[] reservations = _store.Reservations.ToArray();
        int reservationCount = 0;

        for (int i = 0; i < reservations.Length; i++)
        {
            if (reservations[i].FacilityId == facility.FacilityId)
            {
                reservationCount++;
            }
        }

        if (reservationCount == 0)
        {
            return;
        }

        throw new ConflictException(
            "Cannot delete facility '" + facility.Name + "' because "
            + reservationCount + " reservation(s) still reference it. "
            + "Deactivate the facility instead so booking history stays intact.");
    }

    private FacilityProfile[] BuildProfilesFromNameIndex(bool descending)
    {
        string[] names = _store.FacilityNames.InOrder();
        CustomLinkedList<FacilityProfile> profiles =
            new CustomLinkedList<FacilityProfile>();

        for (int i = 0; i < names.Length; i++)
        {
            if (_store.FacilitiesByName.TryGet(names[i], out Facility facility))
            {
                profiles.AddLast(CreateProfile(facility));
            }
        }

        FacilityProfile[] result = profiles.ToArray();

        if (descending)
        {
            ReverseArray(result);
        }

        return result;
    }

    private FacilityProfile[] BuildAllProfiles()
    {
        Facility[] facilities = _store.Facilities.ToArray();
        FacilityProfile[] profiles = new FacilityProfile[facilities.Length];

        for (int i = 0; i < facilities.Length; i++)
        {
            profiles[i] = CreateProfile(facilities[i]);
        }

        return profiles;
    }

    private FacilityProfile CreateProfile(Facility facility)
    {
        string locationName = "(missing location)";
        CampusLocation[] locations = _store.CampusLocations.ToArray();

        for (int i = 0; i < locations.Length; i++)
        {
            if (locations[i].LocationId == facility.LocationId)
            {
                locationName = locations[i].Name;
                break;
            }
        }

        int reservationCount = 0;
        int confirmedCount = 0;
        Reservation[] reservations = _store.Reservations.ToArray();

        for (int i = 0; i < reservations.Length; i++)
        {
            if (reservations[i].FacilityId != facility.FacilityId)
            {
                continue;
            }

            reservationCount++;

            if (reservations[i].Status == ReservationStatus.Confirmed)
            {
                confirmedCount++;
            }
        }

        FacilityProfile profile = new FacilityProfile();
        profile.FacilityId = facility.FacilityId;
        profile.Name = facility.Name;
        profile.Type = facility.Type;
        profile.LocationId = facility.LocationId;
        profile.LocationName = locationName;
        profile.Capacity = facility.Capacity;
        profile.IsActive = facility.IsActive;
        profile.ReservationCount = reservationCount;
        profile.ConfirmedReservationCount = confirmedCount;
        return profile;
    }

    private static bool MatchesSearch(FacilityProfile profile, string term)
    {
        return ContainsText(profile.FacilityId, term)
            || ContainsText(profile.Name, term)
            || ContainsText(profile.Type, term)
            || ContainsText(profile.LocationId, term)
            || ContainsText(profile.LocationName, term)
            || ContainsText(profile.Capacity.ToString(), term);
    }

    private static bool ContainsText(string? value, string term)
    {
        if (string.IsNullOrEmpty(value))
        {
            return false;
        }

        return value.IndexOf(term, StringComparison.OrdinalIgnoreCase) >= 0;
    }

    private static void SortProfiles(
        FacilityProfile[] profiles,
        FacilitySortField sortBy,
        bool descending)
    {
        SortAlgorithms.MergeSort(profiles, new FacilityProfileComparer(sortBy));

        if (descending)
        {
            ReverseArray(profiles);
        }
    }

    private static void ReverseArray<T>(T[] items)
    {
        int left = 0;
        int right = items.Length - 1;

        while (left < right)
        {
            T temporary = items[left];
            items[left] = items[right];
            items[right] = temporary;
            left++;
            right--;
        }
    }

    private void SaveFacilityFile()
    {
        new FacilityRepository(_store.DataFolder).SaveAll(_store.Facilities.ToArray());
    }

    private void RestoreFacilityFile(Exception originalException)
    {
        try
        {
            SaveFacilityFile();
        }
        catch (StorageException restoreException)
        {
            throw new StorageException(
                originalException.Message
                + " The in-memory data was restored, but the previous text data file "
                + "could not be rewritten: " + restoreException.Message,
                originalException);
        }
    }

    /// <summary>Orders facilities by one chosen field with name/ID tie-breaks.</summary>
    private sealed class FacilityProfileComparer : IComparer<FacilityProfile>
    {
        private readonly FacilitySortField _sortBy;

        public FacilityProfileComparer(FacilitySortField sortBy)
        {
            _sortBy = sortBy;
        }

        public int Compare(FacilityProfile? first, FacilityProfile? second)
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

            int result;

            switch (_sortBy)
            {
                case FacilitySortField.FacilityId:
                    result = CompareText(first.FacilityId, second.FacilityId);
                    break;
                case FacilitySortField.Name:
                    result = CompareText(first.Name, second.Name);
                    break;
                case FacilitySortField.Type:
                    result = CompareText(first.Type, second.Type);
                    break;
                case FacilitySortField.Location:
                    result = CompareText(first.LocationName, second.LocationName);
                    break;
                case FacilitySortField.Capacity:
                    result = first.Capacity.CompareTo(second.Capacity);
                    break;
                default:
                    result = 0;
                    break;
            }

            if (result != 0)
            {
                return result;
            }

            return CompareText(first.Name, second.Name);
        }

        private static int CompareText(string? first, string? second)
        {
            return string.Compare(
                first ?? string.Empty,
                second ?? string.Empty,
                StringComparison.OrdinalIgnoreCase);
        }
    }

    /// <summary>Orders location choices alphabetically by display name.</summary>
    private sealed class LocationOptionComparer : IComparer<FacilityLocationOption>
    {
        public int Compare(FacilityLocationOption? first, FacilityLocationOption? second)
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

            int result = string.Compare(
                first.Name,
                second.Name,
                StringComparison.OrdinalIgnoreCase);

            if (result != 0)
            {
                return result;
            }

            return string.CompareOrdinal(first.LocationId, second.LocationId);
        }
    }
}
