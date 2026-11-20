namespace StudentProjectManagement.Models;

public sealed class StudentGroup : BaseEntity
{
    public string Name { get; set; } = string.Empty;
    public Guid LeaderId { get; set; }
    public GroupStatus Status { get; set; } = GroupStatus.Active;
    public User? Leader { get; set; }
    public ICollection<GroupMember> Members { get; set; } = new List<GroupMember>();
}
