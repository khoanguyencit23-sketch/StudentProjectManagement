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
    /// Legacy field retained for compatibility; official grading accepts one manual total score only.
    /// </summary>
    public List<GradeDetailRequest> Details { get; set; } = new();

    /// <summary>Official total score, on a 0-100 scale.</summary>
    [Range(0, 100)]
    public double? ManualTotalScore { get; set; }
}
