namespace StudentProjectManagement.DTOs.Grading;

public sealed class GradeDetailDto
{
    public Guid Id { get; set; }
    public Guid CriteriaId { get; set; }
    public string CriteriaName { get; set; } = string.Empty;
    public double MaxScore { get; set; }
    public double Weight { get; set; }
    public double Score { get; set; }
    public string? Comment { get; set; }
}
