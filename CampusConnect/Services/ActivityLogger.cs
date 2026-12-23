using CampusConnect.DataAccess;
using CampusConnect.Models;
using CampusConnect.Utilities;

namespace CampusConnect.Services;

/// <summary>
/// Shared helper used by Phase 7 services to append one audit activity and
/// persist <c>activities.csv</c>. If the save fails, the appended row is
/// removed so the in-memory list never differs from the file.
/// </summary>
internal static class ActivityLogger
{
    private const string ActivityPrefix = "ACT";

    public static void Append(
        CampusDataStore store,
        string userId,
        string actionType,
        string description)
    {
        Activity[] existing = store.Activities.ToArray();
        string[] existingIds = new string[existing.Length];

        for (int i = 0; i < existing.Length; i++)
        {
            existingIds[i] = existing[i].ActivityId;
        }

        string activityId = IdGenerator.NextId(ActivityPrefix, existingIds);

        Activity activity = new Activity
        {
            ActivityId = activityId,
            UserId = userId,
            ActionType = actionType,
            Description = description,
            Timestamp = DateTime.Now
        };

        store.Activities.AddLast(activity);

        try
        {
            ActivityRepository repository = new ActivityRepository(store.DataFolder);
            repository.SaveAll(store.Activities.ToArray());
        }
        catch (StorageException)
        {
            // Keep memory and disk aligned when the save fails.
            store.Activities.Remove(activity);
            throw;
        }
    }
}
