namespace CampusConnect.Services;

/// <summary>Input needed to create a bookable facility.</summary>
public sealed class FacilityCreateRequest
{
    /// <summary>Optional facility ID; blank generates the next FCL ID.</summary>
    public string? FacilityId { get; set; }

    public string Name { get; set; } = string.Empty;

    public string Type { get; set; } = string.Empty;

    public string LocationId { get; set; } = string.Empty;

    public int Capacity { get; set; }

    public bool IsActive { get; set; } = true;
}

/// <summary>Input needed to update a facility's editable fields.</summary>
public sealed class FacilityUpdateRequest
{
    public string Name { get; set; } = string.Empty;

    public string Type { get; set; } = string.Empty;

    public string LocationId { get; set; } = string.Empty;

    public int Capacity { get; set; }
}
