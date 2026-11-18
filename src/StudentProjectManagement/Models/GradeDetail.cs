namespace StudentProjectManagement.Models;

/// <summary>
/// Chi tiết điểm theo từng tiêu chí đánh giá trong một lần chấm điểm.
/// </summary>
public sealed class GradeDetail : BaseEntity
{
    public Guid GradeId { get; set; }

    public Guid CriteriaId { get; set; }

    /// <summary>Điểm thực tế đạt được cho tiêu chí này (≤ EvaluationCriteria.MaxScore).</summary>
    public double Score { get; set; }

    public string? Comment { get; set; }

    public Grade? Grade { get; set; }

    public EvaluationCriteria? Criteria { get; set; }
}
