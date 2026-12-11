namespace CampusConnect.Models;

/// <summary>
/// Complaint priority. Numeric values give a natural ordering where a higher
/// value is more urgent; the max-heap uses this order in Phase 9.
/// </summary>
public enum Priority
{
    Low = 1,
    Medium = 2,
    High = 3,
    Critical = 4
}
