namespace StudentProjectManagement.Models;

/// <summary>
/// Thành viên của một hội đồng bảo vệ.
/// </summary>
public sealed class CommitteeMember : BaseEntity
{
    public Guid CommitteeId { get; set; }

    /// <summary>FK → User.Id (phải là Lecturer hoặc Admin).</summary>
    public Guid LecturerId { get; set; }

    /// <summary>Vai trò trong hội đồng: Chair | Member | Secretary.</summary>
    public string MemberRole { get; set; } = "Member";

    public DefenseCommittee? Committee { get; set; }

    public User? Lecturer { get; set; }
}
