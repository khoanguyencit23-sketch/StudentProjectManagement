namespace StudentProjectManagement.Models;

/// <summary>
/// Lịch bảo vệ cụ thể: phân công một đề tài vào hội đồng và thời gian bảo vệ.
/// </summary>
public sealed class DefenseSlot : BaseEntity
{
    public Guid CommitteeId { get; set; }

    /// <summary>FK → TopicRegistration.Id (đăng ký đã được Approved).</summary>
    public Guid TopicRegistrationId { get; set; }

    public DateTimeOffset ScheduledTime { get; set; }

    /// <summary>Every defense presentation is exactly 20 minutes.</summary>
    public DateTimeOffset EndTime { get; set; }

    public string? Room { get; set; }

    /// <summary>Trạng thái: Scheduled | Completed | Cancelled.</summary>
    public string Status { get; set; } = "Scheduled";

    public DefenseCommittee? Committee { get; set; }

    public TopicRegistration? TopicRegistration { get; set; }

    public ICollection<StudentDefenseResult> StudentResults { get; set; } = new List<StudentDefenseResult>();
}
