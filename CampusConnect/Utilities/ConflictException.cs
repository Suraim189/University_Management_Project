namespace CampusConnect.Utilities;

/// <summary>
/// Thrown when an operation is blocked because other records still depend on
/// the item. For example, a department cannot be deleted while students or
/// faculty still belong to it. The message always explains what to do first.
/// </summary>
public sealed class ConflictException : Exception
{
    public ConflictException(string message)
        : base(message)
    {
    }

    public ConflictException(string message, Exception innerException)
        : base(message, innerException)
    {
    }
}
