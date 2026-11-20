using System.ComponentModel.DataAnnotations;

namespace StudentProjectManagement.DTOs.Grading;

public sealed class GradeDetailRequest
{
    [Required]
    public Guid CriteriaId { get; set; }

    [Range(0, 1000)]
    public double Score { get; set; }

    [MaxLength(500)]
    public string? Comment { get; set; }
}

public sealed class CreateGradeRequest
{
    public Guid TopicRegistrationId { get; set; }

    public Guid? TopicId { get; set; }

    public Guid? StudentId { get; set; }

    public string? EvaluationType { get; set; }

    [MaxLength(1000)]
    public string? Comment { get; set; }

    /// <summary>
    /// Danh sách điểm theo từng tiêu chí. Nếu để rỗng thì phải cung cấp TotalScore.
    /// </summary>
    /// <summary>Legacy field retained for payload compatibility; official grading rejects criterion details.</summary>
    public List<GradeDetailRequest> Details { get; set; } = new();

    /// <summary>One official total score on a 0-100 scale.</summary>
    [Range(0, 100)]
    public double? ManualTotalScore { get; set; }
}
