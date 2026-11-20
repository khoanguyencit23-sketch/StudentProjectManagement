<<<<<<< HEAD
=======
<<<<<<< HEAD:src/StudentProjectManagement/Models/ProjectTask.cs
>>>>>>> 96777202c7845813f6ba2e8e69f998c1d2a13306
namespace StudentProjectManagement.Models;

/// <summary>A supervisor-owned work item inside a project milestone.</summary>
public sealed class ProjectTask : BaseEntity
{
    public Guid MilestoneId { get; set; }
    public string Title { get; set; } = string.Empty;
    public string? Description { get; set; }
    public DateTimeOffset Deadline { get; set; }
    public TaskStatus Status { get; set; } = TaskStatus.ToDo;
    public decimal CompletionPercent { get; set; }
    public string? Result { get; set; }
    public string? EvidenceUrl { get; set; }
    public string? BlockedReason { get; set; }
    public byte[] RowVersion { get; set; } = Array.Empty<byte>();
    public Milestone? Milestone { get; set; }
    public ICollection<TaskAssignee> Assignees { get; set; } = new List<TaskAssignee>();
<<<<<<< HEAD
=======
=======
using StudentProjectManagement.Domain.Common;
using StudentProjectManagement.Domain.Enums;

namespace StudentProjectManagement.Domain.Entities;

public sealed class ProjectTask : BaseEntity
{
    public Guid MilestoneId { get; set; }

    public string Title { get; set; } = string.Empty;

    public string Description { get; set; } = string.Empty;

    public DateTimeOffset Deadline { get; set; }

    /// <summary>Trọng số dùng để tính tiến độ Milestone/Group. Mặc định 1 (các Task đồng đều).</summary>
    public int Weight { get; set; } = 1;

    public ProjectTaskStatus Status { get; set; } = ProjectTaskStatus.ToDo;

    /// <summary>0-100, do thành viên được giao cập nhật.</summary>
    public int ProgressPercent { get; set; }

    public string? ResultNote { get; set; }

    /// <summary>Minh chứng: chỉ lưu đường dẫn URL (Google Drive, GitHub, ...).</summary>
    public string? EvidenceUrl { get; set; }

    public string? BlockedReason { get; set; }

    public DateTimeOffset? SubmittedForReviewAt { get; set; }

    public Guid? SubmittedForReviewBy { get; set; }

    public DateTimeOffset? CompletedAt { get; set; }

    public Guid? CompletedBy { get; set; }

    public byte[] RowVersion { get; set; } = Array.Empty<byte>();

    public Milestone? Milestone { get; set; }

    public ICollection<ProjectTaskAssignee> Assignees { get; set; } = new List<ProjectTaskAssignee>();

    public ICollection<TaskFeedback> Feedbacks { get; set; } = new List<TaskFeedback>();
>>>>>>> afe8e1ea225358afa79b48ab017aa68fe5c97ce9:src/StudentProjectManagement.Domain/Entities/ProjectTask.cs
>>>>>>> 96777202c7845813f6ba2e8e69f998c1d2a13306
}
