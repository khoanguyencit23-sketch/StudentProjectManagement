using StudentProjectManagement.Domain.Enums;

namespace StudentProjectManagement.Application.Milestones.DTOs;

public sealed class TopicProgressDto
{
    public Guid TopicId { get; init; }

    public string TopicTitle { get; init; } = string.Empty;

    public int TotalMilestones { get; init; }

    public IReadOnlyCollection<StudentProgressDto> Students { get; init; } = Array.Empty<StudentProgressDto>();
}

public sealed class StudentProgressDto
{
    public Guid StudentId { get; init; }

    public string StudentName { get; init; } = string.Empty;

    /// <summary>Số milestone đã được giảng viên xác nhận (Approved).</summary>
    public int ApprovedCount { get; init; }

    public double CompletionPercent { get; init; }

    public IReadOnlyCollection<MilestoneProgressItemDto> Milestones { get; init; } = Array.Empty<MilestoneProgressItemDto>();
}

public sealed class MilestoneProgressItemDto
{
    public Guid MilestoneId { get; init; }

    public MilestoneType Type { get; init; }

    public string Title { get; init; } = string.Empty;

    public DateTimeOffset Deadline { get; init; }

    public bool IsOverdue { get; init; }

    /// <summary>NotSubmitted, Pending, Approved hoặc Rejected.</summary>
    public string Status { get; init; } = "NotSubmitted";

    public Guid? SubmissionId { get; init; }
}
