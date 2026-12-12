using System.ComponentModel.DataAnnotations.Schema;

namespace StudentProjectManagement.Models;

/// <summary>
/// Kết quả chấm điểm cho một sinh viên được duyệt vào đề tài.
/// Cho phép cả GVHD (Supervisor) và thành viên Hội đồng (CouncilMember) cùng chấm điểm.
/// </summary>
public sealed class Grade : BaseEntity
{
    /// <summary>Liên kết đến bản đăng ký đã được xét duyệt (Approved).</summary>
    public Guid TopicRegistrationId { get; set; }

    /// <summary>The individual student receiving this evaluation (including group registrations).</summary>
    public Guid StudentId { get; set; }

    public User? StudentUser { get; set; }

    /// <summary>True for system-generated zero grades when the student is marked Absent.</summary>
    public bool IsSystemGenerated { get; set; }

    /// <summary>ID giảng viên thực hiện chấm điểm (supervisor hoặc hội đồng).</summary>
    public Guid GradedBy { get; set; }

    /// <summary>
    /// Loại đánh giá / Vai trò người chấm: Supervisor hoặc CouncilMember.
    /// </summary>
    public string EvaluationType { get; set; } = "Supervisor";

    /// <summary>
    /// Trạng thái khóa điểm. Khi IsLocked == true, chặn sửa và xóa điểm.
    /// </summary>
    public bool IsLocked { get; set; } = false;

    /// <summary>Điểm tổng (tính từ GradeDetail theo trọng số hoặc nhập thủ công).</summary>
    public double TotalScore { get; set; }

    public string? Comment { get; set; }

    public TopicRegistration? TopicRegistration { get; set; }

    public User? Grader { get; set; }

    public ICollection<GradeDetail> Details { get; set; } = new List<GradeDetail>();

    // ─── Aliases & Compatibility Helpers ─────────────────────────────────────
    [NotMapped]
    public string EvaluatorRole
    {
        get => EvaluationType;
        set => EvaluationType = value;
    }

    [NotMapped]
    public string LetterGrade => TotalScore switch
    {
        >= 85 => "A",
        >= 70 => "B",
        >= 55 => "C",
        > 40 => "D",
        _ => "F"
    };

    [NotMapped]
    public bool IsPassed => TotalScore > 40;

    [NotMapped]
    public User? Student => StudentUser ?? TopicRegistration?.Student;

    [NotMapped]
    public Topic? Topic => TopicRegistration?.Topic;

    [NotMapped]
    public User? Evaluator => Grader;

    [NotMapped]
    public string? Feedback => Comment;

    [NotMapped]
    public ICollection<GradeDetail> GradeDetails => Details;

    [NotMapped]
    public Guid TopicId => TopicRegistration?.TopicId ?? Guid.Empty;

    [NotMapped]
    public Guid RegistrationStudentId => TopicRegistration?.StudentId ?? Guid.Empty;

    [NotMapped]
    public Guid EvaluatorId => GradedBy;
}
