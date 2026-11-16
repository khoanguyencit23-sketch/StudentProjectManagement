using StudentProjectManagement.Domain.Common;
using StudentProjectManagement.Domain.Enums;

namespace StudentProjectManagement.Domain.Entities;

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

    public ICollection<TopicRegistration> Registrations { get; set; } = new List<TopicRegistration>();
}
