using System.ComponentModel.DataAnnotations;

namespace StudentProjectManagement.DTOs.Grading;

public sealed class CreateEvaluationCriteriaRequest
{
    [Required, MaxLength(200)]
    public string Name { get; set; } = string.Empty;

    [MaxLength(500)]
    public string? Description { get; set; }

    [Range(0.1, 1000)]
    public double MaxScore { get; set; }

    /// <summary>Trọng số 0–100 (tổng tất cả tiêu chí trong hệ thống nên bằng 100).</summary>
    [Range(0.1, 100)]
    public double Weight { get; set; }
}
