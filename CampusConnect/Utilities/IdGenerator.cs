using System.Globalization;

namespace CampusConnect.Utilities;

/// <summary>
/// Generates the next readable ID for an entity, such as <c>ACT-0002</c>.
/// IDs use a prefix, a hyphen and a zero-padded sequence (ADR-011).
/// </summary>
public static class IdGenerator
{
    private const int MinimumDigits = 4;

    /// <summary>
    /// Scans existing IDs for the chosen prefix, finds the highest number and
    /// returns the next one. O(n) in the number of existing IDs.
    /// </summary>
    public static string NextId(string prefix, string[] existingIds)
    {
        if (string.IsNullOrWhiteSpace(prefix))
        {
            throw new ArgumentException("An ID prefix is required.", nameof(prefix));
        }

        if (existingIds is null)
        {
            throw new ArgumentNullException(nameof(existingIds));
        }

        string trimmedPrefix = prefix.Trim();
        string expectedStart = trimmedPrefix + "-";
        int highestNumber = 0;

        for (int i = 0; i < existingIds.Length; i++)
        {
            string currentId = existingIds[i];

            if (string.IsNullOrWhiteSpace(currentId))
            {
                continue;
            }

            if (!currentId.StartsWith(expectedStart, StringComparison.Ordinal))
            {
                continue;
            }

            string numberText = currentId.Substring(expectedStart.Length);

            if (!int.TryParse(
                    numberText,
                    NumberStyles.None,
                    CultureInfo.InvariantCulture,
                    out int number))
            {
                continue;
            }

            if (number > highestNumber)
            {
                highestNumber = number;
            }
        }

        int nextNumber = checked(highestNumber + 1);
        string nextNumberText = nextNumber.ToString(
            "D" + MinimumDigits.ToString(CultureInfo.InvariantCulture),
            CultureInfo.InvariantCulture);

        return expectedStart + nextNumberText;
    }
}
