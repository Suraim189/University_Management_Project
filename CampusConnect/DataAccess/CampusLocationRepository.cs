using CampusConnect.DataStructures;
using CampusConnect.Models;

namespace CampusConnect.DataAccess;

/// <summary>Reads and writes campus map locations in <c>Data/campus_locations.csv</c>.</summary>
public sealed class CampusLocationRepository
{
    public const string FileName = "campus_locations.csv";

    private static readonly string[] Header =
    {
        "LocationId",
        "Name",
        "X",
        "Y",
        "Description"
    };

    private readonly string _filePath;

    public CampusLocationRepository(string dataFolder)
    {
        _filePath = Path.Combine(dataFolder, FileName);
    }

    /// <summary>Rows that could not be parsed during the last load.</summary>
    public int SkippedRowCount { get; private set; }

    public string FilePath => _filePath;

    public void EnsureFile()
    {
        FileManager.EnsureFile(_filePath, Header);
    }

    public CampusLocation[] LoadAll()
    {
        SkippedRowCount = 0;

        CsvTable table = CsvFile.Read(_filePath);

        if (table.IsEmpty)
        {
            return Array.Empty<CampusLocation>();
        }

        CustomLinkedList<CampusLocation> locations = new CustomLinkedList<CampusLocation>();

        for (int i = 0; i < table.Rows.Length; i++)
        {
            string[] fields = table.Rows[i];

            if (fields.Length != Header.Length)
            {
                SkippedRowCount++;
                continue;
            }

            if (!CsvRow.TryDouble(fields, 2, out double x))
            {
                SkippedRowCount++;
                continue;
            }

            if (!CsvRow.TryDouble(fields, 3, out double y))
            {
                SkippedRowCount++;
                continue;
            }

            CampusLocation location = new CampusLocation
            {
                LocationId = CsvRow.Text(fields, 0),
                Name = CsvRow.Text(fields, 1),
                X = x,
                Y = y,
                Description = CsvRow.Text(fields, 4)
            };

            locations.AddLast(location);
        }

        return locations.ToArray();
    }

    public void SaveAll(CampusLocation[] locations)
    {
        string[][] rows = new string[locations.Length][];

        for (int i = 0; i < locations.Length; i++)
        {
            CampusLocation location = locations[i];

            rows[i] = new string[]
            {
                location.LocationId,
                location.Name,
                CsvRow.FormatDouble(location.X),
                CsvRow.FormatDouble(location.Y),
                location.Description
            };
        }

        CsvFile.Write(_filePath, Header, rows);
    }
}
