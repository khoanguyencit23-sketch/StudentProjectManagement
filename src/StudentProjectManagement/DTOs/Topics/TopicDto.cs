using StudentProjectManagement.Models;

namespace StudentProjectManagement.DTOs.Topics;

public sealed class TopicDto
{
    public Guid Id { get; init; }

    public string Title { get; init; } = string.Empty;

    public string Description { get; init; } = string.Empty;

    public string Major { get; init; } = string.Empty;

    public string Domain { get; init; } = string.Empty;

    public int MaxSlots { get; init; }

    public int CurrentSlots { get; init; }

    public int RemainingSlots => Math.Max(0, MaxSlots - CurrentSlots);

    public TopicStatus Status { get; init; }

    public Guid? SupervisorId { get; init; }

    public string SupervisorName { get; init; } = string.Empty;

    public bool IsStudentProposal { get; init; }

    public bool IsLecturerProposal { get; init; }

    public Guid? ProposedByLecturerId { get; init; }

    public string? ProposedByLecturerName { get; init; }

    public Guid? ProposedByGroupId { get; init; }

    public string? ProposalUrl { get; init; }

    public string? ProposalReviewNotes { get; init; }

    public Guid? ProposedByStudentId { get; init; }

    public string? ProposedByStudentName { get; init; }

    public List<CategoryDto> Categories { get; init; } = new();

    public DateTimeOffset CreatedAt { get; init; }

    public DateTimeOffset? UpdatedAt { get; init; }
}
