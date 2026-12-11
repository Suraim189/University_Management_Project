using System.Globalization;
using System.Text.RegularExpressions;

namespace CampusConnect.Utilities;

/// <summary>
/// Reusable validation rules for models and services. Every method throws
/// <see cref="ValidationException"/> on failure so callers can surface a
/// field-specific message without duplicating checks in Forms.
/// </summary>
public static class ValidationHelper
{
    public const int MinimumPasswordHashIterations = 100_000;
    public const int MinimumSaltBytes = 16;
    public const int MinimumHashBytes = 16;

    private static readonly Regex EmailPattern = new(
        @"^[^@\s]+@[^@\s]+\.[^@\s]+$",
        RegexOptions.Compiled | RegexOptions.CultureInvariant);

    /// <summary>Requires a non-empty text value and returns it trimmed.</summary>
    public static string RequireText(
        string? value,
        string fieldName,
        int minLength = 1,
        int maxLength = 200)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            throw new ValidationException(fieldName, $"{fieldName} is required.");
        }

        string trimmed = value.Trim();

        if (trimmed.Length < minLength)
        {
            throw new ValidationException(
                fieldName,
                $"{fieldName} must be at least {minLength} character(s).");
        }

        if (trimmed.Length > maxLength)
        {
            throw new ValidationException(
                fieldName,
                $"{fieldName} must be at most {maxLength} character(s).");
        }

        return trimmed;
    }

    /// <summary>Requires an integer greater than zero.</summary>
    public static void RequirePositive(int value, string fieldName)
    {
        if (value <= 0)
        {
            throw new ValidationException(fieldName, $"{fieldName} must be greater than zero.");
        }
    }

    /// <summary>Requires a non-negative integer (zero allowed).</summary>
    public static void RequireNonNegative(int value, string fieldName)
    {
        if (value < 0)
        {
            throw new ValidationException(fieldName, $"{fieldName} cannot be negative.");
        }
    }

    /// <summary>Requires an integer within an inclusive range.</summary>
    public static void RequireRange(int value, int min, int max, string fieldName)
    {
        if (min > max)
        {
            throw new ArgumentException("Minimum cannot exceed maximum.", nameof(min));
        }

        if (value < min || value > max)
        {
            throw new ValidationException(
                fieldName,
                $"{fieldName} must be between {min} and {max}.");
        }
    }

    /// <summary>Requires a distance, capacity or score greater than zero.</summary>
    public static void RequirePositive(double value, string fieldName)
    {
        if (double.IsNaN(value) || double.IsInfinity(value) || value <= 0)
        {
            throw new ValidationException(fieldName, $"{fieldName} must be a positive number.");
        }
    }

    /// <summary>Requires a non-negative number (zero allowed).</summary>
    public static void RequireNonNegative(double value, string fieldName)
    {
        if (double.IsNaN(value) || double.IsInfinity(value) || value < 0)
        {
            throw new ValidationException(fieldName, $"{fieldName} cannot be negative.");
        }
    }

    /// <summary>Requires a valid start/end pair where start is strictly before end.</summary>
    public static void RequireDateRange(DateTime start, DateTime end, string fieldName)
    {
        if (start == default)
        {
            throw new ValidationException(fieldName, $"{fieldName} start date is required.");
        }

        if (end == default)
        {
            throw new ValidationException(fieldName, $"{fieldName} end date is required.");
        }

        if (start >= end)
        {
            throw new ValidationException(fieldName, "Start time must be before end time.");
        }
    }

    /// <summary>Requires a valid email address and returns it trimmed.</summary>
    public static string RequireEmail(string? value, string fieldName)
    {
        string email = RequireText(value, fieldName, minLength: 3, maxLength: 254);

        if (!IsValidEmail(email))
        {
            throw new ValidationException(fieldName, $"{fieldName} is not a valid email address.");
        }

        return email;
    }

    public static bool IsValidEmail(string? value)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            return false;
        }

        string email = value.Trim();

        return email.Length <= 254
            && !email.Contains("..", StringComparison.Ordinal)
            && EmailPattern.IsMatch(email);
    }

    /// <summary>Validates an optional phone number and returns it trimmed or null.</summary>
    public static string? ValidateOptionalPhone(string? value, string fieldName)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            return null;
        }

        string phone = value.Trim();

        if (phone.Length is < 7 or > 20)
        {
            throw new ValidationException(
                fieldName,
                $"{fieldName} must be between 7 and 20 characters.");
        }

        foreach (char character in phone)
        {
            if (!char.IsDigit(character)
                && character is not ' '
                && character is not '+'
                && character is not '-'
                && character is not '('
                && character is not ')')
            {
                throw new ValidationException(
                    fieldName,
                    $"{fieldName} contains an invalid character.");
            }
        }

        return phone;
    }

    /// <summary>Requires a PBKDF2 hash in iterations.salt.hash format.</summary>
    public static void RequirePasswordHash(string? value, string fieldName)
    {
        if (!IsValidPasswordHash(value))
        {
            throw new ValidationException(
                fieldName,
                $"{fieldName} must be a PBKDF2 hash in iterations.salt.hash format.");
        }
    }

    public static bool IsValidPasswordHash(string? value)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            return false;
        }

        string[] parts = value.Split('.');

        if (parts.Length != 3)
        {
            return false;
        }

        if (!int.TryParse(
                parts[0],
                NumberStyles.None,
                CultureInfo.InvariantCulture,
                out int iterations)
            || iterations < MinimumPasswordHashIterations)
        {
            return false;
        }

        byte[]? salt = TryDecodeBase64(parts[1]);
        byte[]? hash = TryDecodeBase64(parts[2]);

        return salt is { Length: >= MinimumSaltBytes }
            && hash is { Length: >= MinimumHashBytes };
    }

    /// <summary>Requires a defined value of the given enum type.</summary>
    public static void RequireEnum<TEnum>(TEnum value, string fieldName)
        where TEnum : struct, Enum
    {
        if (!Enum.IsDefined(value))
        {
            throw new ValidationException(fieldName, $"{fieldName} has an invalid value.");
        }
    }

    private static byte[]? TryDecodeBase64(string value)
    {
        if (value.Length is < 4 or > 4096 || value.Length % 4 != 0)
        {
            return null;
        }

        try
        {
            return Convert.FromBase64String(value);
        }
        catch (FormatException)
        {
            return null;
        }
    }
}
