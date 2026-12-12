using StudentProjectManagement.Models;

namespace StudentProjectManagement.Models;

public sealed class Milestone : BaseEntity
{
    public Guid TopicId { get; set; }

    public MilestoneType Type { get; set; }

    public string Title { get; set; } = string.Empty;

    public string? Description { get; set; }

    public MilestoneProgressStatus Status { get; set; } = MilestoneProgressStatus.Planned;

    public ICollection<ProjectTask> Tasks { get; set; } = new List<ProjectTask>();

    /// <summary>Hạn nộp (UTC). Sau thời điểm này sinh viên không thể nộp hoặc nộp lại.</summary>
    public DateTimeOffset Deadline { get; set; }

    public Topic? Topic { get; set; }

    public ICollection<Submission> Submissions { get; set; } = new List<Submission>();
}
