using System.ComponentModel.DataAnnotations;

namespace StudentProjectManagement.DTOs.Statistics;

public sealed class StatisticsFilterRequest
{
    [MaxLength(20)] public string? AcademicYear { get; set; }
    [MaxLength(30)] public string? Semester { get; set; }
    public DateTime? DefenseDate { get; set; }
    public Guid? SupervisorId { get; set; }
    public Guid? TopicId { get; set; }
    public Guid? CategoryId { get; set; }

    public bool HasAnyFilter =>
        !string.IsNullOrWhiteSpace(AcademicYear) ||
        !string.IsNullOrWhiteSpace(Semester) ||
        DefenseDate.HasValue || SupervisorId.HasValue || TopicId.HasValue || CategoryId.HasValue;
}