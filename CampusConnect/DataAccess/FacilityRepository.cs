using CampusConnect.DataStructures;
using CampusConnect.Models;

namespace CampusConnect.DataAccess;

/// <summary>Reads and writes bookable facilities in <c>Data/facilities.txt</c>.</summary>
public sealed class FacilityRepository
{
    public const string FileName = "facilities.txt";

    private static readonly string[] Header =
    {
        "FacilityId",
        "Name",
        "Type",
        "LocationId",
        "Capacity",
        "IsActive"
    };

    private readonly string _filePath;

    public FacilityRepository(string dataFolder)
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

    public Facility[] LoadAll()
    {
        SkippedRowCount = 0;

        CsvTable table = CsvFile.Read(_filePath);

        if (table.IsEmpty)
        {
            return Array.Empty<Facility>();
        }

        CustomLinkedList<Facility> facilities = new CustomLinkedList<Facility>();

        for (int i = 0; i < table.Rows.Length; i++)
        {
            string[] fields = table.Rows[i];

            if (fields.Length != Header.Length)
            {
                SkippedRowCount++;
                continue;
            }

            if (!CsvRow.TryInt(fields, 4, out int capacity))
            {
                SkippedRowCount++;
                continue;
            }

            if (!CsvRow.TryBool(fields, 5, out bool isActive))
            {
                SkippedRowCount++;
                continue;
            }

            Facility facility = new Facility
            {
                FacilityId = CsvRow.Text(fields, 0),
                Name = CsvRow.Text(fields, 1),
                Type = CsvRow.Text(fields, 2),
                LocationId = CsvRow.Text(fields, 3),
                Capacity = capacity,
                IsActive = isActive
            };

            facilities.AddLast(facility);
        }

        return facilities.ToArray();
    }

    public void SaveAll(Facility[] facilities)
    {
        string[][] rows = new string[facilities.Length][];

        for (int i = 0; i < facilities.Length; i++)
        {
            Facility facility = facilities[i];

            rows[i] = new string[]
            {
                facility.FacilityId,
                facility.Name,
                facility.Type,
                facility.LocationId,
                CsvRow.FormatInt(facility.Capacity),
                CsvRow.FormatBool(facility.IsActive)
            };
        }

        CsvFile.Write(_filePath, Header, rows);
    }
}
