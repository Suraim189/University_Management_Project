namespace CampusConnect.DataAccess;

/// <summary>
/// One parsed comma-separated text file: the header row plus the data rows.
/// Each row is an array of text fields.
/// </summary>
public sealed class CsvTable
{
    /// <summary>A table with no header and no rows.</summary>
    public static CsvTable Empty { get; } = new CsvTable(
        Array.Empty<string>(),
        Array.Empty<string[]>());

    public CsvTable(string[] header, string[][] rows)
    {
        Header = header ?? throw new ArgumentNullException(nameof(header));
        Rows = rows ?? throw new ArgumentNullException(nameof(rows));
    }

    public string[] Header { get; }

    public string[][] Rows { get; }

    public bool IsEmpty => Header.Length == 0;
}
