namespace StudentProjectManagement.Models;

/// <summary>A supervisor-owned work item inside a project milestone.</summary>
public sealed class ProjectTask : BaseEntity
{
    public Guid MilestoneId { get; set; }
    public string Title { get; set; } = string.Empty;
    public string? Description { get; set; }
    public DateTimeOffset Deadline { get; set; }
    public decimal? Weight { get; set; }
    public TaskStatus Status { get; set; } = TaskStatus.ToDo;
    public decimal CompletionPercent { get; set; }
    public string? Result { get; set; }
    public string? EvidenceUrl { get; set; }
    public string? BlockedReason { get; set; }
    public string? UncompleteReason { get; set; }
    public byte[] RowVersion { get; set; } = Array.Empty<byte>();
    public Milestone? Milestone { get; set; }
    public ICollection<TaskAssignee> Assignees { get; set; } = new List<TaskAssignee>();
}
