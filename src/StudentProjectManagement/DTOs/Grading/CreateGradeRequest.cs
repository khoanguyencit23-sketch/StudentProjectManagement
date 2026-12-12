using System.ComponentModel.DataAnnotations;

namespace StudentProjectManagement.DTOs.Grading;

public sealed class GradeDetailRequest
{
    [Required]
    public Guid CriteriaId { get; set; }

    [Range(0, 1000)]
    public double Score { get; set; }

    [MaxLength(500)]
    public string? Comment { get; set; }
}

public sealed class CreateGradeRequest
{
    public Guid TopicRegistrationId { get; set; }

    public Guid? TopicId { get; set; }

    public Guid? StudentId { get; set; }

    public string? EvaluationType { get; set; }

    [MaxLength(1000)]
    public string? Comment { get; set; }

    /// <summary>
    /// Danh sách điểm theo từng tiêu chí. Nếu để rỗng thì phải cung cấp TotalScore.
    /// </summary>
    public List<GradeDetailRequest> Details { get; set; } = new();

    /// <summary>Điểm tổng nhập thủ công theo thang 100 (dùng khi không có tiêu chí chi tiết).</summary>
    [Range(0, 100)]
    public double? ManualTotalScore { get; set; }
}
