using StudentProjectManagement.Domain.Common;
using StudentProjectManagement.Domain.Enums;

namespace StudentProjectManagement.Domain.Entities;

public sealed class Milestone : BaseEntity
{
    public Guid TopicId { get; set; }

    public MilestoneType Type { get; set; }

    public string Title { get; set; } = string.Empty;

    public string? Description { get; set; }

    /// <summary>Hạn nộp (UTC). Sau thời điểm này sinh viên không thể nộp hoặc nộp lại.</summary>
    public DateTimeOffset Deadline { get; set; }

    public Topic? Topic { get; set; }

    public ICollection<Submission> Submissions { get; set; } = new List<Submission>();
}
