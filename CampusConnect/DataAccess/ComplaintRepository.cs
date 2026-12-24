using CampusConnect.DataStructures;
using CampusConnect.Models;

namespace CampusConnect.DataAccess;

/// <summary>Reads and writes maintenance complaints in <c>Data/complaints.txt</c>.</summary>
public sealed class ComplaintRepository
{
    public const string FileName = "complaints.txt";

    private static readonly string[] Header =
    {
        "ComplaintId",
        "SubmittedByUserId",
        "Category",
        "Description",
        "Priority",
        "Status",
        "AssignedTo",
        "CreatedAt"
    };

    private readonly string _filePath;

    public ComplaintRepository(string dataFolder)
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

    public Complaint[] LoadAll()
    {
        SkippedRowCount = 0;

        CsvTable table = CsvFile.Read(_filePath);

        if (table.IsEmpty)
        {
            return Array.Empty<Complaint>();
        }

        CustomLinkedList<Complaint> complaints = new CustomLinkedList<Complaint>();

        for (int i = 0; i < table.Rows.Length; i++)
        {
            string[] fields = table.Rows[i];

            if (fields.Length != Header.Length)
            {
                SkippedRowCount++;
                continue;
            }

            if (!CsvRow.TryEnum(fields, 4, out Priority priority))
            {
                SkippedRowCount++;
                continue;
            }

            if (!CsvRow.TryEnum(fields, 5, out ComplaintStatus status))
            {
                SkippedRowCount++;
                continue;
            }

            if (!CsvRow.TryDateTime(fields, 7, out DateTime createdAt))
            {
                SkippedRowCount++;
                continue;
            }

            Complaint complaint = new Complaint
            {
                ComplaintId = CsvRow.Text(fields, 0),
                SubmittedByUserId = CsvRow.Text(fields, 1),
                Category = CsvRow.Text(fields, 2),
                Description = CsvRow.Text(fields, 3),
                Priority = priority,
                Status = status,
                AssignedTo = CsvRow.OptionalText(fields, 6),
                CreatedAt = createdAt
            };

            complaints.AddLast(complaint);
        }

        return complaints.ToArray();
    }

    public void SaveAll(Complaint[] complaints)
    {
        string[][] rows = new string[complaints.Length][];

        for (int i = 0; i < complaints.Length; i++)
        {
            Complaint complaint = complaints[i];

            rows[i] = new string[]
            {
                complaint.ComplaintId,
                complaint.SubmittedByUserId,
                complaint.Category,
                complaint.Description,
                complaint.Priority.ToString(),
                complaint.Status.ToString(),
                complaint.AssignedTo ?? string.Empty,
                CsvRow.FormatDateTime(complaint.CreatedAt)
            };
        }

        CsvFile.Write(_filePath, Header, rows);
    }
}
