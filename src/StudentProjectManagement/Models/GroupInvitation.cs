namespace StudentProjectManagement.Models;

public sealed class GroupInvitation : BaseEntity
{
    public Guid GroupId { get; set; }
    public StudentGroup? Group { get; set; }

    public Guid InvitedStudentId { get; set; }
    public User? InvitedStudent { get; set; }

    public Guid InvitedByStudentId { get; set; }
    public User? InvitedByStudent { get; set; }

    public GroupInvitationStatus Status { get; set; } = GroupInvitationStatus.Pending;
    public DateTimeOffset ExpiresAt { get; set; }
    public DateTimeOffset? RespondedAt { get; set; }
}

public enum GroupInvitationStatus
{
    Pending = 0,
    Accepted = 1,
    Declined = 2,
    Cancelled = 3,
    Expired = 4
}
