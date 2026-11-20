using StudentProjectManagement.Models;

namespace StudentProjectManagement.DTOs.Groups;

public sealed class GroupMemberDto
{
    public Guid Id { get; init; }
    public Guid GroupId { get; init; }
    public Guid StudentId { get; init; }
    public string StudentName { get; init; } = string.Empty;
    public string StudentEmail { get; init; } = string.Empty;
    public GroupMemberRole MemberRole { get; init; }
    public GroupInvitationStatus InvitationStatus { get; init; }
    public DateTimeOffset InvitedAt { get; init; }
    public DateTimeOffset? RespondedAt { get; init; }
}

public sealed class StudentGroupDto
{
    public Guid Id { get; init; }
    public string Name { get; init; } = string.Empty;
    public GroupStatus Status { get; init; }
    public Guid LeaderId { get; init; }
    public string LeaderName { get; init; } = string.Empty;
    public DateTimeOffset CreatedAt { get; init; }
    public IReadOnlyCollection<GroupMemberDto> Members { get; init; } = Array.Empty<GroupMemberDto>();
}

public sealed class GroupInvitationDto
{
    public Guid GroupMemberId { get; init; }
    public Guid GroupId { get; init; }
    public string GroupName { get; init; } = string.Empty;
    public Guid LeaderId { get; init; }
    public string LeaderName { get; init; } = string.Empty;
    public DateTimeOffset InvitedAt { get; init; }
}
