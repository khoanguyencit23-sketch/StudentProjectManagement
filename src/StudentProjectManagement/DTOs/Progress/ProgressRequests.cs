using System.ComponentModel.DataAnnotations;
using StudentProjectManagement.Models;
using ProgressTaskStatus = StudentProjectManagement.Models.TaskStatus;

namespace StudentProjectManagement.DTOs.Progress;

public class CreateTaskRequest
{
    [Required, MinLength(1), MaxLength(250)] public string Title { get; set; } = string.Empty;
    [MaxLength(2000)] public string? Description { get; set; }
    [Required] public DateTimeOffset Deadline { get; set; }
}

public sealed class UpdateTaskRequest : CreateTaskRequest
{
    [Required] public string RowVersion { get; set; } = string.Empty;
}

public sealed class SelectTaskRequest
{
    [Required] public string RowVersion { get; set; } = string.Empty;
}

public sealed class UpdateTaskProgressRequest
{
    public ProgressTaskStatus Status { get; set; }
    [Range(0, 100)] public decimal CompletionPercent { get; set; }
    [MaxLength(2000)] public string? Result { get; set; }
    [Url, MaxLength(1000)] public string? EvidenceUrl { get; set; }
    [MaxLength(1000)] public string? BlockedReason { get; set; }
    [Required] public string RowVersion { get; set; } = string.Empty;
}

public sealed class TaskCompletionRequest
{
    [Required] public string RowVersion { get; set; } = string.Empty;
}

public sealed class UncompleteTaskRequest
{
    [Required, MinLength(1), MaxLength(1000)] public string Reason { get; set; } = string.Empty;
    [Required] public string RowVersion { get; set; } = string.Empty;
}

public sealed class UnblockTaskRequest
{
    [Required] public string RowVersion { get; set; } = string.Empty;
}

public sealed class ReassignTaskRequest
{
    [Required] public Guid StudentId { get; set; }
    [Required] public string RowVersion { get; set; } = string.Empty;
}

public sealed class CreateFeedbackRequest
{
    [Required, MinLength(1), MaxLength(2000)] public string Content { get; set; } = string.Empty;
}
