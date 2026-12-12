using StudentProjectManagement.Models;

namespace StudentProjectManagement.DTOs.Topics;

public sealed class SupervisorAssignmentDto
{
    public Guid Id { get; init; }
    public Guid RegistrationId { get; init; }
    public Guid TopicId { get; init; }
    public string TopicTitle { get; init; } = string.Empty;
    public string ProposalUrl { get; init; } = string.Empty;
    public Guid LecturerId { get; init; }
    public string LecturerName { get; init; } = string.Empty;
    public Guid? AssignedByUserId { get; init; }
    public string? AssignedByName { get; init; }
    public string StudentName { get; init; } = string.Empty;
    public string StudentEmail { get; init; } = string.Empty;
    public Guid? GroupId { get; init; }
    public string? GroupName { get; init; }
    public IReadOnlyCollection<TopicRegistrationMemberDto> StudentMembers { get; init; } = Array.Empty<TopicRegistrationMemberDto>();
    public SupervisorAssignmentStatus Status { get; init; }
    public DateTimeOffset AssignedAt { get; init; }
    public DateTimeOffset? AcceptedAt { get; init; }
}
