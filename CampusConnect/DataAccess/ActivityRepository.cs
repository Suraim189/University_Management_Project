using CampusConnect.DataStructures;
using CampusConnect.Models;

namespace CampusConnect.DataAccess;

/// <summary>Reads and writes audit trail entries in <c>Data/activities.csv</c>.</summary>
public sealed class ActivityRepository
{
    public const string FileName = "activities.csv";

    private static readonly string[] Header =
    {
        "ActivityId",
        "UserId",
        "ActionType",
        "Description",
        "Timestamp"
    };

    private readonly string _filePath;

    public ActivityRepository(string dataFolder)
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

    public Activity[] LoadAll()
    {
        SkippedRowCount = 0;

        CsvTable table = CsvFile.Read(_filePath);

        if (table.IsEmpty)
        {
            return Array.Empty<Activity>();
        }

        CustomLinkedList<Activity> activities = new CustomLinkedList<Activity>();

        for (int i = 0; i < table.Rows.Length; i++)
        {
            string[] fields = table.Rows[i];

            if (fields.Length != Header.Length)
            {
                SkippedRowCount++;
                continue;
            }

            if (!CsvRow.TryDateTime(fields, 4, out DateTime timestamp))
            {
                SkippedRowCount++;
                continue;
            }

            Activity activity = new Activity
            {
                ActivityId = CsvRow.Text(fields, 0),
                UserId = CsvRow.Text(fields, 1),
                ActionType = CsvRow.Text(fields, 2),
                Description = CsvRow.Text(fields, 3),
                Timestamp = timestamp
            };

            activities.AddLast(activity);
        }

        return activities.ToArray();
    }

    public void SaveAll(Activity[] activities)
    {
        string[][] rows = new string[activities.Length][];

        for (int i = 0; i < activities.Length; i++)
        {
            Activity activity = activities[i];

            rows[i] = new string[]
            {
                activity.ActivityId,
                activity.UserId,
                activity.ActionType,
                activity.Description,
                CsvRow.FormatDateTime(activity.Timestamp)
            };
        }

        CsvFile.Write(_filePath, Header, rows);
    }
}
