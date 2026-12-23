using CampusConnect.Models;
using CampusConnect.Utilities;

namespace CampusConnect.Services;

/// <summary>
/// Service-level role checks. Every service that performs a restricted action
/// calls these methods; hiding buttons in a form is only a convenience.
/// </summary>
public sealed class AuthorizationService
{
    private const string NotSignedInMessage = "You must sign in first.";
    private const string AccessDeniedMessage = "You do not have permission to perform this action.";

    /// <summary>Throws when no logged-in session was supplied.</summary>
    public void RequireAuthenticated(LoginSession? session)
    {
        if (session is null)
        {
            throw new AuthorizationException(NotSignedInMessage);
        }
    }

    /// <summary>Throws unless the session has exactly the allowed role.</summary>
    public void RequireRole(LoginSession? session, Role allowedRole)
    {
        RequireAuthenticated(session);

        if (session!.Role == allowedRole)
        {
            return;
        }

        throw new AuthorizationException(AccessDeniedMessage);
    }

    /// <summary>Throws unless the session has at least one of the allowed roles.</summary>
    public void RequireAnyRole(LoginSession? session, params Role[] allowedRoles)
    {
        if (allowedRoles is null)
        {
            throw new ArgumentNullException(nameof(allowedRoles));
        }

        if (allowedRoles.Length == 0)
        {
            throw new ArgumentException(
                "At least one allowed role is required.",
                nameof(allowedRoles));
        }

        RequireAuthenticated(session);

        for (int i = 0; i < allowedRoles.Length; i++)
        {
            if (session!.Role == allowedRoles[i])
            {
                return;
            }
        }

        throw new AuthorizationException(AccessDeniedMessage);
    }
}
