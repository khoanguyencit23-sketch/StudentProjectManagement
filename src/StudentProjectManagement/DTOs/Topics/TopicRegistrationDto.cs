using StudentProjectManagement.Models;

namespace StudentProjectManagement.DTOs.Topics;

public sealed class TopicRegistrationDto
{
    public Guid Id { get; init; }

    public Guid TopicId { get; init; }

    public string TopicTitle { get; init; } = string.Empty;

    public Guid StudentId { get; init; }

    public Guid? GroupId { get; init; }

    public string? GroupName { get; init; }

    public Guid? GroupLeaderId { get; init; }

    public IReadOnlyCollection<TopicRegistrationMemberDto> StudentMembers { get; init; } = Array.Empty<TopicRegistrationMemberDto>();

    public string StudentName { get; init; } = string.Empty;

    public string StudentEmail { get; init; } = string.Empty;

    public string ProposalUrl { get; init; } = string.Empty;

    public bool IsStudentProposal { get; init; }

    public RegistrationStatus Status { get; init; }

    public string? ReviewNotes { get; init; }

    public DateTimeOffset CreatedAt { get; init; }

    public DateTimeOffset? UpdatedAt { get; init; }

    public Guid? AssignedSupervisorId { get; init; }
    public string? AssignedSupervisorName { get; init; }
    public SupervisorAssignmentStatus? SupervisorAssignmentStatus { get; init; }
    public DateTimeOffset? SupervisorAssignedAt { get; init; }
    public DateTimeOffset? SupervisorAcceptedAt { get; init; }

}

public sealed class TopicRegistrationMemberDto
{
    public Guid StudentId { get; init; }
    public string FullName { get; init; } = string.Empty;
    public string Email { get; init; } = string.Empty;
}
