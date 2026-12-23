namespace CampusConnect.Utilities;

/// <summary>
/// Thrown when a signed-in session is missing or does not have the role
/// required by a service operation. Forms show a friendly access denied message.
/// </summary>
public sealed class AuthorizationException : Exception
{
    public AuthorizationException(string message)
        : base(message)
    {
    }

    public AuthorizationException(string message, Exception innerException)
        : base(message, innerException)
    {
    }
}
