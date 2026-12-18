using CampusConnect.DataStructures;
using CampusConnect.Models;

namespace CampusConnect.DataAccess;

/// <summary>Reads and writes departments in <c>Data/departments.csv</c>.</summary>
public sealed class DepartmentRepository
{
    public const string FileName = "departments.csv";

    private static readonly string[] Header =
    {
        "DepartmentId",
        "DepartmentName",
        "Description"
    };

    private readonly string _filePath;

    public DepartmentRepository(string dataFolder)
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

    public Department[] LoadAll()
    {
        SkippedRowCount = 0;

        CsvTable table = CsvFile.Read(_filePath);

        if (table.IsEmpty)
        {
            return Array.Empty<Department>();
        }

        CustomLinkedList<Department> departments = new CustomLinkedList<Department>();

        for (int i = 0; i < table.Rows.Length; i++)
        {
            string[] fields = table.Rows[i];

            if (fields.Length != Header.Length)
            {
                SkippedRowCount++;
                continue;
            }

            Department department = new Department
            {
                DepartmentId = CsvRow.Text(fields, 0),
                DepartmentName = CsvRow.Text(fields, 1),
                Description = CsvRow.Text(fields, 2)
            };

            departments.AddLast(department);
        }

        return departments.ToArray();
    }

    public void SaveAll(Department[] departments)
    {
        string[][] rows = new string[departments.Length][];

        for (int i = 0; i < departments.Length; i++)
        {
            Department department = departments[i];

            rows[i] = new string[]
            {
                department.DepartmentId,
                department.DepartmentName,
                department.Description
            };
        }

        CsvFile.Write(_filePath, Header, rows);
    }
}
