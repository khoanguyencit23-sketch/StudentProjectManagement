using StudentProjectManagement.Domain.Common;

namespace StudentProjectManagement.Domain.Entities;

public sealed class ProjectTaskAssignee : BaseEntity
{
    public Guid TaskId { get; set; }

    public Guid StudentId { get; set; }

    /// <summary>Người chịu trách nhiệm chính. Mỗi Task phải có ít nhất một người.</summary>
    public bool IsPrimary { get; set; }

    public ProjectTask? Task { get; set; }

    public User? Student { get; set; }
}
