namespace StudentProjectManagement.DTOs.Defense;

public sealed class CommitteeMemberDto
{
    public Guid Id { get; set; }
    public Guid LecturerId { get; set; }
    public string LecturerName { get; set; } = string.Empty;
    public string LecturerEmail { get; set; } = string.Empty;
    public string MemberRole { get; set; } = string.Empty;
}

public sealed class DefenseSlotDto
{
    public Guid Id { get; set; }
    public Guid CommitteeId { get; set; }
    public Guid TopicRegistrationId { get; set; }
    public string StudentName { get; set; } = string.Empty;
    public string TopicTitle { get; set; } = string.Empty;
    public DateTimeOffset ScheduledTime { get; set; }
    public DateTimeOffset EndTime { get; set; }
    public string? Room { get; set; }
    public string Status { get; set; } = string.Empty;
}

public sealed class DefenseCommitteeDto
{
    public Guid Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public DateTimeOffset DefenseDate { get; set; }
    public string? AcademicYear { get; set; }
    public string? Semester { get; set; }
    public string? Location { get; set; }
    public string? Note { get; set; }
    public IReadOnlyCollection<CommitteeMemberDto> Members { get; set; } = Array.Empty<CommitteeMemberDto>();
    public IReadOnlyCollection<DefenseSlotDto> Slots { get; set; } = Array.Empty<DefenseSlotDto>();
    public DateTimeOffset CreatedAt { get; set; }
}
