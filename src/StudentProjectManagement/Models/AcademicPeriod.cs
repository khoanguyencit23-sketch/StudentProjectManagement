namespace StudentProjectManagement.Models;

/// <summary>
/// A reporting period used to classify registrations and their related project activity.
/// Dates are inclusive campus calendar dates (Vietnam, UTC+07:00); reporting queries convert
/// their start/end boundaries to UTC before comparing date-time records.
/// </summary>
public sealed class AcademicPeriod : BaseEntity
{
    public string AcademicYear { get; set; } = string.Empty;
    public string Semester { get; set; } = string.Empty;
    public DateOnly StartDate { get; set; }
    public DateOnly EndDate { get; set; }
    public bool IsActive { get; set; } = true;
}
