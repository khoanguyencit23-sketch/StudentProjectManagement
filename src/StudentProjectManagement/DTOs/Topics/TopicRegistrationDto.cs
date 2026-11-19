using StudentProjectManagement.Models;

namespace StudentProjectManagement.DTOs.Topics;

public sealed class TopicRegistrationDto
{
    public Guid Id { get; init; }

    public Guid TopicId { get; init; }

    public string TopicTitle { get; init; } = string.Empty;

    public Guid StudentId { get; init; }

    public string StudentName { get; init; } = string.Empty;

    public string StudentEmail { get; init; } = string.Empty;

    public string ProposalUrl { get; init; } = string.Empty;

    public bool IsStudentProposal { get; init; }

    public RegistrationStatus Status { get; init; }

    public string? ReviewNotes { get; init; }

    public DateTimeOffset CreatedAt { get; init; }

    public DateTimeOffset? UpdatedAt { get; init; }
}
