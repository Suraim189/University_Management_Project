namespace CampusConnect.Utilities;

/// <summary>
/// Raised when a data file cannot be read, parsed or written safely.
/// The message is written for humans: it says what failed and which file.
/// </summary>
public sealed class StorageException : Exception
{
    public StorageException(string message)
        : base(message)
    {
    }

    public StorageException(string message, Exception innerException)
        : base(message, innerException)
    {
    }
}
