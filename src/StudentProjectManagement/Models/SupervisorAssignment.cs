namespace StudentProjectManagement.Models;

/// <summary>Supervisor assignment created by an administrator for an approved topic registration.</summary>
public sealed class SupervisorAssignment : BaseEntity
{
    public Guid RegistrationId { get; set; }
    public TopicRegistration? Registration { get; set; }

    public Guid LecturerId { get; set; }
    public User? Lecturer { get; set; }

    // Nullable only for legacy rows backfilled from registrations approved before this workflow existed.
    public Guid? AssignedByUserId { get; set; }
    public User? AssignedByUser { get; set; }

    public DateTimeOffset AssignedAt { get; set; } = DateTimeOffset.UtcNow;
    public DateTimeOffset? AcceptedAt { get; set; }
    public SupervisorAssignmentStatus Status { get; set; } = SupervisorAssignmentStatus.PendingAcceptance;
}
