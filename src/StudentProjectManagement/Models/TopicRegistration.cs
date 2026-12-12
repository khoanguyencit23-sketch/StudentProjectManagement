using StudentProjectManagement.Models;

namespace StudentProjectManagement.Models;

public sealed class TopicRegistration : BaseEntity
{
    public Guid TopicId { get; set; }

    public Guid StudentId { get; set; }

    /// <summary>Optional owning team. StudentId remains the submitting member for backward compatibility.</summary>
    public Guid? GroupId { get; set; }

    public StudentGroup? Group { get; set; }

    public string ProposalUrl { get; set; } = string.Empty;

    public RegistrationStatus Status { get; set; } = RegistrationStatus.Pending;

    public string? ReviewNotes { get; set; }

    public Topic? Topic { get; set; }

    public User? Student { get; set; }

    public ICollection<SupervisorAssignment> SupervisorAssignments { get; set; } = new List<SupervisorAssignment>();
}
