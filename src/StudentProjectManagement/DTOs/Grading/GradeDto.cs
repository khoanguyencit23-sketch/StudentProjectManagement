namespace StudentProjectManagement.DTOs.Grading;

public sealed class GradeDto
{
    public Guid Id { get; set; }
    public Guid TopicRegistrationId { get; set; }
    public Guid StudentId { get; set; }
    public bool IsSystemGenerated { get; set; }
    public string StudentName { get; set; } = string.Empty;
    public string StudentEmail { get; set; } = string.Empty;
    public string TopicTitle { get; set; } = string.Empty;
    public Guid GradedBy { get; set; }
    public string GraderName { get; set; } = string.Empty;
    public string EvaluationType { get; set; } = "Supervisor";
    public bool IsLocked { get; set; }
    public double TotalScore { get; set; }
    public string LetterGrade { get; set; } = string.Empty;
    public bool IsPassed { get; set; }
    public string? Comment { get; set; }
    public IReadOnlyCollection<GradeDetailDto> Details { get; set; } = Array.Empty<GradeDetailDto>();
    public DateTimeOffset CreatedAt { get; set; }
    public DateTimeOffset? UpdatedAt { get; set; }
}
