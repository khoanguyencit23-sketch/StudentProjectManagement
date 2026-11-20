using System.ComponentModel.DataAnnotations;
using StudentProjectManagement.Models;
using ProgressTaskStatus = StudentProjectManagement.Models.TaskStatus;

namespace StudentProjectManagement.DTOs.Progress;

public class CreateTaskRequest
{
    [Required] public string Title { get; set; } = string.Empty;
    [MaxLength(2000)] public string? Description { get; set; }
    [Required] public DateTimeOffset Deadline { get; set; }
    [Range(typeof(decimal), "0.01", "1000")] public decimal? Weight { get; set; }
    [MinLength(1)] public List<TaskAssigneeRequest> Assignees { get; set; } = new();
}
public sealed class TaskAssigneeRequest
{
    [Required] public Guid StudentId { get; set; }
    public bool IsMainAssignee { get; set; }
}
public sealed class UpdateTaskRequest : CreateTaskRequest { }
public sealed class UpdateTaskProgressRequest
{
    public ProgressTaskStatus Status { get; set; }
    [Range(0, 100)] public decimal CompletionPercent { get; set; }
    [MaxLength(2000)] public string? Result { get; set; }
    [Url, MaxLength(1000)] public string? EvidenceUrl { get; set; }
    [MaxLength(1000)] public string? BlockedReason { get; set; }
    [Required] public string RowVersion { get; set; } = string.Empty;
}
public sealed class MarkTaskUncompleteRequest
{
    [Required, MinLength(3), MaxLength(1000)]
    public string Reason { get; set; } = string.Empty;
}

public sealed class ReviewTaskRequest
{
    public bool Approve { get; set; }
    [MaxLength(2000)] public string? Comment { get; set; }
}
public sealed class CreateFeedbackRequest
{
    [Required, MinLength(1), MaxLength(2000)] public string Content { get; set; } = string.Empty;
}
