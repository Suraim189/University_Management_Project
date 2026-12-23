using System.IO;
using CampusConnect.DataAccess;
using CampusConnect.Models;
using CampusConnect.Services;
using CampusConnect.Utilities;
using Xunit;

namespace CampusConnect.Tests;

public sealed class ReservationServiceTests
{
    [Fact]
    public void Constructor_NullArguments_ThrowArgumentNullException()
    {
        CampusDataStore store = new CampusDataStore(Path.Combine(Path.GetTempPath(), "Unused"));

        Assert.Throws<ArgumentNullException>(
            () => new ReservationService(null!, new AuthorizationService()));
        Assert.Throws<ArgumentNullException>(
            () => new ReservationService(store, null!));
    }

    [Fact]
    public void Methods_WithoutSession_ThrowAuthorizationException()
    {
        string folder = CreateTempFolder();

        try
        {
            CampusDataStore store = CreateStore(folder);
            ReservationService service = CreateService(store);

            Assert.Throws<AuthorizationException>(
                () => service.GetReservations(null, null, ReservationSortField.StartTime, false));
            Assert.Throws<AuthorizationException>(
                () => service.GetWaitingList(null, "FCL-0001"));
            Assert.Throws<AuthorizationException>(
                () => service.FindByReservationId(null, "RSV-0001"));
            Assert.Throws<AuthorizationException>(
                () => service.CancelReservation(null, "RSV-0001"));
            Assert.Throws<AuthorizationException>(
                () => service.DeleteWaitlistedReservation(null, "RSV-0001"));
            Assert.Throws<AuthorizationException>(
                () => service.CanUndo(null));
            Assert.Throws<AuthorizationException>(
                () => service.UndoLastAction(null));
        }
        finally
        {
            DeleteTempFolder(folder);
        }
    }

    [Fact]
    public void CreateReservation_FreeSlot_CreatesConfirmedRecordIndexesFileAndActivity()
    {
        string folder = CreateTempFolder();

        try
        {
            CampusDataStore store = CreateStore(folder);
            ReservationService service = CreateService(store);
            DateTime start = FutureStart(9);
            ReservationCreateRequest request = CreateRequest("FCL-0001", start, start.AddHours(2));

            ReservationProfile profile = service.CreateReservation(
                CreateSession("USR-0002", "student1", Role.Student),
                request);

            Assert.Equal("RSV-0001", profile.ReservationId);
            Assert.Equal("USR-0002", profile.UserId);
            Assert.Equal("student1", profile.Username);
            Assert.Equal("FCL-0001", profile.FacilityId);
            Assert.Equal("CS Lab 1", profile.FacilityName);
            Assert.Equal(ReservationStatus.Confirmed, profile.Status);
            Assert.Equal(start, profile.StartTime);
            Assert.Equal(1, store.Reservations.Count);
            Assert.True(store.ReservationsById.ContainsKey("RSV-0001"));
            Assert.True(store.ReservationsByStartTime.Contains(store.Reservations.GetAt(0)));
            Assert.Equal("ReservationAdded", store.Activities.GetAt(0).ActionType);

            CampusDataStore reloaded = CampusDataStore.Load(folder);
            Assert.Equal(1, reloaded.Reservations.Count);
            Assert.True(reloaded.ReservationsById.TryGet("RSV-0001", out Reservation saved));
            Assert.Equal(ReservationStatus.Confirmed, saved.Status);
            Assert.True(reloaded.ReservationsByStartTime.Contains(saved));
        }
        finally
        {
            DeleteTempFolder(folder);
        }
    }

    [Fact]
    public void CreateReservation_InvalidTimeRange_ThrowsValidationException()
    {
        string folder = CreateTempFolder();

        try
        {
            CampusDataStore store = CreateStore(folder);
            ReservationService service = CreateService(store);
            LoginSession student = CreateSession("USR-0002", "student1", Role.Student);
            DateTime start = FutureStart(9);
            ReservationCreateRequest zeroStart = CreateRequest("FCL-0001", default, start);
            ReservationCreateRequest zeroEnd = CreateRequest("FCL-0001", start, default);
            ReservationCreateRequest equal = CreateRequest("FCL-0001", start, start);
            ReservationCreateRequest reversed = CreateRequest("FCL-0001", start, start.AddHours(-1));
            ReservationCreateRequest past = CreateRequest(
                "FCL-0001",
                DateTime.Now.AddHours(-2),
                DateTime.Now.AddHours(-1));

            ValidationException startError = Assert.Throws<ValidationException>(
                () => service.CreateReservation(student, zeroStart));
            ValidationException endError = Assert.Throws<ValidationException>(
                () => service.CreateReservation(student, zeroEnd));
            ValidationException equalError = Assert.Throws<ValidationException>(
                () => service.CreateReservation(student, equal));
            ValidationException reverseError = Assert.Throws<ValidationException>(
                () => service.CreateReservation(student, reversed));
            ValidationException pastError = Assert.Throws<ValidationException>(
                () => service.CreateReservation(student, past));

            Assert.Equal("StartTime", startError.FieldName);
            Assert.Equal("EndTime", endError.FieldName);
            Assert.Equal("EndTime", equalError.FieldName);
            Assert.Equal("EndTime", reverseError.FieldName);
            Assert.Equal("StartTime", pastError.FieldName);
            Assert.Equal(0, store.Reservations.Count);
        }
        finally
        {
            DeleteTempFolder(folder);
        }
    }

    [Fact]
    public void CreateReservation_MissingOrInactiveFacility_ThrowsValidationException()
    {
        string folder = CreateTempFolder();

        try
        {
            CampusDataStore store = CreateStore(folder);
            ReservationService service = CreateService(store);
            LoginSession student = CreateSession("USR-0002", "student1", Role.Student);
            DateTime start = FutureStart(9);
            ReservationCreateRequest missing = CreateRequest("FCL-9999", start, start.AddHours(1));
            ReservationCreateRequest inactive = CreateRequest("FCL-0003", start, start.AddHours(1));

            ValidationException missingError = Assert.Throws<ValidationException>(
                () => service.CreateReservation(student, missing));
            ValidationException inactiveError = Assert.Throws<ValidationException>(
                () => service.CreateReservation(student, inactive));

            Assert.Equal("FacilityId", missingError.FieldName);
            Assert.Equal("FacilityId", inactiveError.FieldName);
            Assert.Contains("inactive", inactiveError.Message);
            Assert.Equal(0, store.Reservations.Count);
        }
        finally
        {
            DeleteTempFolder(folder);
        }
    }

    [Fact]
    public void CreateReservation_OverlappingConfirmed_ThrowsConflictWhileBoundariesAndOtherFacilityAllowed()
    {
        string folder = CreateTempFolder();

        try
        {
            CampusDataStore store = CreateStore(folder);
            ReservationService service = CreateService(store);
            LoginSession student = CreateSession("USR-0002", "student1", Role.Student);
            DateTime start = FutureStart(9);
            service.CreateReservation(student, CreateRequest("FCL-0001", start, start.AddHours(2)));

            Assert.Throws<ConflictException>(
                () => service.CreateReservation(
                    student,
                    CreateRequest("FCL-0001", start, start.AddHours(2))));
            Assert.Throws<ConflictException>(
                () => service.CreateReservation(
                    student,
                    CreateRequest("FCL-0001", start.AddHours(1), start.AddHours(3))));
            Assert.Throws<ConflictException>(
                () => service.CreateReservation(
                    student,
                    CreateRequest("FCL-0001", start.AddHours(-1), start.AddHours(3))));
            Assert.Throws<ConflictException>(
                () => service.CreateReservation(
                    student,
                    CreateRequest(
                        "FCL-0001",
                        start.AddMinutes(30),
                        start.AddMinutes(90))));

            ReservationProfile backToBack = service.CreateReservation(
                student,
                CreateRequest("FCL-0001", start.AddHours(2), start.AddHours(4)));
            ReservationProfile otherFacility = service.CreateReservation(
                student,
                CreateRequest("FCL-0002", start, start.AddHours(2)));

            AddSeedReservation(
                store,
                "RSV-0099",
                "USR-0002",
                "FCL-0001",
                start.AddHours(5),
                start.AddHours(7),
                ReservationStatus.Cancelled,
                start.AddDays(-1));
            store.RebuildIndexes();
            ReservationProfile afterCancelled = service.CreateReservation(
                student,
                CreateRequest("FCL-0001", start.AddHours(5), start.AddHours(7)));

            Assert.Equal(ReservationStatus.Confirmed, backToBack.Status);
            Assert.Equal(ReservationStatus.Confirmed, otherFacility.Status);
            Assert.Equal(ReservationStatus.Confirmed, afterCancelled.Status);
            Assert.Equal(5, store.Reservations.Count);
        }
        finally
        {
            DeleteTempFolder(folder);
        }
    }

    [Fact]
    public void CreateReservation_ConflictWithJoinWaitlist_CreatesWaitlistedRecordAndLogs()
    {
        string folder = CreateTempFolder();

        try
        {
            CampusDataStore store = CreateStore(folder);
            ReservationService service = CreateService(store);
            LoginSession student = CreateSession("USR-0002", "student1", Role.Student);
            DateTime start = FutureStart(9);
            service.CreateReservation(student, CreateRequest("FCL-0001", start, start.AddHours(2)));
            ReservationCreateRequest waiting = CreateRequest("FCL-0001", start, start.AddHours(2));
            waiting.JoinWaitlist = true;

            ReservationProfile profile = service.CreateReservation(student, waiting);

            Assert.Equal("RSV-0002", profile.ReservationId);
            Assert.Equal(ReservationStatus.Waitlisted, profile.Status);
            Assert.Equal(2, store.Reservations.Count);
            Assert.Equal("ReservationWaitlisted", store.Activities.GetAt(1).ActionType);
            ReservationProfile[] waitingList = service.GetWaitingList(
                CreateSession("USR-0001", "admin", Role.Admin),
                "FCL-0001");
            Assert.Single(waitingList);

            CampusDataStore reloaded = CampusDataStore.Load(folder);
            Assert.True(reloaded.ReservationsById.TryGet("RSV-0002", out Reservation saved));
            Assert.Equal(ReservationStatus.Waitlisted, saved.Status);
        }
        finally
        {
            DeleteTempFolder(folder);
        }
    }

    [Fact]
    public void CreateReservation_AdminOverride_RequiresAdminAndReasonAndLogsOverride()
    {
        string folder = CreateTempFolder();

        try
        {
            CampusDataStore store = CreateStore(folder);
            ReservationService service = CreateService(store);
            LoginSession student = CreateSession("USR-0002", "student1", Role.Student);
            LoginSession admin = CreateSession("USR-0001", "admin", Role.Admin);
            DateTime start = FutureStart(9);
            service.CreateReservation(student, CreateRequest("FCL-0001", start, start.AddHours(2)));
            ReservationCreateRequest overrideRequest = CreateRequest(
                "FCL-0001",
                start,
                start.AddHours(2));
            overrideRequest.AllowAdminOverride = true;
            overrideRequest.OverrideReason = "Dean approved annual function setup";

            Assert.Throws<AuthorizationException>(
                () => service.CreateReservation(student, overrideRequest));

            overrideRequest.OverrideReason = " ";
            ValidationException reasonError = Assert.Throws<ValidationException>(
                () => service.CreateReservation(admin, overrideRequest));
            Assert.Equal("OverrideReason", reasonError.FieldName);

            overrideRequest.OverrideReason = "Dean approved annual function setup";
            ReservationProfile profile = service.CreateReservation(admin, overrideRequest);

            Assert.Equal(ReservationStatus.Confirmed, profile.Status);
            Assert.Equal("USR-0001", profile.UserId);
            Assert.Equal(2, store.Reservations.Count);
            Activity last = store.Activities.GetAt(store.Activities.Count - 1);
            Assert.Equal("ReservationOverride", last.ActionType);
            Assert.Contains("RSV-0001", last.Description);
            Assert.Contains("Dean approved annual function setup", last.Description);
        }
        finally
        {
            DeleteTempFolder(folder);
        }
    }

    [Fact]
    public void CancelReservation_ConfirmedWithWaitlist_PromotesEarliestCreatedAtFirst()
    {
        string folder = CreateTempFolder();

        try
        {
            CampusDataStore store = CreateStore(folder);
            DateTime start = FutureStart(9);
            DateTime created = DateTime.Now.AddHours(-3);
            AddSeedReservation(
                store,
                "RSV-0001",
                "USR-0002",
                "FCL-0001",
                start,
                start.AddHours(2),
                ReservationStatus.Confirmed,
                created);
            AddSeedReservation(
                store,
                "RSV-0002",
                "USR-0003",
                "FCL-0001",
                start,
                start.AddHours(2),
                ReservationStatus.Waitlisted,
                created.AddMinutes(2));
            AddSeedReservation(
                store,
                "RSV-0003",
                "USR-0004",
                "FCL-0001",
                start,
                start.AddHours(2),
                ReservationStatus.Waitlisted,
                created.AddMinutes(1));
            store.RebuildIndexes();
            ReservationService service = CreateService(store);

            ReservationCancelResult result = service.CancelReservation(
                CreateSession("USR-0002", "student1", Role.Student),
                "RSV-0001");

            Assert.Equal(ReservationStatus.Cancelled, result.Cancelled.Status);
            Assert.NotNull(result.Promoted);
            Assert.Equal("RSV-0003", result.Promoted!.ReservationId);
            Assert.Equal(ReservationStatus.Confirmed, result.Promoted.Status);
            Assert.False(result.CanUndo);
            Assert.True(store.ReservationsById.TryGet("RSV-0002", out Reservation stillWaiting));
            Assert.Equal(ReservationStatus.Waitlisted, stillWaiting.Status);
            Assert.True(store.ReservationsById.TryGet("RSV-0003", out Reservation promoted));
            Assert.Equal(ReservationStatus.Confirmed, promoted.Status);
            Assert.Equal("ReservationCancelled",
                store.Activities.GetAt(store.Activities.Count - 2).ActionType);
            Assert.Equal("ReservationPromoted",
                store.Activities.GetAt(store.Activities.Count - 1).ActionType);

            CampusDataStore reloaded = CampusDataStore.Load(folder);
            Assert.True(reloaded.ReservationsById.TryGet("RSV-0001", out Reservation savedCancelled));
            Assert.Equal(ReservationStatus.Cancelled, savedCancelled.Status);
            Assert.True(reloaded.ReservationsById.TryGet("RSV-0003", out Reservation savedPromoted));
            Assert.Equal(ReservationStatus.Confirmed, savedPromoted.Status);
        }
        finally
        {
            DeleteTempFolder(folder);
        }
    }

    [Fact]
    public void CancelReservation_SameCreatedAt_UsesReservationIdAsTieBreak()
    {
        string folder = CreateTempFolder();

        try
        {
            CampusDataStore store = CreateStore(folder);
            DateTime start = FutureStart(9);
            DateTime created = DateTime.Now.AddHours(-2);
            AddSeedReservation(
                store,
                "RSV-0001",
                "USR-0002",
                "FCL-0001",
                start,
                start.AddHours(1),
                ReservationStatus.Confirmed,
                created);
            AddSeedReservation(
                store,
                "RSV-0003",
                "USR-0003",
                "FCL-0001",
                start,
                start.AddHours(1),
                ReservationStatus.Waitlisted,
                created);
            AddSeedReservation(
                store,
                "RSV-0002",
                "USR-0004",
                "FCL-0001",
                start,
                start.AddHours(1),
                ReservationStatus.Waitlisted,
                created);
            store.RebuildIndexes();
            ReservationService service = CreateService(store);

            ReservationCancelResult result = service.CancelReservation(
                CreateSession("USR-0001", "admin", Role.Admin),
                "RSV-0001");

            Assert.NotNull(result.Promoted);
            Assert.Equal("RSV-0002", result.Promoted!.ReservationId);
        }
        finally
        {
            DeleteTempFolder(folder);
        }
    }

    [Fact]
    public void CancelReservation_SkipsIneligibleWaitlistedAndPromotesNextEligible()
    {
        string folder = CreateTempFolder();

        try
        {
            CampusDataStore store = CreateStore(folder);
            DateTime start = FutureStart(9);
            DateTime created = DateTime.Now.AddHours(-2);
            AddSeedReservation(
                store,
                "RSV-0001",
                "USR-0002",
                "FCL-0001",
                start,
                start.AddHours(2),
                ReservationStatus.Confirmed,
                created);
            AddSeedReservation(
                store,
                "RSV-0002",
                "USR-0003",
                "FCL-0001",
                start.AddHours(2),
                start.AddHours(4),
                ReservationStatus.Confirmed,
                created);
            AddSeedReservation(
                store,
                "RSV-0003",
                "USR-0004",
                "FCL-0001",
                start,
                start.AddHours(3),
                ReservationStatus.Waitlisted,
                created.AddMinutes(1));
            AddSeedReservation(
                store,
                "RSV-0004",
                "USR-0002",
                "FCL-0001",
                start,
                start.AddHours(1),
                ReservationStatus.Waitlisted,
                created.AddMinutes(2));
            store.RebuildIndexes();
            ReservationService service = CreateService(store);

            ReservationCancelResult result = service.CancelReservation(
                CreateSession("USR-0002", "student1", Role.Student),
                "RSV-0001");

            Assert.NotNull(result.Promoted);
            Assert.Equal("RSV-0004", result.Promoted!.ReservationId);
            Assert.True(store.ReservationsById.TryGet("RSV-0003", out Reservation skipped));
            Assert.Equal(ReservationStatus.Waitlisted, skipped.Status);
        }
        finally
        {
            DeleteTempFolder(folder);
        }
    }

    [Fact]
    public void CancelReservation_NoEligibleWaitlist_AllowsUndoAndRestoresConfirmed()
    {
        string folder = CreateTempFolder();

        try
        {
            CampusDataStore store = CreateStore(folder);
            DateTime start = FutureStart(9);
            DateTime created = DateTime.Now.AddHours(-2);
            AddSeedReservation(
                store,
                "RSV-0001",
                "USR-0002",
                "FCL-0001",
                start,
                start.AddHours(2),
                ReservationStatus.Confirmed,
                created);
            AddSeedReservation(
                store,
                "RSV-0002",
                "USR-0003",
                "FCL-0001",
                start.AddHours(4),
                start.AddHours(6),
                ReservationStatus.Confirmed,
                created);
            AddSeedReservation(
                store,
                "RSV-0003",
                "USR-0004",
                "FCL-0001",
                start.AddHours(4),
                start.AddHours(6),
                ReservationStatus.Waitlisted,
                created.AddMinutes(1));
            store.RebuildIndexes();
            ReservationService service = CreateService(store);
            LoginSession admin = CreateSession("USR-0001", "admin", Role.Admin);

            ReservationCancelResult cancelled = service.CancelReservation(admin, "RSV-0001");

            Assert.Null(cancelled.Promoted);
            Assert.True(cancelled.CanUndo);
            Assert.True(service.CanUndo(admin));

            ReservationUndoResult undone = service.UndoLastAction(admin);

            Assert.Equal("CancellationUndone", undone.ActionType);
            Assert.Equal(ReservationStatus.Confirmed, undone.Reservation.Status);
            Assert.False(service.CanUndo(admin));
            Assert.Equal("ReservationUndo",
                store.Activities.GetAt(store.Activities.Count - 1).ActionType);

            CampusDataStore reloaded = CampusDataStore.Load(folder);
            Assert.True(reloaded.ReservationsById.TryGet("RSV-0001", out Reservation saved));
            Assert.Equal(ReservationStatus.Confirmed, saved.Status);
        }
        finally
        {
            DeleteTempFolder(folder);
        }
    }

    [Fact]
    public void CancelReservation_WaitlistedAndUndo_RestoresWaitlisted()
    {
        string folder = CreateTempFolder();

        try
        {
            CampusDataStore store = CreateStore(folder);
            DateTime start = FutureStart(9);
            AddSeedReservation(
                store,
                "RSV-0001",
                "USR-0002",
                "FCL-0001",
                start,
                start.AddHours(1),
                ReservationStatus.Waitlisted,
                DateTime.Now.AddHours(-1));
            store.RebuildIndexes();
            ReservationService service = CreateService(store);
            LoginSession student = CreateSession("USR-0002", "student1", Role.Student);

            ReservationCancelResult result = service.CancelReservation(student, "RSV-0001");
            ReservationUndoResult undone = service.UndoLastAction(student);

            Assert.Null(result.Promoted);
            Assert.True(result.CanUndo);
            Assert.Equal(ReservationStatus.Waitlisted, undone.Reservation.Status);
        }
        finally
        {
            DeleteTempFolder(folder);
        }
    }

    [Fact]
    public void UndoLastAction_WhenSlotWasTakenLater_ThrowsConflictException()
    {
        string folder = CreateTempFolder();

        try
        {
            CampusDataStore store = CreateStore(folder);
            ReservationService service = CreateService(store);
            LoginSession student = CreateSession("USR-0002", "student1", Role.Student);
            LoginSession admin = CreateSession("USR-0001", "admin", Role.Admin);
            DateTime start = FutureStart(9);
            service.CreateReservation(student, CreateRequest("FCL-0001", start, start.AddHours(2)));
            service.CancelReservation(student, "RSV-0001");
            service.CreateReservation(student, CreateRequest("FCL-0001", start, start.AddHours(2)));

            Assert.Throws<ConflictException>(() => service.UndoLastAction(admin));
            Assert.True(store.ReservationsById.TryGet("RSV-0001", out Reservation original));
            Assert.Equal(ReservationStatus.Cancelled, original.Status);
        }
        finally
        {
            DeleteTempFolder(folder);
        }
    }

    [Fact]
    public void UndoLastAction_WhenFacilityInactive_ThrowsConflictException()
    {
        string folder = CreateTempFolder();

        try
        {
            CampusDataStore store = CreateStore(folder);
            ReservationService service = CreateService(store);
            LoginSession student = CreateSession("USR-0002", "student1", Role.Student);
            DateTime start = FutureStart(9);
            service.CreateReservation(student, CreateRequest("FCL-0001", start, start.AddHours(2)));
            service.CancelReservation(student, "RSV-0001");
            store.FacilitiesById.TryGet("FCL-0001", out Facility facility);
            facility!.IsActive = false;
            store.RebuildIndexes();

            Assert.Throws<ConflictException>(() => service.UndoLastAction(student));
            Assert.True(store.ReservationsById.TryGet("RSV-0001", out Reservation original));
            Assert.Equal(ReservationStatus.Cancelled, original.Status);
        }
        finally
        {
            DeleteTempFolder(folder);
        }
    }

    [Fact]
    public void UndoLastAction_WhenOtherUserOwnsActionOrStackEmpty_EnforcesOwnership()
    {
        string folder = CreateTempFolder();

        try
        {
            CampusDataStore store = CreateStore(folder);
            ReservationService service = CreateService(store);
            LoginSession student = CreateSession("USR-0002", "student1", Role.Student);
            LoginSession otherStudent = CreateSession("USR-0004", "student2", Role.Student);
            DateTime start = FutureStart(9);
            service.CreateReservation(student, CreateRequest("FCL-0001", start, start.AddHours(2)));
            service.CancelReservation(student, "RSV-0001");

            Assert.Throws<AuthorizationException>(
                () => service.UndoLastAction(otherStudent));

            LoginSession admin = CreateSession("USR-0001", "admin", Role.Admin);
            service.UndoLastAction(admin);

            Assert.Throws<InvalidOperationException>(
                () => service.UndoLastAction(admin));
        }
        finally
        {
            DeleteTempFolder(folder);
        }
    }

    [Fact]
    public void DeleteWaitlistedReservation_RemovesAndUndoRestoresRecordIndexesAndFile()
    {
        string folder = CreateTempFolder();

        try
        {
            CampusDataStore store = CreateStore(folder);
            DateTime start = FutureStart(9);
            AddSeedReservation(
                store,
                "RSV-0001",
                "USR-0002",
                "FCL-0001",
                start,
                start.AddHours(1),
                ReservationStatus.Waitlisted,
                DateTime.Now.AddHours(-1));
            AddSeedReservation(
                store,
                "RSV-0002",
                "USR-0003",
                "FCL-0001",
                start.AddHours(2),
                start.AddHours(3),
                ReservationStatus.Waitlisted,
                DateTime.Now.AddHours(-1));
            store.RebuildIndexes();
            ReservationService service = CreateService(store);
            LoginSession student = CreateSession("USR-0002", "student1", Role.Student);

            service.DeleteWaitlistedReservation(student, "RSV-0001");

            Assert.Equal(1, store.Reservations.Count);
            Assert.False(store.ReservationsById.ContainsKey("RSV-0001"));
            Assert.True(service.CanUndo(student));
            Assert.Empty(
                FindReservationsForTest(new ReservationRepository(folder).LoadAll(), "RSV-0001"));

            ReservationUndoResult undone = service.UndoLastAction(student);

            Assert.Equal("WaitlistDeletionUndone", undone.ActionType);
            Assert.Equal("RSV-0001", undone.Reservation.ReservationId);
            Assert.Equal(ReservationStatus.Waitlisted, undone.Reservation.Status);
            Assert.Equal(2, store.Reservations.Count);
            Assert.True(store.ReservationsById.ContainsKey("RSV-0001"));
            Assert.True(store.ReservationsByStartTime.Contains(store.Reservations.GetAt(0)));
            Assert.Equal(2, new ReservationRepository(folder).LoadAll().Length);
        }
        finally
        {
            DeleteTempFolder(folder);
        }
    }

    [Fact]
    public void DeleteWaitlistedReservation_OnConfirmed_ThrowsConflictException()
    {
        string folder = CreateTempFolder();

        try
        {
            CampusDataStore store = CreateStore(folder);
            ReservationService service = CreateService(store);
            LoginSession student = CreateSession("USR-0002", "student1", Role.Student);
            DateTime start = FutureStart(9);
            service.CreateReservation(student, CreateRequest("FCL-0001", start, start.AddHours(1)));

            Assert.Throws<ConflictException>(
                () => service.DeleteWaitlistedReservation(student, "RSV-0001"));
            Assert.Equal(1, store.Reservations.Count);
        }
        finally
        {
            DeleteTempFolder(folder);
        }
    }

    [Fact]
    public void GetReservations_Visibility_AdminSeesAllOthersOnlyOwn()
    {
        string folder = CreateTempFolder();

        try
        {
            CampusDataStore store = CreateStore(folder);
            DateTime start = FutureStart(9);
            AddSeedReservation(store, "RSV-0001", "USR-0002", "FCL-0001", start, start.AddHours(1), ReservationStatus.Confirmed, DateTime.Now);
            AddSeedReservation(store, "RSV-0002", "USR-0003", "FCL-0002", start.AddHours(2), start.AddHours(3), ReservationStatus.Confirmed, DateTime.Now);
            store.RebuildIndexes();
            ReservationService service = CreateService(store);
            LoginSession student = CreateSession("USR-0002", "student1", Role.Student);
            LoginSession admin = CreateSession("USR-0001", "admin", Role.Admin);

            ReservationProfile[] ownRows = service.GetReservations(
                student,
                null,
                ReservationSortField.StartTime,
                false);
            ReservationProfile[] adminRows = service.GetReservations(
                admin,
                null,
                ReservationSortField.StartTime,
                false);

            Assert.Single(ownRows);
            Assert.Equal("RSV-0001", ownRows[0].ReservationId);
            Assert.Equal(2, adminRows.Length);
            Assert.Null(service.FindByReservationId(student, "RSV-0002"));
            Assert.NotNull(service.FindByReservationId(admin, "RSV-0002"));
        }
        finally
        {
            DeleteTempFolder(folder);
        }
    }

    [Fact]
    public void CancelReservation_OtherUsersBooking_DeniedForStudentAllowedForAdmin()
    {
        string folder = CreateTempFolder();

        try
        {
            CampusDataStore store = CreateStore(folder);
            DateTime start = FutureStart(9);
            AddSeedReservation(store, "RSV-0001", "USR-0003", "FCL-0001", start, start.AddHours(1), ReservationStatus.Confirmed, DateTime.Now);
            store.RebuildIndexes();
            ReservationService service = CreateService(store);
            LoginSession student = CreateSession("USR-0002", "student1", Role.Student);
            LoginSession admin = CreateSession("USR-0001", "admin", Role.Admin);

            Assert.Throws<AuthorizationException>(
                () => service.CancelReservation(student, "RSV-0001"));

            ReservationCancelResult result = service.CancelReservation(admin, "RSV-0001");
            Assert.Equal(ReservationStatus.Cancelled, result.Cancelled.Status);
        }
        finally
        {
            DeleteTempFolder(folder);
        }
    }

    [Fact]
    public void GetReservations_SearchSortAndStartTimeBst_ReturnsExpectedRows()
    {
        string folder = CreateTempFolder();

        try
        {
            CampusDataStore store = CreateStore(folder);
            DateTime start = FutureStart(9);
            AddSeedReservation(store, "RSV-0001", "USR-0002", "FCL-0002", start.AddHours(4), start.AddHours(5), ReservationStatus.Waitlisted, start.AddDays(-2));
            AddSeedReservation(store, "RSV-0002", "USR-0003", "FCL-0001", start, start.AddHours(1), ReservationStatus.Confirmed, start.AddDays(-1));
            AddSeedReservation(store, "RSV-0003", "USR-0002", "FCL-0001", start.AddHours(2), start.AddHours(3), ReservationStatus.Cancelled, start);
            store.RebuildIndexes();
            ReservationService service = CreateService(store);
            LoginSession admin = CreateSession("USR-0001", "admin", Role.Admin);

            ReservationProfile[] byStart = service.GetReservations(
                admin,
                null,
                ReservationSortField.StartTime,
                false);
            ReservationProfile[] byStartDesc = service.GetReservations(
                admin,
                null,
                ReservationSortField.StartTime,
                true);
            ReservationProfile[] byFacility = service.GetReservations(
                admin,
                null,
                ReservationSortField.Facility,
                false);
            ReservationProfile[] exactId = service.GetReservations(
                admin,
                "RSV-0002",
                ReservationSortField.StartTime,
                false);
            ReservationProfile[] searchFacility = service.GetReservations(
                admin,
                "CS Lab",
                ReservationSortField.StartTime,
                false);
            ReservationProfile[] searchStatus = service.GetReservations(
                admin,
                "Waitlisted",
                ReservationSortField.StartTime,
                false);

            Assert.Equal("RSV-0002", byStart[0].ReservationId);
            Assert.Equal("RSV-0003", byStart[1].ReservationId);
            Assert.Equal("RSV-0001", byStart[2].ReservationId);
            Assert.Equal("RSV-0001", byStartDesc[0].ReservationId);
            Assert.Equal("RSV-0002", byFacility[0].ReservationId);
            Assert.Single(exactId);
            Assert.Equal("RSV-0002", exactId[0].ReservationId);
            Assert.Equal(2, searchFacility.Length);
            Assert.Single(searchStatus);
            Assert.Equal("RSV-0001", searchStatus[0].ReservationId);
        }
        finally
        {
            DeleteTempFolder(folder);
        }
    }

    [Fact]
    public void GetWaitingList_ReturnsFcfsQueueForSelectedFacility()
    {
        string folder = CreateTempFolder();

        try
        {
            CampusDataStore store = CreateStore(folder);
            DateTime start = FutureStart(9);
            DateTime created = DateTime.Now.AddHours(-4);
            AddSeedReservation(store, "RSV-0001", "USR-0002", "FCL-0001", start, start.AddHours(1), ReservationStatus.Waitlisted, created.AddMinutes(2));
            AddSeedReservation(store, "RSV-0002", "USR-0003", "FCL-0001", start, start.AddHours(1), ReservationStatus.Waitlisted, created);
            AddSeedReservation(store, "RSV-0003", "USR-0004", "FCL-0002", start, start.AddHours(1), ReservationStatus.Waitlisted, created.AddMinutes(-1));
            AddSeedReservation(store, "RSV-0004", "USR-0002", "FCL-0001", start, start.AddHours(1), ReservationStatus.Confirmed, created.AddMinutes(-5));
            store.RebuildIndexes();
            ReservationService service = CreateService(store);

            ReservationProfile[] queue = service.GetWaitingList(
                CreateSession("USR-0002", "student1", Role.Student),
                "FCL-0001");

            Assert.Equal(2, queue.Length);
            Assert.Equal("RSV-0002", queue[0].ReservationId);
            Assert.Equal("RSV-0001", queue[1].ReservationId);
        }
        finally
        {
            DeleteTempFolder(folder);
        }
    }

    [Fact]
    public void CreateReservation_ActivitySaveFailure_RollsBackMemoryIndexesAndFile()
    {
        string folder = CreateTempFolder();

        try
        {
            CampusDataStore store = CreateStore(folder);
            ReservationService service = CreateService(store);
            string activitiesPath = Path.Combine(folder, ActivityRepository.FileName);
            File.Delete(activitiesPath);
            Directory.CreateDirectory(activitiesPath);
            DateTime start = FutureStart(9);

            Assert.Throws<StorageException>(
                () => service.CreateReservation(
                    CreateSession("USR-0002", "student1", Role.Student),
                    CreateRequest("FCL-0001", start, start.AddHours(1))));

            Assert.Equal(0, store.Reservations.Count);
            Assert.False(store.ReservationsById.ContainsKey("RSV-0001"));
            Assert.Equal(0, store.ReservationsByStartTime.Count);
            Assert.Equal(0, store.Activities.Count);
            Assert.Empty(new ReservationRepository(folder).LoadAll());
        }
        finally
        {
            DeleteTempFolder(folder);
        }
    }

    [Fact]
    public void CancelReservation_ActivitySaveFailure_RollsBackCancellationAndPromotion()
    {
        string folder = CreateTempFolder();

        try
        {
            CampusDataStore store = CreateStore(folder);
            DateTime start = FutureStart(9);
            DateTime created = DateTime.Now.AddHours(-2);
            AddSeedReservation(store, "RSV-0001", "USR-0002", "FCL-0001", start, start.AddHours(2), ReservationStatus.Confirmed, created);
            AddSeedReservation(store, "RSV-0002", "USR-0003", "FCL-0001", start, start.AddHours(2), ReservationStatus.Waitlisted, created.AddMinutes(1));
            store.RebuildIndexes();
            store.SaveAll();
            ReservationService service = CreateService(store);
            string activitiesPath = Path.Combine(folder, ActivityRepository.FileName);
            File.Delete(activitiesPath);
            Directory.CreateDirectory(activitiesPath);

            Assert.Throws<StorageException>(
                () => service.CancelReservation(
                    CreateSession("USR-0001", "admin", Role.Admin),
                    "RSV-0001"));

            Assert.True(store.ReservationsById.TryGet("RSV-0001", out Reservation original));
            Assert.Equal(ReservationStatus.Confirmed, original.Status);
            Assert.True(store.ReservationsById.TryGet("RSV-0002", out Reservation waiting));
            Assert.Equal(ReservationStatus.Waitlisted, waiting.Status);
            Assert.Equal(0, store.Activities.Count);

            Reservation[] saved = new ReservationRepository(folder).LoadAll();
            Assert.Equal(ReservationStatus.Confirmed, FindReservationForTest(saved, "RSV-0001").Status);
            Assert.Equal(ReservationStatus.Waitlisted, FindReservationForTest(saved, "RSV-0002").Status);
        }
        finally
        {
            DeleteTempFolder(folder);
        }
    }

    private static ReservationService CreateService(CampusDataStore store)
    {
        return new ReservationService(store, new AuthorizationService());
    }

    private static LoginSession CreateSession(string userId, string username, Role role)
    {
        return new LoginSession(userId, username, role, "Test " + role);
    }

    private static ReservationCreateRequest CreateRequest(
        string facilityId,
        DateTime start,
        DateTime end)
    {
        ReservationCreateRequest request = new ReservationCreateRequest();
        request.FacilityId = facilityId;
        request.StartTime = start;
        request.EndTime = end;
        return request;
    }

    private static DateTime FutureStart(int hour)
    {
        return DateTime.Now.Date.AddDays(7).AddHours(hour);
    }

    private static void AddSeedReservation(
        CampusDataStore store,
        string reservationId,
        string userId,
        string facilityId,
        DateTime start,
        DateTime end,
        ReservationStatus status,
        DateTime createdAt)
    {
        store.Reservations.AddLast(new Reservation
        {
            ReservationId = reservationId,
            UserId = userId,
            FacilityId = facilityId,
            StartTime = start,
            EndTime = end,
            Status = status,
            CreatedAt = createdAt
        });
    }

    private static Reservation[] FindReservationsForTest(
        Reservation[] reservations,
        string reservationId)
    {
        int count = 0;

        for (int i = 0; i < reservations.Length; i++)
        {
            if (reservations[i].ReservationId == reservationId)
            {
                count++;
            }
        }

        Reservation[] matches = new Reservation[count];
        int index = 0;

        for (int i = 0; i < reservations.Length; i++)
        {
            if (reservations[i].ReservationId == reservationId)
            {
                matches[index] = reservations[i];
                index++;
            }
        }

        return matches;
    }

    private static Reservation FindReservationForTest(
        Reservation[] reservations,
        string reservationId)
    {
        for (int i = 0; i < reservations.Length; i++)
        {
            if (reservations[i].ReservationId == reservationId)
            {
                return reservations[i];
            }
        }

        throw new InvalidOperationException("Missing reservation " + reservationId);
    }

    private static CampusDataStore CreateStore(string folder)
    {
        CampusDataStore store = CampusDataStore.Load(folder);

        store.Users.AddLast(new User
        {
            UserId = "USR-0001",
            Username = "admin",
            PasswordHash = "100000.a.b",
            Role = Role.Admin,
            IsActive = true
        });
        store.Users.AddLast(new User
        {
            UserId = "USR-0002",
            Username = "student1",
            PasswordHash = "100000.c.d",
            Role = Role.Student,
            IsActive = true
        });
        store.Users.AddLast(new User
        {
            UserId = "USR-0003",
            Username = "faculty1",
            PasswordHash = "100000.e.f",
            Role = Role.Faculty,
            IsActive = true
        });
        store.Users.AddLast(new User
        {
            UserId = "USR-0004",
            Username = "student2",
            PasswordHash = "100000.g.h",
            Role = Role.Student,
            IsActive = true
        });
        store.CampusLocations.AddLast(new CampusLocation
        {
            LocationId = "LOC-0001",
            Name = "Main Academic Block"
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
        store.Facilities.AddLast(new Facility
        {
            FacilityId = "FCL-0002",
            Name = "Seminar Hall",
            Type = "Seminar Hall",
            LocationId = "LOC-0001",
            Capacity = 120,
            IsActive = true
        });
        store.Facilities.AddLast(new Facility
        {
            FacilityId = "FCL-0003",
            Name = "Old Lab",
            Type = "Lab",
            LocationId = "LOC-0001",
            Capacity = 20,
            IsActive = false
        });
        store.SaveAll();
        store.RebuildIndexes();
        return store;
    }

    private static string CreateTempFolder()
    {
        string folder = Path.Combine(
            Path.GetTempPath(),
            "CampusConnectReservationTests",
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
