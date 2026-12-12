namespace StudentProjectManagement.DTOs.Statistics;

public sealed class DashboardStatsDto
{
    public int TotalTopics { get; set; }
    public int OpenTopics { get; set; }
    public int AssignedTopics { get; set; }
    public int TotalStudents { get; set; }
    public int TotalLecturers { get; set; }
    public int PendingRegistrations { get; set; }
    public int TotalMilestones { get; set; }
    public int OverdueMilestones { get; set; }
    public int TotalSubmissions { get; set; }
    public int PendingSubmissions { get; set; }
    public int GradedTopics { get; set; }
    public double AverageGrade { get; set; }
    public int TotalGroups { get; set; }
    public int CompletedMilestones { get; set; }
    public int PublishedResults { get; set; }
    public int AbsentStudents { get; set; }
}
