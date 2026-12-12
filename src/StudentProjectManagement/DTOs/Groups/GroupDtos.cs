using StudentProjectManagement.Models;

namespace StudentProjectManagement.DTOs.Groups;

public sealed class GroupMemberDto
{
    public Guid StudentId { get; init; }
    public string FullName { get; init; } = string.Empty;
    public string Email { get; init; } = string.Empty;
    public GroupMemberRole Role { get; init; }
    public bool IsCurrentUser { get; init; }
    public DateTimeOffset JoinedAt { get; init; }
}

public sealed class GroupInvitationDto
{
    public Guid Id { get; init; }
    public Guid GroupId { get; init; }
    public string GroupName { get; init; } = string.Empty;
    public Guid InvitedStudentId { get; init; }
    public Guid InvitedByStudentId { get; init; }
    public string InvitedByName { get; init; } = string.Empty;
    public string InvitedStudentName { get; init; } = string.Empty;
    public string InvitedStudentEmail { get; init; } = string.Empty;
    public GroupInvitationStatus Status { get; init; }
    public DateTimeOffset ExpiresAt { get; init; }
    public DateTimeOffset CreatedAt { get; init; }
}

public sealed class StudentGroupDto
{
    public Guid Id { get; init; }
    public string Name { get; init; } = string.Empty;
    public Guid LeaderId { get; init; }
    public string LeaderName { get; init; } = string.Empty;
    public bool IsCurrentUserLeader { get; init; }
    public IReadOnlyCollection<GroupMemberDto> Members { get; init; } = Array.Empty<GroupMemberDto>();
    public IReadOnlyCollection<GroupInvitationDto> PendingInvitations { get; init; } = Array.Empty<GroupInvitationDto>();
    public Guid? RegisteredTopicId { get; init; }
    public string? RegisteredTopicTitle { get; init; }
    public DateTimeOffset CreatedAt { get; init; }
}
