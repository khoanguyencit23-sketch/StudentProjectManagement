namespace StudentProjectManagement.DTOs.Grading;

public sealed class EvaluationCriteriaDto
{
    public Guid Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public string? Description { get; set; }
    public double MaxScore { get; set; }
    public double Weight { get; set; }
}
