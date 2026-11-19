namespace StudentProjectManagement.Models;

/// <summary>
/// Tiêu chí đánh giá dùng trong quá trình chấm điểm.
/// Ví dụ: "Tính sáng tạo", "Chất lượng code", "Báo cáo", …
/// </summary>
public sealed class EvaluationCriteria : BaseEntity
{
    public string Name { get; set; } = string.Empty;

    public string? Description { get; set; }

    /// <summary>Điểm tối đa cho tiêu chí này.</summary>
    public double MaxScore { get; set; }

    /// <summary>Trọng số phần trăm (0–100). Tổng trọng số các tiêu chí phải bằng 100.</summary>
    public double Weight { get; set; }

    public ICollection<GradeDetail> GradeDetails { get; set; } = new List<GradeDetail>();
}
