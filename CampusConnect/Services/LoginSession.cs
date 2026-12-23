using CampusConnect.Models;
using CampusConnect.Utilities;

namespace CampusConnect.Services;

/// <summary>
/// Immutable snapshot of a successful login. Services receive this object to
/// check the current user ID, role and display name; it never contains a
/// password or password hash.
/// </summary>
public sealed class LoginSession
{
    public LoginSession(
        string userId,
        string username,
        Role role,
        string displayName)
    {
        UserId = ValidationHelper.RequireText(userId, "User ID", maxLength: 100);
        Username = ValidationHelper.RequireText(username, "Username", minLength: 3, maxLength: 30);
        ValidationHelper.RequireEnum(role, "Role");
        DisplayName = ValidationHelper.RequireText(displayName, "Display name", maxLength: 200);

        Role = role;
        SignedInAt = DateTime.Now;
    }

    public string UserId { get; }

    public string Username { get; }

    public Role Role { get; }

    public string DisplayName { get; }

    public DateTime SignedInAt { get; }
}
