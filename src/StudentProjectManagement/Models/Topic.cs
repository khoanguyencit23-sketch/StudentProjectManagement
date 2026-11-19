using StudentProjectManagement.Models;

namespace StudentProjectManagement.Models;

public sealed class Topic : BaseEntity
{
    public string Title { get; set; } = string.Empty;

    public string Description { get; set; } = string.Empty;

    public string Major { get; set; } = string.Empty;

    public string Domain { get; set; } = string.Empty;

    public int MaxSlots { get; set; }

    public int CurrentSlots { get; set; } = 0;

    public TopicStatus Status { get; set; } = TopicStatus.OpenForRegistration;

    public Guid SupervisorId { get; set; }

    public User? Supervisor { get; set; }

    public bool IsStudentProposal { get; set; } = false;

    public Guid? ProposedByStudentId { get; set; }

    public User? ProposedByStudent { get; set; }

    public ICollection<TopicRegistration> Registrations { get; set; } = new List<TopicRegistration>();

    public ICollection<TopicCategory> TopicCategories { get; set; } = new List<TopicCategory>();
}
