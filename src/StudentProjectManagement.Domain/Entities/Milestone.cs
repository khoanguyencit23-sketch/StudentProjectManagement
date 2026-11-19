using StudentProjectManagement.Domain.Common;
using StudentProjectManagement.Domain.Enums;

namespace StudentProjectManagement.Domain.Entities;

/// <summary>Mốc tiến độ của một đề tài/dự án (Topic đóng vai trò Project).</summary>
public sealed class Milestone : BaseEntity
{
    public Guid TopicId { get; set; }

    public string Title { get; set; } = string.Empty;

    public string Description { get; set; } = string.Empty;

    public DateTimeOffset Deadline { get; set; }

    public MilestoneStatus Status { get; set; } = MilestoneStatus.Planned;

    public DateTimeOffset? CompletedAt { get; set; }

    public Guid? CompletedBy { get; set; }

    /// <summary>Optimistic concurrency token (EX-PRO-10).</summary>
    public byte[] RowVersion { get; set; } = Array.Empty<byte>();

    public Topic? Topic { get; set; }

    public ICollection<ProjectTask> Tasks { get; set; } = new List<ProjectTask>();
}
