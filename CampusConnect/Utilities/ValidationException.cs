namespace CampusConnect.Utilities;

/// <summary>
/// Thrown when user input or a model value fails validation. Services catch
/// or propagate this; Forms decide how to display it.
/// </summary>
public sealed class ValidationException : Exception
{
    public ValidationException(string fieldName, string message)
        : base(message)
    {
        FieldName = fieldName;
    }

    public ValidationException(string fieldName, string message, Exception innerException)
        : base(message, innerException)
    {
        FieldName = fieldName;
    }

    /// <summary>Name of the offending field or property.</summary>
    public string FieldName { get; }
}
