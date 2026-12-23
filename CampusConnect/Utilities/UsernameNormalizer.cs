namespace CampusConnect.Utilities;

/// <summary>
/// Normalizes usernames for lookup. Usernames are trimmed and compared
/// case-insensitively, while the original stored spelling is kept for display.
/// </summary>
public static class UsernameNormalizer
{
    /// <summary>
    /// Returns the trimmed lowercase form used as the hash-table index key.
    /// Null or blank input returns an empty string.
    /// </summary>
    public static string Normalize(string? username)
    {
        if (string.IsNullOrWhiteSpace(username))
        {
            return string.Empty;
        }

        return username.Trim().ToLowerInvariant();
    }
}
