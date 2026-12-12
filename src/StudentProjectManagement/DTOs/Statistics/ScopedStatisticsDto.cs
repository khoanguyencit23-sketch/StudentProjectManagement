namespace StudentProjectManagement.DTOs.Statistics;

/// <summary>Aggregated metrics restricted to the authenticated lecturer or student.</summary>
public sealed class ScopedStatisticsDto
{
    public int TotalTopics { get; set; }
    public int TotalGroups { get; set; }
    public int TotalMilestones { get; set; }
    public int CompletedMilestones { get; set; }
    public int TotalTasks { get; set; }
    public int CompletedTasks { get; set; }
    public int InProgressTasks { get; set; }
    public int UncompleteTasks { get; set; }
    public int OverdueTasks { get; set; }
    public int PublishedDefenseResults { get; set; }
    public int PassedResults { get; set; }
    public int FailedResults { get; set; }
    public double? AverageDefenseScore { get; set; }
}
