using CampusConnect.DataAccess;
using CampusConnect.Models;
using CampusConnect.Utilities;

namespace CampusConnect.Services;

/// <summary>
/// Shared helper used by services to append one audit activity and persist
/// <c>activities.txt</c>. If the save fails, the appended rows are removed so
/// the in-memory list never differs from the file.
/// </summary>
internal static class ActivityLogger
{
    private const string ActivityPrefix = "ACT";

    /// <summary>Appends one activity row, persists it and rolls back on failure.</summary>
    public static void Append(
        CampusDataStore store,
        string userId,
        string actionType,
        string description)
    {
        ActivityEntry[] entries = new ActivityEntry[1];
        entries[0] = new ActivityEntry(actionType, description);
        AppendBatch(store, userId, entries);
    }

    /// <summary>
    /// Appends a batch of activity rows and saves the file once. A single save
    /// keeps linked cancellation/promotion records consistent with the text file.
    /// </summary>
    public static void AppendBatch(
        CampusDataStore store,
        string userId,
        ActivityEntry[] entries)
    {
        if (entries is null)
        {
            throw new ArgumentNullException(nameof(entries));
        }

        Activity[] existing = store.Activities.ToArray();
        string[] knownIds = new string[existing.Length + entries.Length];

        for (int i = 0; i < existing.Length; i++)
        {
            knownIds[i] = existing[i].ActivityId;
        }

        Activity[] added = new Activity[entries.Length];
        DateTime timestamp = DateTime.Now;

        for (int i = 0; i < entries.Length; i++)
        {
            string activityId = IdGenerator.NextId(ActivityPrefix, knownIds);
            knownIds[existing.Length + i] = activityId;

            Activity activity = new Activity
            {
                ActivityId = activityId,
                UserId = userId,
                ActionType = entries[i].ActionType,
                Description = entries[i].Description,
                Timestamp = timestamp
            };

            added[i] = activity;
            store.Activities.AddLast(activity);
        }

        try
        {
            ActivityRepository repository = new ActivityRepository(store.DataFolder);
            repository.SaveAll(store.Activities.ToArray());
        }
        catch (StorageException)
        {
            // Keep memory and disk aligned when the save fails.
            for (int i = added.Length - 1; i >= 0; i--)
            {
                store.Activities.Remove(added[i]);
            }

            throw;
        }
    }

    /// <summary>One pending activity row passed to <see cref="AppendBatch"/>.</summary>
    public sealed class ActivityEntry
    {
        public ActivityEntry(string actionType, string description)
        {
            ActionType = actionType;
            Description = description;
        }

        public string ActionType { get; }

        public string Description { get; }
    }
}
