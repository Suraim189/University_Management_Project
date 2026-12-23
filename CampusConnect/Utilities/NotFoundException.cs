namespace CampusConnect.Utilities;

/// <summary>
/// Thrown when a requested record does not exist. It also covers an
/// inconsistent data file where a profile references a missing login account.
/// </summary>
public sealed class NotFoundException : Exception
{
    public NotFoundException(string message)
        : base(message)
    {
    }
}
