using System.Globalization;
using System.Security.Cryptography;

namespace CampusConnect.Utilities;

/// <summary>
/// Creates and verifies PBKDF2-HMAC-SHA256 password hashes.
///
/// Stored format: <c>iterations.salt.hash</c> where salt and hash are Base64.
/// A fresh random salt is generated for every password, so two users with the
/// same password still get different stored values.
/// </summary>
public static class PasswordHasher
{
    public const int DefaultIterations = ValidationHelper.MinimumPasswordHashIterations;

    private const int SaltSizeBytes = 16;
    private const int HashSizeBytes = 32;

    /// <summary>
    /// Hashes a password with PBKDF2-HMAC-SHA256 and a random 16-byte salt.
    /// O(iterations) work by design so brute forcing is slow.
    /// </summary>
    public static string HashPassword(
        string password,
        int iterations = DefaultIterations)
    {
        if (password is null)
        {
            throw new ArgumentNullException(nameof(password));
        }

        if (password.Length == 0)
        {
            throw new ArgumentException("Password is required.", nameof(password));
        }

        if (iterations < ValidationHelper.MinimumPasswordHashIterations)
        {
            throw new ArgumentOutOfRangeException(
                nameof(iterations),
                "PBKDF2 iterations must be at least "
                    + ValidationHelper.MinimumPasswordHashIterations + ".");
        }

        // RandomNumberGenerator produces cryptographically secure random bytes.
        byte[] salt = RandomNumberGenerator.GetBytes(SaltSizeBytes);
        byte[] hash = Rfc2898DeriveBytes.Pbkdf2(
            password,
            salt,
            iterations,
            HashAlgorithmName.SHA256,
            HashSizeBytes);

        string saltText = Convert.ToBase64String(salt);
        string hashText = Convert.ToBase64String(hash);
        string iterationsText = iterations.ToString(CultureInfo.InvariantCulture);

        return iterationsText + "." + saltText + "." + hashText;
    }

    /// <summary>
    /// Returns true when the password matches the stored hash.
    /// A malformed or missing stored hash returns false instead of throwing,
    /// so a corrupt account row fails the login safely.
    /// </summary>
    public static bool VerifyPassword(string? password, string? storedHash)
    {
        if (string.IsNullOrEmpty(password))
        {
            return false;
        }

        if (!TryParseStoredHash(
                storedHash,
                out int iterations,
                out byte[] salt,
                out byte[] expectedHash))
        {
            return false;
        }

        byte[] actualHash = Rfc2898DeriveBytes.Pbkdf2(
            password,
            salt,
            iterations,
            HashAlgorithmName.SHA256,
            expectedHash.Length);

        // FixedTimeEquals compares every byte instead of stopping at the first
        // mismatch, so response time does not reveal which bytes matched.
        return CryptographicOperations.FixedTimeEquals(actualHash, expectedHash);
    }

    private static bool TryParseStoredHash(
        string? storedHash,
        out int iterations,
        out byte[] salt,
        out byte[] hash)
    {
        iterations = 0;
        salt = Array.Empty<byte>();
        hash = Array.Empty<byte>();

        if (!ValidationHelper.IsValidPasswordHash(storedHash))
        {
            return false;
        }

        string[] parts = storedHash!.Split('.');

        if (!int.TryParse(
                parts[0],
                NumberStyles.None,
                CultureInfo.InvariantCulture,
                out iterations))
        {
            return false;
        }

        try
        {
            salt = Convert.FromBase64String(parts[1]);
            hash = Convert.FromBase64String(parts[2]);
        }
        catch (FormatException)
        {
            // ValidationHelper already checked Base64, but return false defensively.
            return false;
        }

        return true;
    }
}
