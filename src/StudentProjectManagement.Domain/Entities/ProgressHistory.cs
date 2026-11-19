using StudentProjectManagement.Domain.Common;
using StudentProjectManagement.Domain.Enums;

namespace StudentProjectManagement.Domain.Entities;

/// <summary>Nhật ký chỉ ghi thêm (append-only): không có API sửa hoặc xóa (BR-PRO-11).</summary>
public sealed class ProgressHistory : BaseEntity
{
    public Guid TopicId { get; set; }

    public Guid? MilestoneId { get; set; }

    public Guid? TaskId { get; set; }

    public ProgressAction Action { get; set; }

    public Guid ActorId { get; set; }

    public string? PreviousStatus { get; set; }

    public string? NewStatus { get; set; }

    public int? PreviousProgress { get; set; }

    public int? NewProgress { get; set; }

    public DateTimeOffset? PreviousDeadline { get; set; }

    public DateTimeOffset? NewDeadline { get; set; }

    public string? Content { get; set; }

    public User? Actor { get; set; }
}
