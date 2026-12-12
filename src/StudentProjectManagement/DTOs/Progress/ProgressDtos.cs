using StudentProjectManagement.Models;
using ProgressTaskStatus = StudentProjectManagement.Models.TaskStatus;

namespace StudentProjectManagement.DTOs.Progress;

public sealed class TaskDto
{
    public Guid Id { get; set; }
    public Guid MilestoneId { get; set; }
    public string Title { get; set; } = string.Empty;
    public string? Description { get; set; }
    public DateTimeOffset Deadline { get; set; }
    public ProgressTaskStatus Status { get; set; }
    public bool IsOverdue { get; set; }
    public bool IsUnassigned { get; set; }
    public decimal CompletionPercent { get; set; }
    public string? Result { get; set; }
    public string? EvidenceUrl { get; set; }
    public string? BlockedReason { get; set; }
    public string? UncompleteReason { get; set; }
    public string RowVersion { get; set; } = string.Empty;
    public List<TaskAssigneeDto> Assignees { get; set; } = new();
}

public sealed class TaskAssigneeDto
{
    public Guid StudentId { get; set; }
    public string StudentName { get; set; } = string.Empty;
    public bool IsMainAssignee { get; set; }
}

public sealed class ProjectProgressDto
{
    public Guid TopicId { get; set; }
    public string TopicTitle { get; set; } = string.Empty;
    public decimal CompletionPercent { get; set; }
    public int TotalTasks { get; set; }
    public int CompletedTasks { get; set; }
    public int UncompleteTasks { get; set; }
    public int OverdueTasks { get; set; }
    public int GroupCompletionScore { get; set; }
    public List<MemberProgressDto> Members { get; set; } = new();
    public List<MilestoneProgressDto> Milestones { get; set; } = new();
}

public sealed class MilestoneProgressDto
{
    public Guid Id { get; set; }
    public string Title { get; set; } = string.Empty;
    public MilestoneProgressStatus Status { get; set; }
    public decimal CompletionPercent { get; set; }
    public List<TaskDto> Tasks { get; set; } = new();
}

public sealed class MemberProgressDto
{
    public Guid StudentId { get; set; }
    public string StudentName { get; set; } = string.Empty;
    public int AssignedTaskCount { get; set; }
    public int CompletedTaskCount { get; set; }
    public int UncompleteTaskCount { get; set; }
    public decimal CompletionPercent { get; set; }
}

public sealed class MemberContributionDto
{
    public Guid StudentId { get; set; }
    public string StudentName { get; set; } = string.Empty;
    public decimal BaseContributionPercent { get; set; }
    public int UncompleteTaskCount { get; set; }
    public bool IndividualPenaltyPendingConfiguration { get; set; }
}

public sealed class ProgressHistoryDto
{
    public Guid Id { get; set; }
    public Guid? TaskId { get; set; }
    public Guid? MilestoneId { get; set; }
    public Guid ActorId { get; set; }
    public string ActorName { get; set; } = string.Empty;
    public string Action { get; set; } = string.Empty;
    public string? PreviousValue { get; set; }
    public string? NewValue { get; set; }
    public DateTimeOffset CreatedAt { get; set; }
}

public sealed class TaskFeedbackDto
{
    public Guid Id { get; set; }
    public Guid TaskId { get; set; }
    public Guid AuthorId { get; set; }
    public string Content { get; set; } = string.Empty;
    public DateTimeOffset CreatedAt { get; set; }
}
