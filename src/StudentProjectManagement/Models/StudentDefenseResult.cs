namespace StudentProjectManagement.Models;

/// <summary>
/// Per-student defense attendance and final-result lock for a group defense slot.
/// </summary>
public sealed class StudentDefenseResult : BaseEntity
{
    public Guid DefenseSlotId { get; set; }
    public DefenseSlot? DefenseSlot { get; set; }

    public Guid TopicRegistrationId { get; set; }
    public TopicRegistration? TopicRegistration { get; set; }

    public Guid StudentId { get; set; }
    public User? Student { get; set; }

    /// <summary>Pending, Present or Absent.</summary>
    public string AttendanceStatus { get; set; } = "Pending";

    /// <summary>Pending, Pass, Fail or Absent. Published only after Admin locks the result.</summary>
    public string ResultStatus { get; set; } = "Pending";

    public double? FinalScore { get; set; }

    public bool IsFinalLocked { get; set; }
    public Guid? FinalLockedBy { get; set; }
    public User? FinalLocker { get; set; }
    public DateTimeOffset? FinalLockedAt { get; set; }
}
