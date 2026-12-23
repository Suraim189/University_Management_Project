namespace CampusConnect.Services;

/// <summary>Input needed to create a student account and profile.</summary>
public sealed class StudentCreateRequest
{
    public string Username { get; set; } = string.Empty;

    public string Password { get; set; } = string.Empty;

    /// <summary>Optional registration number; blank generates the next STU ID.</summary>
    public string? RegistrationNo { get; set; }

    public string FullName { get; set; } = string.Empty;

    public string DepartmentId { get; set; } = string.Empty;

    public int Semester { get; set; }

    public string Email { get; set; } = string.Empty;

    public string? Phone { get; set; }
}

/// <summary>Input needed to update a student profile and login name.</summary>
public sealed class StudentUpdateRequest
{
    public string Username { get; set; } = string.Empty;

    public string FullName { get; set; } = string.Empty;

    public string DepartmentId { get; set; } = string.Empty;

    public int Semester { get; set; }

    public string Email { get; set; } = string.Empty;

    public string? Phone { get; set; }

    /// <summary>Optional replacement password; blank keeps the current hash.</summary>
    public string? NewPassword { get; set; }
}

/// <summary>Input needed to create a faculty account and profile.</summary>
public sealed class FacultyCreateRequest
{
    public string Username { get; set; } = string.Empty;

    public string Password { get; set; } = string.Empty;

    /// <summary>Optional faculty ID; blank generates the next FAC ID.</summary>
    public string? FacultyId { get; set; }

    public string FullName { get; set; } = string.Empty;

    public string DepartmentId { get; set; } = string.Empty;

    public string Designation { get; set; } = string.Empty;

    public string Email { get; set; } = string.Empty;

    public string? Phone { get; set; }
}

/// <summary>Input needed to update a faculty profile and login name.</summary>
public sealed class FacultyUpdateRequest
{
    public string Username { get; set; } = string.Empty;

    public string FullName { get; set; } = string.Empty;

    public string DepartmentId { get; set; } = string.Empty;

    public string Designation { get; set; } = string.Empty;

    public string Email { get; set; } = string.Empty;

    public string? Phone { get; set; }

    /// <summary>Optional replacement password; blank keeps the current hash.</summary>
    public string? NewPassword { get; set; }
}

/// <summary>Input needed to create a department.</summary>
public sealed class DepartmentCreateRequest
{
    /// <summary>Optional department ID; blank generates the next DEP ID.</summary>
    public string? DepartmentId { get; set; }

    public string DepartmentName { get; set; } = string.Empty;

    public string Description { get; set; } = string.Empty;
}

/// <summary>Input needed to update a department.</summary>
public sealed class DepartmentUpdateRequest
{
    public string DepartmentName { get; set; } = string.Empty;

    public string Description { get; set; } = string.Empty;
}
