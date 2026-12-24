using CampusConnect.DataStructures;
using CampusConnect.Models;

namespace CampusConnect.DataAccess;

/// <summary>
/// Reads and writes campus walkway edges in <c>Data/campus_edges.txt</c>.
/// Edges have no ID of their own; FromLocationId + ToLocationId identify them.
/// </summary>
public sealed class CampusEdgeRepository
{
    public const string FileName = "campus_edges.txt";

    private static readonly string[] Header =
    {
        "FromLocationId",
        "ToLocationId",
        "Distance"
    };

    private readonly string _filePath;

    public CampusEdgeRepository(string dataFolder)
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

    public CampusEdge[] LoadAll()
    {
        SkippedRowCount = 0;

        CsvTable table = CsvFile.Read(_filePath);

        if (table.IsEmpty)
        {
            return Array.Empty<CampusEdge>();
        }

        CustomLinkedList<CampusEdge> edges = new CustomLinkedList<CampusEdge>();

        for (int i = 0; i < table.Rows.Length; i++)
        {
            string[] fields = table.Rows[i];

            if (fields.Length != Header.Length)
            {
                SkippedRowCount++;
                continue;
            }

            if (!CsvRow.TryDouble(fields, 2, out double distance))
            {
                SkippedRowCount++;
                continue;
            }

            CampusEdge edge = new CampusEdge
            {
                FromLocationId = CsvRow.Text(fields, 0),
                ToLocationId = CsvRow.Text(fields, 1),
                Distance = distance
            };

            edges.AddLast(edge);
        }

        return edges.ToArray();
    }

    public void SaveAll(CampusEdge[] edges)
    {
        string[][] rows = new string[edges.Length][];

        for (int i = 0; i < edges.Length; i++)
        {
            CampusEdge edge = edges[i];

            rows[i] = new string[]
            {
                edge.FromLocationId,
                edge.ToLocationId,
                CsvRow.FormatDouble(edge.Distance)
            };
        }

        CsvFile.Write(_filePath, Header, rows);
    }
}
