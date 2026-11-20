<<<<<<< HEAD
=======
<<<<<<< HEAD:src/StudentProjectManagement/Models/ProgressHistory.cs
>>>>>>> 96777202c7845813f6ba2e8e69f998c1d2a13306
namespace StudentProjectManagement.Models;

public sealed class ProgressHistory : BaseEntity
{
    public Guid TaskId { get; set; }
    public Guid ActorId { get; set; }
    public string Action { get; set; } = string.Empty;
    public string? PreviousValue { get; set; }
    public string? NewValue { get; set; }
    public ProjectTask? Task { get; set; }
<<<<<<< HEAD
=======
=======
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
>>>>>>> afe8e1ea225358afa79b48ab017aa68fe5c97ce9:src/StudentProjectManagement.Domain/Entities/ProgressHistory.cs
>>>>>>> 96777202c7845813f6ba2e8e69f998c1d2a13306
}
