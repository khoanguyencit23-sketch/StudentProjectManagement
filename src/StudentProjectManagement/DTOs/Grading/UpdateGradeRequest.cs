using System.ComponentModel.DataAnnotations;

namespace StudentProjectManagement.DTOs.Grading;

public sealed class UpdateGradeRequest
{
    [MaxLength(1000)]
    public string? Comment { get; set; }

    /// <summary>Legacy field retained for payload compatibility; official grading rejects criterion details.</summary>
    public List<GradeDetailRequest> Details { get; set; } = new();

    [Range(0, 100)]
    public double? ManualTotalScore { get; set; }
}
