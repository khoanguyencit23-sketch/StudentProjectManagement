using StudentProjectManagement.Domain.Enums;

namespace StudentProjectManagement.Application.Milestones.DTOs;

public sealed class MilestoneDto
{
    public Guid Id { get; init; }

    public Guid TopicId { get; init; }

    public string TopicTitle { get; init; } = string.Empty;

    public MilestoneType Type { get; init; }

    public string Title { get; init; } = string.Empty;

    public string? Description { get; init; }

    public DateTimeOffset Deadline { get; init; }

    /// <summary>true nếu đã quá hạn nộp tại thời điểm truy vấn.</summary>
    public bool IsOverdue { get; init; }

    public DateTimeOffset CreatedAt { get; init; }

    public DateTimeOffset? UpdatedAt { get; init; }
}
