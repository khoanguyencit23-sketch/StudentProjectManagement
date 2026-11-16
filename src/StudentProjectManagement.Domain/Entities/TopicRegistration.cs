using StudentProjectManagement.Domain.Common;
using StudentProjectManagement.Domain.Enums;

namespace StudentProjectManagement.Domain.Entities;

public sealed class TopicRegistration : BaseEntity
{
    public Guid TopicId { get; set; }

    public Guid StudentId { get; set; }

    public string ProposalUrl { get; set; } = string.Empty;

    public RegistrationStatus Status { get; set; } = RegistrationStatus.Pending;

    public string? ReviewNotes { get; set; }

    public Topic? Topic { get; set; }

    public User? Student { get; set; }
}
