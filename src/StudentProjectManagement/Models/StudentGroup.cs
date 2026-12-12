namespace StudentProjectManagement.Models;

/// <summary>A student team that owns one group-based topic registration.</summary>
public sealed class StudentGroup : BaseEntity
{
    public string Name { get; set; } = string.Empty;

    public Guid LeaderId { get; set; }

    /// <summary>Membership is frozen after the group's topic registration is approved.</summary>
    public bool IsLocked { get; set; }
    public User? Leader { get; set; }

    public ICollection<GroupMember> Members { get; set; } = new List<GroupMember>();
    public ICollection<GroupInvitation> Invitations { get; set; } = new List<GroupInvitation>();
    public ICollection<TopicRegistration> TopicRegistrations { get; set; } = new List<TopicRegistration>();
}
