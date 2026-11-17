using StudentProjectManagement.Domain.Enums;

namespace StudentProjectManagement.Application.Milestones.DTOs;

public sealed class SubmissionDto
{
    public Guid Id { get; init; }

    public Guid MilestoneId { get; init; }

    public string MilestoneTitle { get; init; } = string.Empty;

    public MilestoneType MilestoneType { get; init; }

    public Guid StudentId { get; init; }

    public string StudentName { get; init; } = string.Empty;

    public string SubmissionUrl { get; init; } = string.Empty;

    public string? Note { get; init; }

    public DateTimeOffset SubmittedAt { get; init; }

    public SubmissionStatus Status { get; init; }

    public string? ReviewNotes { get; init; }

    public Guid? ReviewedBy { get; init; }

    public DateTimeOffset? ReviewedAt { get; init; }
}
