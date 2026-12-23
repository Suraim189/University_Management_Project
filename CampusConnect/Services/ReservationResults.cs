namespace CampusConnect.Services;

/// <summary>
/// Result of cancelling a reservation: the cancelled booking, the waitlisted
/// request promoted into the freed slot (if any), and undo availability.
/// </summary>
public sealed class ReservationCancelResult
{
    public ReservationProfile Cancelled { get; set; } = new ReservationProfile();

    public ReservationProfile? Promoted { get; set; }

    /// <summary>True only when nothing was promoted and undo is safe.</summary>
    public bool CanUndo { get; set; }
}

/// <summary>Result of undoing the latest safe reservation action.</summary>
public sealed class ReservationUndoResult
{
    public string ActionType { get; set; } = string.Empty;

    public ReservationProfile Reservation { get; set; } = new ReservationProfile();
}
