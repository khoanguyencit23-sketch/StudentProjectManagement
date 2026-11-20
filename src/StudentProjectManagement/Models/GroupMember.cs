namespace StudentProjectManagement.Models;

public sealed class GroupMember : BaseEntity
{
    public Guid GroupId { get; set; }
    public Guid StudentId { get; set; }
    public Guid InvitedByStudentId { get; set; }
    public GroupMemberRole MemberRole { get; set; } = GroupMemberRole.Member;
    public GroupInvitationStatus InvitationStatus { get; set; } = GroupInvitationStatus.Invited;
    public DateTimeOffset InvitedAt { get; set; } = DateTimeOffset.UtcNow;
    public DateTimeOffset? RespondedAt { get; set; }
    public StudentGroup? Group { get; set; }
    public User? Student { get; set; }
    public User? InvitedByStudent { get; set; }
}
