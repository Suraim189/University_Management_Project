using System.Globalization;

namespace CampusConnect.DataAccess;

/// <summary>
/// Small helpers for reading and writing one comma-separated text field.
///
/// The methods use TryParse and return true/false instead of throwing, so a
/// repository can skip one bad row and keep loading the rest of the file.
/// Dates use ISO 8601 and numbers use the invariant culture, so the same file
/// works on every machine.
/// </summary>
public static class CsvRow
{
    private const string DateFormat = "yyyy-MM-ddTHH:mm:ss";

    /// <summary>Returns the field text, or an empty string when the column is missing.</summary>
    public static string Text(string[] fields, int index)
    {
        if (index < 0 || index >= fields.Length)
        {
            return string.Empty;
        }

        return fields[index];
    }

    /// <summary>Returns null for an empty optional field (for example AssignedTo).</summary>
    public static string? OptionalText(string[] fields, int index)
    {
        string text = Text(fields, index);

        if (text.Length == 0)
        {
            return null;
        }

        return text;
    }

    public static bool TryInt(string[] fields, int index, out int value)
    {
        string text = Text(fields, index);

        return int.TryParse(
            text,
            NumberStyles.Integer,
            CultureInfo.InvariantCulture,
            out value);
    }

    public static bool TryDouble(string[] fields, int index, out double value)
    {
        string text = Text(fields, index);

        return double.TryParse(
            text,
            NumberStyles.Float,
            CultureInfo.InvariantCulture,
            out value);
    }

    public static bool TryBool(string[] fields, int index, out bool value)
    {
        string text = Text(fields, index);

        return bool.TryParse(text, out value);
    }

    /// <summary>
    /// Reads an ISO 8601 date. A general invariant parse is accepted as a
    /// fallback so hand-edited seed files still load.
    /// </summary>
    public static bool TryDateTime(string[] fields, int index, out DateTime value)
    {
        string text = Text(fields, index);

        bool exact = DateTime.TryParseExact(
            text,
            DateFormat,
            CultureInfo.InvariantCulture,
            DateTimeStyles.None,
            out value);

        if (exact)
        {
            return true;
        }

        return DateTime.TryParse(
            text,
            CultureInfo.InvariantCulture,
            DateTimeStyles.None,
            out value);
    }

    /// <summary>
    /// Reads an enum by name. Numeric text is rejected on purpose, because
    /// Enum.TryParse would otherwise accept values such as "99".
    /// </summary>
    public static bool TryEnum<TEnum>(string[] fields, int index, out TEnum value)
        where TEnum : struct, Enum
    {
        string text = Text(fields, index);

        // Reject numeric text up front. Enum.TryParse("4") would otherwise
        // succeed and silently map the number to a different enum member.
        if (text.Length == 0 || text[0] == '-' || text[0] == '+'
            || (text[0] >= '0' && text[0] <= '9'))
        {
            value = default;
            return false;
        }

        if (!Enum.TryParse(text, ignoreCase: true, out value))
        {
            value = default;
            return false;
        }

        if (!Enum.IsDefined(typeof(TEnum), value))
        {
            value = default;
            return false;
        }

        return true;
    }

    public static string FormatInt(int value)
    {
        return value.ToString(CultureInfo.InvariantCulture);
    }

    public static string FormatDouble(double value)
    {
        // "R" keeps the shortest text that reads back to the same number.
        return value.ToString("R", CultureInfo.InvariantCulture);
    }

    public static string FormatBool(bool value)
    {
        return value ? "true" : "false";
    }

    public static string FormatDateTime(DateTime value)
    {
        return value.ToString(DateFormat, CultureInfo.InvariantCulture);
    }
}
