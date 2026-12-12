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

    public Guid? SupervisorId { get; set; }

    public User? Supervisor { get; set; }

    public bool IsStudentProposal { get; set; } = false;

    public bool IsLecturerProposal { get; set; } = false;

    public Guid? ProposedByLecturerId { get; set; }

    public User? ProposedByLecturer { get; set; }

    public Guid? ProposedByGroupId { get; set; }

    public StudentGroup? ProposedByGroup { get; set; }

    public string? ProposalUrl { get; set; }

    public string? ProposalReviewNotes { get; set; }

    /// <summary>
    /// Student proposals always use the dedicated proposal-review workflow.
    /// Lecturer proposals use that workflow only until Admin publishes them;
    /// once published, students may register and the registration follows the
    /// normal Admin approval and Supervisor-assignment workflow.
    /// </summary>
    public bool RequiresProposalReviewWorkflowForRegistration()
    {
        if (IsStudentProposal)
            return true;

        return IsLecturerProposal &&
            Status is not (TopicStatus.Published or TopicStatus.OpenForRegistration or
                TopicStatus.Assigned or TopicStatus.Closed);
    }

    public Guid? ProposedByStudentId { get; set; }

    public User? ProposedByStudent { get; set; }

    public ICollection<TopicRegistration> Registrations { get; set; } = new List<TopicRegistration>();

    public ICollection<TopicCategory> TopicCategories { get; set; } = new List<TopicCategory>();
}
