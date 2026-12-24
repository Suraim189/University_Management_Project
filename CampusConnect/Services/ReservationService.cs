using System.Globalization;
using CampusConnect.Algorithms;
using CampusConnect.DataAccess;
using CampusConnect.DataStructures;
using CampusConnect.Models;
using CampusConnect.Utilities;

namespace CampusConnect.Services;

/// <summary>Columns that the reservation list can be sorted by.</summary>
public enum ReservationSortField
{
    ReservationId,
    Facility,
    StartTime,
    EndTime,
    Status,
    CreatedAt
}

/// <summary>
/// Facility reservation rules: authorization, future date/time validation,
/// overlap rejection against Confirmed bookings, FCFS waiting queue and
/// promotion, safe stack-based undo, synchronized indexes, persistence and
/// activity logging. Admin accounts see and cancel any reservation and may
/// explicitly override a conflict with a logged reason. Faculty and Student
/// accounts see and manage only their own reservations.
/// </summary>
public sealed class ReservationService
{
    private const string ReservationPrefix = "RSV";
    private const string CancelUndoAction = "Cancel";
    private const string DeleteWaitlistedUndoAction = "DeleteWaitlisted";

    private readonly CampusDataStore _store;
    private readonly AuthorizationService _authorization;
    private readonly CustomStack<ReservationUndoAction> _undoStack =
        new CustomStack<ReservationUndoAction>();

    public ReservationService(CampusDataStore store, AuthorizationService authorization)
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
    /// Returns a filtered, sorted copy of the reservations visible to the
    /// signed-in user. Exact ID search uses the hash table; unfiltered
    /// StartTime sorting walks the reservation start-time BST.
    /// Complexity: O(n) copy plus O(n log n) sorting when another field is used.
    /// </summary>
    public ReservationProfile[] GetReservations(
        LoginSession? session,
        string? searchText,
        ReservationSortField sortBy,
        bool descending)
    {
        _authorization.RequireAuthenticated(session);

        string trimmedSearch = searchText is null ? string.Empty : searchText.Trim();

        if (trimmedSearch.Length == 0 && sortBy == ReservationSortField.StartTime)
        {
            return BuildProfilesFromStartTimeIndex(session!, descending);
        }

        if (trimmedSearch.Length > 0
            && _store.ReservationsById.TryGet(trimmedSearch, out Reservation exact)
            && CanViewReservation(session!, exact))
        {
            return new ReservationProfile[] { CreateProfile(exact) };
        }

        Reservation[] reservations = _store.Reservations.ToArray();
        CustomLinkedList<ReservationProfile> visible =
            new CustomLinkedList<ReservationProfile>();

        for (int i = 0; i < reservations.Length; i++)
        {
            if (!CanViewReservation(session!, reservations[i]))
            {
                continue;
            }

            ReservationProfile profile = CreateProfile(reservations[i]);

            if (trimmedSearch.Length == 0 || MatchesSearch(profile, trimmedSearch))
            {
                visible.AddLast(profile);
            }
        }

        ReservationProfile[] result = visible.ToArray();
        SortProfiles(result, sortBy, descending);
        return result;
    }

    /// <summary>
    /// Finds one reservation by exact ID using the hash table. A user who is
    /// not allowed to view that reservation receives null. Average O(1).
    /// </summary>
    public ReservationProfile? FindByReservationId(
        LoginSession? session,
        string? reservationId)
    {
        _authorization.RequireAuthenticated(session);

        string key = ValidationHelper.RequireText(
            reservationId,
            "ReservationId",
            maxLength: 40);

        if (!_store.ReservationsById.TryGet(key, out Reservation reservation))
        {
            return null;
        }

        if (!CanViewReservation(session!, reservation))
        {
            return null;
        }

        return CreateProfile(reservation);
    }

    /// <summary>
    /// Returns the waiting requests for one facility in strict first-come,
    /// first-served order (CreatedAt, then ReservationId) using a custom
    /// queue. Complexity: O(k log k) for k waitlisted requests.
    /// </summary>
    public ReservationProfile[] GetWaitingList(
        LoginSession? session,
        string? facilityId)
    {
        _authorization.RequireAuthenticated(session);

        Facility facility = FindRequiredFacility(facilityId);
        CustomQueue<Reservation> queue = BuildWaitingQueue(facility.FacilityId);
        CustomLinkedList<ReservationProfile> ordered =
            new CustomLinkedList<ReservationProfile>();

        while (!queue.IsEmpty)
        {
            ordered.AddLast(CreateProfile(queue.Dequeue()));
        }

        return ordered.ToArray();
    }

    /// <summary>
    /// Creates a Confirmed booking for a free slot, a Waitlisted request when
    /// JoinWaitlist is true, or an Admin override with a logged reason.
    /// Overlapping Confirmed reservations for the same facility are rejected
    /// unless an Admin explicitly overrides with a reason.
    /// </summary>
    public ReservationProfile CreateReservation(
        LoginSession? session,
        ReservationCreateRequest request)
    {
        _authorization.RequireAuthenticated(session);

        if (request is null)
        {
            throw new ArgumentNullException(nameof(request));
        }

        bool isAdmin = session!.Role == Role.Admin;

        if (request.AllowAdminOverride && !isAdmin)
        {
            throw new AuthorizationException(
                "Only Admin accounts may override a reservation conflict.");
        }

        Facility facility = FindRequiredFacility(request.FacilityId);
        ValidateTimeRange(request.StartTime, request.EndTime);

        if (!facility.IsActive)
        {
            throw new ValidationException(
                "FacilityId",
                "Facility '" + facility.Name + "' is inactive and cannot be booked.");
        }

        Reservation? conflict = FindConflictingConfirmedReservation(
            facility.FacilityId,
            request.StartTime,
            request.EndTime);
        ReservationStatus status;
        string actionType;
        string description;

        if (conflict is null)
        {
            status = ReservationStatus.Confirmed;
            actionType = "ReservationAdded";
            description = "Booked " + facility.Name + " for " + session.Username
                + " from " + FormatTime(request.StartTime) + " to "
                + FormatTime(request.EndTime);
        }
        else if (request.AllowAdminOverride)
        {
            string reason = ValidationHelper.RequireText(
                request.OverrideReason,
                "OverrideReason",
                maxLength: 300);
            status = ReservationStatus.Confirmed;
            actionType = "ReservationOverride";
            description = "Admin override by " + session.Username + " for "
                + facility.Name + " over conflicting reservation "
                + conflict.ReservationId + "; reason: " + reason;
        }
        else if (request.JoinWaitlist)
        {
            status = ReservationStatus.Waitlisted;
            actionType = "ReservationWaitlisted";
            description = "Joined waiting list for " + facility.Name + " for "
                + session.Username + " from " + FormatTime(request.StartTime)
                + " to " + FormatTime(request.EndTime);
        }
        else
        {
            throw new ConflictException(
                "This facility is already booked during the requested time by "
                + "reservation '" + conflict.ReservationId
                + "'. Join the waiting list or choose another slot.");
        }

        string reservationId = GenerateNextReservationId();
        Reservation reservation = new Reservation
        {
            ReservationId = reservationId,
            UserId = session.UserId,
            FacilityId = facility.FacilityId,
            StartTime = request.StartTime,
            EndTime = request.EndTime,
            Status = status,
            CreatedAt = DateTime.Now
        };

        _store.Reservations.AddLast(reservation);
        _store.RebuildIndexes();

        try
        {
            SaveReservationFile();
            ActivityLogger.Append(
                _store,
                session.UserId,
                actionType,
                description + " (" + reservationId + ")");
        }
        catch (StorageException exception)
        {
            _store.Reservations.Remove(reservation);
            _store.RebuildIndexes();
            RestoreReservationFile(exception);
            throw;
        }

        return CreateProfile(reservation);
    }

    /// <summary>
    /// Cancels a reservation. Cancelling a Confirmed booking promotes the
    /// earliest eligible Waitlisted request for that facility after
    /// revalidation. Undo is pushed only when nothing was promoted.
    /// </summary>
    public ReservationCancelResult CancelReservation(
        LoginSession? session,
        string? reservationId)
    {
        _authorization.RequireAuthenticated(session);

        Reservation reservation = FindRequiredReservation(reservationId);

        if (!CanManageReservation(session!, reservation))
        {
            throw new AuthorizationException(
                "You can only cancel your own reservations.");
        }

        if (reservation.Status == ReservationStatus.Cancelled)
        {
            throw new ConflictException(
                "Reservation '" + reservation.ReservationId + "' is already cancelled.");
        }

        if (reservation.Status == ReservationStatus.Completed)
        {
            throw new ConflictException(
                "Completed reservations cannot be cancelled.");
        }

        ReservationStatus previousStatus = reservation.Status;
        reservation.Status = ReservationStatus.Cancelled;
        Reservation? promoted = null;

        if (previousStatus == ReservationStatus.Confirmed)
        {
            promoted = PromoteNextEligibleReservation(reservation.FacilityId);
        }

        _store.RebuildIndexes();

        try
        {
            SaveReservationFile();
            ActivityLogger.ActivityEntry[] entries = BuildCancelActivities(reservation, promoted);
            ActivityLogBatch(entries, session!.UserId);
        }
        catch (StorageException exception)
        {
            if (promoted is not null)
            {
                promoted.Status = ReservationStatus.Waitlisted;
            }

            reservation.Status = previousStatus;
            _store.RebuildIndexes();
            RestoreReservationFile(exception);
            throw;
        }

        bool canUndo = promoted is null;
        ReservationCancelResult result = new ReservationCancelResult();
        result.Cancelled = CreateProfile(reservation);
        result.Promoted = promoted is null ? null : CreateProfile(promoted);
        result.CanUndo = canUndo;

        if (canUndo)
        {
            ReservationUndoAction action = new ReservationUndoAction();
            action.ActionType = CancelUndoAction;
            action.PerformedByUserId = session!.UserId;
            action.Reservation = reservation;
            action.PreviousStatus = previousStatus;
            _undoStack.Push(action);
        }

        return result;
    }

    /// <summary>
    /// Deletes a Waitlisted request only. Confirmed and Pending bookings must
    /// be cancelled instead. The removal can be undone safely.
    /// </summary>
    public void DeleteWaitlistedReservation(
        LoginSession? session,
        string? reservationId)
    {
        _authorization.RequireAuthenticated(session);

        Reservation reservation = FindRequiredReservation(reservationId);

        if (!CanManageReservation(session!, reservation))
        {
            throw new AuthorizationException(
                "You can only delete your own waiting-list requests.");
        }

        if (reservation.Status != ReservationStatus.Waitlisted)
        {
            throw new ConflictException(
                "Only Waitlisted requests can be deleted. Cancel a confirmed "
                + "booking instead.");
        }

        int originalIndex = _store.Reservations.IndexOf(reservation);
        _store.Reservations.Remove(reservation);
        _store.RebuildIndexes();

        try
        {
            SaveReservationFile();
            ActivityLogger.Append(
                _store,
                session!.UserId,
                "ReservationWaitlistDeleted",
                "Deleted waitlisted reservation for " + reservation.FacilityId
                    + " (" + reservation.ReservationId + ")");
        }
        catch (StorageException exception)
        {
            if (originalIndex >= 0)
            {
                _store.Reservations.InsertAt(originalIndex, reservation);
            }

            _store.RebuildIndexes();
            RestoreReservationFile(exception);
            throw;
        }

        ReservationUndoAction action = new ReservationUndoAction();
        action.ActionType = DeleteWaitlistedUndoAction;
        action.PerformedByUserId = session!.UserId;
        action.Reservation = reservation;
        action.PreviousStatus = ReservationStatus.Waitlisted;
        action.PreviousIndex = originalIndex;
        _undoStack.Push(action);
    }

    /// <summary>
    /// True when the signed-in user is allowed to undo the latest safe
    /// reservation action. Read-only check; does not change data.
    /// </summary>
    public bool CanUndo(LoginSession? session)
    {
        _authorization.RequireAuthenticated(session);

        if (_undoStack.IsEmpty)
        {
            return false;
        }

        ReservationUndoAction action = _undoStack.Peek();
        return session!.Role == Role.Admin
            || action.PerformedByUserId == session.UserId;
    }

    /// <summary>
    /// Reverses the latest safe action: a cancellation where nobody was
    /// promoted, or a deleted Waitlisted request. The action is revalidated
    /// first so undo never creates an overlap or books an inactive facility.
    /// </summary>
    public ReservationUndoResult UndoLastAction(LoginSession? session)
    {
        _authorization.RequireAuthenticated(session);

        if (_undoStack.IsEmpty)
        {
            throw new InvalidOperationException(
                "There is no safe reservation change to undo.");
        }

        ReservationUndoAction action = _undoStack.Peek();

        if (session!.Role != Role.Admin
            && action.PerformedByUserId != session.UserId)
        {
            throw new AuthorizationException(
                "You can only undo your own reservation changes.");
        }

        if (action.ActionType == CancelUndoAction)
        {
            return UndoCancellation(session, action);
        }

        if (action.ActionType == DeleteWaitlistedUndoAction)
        {
            return UndoWaitlistDeletion(session, action);
        }

        throw new InvalidOperationException(
            "The latest reservation action cannot be undone safely.");
    }

    private ReservationUndoResult UndoCancellation(
        LoginSession session,
        ReservationUndoAction action)
    {
        Reservation reservation = action.Reservation;

        if (reservation.Status != ReservationStatus.Cancelled)
        {
            throw new ConflictException(
                "Reservation '" + reservation.ReservationId
                + "' changed after cancellation and can no longer be restored.");
        }

        if (action.PreviousStatus == ReservationStatus.Confirmed)
        {
            EnsureCancellationCanBeRestored(reservation);
        }

        ReservationStatus cancelledStatus = reservation.Status;
        reservation.Status = action.PreviousStatus;
        _store.RebuildIndexes();

        try
        {
            SaveReservationFile();
            ActivityLogger.Append(
                _store,
                session.UserId,
                "ReservationUndo",
                "Undid cancellation of reservation " + reservation.ReservationId
                    + " and restored status to " + action.PreviousStatus + ".");
        }
        catch (StorageException exception)
        {
            reservation.Status = cancelledStatus;
            _store.RebuildIndexes();
            RestoreReservationFile(exception);
            throw;
        }

        _undoStack.Pop();

        ReservationUndoResult result = new ReservationUndoResult();
        result.ActionType = "CancellationUndone";
        result.Reservation = CreateProfile(reservation);
        return result;
    }

    private ReservationUndoResult UndoWaitlistDeletion(
        LoginSession session,
        ReservationUndoAction action)
    {
        Reservation reservation = action.Reservation;

        if (_store.ReservationsById.ContainsKey(reservation.ReservationId))
        {
            throw new ConflictException(
                "Reservation '" + reservation.ReservationId
                + "' already exists again and cannot be reinserted.");
        }

        int insertIndex = action.PreviousIndex;

        if (insertIndex < 0 || insertIndex > _store.Reservations.Count)
        {
            insertIndex = _store.Reservations.Count;
        }

        _store.Reservations.InsertAt(insertIndex, reservation);
        _store.RebuildIndexes();

        try
        {
            SaveReservationFile();
            ActivityLogger.Append(
                _store,
                session.UserId,
                "ReservationUndo",
                "Restored deleted waitlisted reservation "
                    + reservation.ReservationId + ".");
        }
        catch (StorageException exception)
        {
            _store.Reservations.Remove(reservation);
            _store.RebuildIndexes();
            RestoreReservationFile(exception);
            throw;
        }

        _undoStack.Pop();

        ReservationUndoResult result = new ReservationUndoResult();
        result.ActionType = "WaitlistDeletionUndone";
        result.Reservation = CreateProfile(reservation);
        return result;
    }

    private void EnsureCancellationCanBeRestored(Reservation reservation)
    {
        if (!_store.FacilitiesById.TryGet(reservation.FacilityId, out Facility facility))
        {
            throw new ConflictException(
                "The facility for this reservation no longer exists.");
        }

        if (!facility.IsActive)
        {
            throw new ConflictException(
                "Cannot restore the booking because facility '" + facility.Name
                + "' is inactive.");
        }

        if (reservation.StartTime <= DateTime.Now)
        {
            throw new ConflictException(
                "Cannot restore the booking because its start time has passed.");
        }

        Reservation? conflict = FindConflictingConfirmedReservation(
            reservation.FacilityId,
            reservation.StartTime,
            reservation.EndTime,
            excludedReservation: reservation);

        if (conflict is not null)
        {
            throw new ConflictException(
                "Cannot undo the cancellation because reservation '"
                + conflict.ReservationId + "' now occupies that slot.");
        }
    }

    private Reservation? PromoteNextEligibleReservation(string facilityId)
    {
        CustomQueue<Reservation> queue = BuildWaitingQueue(facilityId);

        while (!queue.IsEmpty)
        {
            Reservation candidate = queue.Dequeue();

            if (!IsEligibleForPromotion(candidate))
            {
                continue;
            }

            candidate.Status = ReservationStatus.Confirmed;
            return candidate;
        }

        return null;
    }

    private bool IsEligibleForPromotion(Reservation candidate)
    {
        if (candidate.Status != ReservationStatus.Waitlisted)
        {
            return false;
        }

        if (candidate.StartTime >= candidate.EndTime
            || candidate.StartTime <= DateTime.Now)
        {
            return false;
        }

        if (!_store.FacilitiesById.TryGet(candidate.FacilityId, out Facility facility))
        {
            return false;
        }

        if (!facility.IsActive)
        {
            return false;
        }

        Reservation? conflict = FindConflictingConfirmedReservation(
            candidate.FacilityId,
            candidate.StartTime,
            candidate.EndTime,
            excludedReservation: candidate);

        return conflict is null;
    }

    /// <summary>
    /// Collects Waitlisted requests for one facility into a custom FCFS queue
    /// ordered by CreatedAt and then ReservationId. Eligible requests are
    /// always picked from the front of this queue.
    /// </summary>
    private CustomQueue<Reservation> BuildWaitingQueue(string facilityId)
    {
        Reservation[] reservations = _store.Reservations.ToArray();
        CustomLinkedList<Reservation> waitlisted = new CustomLinkedList<Reservation>();

        for (int i = 0; i < reservations.Length; i++)
        {
            Reservation reservation = reservations[i];
            bool sameFacility = reservation.FacilityId == facilityId;
            bool isWaiting = reservation.Status == ReservationStatus.Waitlisted;

            if (sameFacility && isWaiting)
            {
                waitlisted.AddLast(reservation);
            }
        }

        Reservation[] ordered = waitlisted.ToArray();
        SortAlgorithms.MergeSort(ordered, new WaitingOrderComparer());
        CustomQueue<Reservation> queue = new CustomQueue<Reservation>();

        for (int i = 0; i < ordered.Length; i++)
        {
            queue.Enqueue(ordered[i]);
        }

        return queue;
    }

    private Reservation? FindConflictingConfirmedReservation(
        string facilityId,
        DateTime startTime,
        DateTime endTime,
        Reservation? excludedReservation = null)
    {
        Reservation[] reservations = _store.Reservations.ToArray();

        for (int i = 0; i < reservations.Length; i++)
        {
            Reservation existing = reservations[i];

            if (ReferenceEquals(existing, excludedReservation))
            {
                continue;
            }

            if (existing.FacilityId != facilityId)
            {
                continue;
            }

            if (existing.Status != ReservationStatus.Confirmed)
            {
                continue;
            }

            if (Overlaps(startTime, endTime, existing.StartTime, existing.EndTime))
            {
                return existing;
            }
        }

        return null;
    }

    /// <summary>
    /// Half-open interval overlap test: back-to-back bookings where one ends
    /// exactly when the next starts are allowed.
    /// </summary>
    private static bool Overlaps(
        DateTime firstStart,
        DateTime firstEnd,
        DateTime secondStart,
        DateTime secondEnd)
    {
        return firstStart < secondEnd && firstEnd > secondStart;
    }

    private static void ValidateTimeRange(DateTime startTime, DateTime endTime)
    {
        if (startTime == default)
        {
            throw new ValidationException("StartTime", "Start time is required.");
        }

        if (endTime == default)
        {
            throw new ValidationException("EndTime", "End time is required.");
        }

        if (startTime >= endTime)
        {
            throw new ValidationException(
                "EndTime",
                "End time must be after start time.");
        }

        if (startTime <= DateTime.Now)
        {
            throw new ValidationException(
                "StartTime",
                "Start time must be in the future.");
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
            throw new ValidationException(
                "FacilityId",
                "Select an existing facility.");
        }

        return facility;
    }

    private Reservation FindRequiredReservation(string? reservationId)
    {
        string key = ValidationHelper.RequireText(
            reservationId,
            "ReservationId",
            maxLength: 40);

        if (!_store.ReservationsById.TryGet(key, out Reservation reservation))
        {
            throw new NotFoundException(
                "Reservation '" + key + "' was not found.");
        }

        return reservation;
    }

    private static bool CanViewReservation(
        LoginSession session,
        Reservation reservation)
    {
        return session.Role == Role.Admin || reservation.UserId == session.UserId;
    }

    private static bool CanManageReservation(
        LoginSession session,
        Reservation reservation)
    {
        return session.Role == Role.Admin || reservation.UserId == session.UserId;
    }

    private string GenerateNextReservationId()
    {
        Reservation[] reservations = _store.Reservations.ToArray();
        string[] existingIds = new string[reservations.Length];

        for (int i = 0; i < reservations.Length; i++)
        {
            existingIds[i] = reservations[i].ReservationId;
        }

        return IdGenerator.NextId(ReservationPrefix, existingIds);
    }

    private ReservationProfile[] BuildProfilesFromStartTimeIndex(
        LoginSession session,
        bool descending)
    {
        Reservation[] ordered = _store.ReservationsByStartTime.InOrder();
        CustomLinkedList<ReservationProfile> profiles =
            new CustomLinkedList<ReservationProfile>();

        for (int i = 0; i < ordered.Length; i++)
        {
            if (CanViewReservation(session, ordered[i]))
            {
                profiles.AddLast(CreateProfile(ordered[i]));
            }
        }

        ReservationProfile[] result = profiles.ToArray();

        if (descending)
        {
            ReverseArray(result);
        }

        return result;
    }

    private ReservationProfile CreateProfile(Reservation reservation)
    {
        string username = "(missing account)";

        if (_store.UsersById.TryGet(reservation.UserId, out User user))
        {
            username = user.Username;
        }

        string facilityName = "(missing facility)";

        if (_store.FacilitiesById.TryGet(
            reservation.FacilityId,
            out Facility facility))
        {
            facilityName = facility.Name;
        }

        ReservationProfile profile = new ReservationProfile();
        profile.ReservationId = reservation.ReservationId;
        profile.UserId = reservation.UserId;
        profile.Username = username;
        profile.FacilityId = reservation.FacilityId;
        profile.FacilityName = facilityName;
        profile.StartTime = reservation.StartTime;
        profile.EndTime = reservation.EndTime;
        profile.Status = reservation.Status;
        profile.CreatedAt = reservation.CreatedAt;
        return profile;
    }

    private static bool MatchesSearch(ReservationProfile profile, string term)
    {
        return ContainsText(profile.ReservationId, term)
            || ContainsText(profile.FacilityId, term)
            || ContainsText(profile.FacilityName, term)
            || ContainsText(profile.UserId, term)
            || ContainsText(profile.Username, term)
            || ContainsText(profile.Status.ToString(), term)
            || ContainsText(FormatTime(profile.StartTime), term)
            || ContainsText(FormatTime(profile.EndTime), term);
    }

    private static bool ContainsText(string? value, string term)
    {
        if (string.IsNullOrEmpty(value))
        {
            return false;
        }

        return value.IndexOf(term, StringComparison.OrdinalIgnoreCase) >= 0;
    }

    private static string FormatTime(DateTime value)
    {
        return value.ToString("yyyy-MM-dd HH:mm", CultureInfo.InvariantCulture);
    }

    private static void SortProfiles(
        ReservationProfile[] profiles,
        ReservationSortField sortBy,
        bool descending)
    {
        SortAlgorithms.MergeSort(profiles, new ReservationProfileComparer(sortBy));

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

    private ActivityLogger.ActivityEntry[] BuildCancelActivities(
        Reservation cancelled,
        Reservation? promoted)
    {
        if (promoted is null)
        {
            ActivityLogger.ActivityEntry[] single =
                new ActivityLogger.ActivityEntry[1];
            single[0] = new ActivityLogger.ActivityEntry(
                "ReservationCancelled",
                "Cancelled reservation " + cancelled.ReservationId + " for "
                    + CreateProfile(cancelled).FacilityName + ".");
            return single;
        }

        ActivityLogger.ActivityEntry[] entries =
            new ActivityLogger.ActivityEntry[2];
        entries[0] = new ActivityLogger.ActivityEntry(
            "ReservationCancelled",
            "Cancelled reservation " + cancelled.ReservationId + " for "
                + CreateProfile(cancelled).FacilityName + ".");
        entries[1] = new ActivityLogger.ActivityEntry(
            "ReservationPromoted",
            "Promoted waitlisted reservation " + promoted.ReservationId
                + " to Confirmed after cancellation of "
                + cancelled.ReservationId + ".");
        return entries;
    }

    private void ActivityLogBatch(
        ActivityLogger.ActivityEntry[] entries,
        string userId)
    {
        ActivityLogger.AppendBatch(_store, userId, entries);
    }

    private void SaveReservationFile()
    {
        new ReservationRepository(_store.DataFolder).SaveAll(
            _store.Reservations.ToArray());
    }

    private void RestoreReservationFile(Exception originalException)
    {
        try
        {
            SaveReservationFile();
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

    /// <summary>One pending stack-based undo entry for a safe change.</summary>
    private sealed class ReservationUndoAction
    {
        public string ActionType { get; set; } = string.Empty;

        public string PerformedByUserId { get; set; } = string.Empty;

        public Reservation Reservation { get; set; } = new Reservation();

        public ReservationStatus PreviousStatus { get; set; }

        public int PreviousIndex { get; set; }
    }

    /// <summary>Orders waiting requests by creation time then reservation ID.</summary>
    private sealed class WaitingOrderComparer : IComparer<Reservation>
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

            int byCreatedAt = first.CreatedAt.CompareTo(second.CreatedAt);

            if (byCreatedAt != 0)
            {
                return byCreatedAt;
            }

            return string.CompareOrdinal(first.ReservationId, second.ReservationId);
        }
    }

    /// <summary>Orders reservation rows by one chosen field and then ID.</summary>
    private sealed class ReservationProfileComparer : IComparer<ReservationProfile>
    {
        private readonly ReservationSortField _sortBy;

        public ReservationProfileComparer(ReservationSortField sortBy)
        {
            _sortBy = sortBy;
        }

        public int Compare(ReservationProfile? first, ReservationProfile? second)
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
                case ReservationSortField.ReservationId:
                    result = CompareText(first.ReservationId, second.ReservationId);
                    break;
                case ReservationSortField.Facility:
                    result = CompareText(first.FacilityName, second.FacilityName);
                    break;
                case ReservationSortField.StartTime:
                    result = first.StartTime.CompareTo(second.StartTime);
                    break;
                case ReservationSortField.EndTime:
                    result = first.EndTime.CompareTo(second.EndTime);
                    break;
                case ReservationSortField.Status:
                    result = first.Status.CompareTo(second.Status);
                    break;
                case ReservationSortField.CreatedAt:
                    result = first.CreatedAt.CompareTo(second.CreatedAt);
                    break;
                default:
                    result = 0;
                    break;
            }

            if (result != 0)
            {
                return result;
            }

            return string.CompareOrdinal(first.ReservationId, second.ReservationId);
        }

        private static int CompareText(string? first, string? second)
        {
            return string.Compare(
                first ?? string.Empty,
                second ?? string.Empty,
                StringComparison.OrdinalIgnoreCase);
        }
    }
}
