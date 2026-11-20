using StudentProjectManagement.Models;

namespace StudentProjectManagement.Models;

/// <summary>Mốc tiến độ của một đề tài/dự án (Topic đóng vai trò Project).</summary>
public sealed class Milestone : BaseEntity
{
    public Guid TopicId { get; set; }

    public string Title { get; set; } = string.Empty;

    public string Description { get; set; } = string.Empty;

<<<<<<< HEAD:src/StudentProjectManagement/Models/Milestone.cs
    public MilestoneProgressStatus Status { get; set; } = MilestoneProgressStatus.Planned;

    public ICollection<ProjectTask> Tasks { get; set; } = new List<ProjectTask>();

    public MilestoneProgressStatus Status { get; set; } = MilestoneProgressStatus.Planned;

    public ICollection<ProjectTask> Tasks { get; set; } = new List<ProjectTask>();

    /// <summary>Hạn nộp (UTC). Sau thời điểm này sinh viên không thể nộp hoặc nộp lại.</summary>
=======
>>>>>>> afe8e1ea225358afa79b48ab017aa68fe5c97ce9:src/StudentProjectManagement.Domain/Entities/Milestone.cs
    public DateTimeOffset Deadline { get; set; }

    public MilestoneStatus Status { get; set; } = MilestoneStatus.Planned;

    public DateTimeOffset? CompletedAt { get; set; }

    public Guid? CompletedBy { get; set; }

    /// <summary>Optimistic concurrency token (EX-PRO-10).</summary>
    public byte[] RowVersion { get; set; } = Array.Empty<byte>();

    public Topic? Topic { get; set; }

    public ICollection<ProjectTask> Tasks { get; set; } = new List<ProjectTask>();
}
