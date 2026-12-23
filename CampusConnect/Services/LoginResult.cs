namespace CampusConnect.Services;

/// <summary>
/// Result of an authentication attempt. Failed logins carry one generic
/// message so the form never reveals whether the username or password was wrong.
/// </summary>
public sealed class LoginResult
{
    private LoginResult(bool succeeded, LoginSession? session, string errorMessage)
    {
        Succeeded = succeeded;
        Session = session;
        ErrorMessage = errorMessage;
    }

    public bool Succeeded { get; }

    public LoginSession? Session { get; }

    public string ErrorMessage { get; }

    public static LoginResult Success(LoginSession session)
    {
        if (session is null)
        {
            throw new ArgumentNullException(nameof(session));
        }

        return new LoginResult(true, session, string.Empty);
    }

    public static LoginResult Failure(string errorMessage)
    {
        if (string.IsNullOrWhiteSpace(errorMessage))
        {
            throw new ArgumentException("A failure message is required.", nameof(errorMessage));
        }

        return new LoginResult(false, null, errorMessage);
    }
}
