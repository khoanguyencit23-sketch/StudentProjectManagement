using System.ComponentModel.DataAnnotations;

namespace StudentProjectManagement.DTOs.Defense;

public sealed class AddCommitteeMemberRequest
{
    [Required]
    public Guid LecturerId { get; set; }

    [Required, MaxLength(50)]
    public string MemberRole { get; set; } = "Chairman"; // Chairman | Reviewer | Supervisor
}

public sealed class CreateDefenseCommitteeRequest
{
    [Required, MaxLength(200)]
    public string Name { get; set; } = string.Empty;

    [Required]
    public DateTimeOffset DefenseDate { get; set; }

    [MaxLength(200)]
    public string? Location { get; set; }

    [MaxLength(500)]
    public string? Note { get; set; }

    public List<AddCommitteeMemberRequest> Members { get; set; } = new();
}

public sealed class AssignDefenseSlotRequest
{
    [Required]
    public Guid TopicRegistrationId { get; set; }

    [Required]
    public DateTimeOffset ScheduledTime { get; set; }

    [MaxLength(100)]
    public string? Room { get; set; }
}

public sealed class UpdateDefenseSlotStatusRequest
{
    [Required, MaxLength(50)]
    public string Status { get; set; } = "Completed"; // Scheduled | Completed | Cancelled
}
