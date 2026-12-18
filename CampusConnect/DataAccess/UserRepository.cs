using CampusConnect.DataStructures;
using CampusConnect.Models;

namespace CampusConnect.DataAccess;

/// <summary>
/// Reads and writes login accounts in <c>Data/users.csv</c>.
/// Student and faculty details live in their own files and are joined by UserId.
/// </summary>
public sealed class UserRepository
{
    public const string FileName = "users.csv";

    private static readonly string[] Header =
    {
        "UserId",
        "Username",
        "PasswordHash",
        "Role",
        "IsActive"
    };

    private readonly string _filePath;

    public UserRepository(string dataFolder)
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

    public User[] LoadAll()
    {
        SkippedRowCount = 0;

        CsvTable table = CsvFile.Read(_filePath);

        if (table.IsEmpty)
        {
            return Array.Empty<User>();
        }

        CustomLinkedList<User> users = new CustomLinkedList<User>();

        for (int i = 0; i < table.Rows.Length; i++)
        {
            string[] fields = table.Rows[i];

            if (fields.Length != Header.Length)
            {
                SkippedRowCount++;
                continue;
            }

            if (!CsvRow.TryEnum(fields, 3, out Role role))
            {
                SkippedRowCount++;
                continue;
            }

            if (!CsvRow.TryBool(fields, 4, out bool isActive))
            {
                SkippedRowCount++;
                continue;
            }

            User user = new User
            {
                UserId = CsvRow.Text(fields, 0),
                Username = CsvRow.Text(fields, 1),
                PasswordHash = CsvRow.Text(fields, 2),
                Role = role,
                IsActive = isActive
            };

            users.AddLast(user);
        }

        return users.ToArray();
    }

    public void SaveAll(User[] users)
    {
        string[][] rows = new string[users.Length][];

        for (int i = 0; i < users.Length; i++)
        {
            User user = users[i];

            rows[i] = new string[]
            {
                user.UserId,
                user.Username,
                user.PasswordHash,
                user.Role.ToString(),
                CsvRow.FormatBool(user.IsActive)
            };
        }

        CsvFile.Write(_filePath, Header, rows);
    }
}
