namespace StudentProjectManagement.DTOs.Statistics;

public sealed class StatisticsFilterRequest
{
    public string? AcademicYear { get; set; }
    public string? Semester { get; set; }
    public DateOnly? DefenseDateFrom { get; set; }
    public DateOnly? DefenseDateTo { get; set; }
    public Guid? SupervisorId { get; set; }
    public Guid? TopicId { get; set; }
}
