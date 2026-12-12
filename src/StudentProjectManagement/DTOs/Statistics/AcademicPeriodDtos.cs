using System.ComponentModel.DataAnnotations;

namespace StudentProjectManagement.DTOs.Statistics;

public sealed class AcademicPeriodDto
{
    public Guid Id { get; init; }
    public string AcademicYear { get; init; } = string.Empty;
    public string Semester { get; init; } = string.Empty;
    public DateOnly StartDate { get; init; }
    public DateOnly EndDate { get; init; }
    public bool IsActive { get; init; }
}

public sealed class SaveAcademicPeriodRequest
{
    [Required, RegularExpression(@"^\d{4}-\d{4}$")]
    public string AcademicYear { get; set; } = string.Empty;

    [Required, MaxLength(40)]
    public string Semester { get; set; } = string.Empty;

    [Required]
    public DateOnly StartDate { get; set; }

    [Required]
    public DateOnly EndDate { get; set; }

    public bool IsActive { get; set; } = true;
}
