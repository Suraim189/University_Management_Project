namespace CampusConnect.Utilities;

/// <summary>
/// Thrown when a service would create a duplicate unique value such as a
/// username, email address, registration number, faculty ID or department
/// name. Forms show the message next to the related field.
/// </summary>
public sealed class DuplicateException : Exception
{
    public DuplicateException(string fieldName, string message)
        : base(message)
    {
        FieldName = fieldName;
    }

    /// <summary>Name of the field whose value is already in use.</summary>
    public string FieldName { get; }
}
