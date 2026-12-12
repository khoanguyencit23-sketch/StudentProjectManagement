namespace StudentProjectManagement.Models;

public sealed class GroupMember : BaseEntity
{
    public Guid GroupId { get; set; }
    public StudentGroup? Group { get; set; }

    public Guid StudentId { get; set; }
    public User? Student { get; set; }

    public GroupMemberRole Role { get; set; } = GroupMemberRole.Member;
    public DateTimeOffset JoinedAt { get; set; } = DateTimeOffset.UtcNow;
}

public enum GroupMemberRole
{
    Member = 0,
    Leader = 1
}
