using CampusConnect.DataStructures;
using CampusConnect.Models;

namespace CampusConnect.DataAccess;

/// <summary>Reads and writes facility reservations in <c>Data/reservations.txt</c>.</summary>
public sealed class ReservationRepository
{
    public const string FileName = "reservations.txt";

    private static readonly string[] Header =
    {
        "ReservationId",
        "UserId",
        "FacilityId",
        "StartTime",
        "EndTime",
        "Status",
        "CreatedAt"
    };

    private readonly string _filePath;

    public ReservationRepository(string dataFolder)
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

    public Reservation[] LoadAll()
    {
        SkippedRowCount = 0;

        CsvTable table = CsvFile.Read(_filePath);

        if (table.IsEmpty)
        {
            return Array.Empty<Reservation>();
        }

        CustomLinkedList<Reservation> reservations = new CustomLinkedList<Reservation>();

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

            if (!CsvRow.TryDateTime(fields, 4, out DateTime endTime))
            {
                SkippedRowCount++;
                continue;
            }

            if (!CsvRow.TryEnum(fields, 5, out ReservationStatus status))
            {
                SkippedRowCount++;
                continue;
            }

            if (!CsvRow.TryDateTime(fields, 6, out DateTime createdAt))
            {
                SkippedRowCount++;
                continue;
            }

            Reservation reservation = new Reservation
            {
                ReservationId = CsvRow.Text(fields, 0),
                UserId = CsvRow.Text(fields, 1),
                FacilityId = CsvRow.Text(fields, 2),
                StartTime = startTime,
                EndTime = endTime,
                Status = status,
                CreatedAt = createdAt
            };

            reservations.AddLast(reservation);
        }

        return reservations.ToArray();
    }

    public void SaveAll(Reservation[] reservations)
    {
        string[][] rows = new string[reservations.Length][];

        for (int i = 0; i < reservations.Length; i++)
        {
            Reservation reservation = reservations[i];

            rows[i] = new string[]
            {
                reservation.ReservationId,
                reservation.UserId,
                reservation.FacilityId,
                CsvRow.FormatDateTime(reservation.StartTime),
                CsvRow.FormatDateTime(reservation.EndTime),
                reservation.Status.ToString(),
                CsvRow.FormatDateTime(reservation.CreatedAt)
            };
        }

        CsvFile.Write(_filePath, Header, rows);
    }
}
