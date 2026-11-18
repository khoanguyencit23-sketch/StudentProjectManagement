namespace StudentProjectManagement.Models;

/// <summary>
/// Kết quả chấm điểm cuối cùng cho một sinh viên được duyệt vào đề tài.
/// Mỗi TopicRegistration được Approved sẽ có tối đa một Grade.
/// </summary>
public sealed class Grade : BaseEntity
{
    /// <summary>Liên kết đến bản đăng ký đã được xét duyệt (Approved).</summary>
    public Guid TopicRegistrationId { get; set; }

    /// <summary>ID giảng viên thực hiện chấm điểm (supervisor hoặc hội đồng).</summary>
    public Guid GradedBy { get; set; }

    /// <summary>Điểm tổng (tính từ GradeDetail theo trọng số hoặc nhập thủ công).</summary>
    public double TotalScore { get; set; }

    public string? Comment { get; set; }

    public TopicRegistration? TopicRegistration { get; set; }

    public User? Grader { get; set; }

    public ICollection<GradeDetail> Details { get; set; } = new List<GradeDetail>();
}
