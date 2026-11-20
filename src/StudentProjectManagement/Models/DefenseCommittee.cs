namespace StudentProjectManagement.Models;

/// <summary>
/// Hội đồng bảo vệ đồ án. Mỗi hội đồng có nhiều thành viên và nhiều lịch bảo vệ.
/// </summary>
public sealed class DefenseCommittee : BaseEntity
{
    public string Name { get; set; } = string.Empty;

    public DateTimeOffset DefenseDate { get; set; }

    public string? AcademicYear { get; set; }

    public string? Semester { get; set; }

    public string? Location { get; set; }

    public string? Note { get; set; }

    public ICollection<CommitteeMember> Members { get; set; } = new List<CommitteeMember>();

    public ICollection<DefenseSlot> Slots { get; set; } = new List<DefenseSlot>();
}
