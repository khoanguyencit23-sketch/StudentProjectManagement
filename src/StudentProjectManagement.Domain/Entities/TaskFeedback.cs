using StudentProjectManagement.Domain.Common;
using StudentProjectManagement.Domain.Enums;

namespace StudentProjectManagement.Domain.Entities;

public sealed class TaskFeedback : BaseEntity
{
    public Guid TaskId { get; set; }

    public Guid AuthorId { get; set; }

    public FeedbackKind Kind { get; set; } = FeedbackKind.Comment;

    public string Content { get; set; } = string.Empty;

    public ProjectTask? Task { get; set; }

    public User? Author { get; set; }
}
