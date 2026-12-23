using CampusConnect.DataAccess;
using CampusConnect.Models;
using CampusConnect.Utilities;

namespace CampusConnect.Services;

/// <summary>
/// Verifies login credentials against the user hash table, creates the
/// in-memory <see cref="LoginSession"/> and records login activity.
/// </summary>
public sealed class AuthenticationService
{
    public const string InvalidCredentialsMessage = "Invalid username or password.";
    public const string MissingCredentialsMessage = "Enter your username and password.";

    private const string ActivityIdPrefix = "ACT";
    private const string LoginActionType = "Login";

    private readonly CampusDataStore _store;

    public AuthenticationService(CampusDataStore store)
    {
        if (store is null)
        {
            throw new ArgumentNullException(nameof(store));
        }

        _store = store;
    }

    public LoginSession? CurrentSession { get; private set; }

    public bool IsAuthenticated => CurrentSession is not null;

    /// <summary>
    /// Checks username and password. Unknown, inactive and wrong-password
    /// accounts all receive the same generic failure message. A successful
    /// login appends and saves a <c>Login</c> activity entry.
    /// </summary>
    public LoginResult Login(string? username, string? password)
    {
        if (string.IsNullOrWhiteSpace(username) || string.IsNullOrEmpty(password))
        {
            return LoginResult.Failure(MissingCredentialsMessage);
        }

        User? user = FindUser(username);

        if (user is null || !user.IsActive)
        {
            return LoginResult.Failure(InvalidCredentialsMessage);
        }

        if (!PasswordHasher.VerifyPassword(password, user.PasswordHash))
        {
            return LoginResult.Failure(InvalidCredentialsMessage);
        }

        string displayName = ResolveDisplayName(user);
        LoginSession session = new LoginSession(
            user.UserId,
            user.Username,
            user.Role,
            displayName);

        string activityId = NextActivityId();
        Activity activity = CreateLoginActivity(activityId, user, displayName);
        AppendActivity(activity);

        CurrentSession = session;
        return LoginResult.Success(session);
    }

    /// <summary>Clears the current in-memory session.</summary>
    public void Logout()
    {
        CurrentSession = null;
    }

    private User? FindUser(string username)
    {
        string normalizedUsername = UsernameNormalizer.Normalize(username);

        if (_store.UsersByUsername.TryGet(normalizedUsername, out User user))
        {
            return user;
        }

        return null;
    }

    private string ResolveDisplayName(User user)
    {
        if (user.Role == Role.Student)
        {
            string? studentName = FindStudentName(user);

            if (studentName is not null)
            {
                return studentName;
            }
        }

        if (user.Role == Role.Faculty)
        {
            string? facultyName = FindFacultyName(user);

            if (facultyName is not null)
            {
                return facultyName;
            }
        }

        return user.Username.Trim();
    }

    private string? FindStudentName(User user)
    {
        Student[] students = _store.Students.ToArray();

        for (int i = 0; i < students.Length; i++)
        {
            bool sameUser = students[i].UserId == user.UserId;
            bool hasName = !string.IsNullOrWhiteSpace(students[i].FullName);

            if (sameUser && hasName)
            {
                return students[i].FullName.Trim();
            }
        }

        return null;
    }

    private string? FindFacultyName(User user)
    {
        Faculty[] facultyMembers = _store.FacultyMembers.ToArray();

        for (int i = 0; i < facultyMembers.Length; i++)
        {
            bool sameUser = facultyMembers[i].UserId == user.UserId;
            bool hasName = !string.IsNullOrWhiteSpace(facultyMembers[i].FullName);

            if (sameUser && hasName)
            {
                return facultyMembers[i].FullName.Trim();
            }
        }

        return null;
    }

    private string NextActivityId()
    {
        Activity[] activities = _store.Activities.ToArray();
        string[] existingIds = new string[activities.Length];

        for (int i = 0; i < activities.Length; i++)
        {
            existingIds[i] = activities[i].ActivityId;
        }

        return IdGenerator.NextId(ActivityIdPrefix, existingIds);
    }

    private static Activity CreateLoginActivity(
        string activityId,
        User user,
        string displayName)
    {
        return new Activity
        {
            ActivityId = activityId,
            UserId = user.UserId,
            ActionType = LoginActionType,
            // Only the display name is recorded; passwords never enter activity text.
            Description = displayName + " logged in",
            Timestamp = DateTime.Now
        };
    }

    private void AppendActivity(Activity activity)
    {
        _store.Activities.AddLast(activity);

        try
        {
            ActivityRepository repository = new ActivityRepository(_store.DataFolder);
            repository.SaveAll(_store.Activities.ToArray());
        }
        catch (StorageException)
        {
            // Roll back the in-memory activity so the list still matches disk.
            _store.Activities.Remove(activity);
            throw;
        }
    }
}
