using CampusConnect.DataStructures;
using CampusConnect.Models;

namespace CampusConnect.DataAccess;

/// <summary>Reads and writes campus events in <c>Data/events.txt</c>.</summary>
public sealed class EventRepository
{
    public const string FileName = "events.txt";

    private static readonly string[] Header =
    {
        "EventId",
        "EventName",
        "Description",
        "StartTime",
        "Capacity",
        "Status"
    };

    private readonly string _filePath;

    public EventRepository(string dataFolder)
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

    public Event[] LoadAll()
    {
        SkippedRowCount = 0;

        CsvTable table = CsvFile.Read(_filePath);

        if (table.IsEmpty)
        {
            return Array.Empty<Event>();
        }

        CustomLinkedList<Event> events = new CustomLinkedList<Event>();

        for (int i = 0; i < table.Rows.Length; i++)
        {
            string[] fields = table.Rows[i];

            if (fields.Length != Header.Length)
            {
                SkippedRowCount++;
                continue;
            }

            if (!CsvRow.TryDateTime(fields, 3, out DateTime startTime))
            {
                SkippedRowCount++;
                continue;
            }

            if (!CsvRow.TryInt(fields, 4, out int capacity))
            {
                SkippedRowCount++;
                continue;
            }

            if (!CsvRow.TryEnum(fields, 5, out EventStatus status))
            {
                SkippedRowCount++;
                continue;
            }

            Event campusEvent = new Event
            {
                EventId = CsvRow.Text(fields, 0),
                EventName = CsvRow.Text(fields, 1),
                Description = CsvRow.Text(fields, 2),
                StartTime = startTime,
                Capacity = capacity,
                Status = status
            };

            events.AddLast(campusEvent);
        }

        return events.ToArray();
    }

    public void SaveAll(Event[] events)
    {
        string[][] rows = new string[events.Length][];

        for (int i = 0; i < events.Length; i++)
        {
            Event campusEvent = events[i];

            rows[i] = new string[]
            {
                campusEvent.EventId,
                campusEvent.EventName,
                campusEvent.Description,
                CsvRow.FormatDateTime(campusEvent.StartTime),
                CsvRow.FormatInt(campusEvent.Capacity),
                campusEvent.Status.ToString()
            };
        }

        CsvFile.Write(_filePath, Header, rows);
    }
}
