using CampusConnect.DataStructures;
using CampusConnect.Models;

namespace CampusConnect.DataAccess;

/// <summary>
/// Reads and writes faculty details in <c>Data/faculty.txt</c>.
/// Login fields are stored in users.txt and joined by UserId.
/// </summary>
public sealed class FacultyRepository
{
    public const string FileName = "faculty.txt";

    private static readonly string[] Header =
    {
        "UserId",
        "FacultyId",
        "FullName",
        "DepartmentId",
        "Designation",
        "Email",
        "Phone"
    };

    private readonly string _filePath;

    public FacultyRepository(string dataFolder)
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

    public Faculty[] LoadAll()
    {
        SkippedRowCount = 0;

        CsvTable table = CsvFile.Read(_filePath);

        if (table.IsEmpty)
        {
            return Array.Empty<Faculty>();
        }

        CustomLinkedList<Faculty> facultyMembers = new CustomLinkedList<Faculty>();

        for (int i = 0; i < table.Rows.Length; i++)
        {
            string[] fields = table.Rows[i];

            if (fields.Length != Header.Length)
            {
                SkippedRowCount++;
                continue;
            }

            Faculty faculty = new Faculty
            {
                UserId = CsvRow.Text(fields, 0),
                FacultyId = CsvRow.Text(fields, 1),
                FullName = CsvRow.Text(fields, 2),
                DepartmentId = CsvRow.Text(fields, 3),
                Designation = CsvRow.Text(fields, 4),
                Email = CsvRow.Text(fields, 5),
                Phone = CsvRow.Text(fields, 6)
            };

            facultyMembers.AddLast(faculty);
        }

        return facultyMembers.ToArray();
    }

    public void SaveAll(Faculty[] facultyMembers)
    {
        string[][] rows = new string[facultyMembers.Length][];

        for (int i = 0; i < facultyMembers.Length; i++)
        {
            Faculty faculty = facultyMembers[i];

            rows[i] = new string[]
            {
                faculty.UserId,
                faculty.FacultyId,
                faculty.FullName,
                faculty.DepartmentId,
                faculty.Designation,
                faculty.Email,
                faculty.Phone
            };
        }

        CsvFile.Write(_filePath, Header, rows);
    }
}
