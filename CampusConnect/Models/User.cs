namespace CampusConnect.Models;

/// <summary>
/// Common login identity for every account. Admin accounts use this class
/// directly; Student and Faculty add role-specific fields.
/// </summary>
public class User
{
    public string UserId { get; set; } = string.Empty;

    public string Username { get; set; } = string.Empty;

    /// <summary>PBKDF2 hash in the format iterations.salt.hash (Base64).</summary>
    public string PasswordHash { get; set; } = string.Empty;

    public Role Role { get; set; }

    public bool IsActive { get; set; } = true;
}
