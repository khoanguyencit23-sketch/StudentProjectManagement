namespace StudentProjectManagement.DTOs.Statistics;

public sealed class TopicSummaryDto
{
    public Guid TopicId { get; set; }
    public string TopicTitle { get; set; } = string.Empty;
    public string SupervisorName { get; set; } = string.Empty;
    public Guid? SupervisorId { get; set; }
    public int ApprovedRegistrations { get; set; }
    public int GroupRegistrations { get; set; }
    public int StudentCount { get; set; }
    public int PublishedResults { get; set; }
    public int CurrentSlots { get; set; }
    public int MaxSlots { get; set; }
    public string Status { get; set; } = string.Empty;
    public int MilestoneCount { get; set; }
    public int CompletedMilestones { get; set; }
    public double? AverageGrade { get; set; }
}
