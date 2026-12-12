using System.ComponentModel.DataAnnotations;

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
    public Guid TopicId { get; set; }
    public string StudentName { get; set; } = string.Empty;
    public string TopicTitle { get; set; } = string.Empty;
    public DateTimeOffset ScheduledTime { get; set; }
    public string? Room { get; set; }
    public string Status { get; set; } = string.Empty;
    public DateTimeOffset EndTime { get; set; }
    public int DurationMinutes { get; set; } = 20;
    public string? GroupName { get; set; }
    public IReadOnlyCollection<string> StudentNames { get; set; } = Array.Empty<string>();
    public IReadOnlyCollection<StudentDefenseResultDto> StudentResults { get; set; } = Array.Empty<StudentDefenseResultDto>();
}

public sealed class DefenseCommitteeDto
{
    public Guid Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public DateTimeOffset DefenseDate { get; set; }
    public string? Location { get; set; }
    public string? Note { get; set; }
    public IReadOnlyCollection<CommitteeMemberDto> Members { get; set; } = Array.Empty<CommitteeMemberDto>();
    public IReadOnlyCollection<DefenseSlotDto> Slots { get; set; } = Array.Empty<DefenseSlotDto>();
    public DateTimeOffset CreatedAt { get; set; }
}


public sealed class EligibleLecturerDto
{
    public Guid Id { get; set; }
    public string FullName { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
}

public sealed class StudentDefenseResultDto
{
    public Guid Id { get; set; }
    public Guid DefenseSlotId { get; set; }
    public Guid TopicRegistrationId { get; set; }
    public Guid StudentId { get; set; }
    public string StudentName { get; set; } = string.Empty;
    public string AttendanceStatus { get; set; } = "Pending";
    public string ResultStatus { get; set; } = "Pending";
    public double? FinalScore { get; set; }
    public bool IsFinalLocked { get; set; }
    public DateTimeOffset? FinalLockedAt { get; set; }
}

public sealed class UpdateDefenseAttendanceRequest
{
    [Required, MaxLength(20)]
    public string AttendanceStatus { get; set; } = "Present";
}
