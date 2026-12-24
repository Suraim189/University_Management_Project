using CampusConnect.Utilities;

namespace CampusConnect.DataAccess;

/// <summary>
/// Reads and writes a <see cref="CsvTable"/> using comma-separated text
/// stored in <c>.txt</c> data files.
/// The actual file safety work is done by <see cref="FileManager"/>.
/// </summary>
public static class CsvFile
{
    /// <summary>
    /// Reads a comma-separated text file. A missing file returns an empty table.
    /// Invalid comma-separated text throws <see cref="StorageException"/> so the caller can
    /// report the file name and continue with the other files.
    /// </summary>
    public static CsvTable Read(string filePath)
    {
        string content = FileManager.ReadAllText(filePath);

        if (content.Length == 0)
        {
            return CsvTable.Empty;
        }

        string[][] rows;

        try
        {
            rows = CsvText.Parse(content);
        }
        catch (FormatException exception)
        {
            throw new StorageException(
                "The file '" + filePath + "' is not valid comma-separated text. " + exception.Message,
                exception);
        }

        if (rows.Length == 0)
        {
            return CsvTable.Empty;
        }

        string[] header = rows[0];
        string[][] dataRows = new string[rows.Length - 1][];

        for (int i = 1; i < rows.Length; i++)
        {
            dataRows[i - 1] = rows[i];
        }

        return new CsvTable(header, dataRows);
    }

    /// <summary>Writes a header and data rows using an atomic replace.</summary>
    public static void Write(string filePath, string[] header, string[][] rows)
    {
        string content = CsvText.FormatFile(header, rows);
        FileManager.WriteAllTextAtomic(filePath, content);
    }
}
