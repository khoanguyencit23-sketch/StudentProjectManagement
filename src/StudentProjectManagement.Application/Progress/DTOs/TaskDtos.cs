using System.ComponentModel.DataAnnotations;
using StudentProjectManagement.Application.Common.Validation;
using StudentProjectManagement.Domain.Enums;

namespace StudentProjectManagement.Application.Progress.DTOs;

public sealed class TaskAssigneeRequest
{
    [Required(ErrorMessage = "StudentId is required.")]
    public Guid StudentId { get; set; }

    /// <summary>Người chịu trách nhiệm chính. Mỗi Task cần ít nhất một người.</summary>
    public bool IsPrimary { get; set; }
}

public sealed class CreateTaskRequest
{
    [Required(ErrorMessage = "Title is required.")]
    [MaxLength(250, ErrorMessage = "Title must not exceed 250 characters.")]
    public string Title { get; set; } = string.Empty;

    [Required(ErrorMessage = "Description is required.")]
    [MaxLength(1000, ErrorMessage = "Description must not exceed 1000 characters.")]
    public string Description { get; set; } = string.Empty;

    [Required(ErrorMessage = "Deadline is required.")]
    public DateTimeOffset Deadline { get; set; }

    /// <summary>Trọng số 1-100 (mặc định 1 = các Task đồng đều).</summary>
    [Range(1, 100, ErrorMessage = "Weight must be between 1 and 100.")]
    public int Weight { get; set; } = 1;

    [Required(ErrorMessage = "At least one assignee is required.")]
    [MinLength(1, ErrorMessage = "At least one assignee is required.")]
    public List<TaskAssigneeRequest> Assignees { get; set; } = new();
}

public sealed class UpdateTaskRequest
{
    [Required(ErrorMessage = "Title is required.")]
    [MaxLength(250, ErrorMessage = "Title must not exceed 250 characters.")]
    public string Title { get; set; } = string.Empty;

    [Required(ErrorMessage = "Description is required.")]
    [MaxLength(1000, ErrorMessage = "Description must not exceed 1000 characters.")]
    public string Description { get; set; } = string.Empty;

    [Required(ErrorMessage = "Deadline is required.")]
    public DateTimeOffset Deadline { get; set; }

    [Range(1, 100, ErrorMessage = "Weight must be between 1 and 100.")]
    public int Weight { get; set; } = 1;

    [Required(ErrorMessage = "At least one assignee is required.")]
    [MinLength(1, ErrorMessage = "At least one assignee is required.")]
    public List<TaskAssigneeRequest> Assignees { get; set; } = new();

    [Required(ErrorMessage = "RowVersion is required.")]
    public byte[]? RowVersion { get; set; }
}

public sealed class UpdateTaskProgressRequest
{
    /// <summary>Thành viên chỉ được đặt InProgress (1) hoặc Blocked (5).</summary>
    [EnumDataType(typeof(ProjectTaskStatus), ErrorMessage = "Status is invalid.")]
    public ProjectTaskStatus Status { get; set; }

    [Range(0, 100, ErrorMessage = "ProgressPercent must be between 0 and 100.")]
    public int ProgressPercent { get; set; }

    [MaxLength(2000, ErrorMessage = "ResultNote must not exceed 2000 characters.")]
    public string? ResultNote { get; set; }

    [MaxLength(1000, ErrorMessage = "EvidenceUrl must not exceed 1000 characters.")]
    [HttpUrl(ErrorMessage = "EvidenceUrl must be a valid http or https URL.")]
    public string? EvidenceUrl { get; set; }

    /// <summary>Bắt buộc khi Status = Blocked.</summary>
    [MaxLength(1000, ErrorMessage = "BlockedReason must not exceed 1000 characters.")]
    public string? BlockedReason { get; set; }

    [Required(ErrorMessage = "RowVersion is required.")]
    public byte[]? RowVersion { get; set; }
}

public sealed class SubmitTaskReviewRequest
{
    [MaxLength(1000, ErrorMessage = "Note must not exceed 1000 characters.")]
    public string? Note { get; set; }

    [Required(ErrorMessage = "RowVersion is required.")]
    public byte[]? RowVersion { get; set; }
}

public sealed class ReviewTaskRequest
{
    /// <summary>Completed (4) hoặc RevisionRequired (3).</summary>
    [EnumDataType(typeof(ProjectTaskStatus), ErrorMessage = "Decision is invalid.")]
    public ProjectTaskStatus Decision { get; set; }

    /// <summary>Bắt buộc khi Decision = RevisionRequired.</summary>
    [MaxLength(2000, ErrorMessage = "Comment must not exceed 2000 characters.")]
    public string? Comment { get; set; }

    [Required(ErrorMessage = "RowVersion is required.")]
    public byte[]? RowVersion { get; set; }
}

public sealed class CreateTaskFeedbackRequest
{
    [Required(ErrorMessage = "Content is required.")]
    [MaxLength(2000, ErrorMessage = "Content must not exceed 2000 characters.")]
    public string Content { get; set; } = string.Empty;
}

public sealed class TaskAssigneeDto
{
    public Guid StudentId { get; init; }

    public string StudentName { get; init; } = string.Empty;

    public bool IsPrimary { get; init; }
}

public sealed class TaskFeedbackDto
{
    public Guid Id { get; init; }

    public Guid TaskId { get; init; }

    public Guid AuthorId { get; init; }

    public string AuthorName { get; init; } = string.Empty;

    public FeedbackKind Kind { get; init; }

    public string Content { get; init; } = string.Empty;

    public DateTimeOffset CreatedAt { get; init; }
}

public sealed class ProjectTaskDto
{
    public Guid Id { get; init; }

    public Guid MilestoneId { get; init; }

    public string Title { get; init; } = string.Empty;

    public string Description { get; init; } = string.Empty;

    public DateTimeOffset Deadline { get; init; }

    public int Weight { get; init; }

    public ProjectTaskStatus Status { get; init; }

    public int ProgressPercent { get; init; }

    /// <summary>Quá Deadline và chưa Completed (trạng thái cảnh báo, không lưu).</summary>
    public bool IsOverdue { get; init; }

    public string? ResultNote { get; init; }

    public string? EvidenceUrl { get; init; }

    public string? BlockedReason { get; init; }

    public DateTimeOffset? SubmittedForReviewAt { get; init; }

    public DateTimeOffset? CompletedAt { get; init; }

    public byte[] RowVersion { get; init; } = Array.Empty<byte>();

    public IReadOnlyCollection<TaskAssigneeDto> Assignees { get; init; } = Array.Empty<TaskAssigneeDto>();

    public IReadOnlyCollection<TaskFeedbackDto> Feedbacks { get; init; } = Array.Empty<TaskFeedbackDto>();
}
