using System.ComponentModel.DataAnnotations;
using StudentProjectManagement.Domain.Enums;

namespace StudentProjectManagement.Application.Progress.DTOs;

public sealed class CreateMilestoneRequest
{
    [Required(ErrorMessage = "Title is required.")]
    [MaxLength(250, ErrorMessage = "Title must not exceed 250 characters.")]
    public string Title { get; set; } = string.Empty;

    [Required(ErrorMessage = "Description is required.")]
    [MaxLength(1000, ErrorMessage = "Description must not exceed 1000 characters.")]
    public string Description { get; set; } = string.Empty;

    [Required(ErrorMessage = "Deadline is required.")]
    public DateTimeOffset Deadline { get; set; }
}

public sealed class UpdateMilestoneRequest
{
    [Required(ErrorMessage = "Title is required.")]
    [MaxLength(250, ErrorMessage = "Title must not exceed 250 characters.")]
    public string Title { get; set; } = string.Empty;

    [Required(ErrorMessage = "Description is required.")]
    [MaxLength(1000, ErrorMessage = "Description must not exceed 1000 characters.")]
    public string Description { get; set; } = string.Empty;

    [Required(ErrorMessage = "Deadline is required.")]
    public DateTimeOffset Deadline { get; set; }

    /// <summary>Chỉ Planned (0) hoặc InProgress (1). Completed phải dùng PATCH /completion.</summary>
    [EnumDataType(typeof(MilestoneStatus), ErrorMessage = "Status is invalid.")]
    public MilestoneStatus Status { get; set; }

    /// <summary>Giá trị RowVersion lấy từ lần đọc gần nhất; dùng để phát hiện cập nhật đồng thời.</summary>
    [Required(ErrorMessage = "RowVersion is required.")]
    public byte[]? RowVersion { get; set; }
}

public sealed class CompleteMilestoneRequest
{
    [MaxLength(1000, ErrorMessage = "Note must not exceed 1000 characters.")]
    public string? Note { get; set; }

    [Required(ErrorMessage = "RowVersion is required.")]
    public byte[]? RowVersion { get; set; }
}

public sealed class MilestoneDto
{
    public Guid Id { get; init; }

    public Guid ProjectId { get; init; }

    public string Title { get; init; } = string.Empty;

    public string Description { get; init; } = string.Empty;

    public DateTimeOffset Deadline { get; init; }

    public MilestoneStatus Status { get; init; }

    /// <summary>Quá Deadline và chưa Completed (trạng thái cảnh báo, không lưu).</summary>
    public bool IsOverdue { get; init; }

    /// <summary>Σ(trọng số × % Task) / Σ trọng số Task.</summary>
    public double ProgressPercent { get; init; }

    public DateTimeOffset? CompletedAt { get; init; }

    public byte[] RowVersion { get; init; } = Array.Empty<byte>();

    public IReadOnlyCollection<ProjectTaskDto> Tasks { get; init; } = Array.Empty<ProjectTaskDto>();
}
