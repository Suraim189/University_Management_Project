using CampusConnect.DataStructures;
using CampusConnect.Models;

namespace CampusConnect.DataAccess;

/// <summary>
/// Reads and writes student details in <c>Data/students.txt</c>.
/// Login fields (username, password hash, role) are stored in users.txt.
/// </summary>
public sealed class StudentRepository
{
    public const string FileName = "students.txt";

    private static readonly string[] Header =
    {
        "UserId",
        "RegistrationNo",
        "FullName",
        "DepartmentId",
        "Semester",
        "Email",
        "Phone"
    };

    private readonly string _filePath;

    public StudentRepository(string dataFolder)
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

    public Student[] LoadAll()
    {
        SkippedRowCount = 0;

        CsvTable table = CsvFile.Read(_filePath);

        if (table.IsEmpty)
        {
            return Array.Empty<Student>();
        }

        CustomLinkedList<Student> students = new CustomLinkedList<Student>();

        for (int i = 0; i < table.Rows.Length; i++)
        {
            string[] fields = table.Rows[i];

            if (fields.Length != Header.Length)
            {
                SkippedRowCount++;
                continue;
            }

            if (!CsvRow.TryInt(fields, 4, out int semester))
            {
                SkippedRowCount++;
                continue;
            }

            Student student = new Student
            {
                UserId = CsvRow.Text(fields, 0),
                RegistrationNo = CsvRow.Text(fields, 1),
                FullName = CsvRow.Text(fields, 2),
                DepartmentId = CsvRow.Text(fields, 3),
                Semester = semester,
                Email = CsvRow.Text(fields, 5),
                Phone = CsvRow.Text(fields, 6)
            };

            students.AddLast(student);
        }

        return students.ToArray();
    }

    public void SaveAll(Student[] students)
    {
        string[][] rows = new string[students.Length][];

        for (int i = 0; i < students.Length; i++)
        {
            Student student = students[i];

            rows[i] = new string[]
            {
                student.UserId,
                student.RegistrationNo,
                student.FullName,
                student.DepartmentId,
                CsvRow.FormatInt(student.Semester),
                student.Email,
                student.Phone
            };
        }

        CsvFile.Write(_filePath, Header, rows);
    }
}
