namespace StudentProjectManagement.DTOs.Grading;

public sealed class FinalGradeSummaryDto
{
    public Guid TopicRegistrationId { get; set; }
    public Guid StudentId { get; set; }
    public string StudentName { get; set; } = string.Empty;
    public string TopicTitle { get; set; } = string.Empty;
    public string AttendanceStatus { get; set; } = "Pending";
    public bool IsComplete { get; set; }
    public bool IsFinalLocked { get; set; }
    public string ResultStatus { get; set; } = "Pending";
    public double? ChairmanScore { get; set; }
    public double? ReviewerScore { get; set; }
    public double? SupervisorScore { get; set; }
    public double? FinalScore { get; set; }
    public DateTimeOffset? FinalLockedAt { get; set; }
}
