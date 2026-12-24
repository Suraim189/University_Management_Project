using CampusConnect.DataStructures;
using CampusConnect.Models;

namespace CampusConnect.DataAccess;

/// <summary>
/// Reads and writes event registrations in <c>Data/event_registrations.txt</c>.
/// </summary>
public sealed class EventRegistrationRepository
{
    public const string FileName = "event_registrations.txt";

    private static readonly string[] Header =
    {
        "RegistrationId",
        "EventId",
        "StudentId",
        "Status",
        "RegisteredAt"
    };

    private readonly string _filePath;

    public EventRegistrationRepository(string dataFolder)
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

    public EventRegistration[] LoadAll()
    {
        SkippedRowCount = 0;

        CsvTable table = CsvFile.Read(_filePath);

        if (table.IsEmpty)
        {
            return Array.Empty<EventRegistration>();
        }

        CustomLinkedList<EventRegistration> registrations =
            new CustomLinkedList<EventRegistration>();

        for (int i = 0; i < table.Rows.Length; i++)
        {
            string[] fields = table.Rows[i];

            if (fields.Length != Header.Length)
            {
                SkippedRowCount++;
                continue;
            }

            if (!CsvRow.TryEnum(fields, 3, out RegistrationStatus status))
            {
                SkippedRowCount++;
                continue;
            }

            if (!CsvRow.TryDateTime(fields, 4, out DateTime registeredAt))
            {
                SkippedRowCount++;
                continue;
            }

            EventRegistration registration = new EventRegistration
            {
                RegistrationId = CsvRow.Text(fields, 0),
                EventId = CsvRow.Text(fields, 1),
                StudentId = CsvRow.Text(fields, 2),
                Status = status,
                RegisteredAt = registeredAt
            };

            registrations.AddLast(registration);
        }

        return registrations.ToArray();
    }

    public void SaveAll(EventRegistration[] registrations)
    {
        string[][] rows = new string[registrations.Length][];

        for (int i = 0; i < registrations.Length; i++)
        {
            EventRegistration registration = registrations[i];

            rows[i] = new string[]
            {
                registration.RegistrationId,
                registration.EventId,
                registration.StudentId,
                registration.Status.ToString(),
                CsvRow.FormatDateTime(registration.RegisteredAt)
            };
        }

        CsvFile.Write(_filePath, Header, rows);
    }
}
