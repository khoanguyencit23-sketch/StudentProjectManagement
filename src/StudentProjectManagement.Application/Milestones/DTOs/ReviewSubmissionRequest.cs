using System.ComponentModel.DataAnnotations;
using StudentProjectManagement.Domain.Enums;

namespace StudentProjectManagement.Application.Milestones.DTOs;

public sealed class ReviewSubmissionRequest
{
    /// <summary>Chỉ nhận Approved (1) hoặc Rejected (2).</summary>
    [Required(ErrorMessage = "Status is required.")]
    public SubmissionStatus Status { get; set; }

    /// <summary>Bắt buộc khi Status là Rejected.</summary>
    [MaxLength(1000, ErrorMessage = "ReviewNotes must not exceed 1000 characters.")]
    public string? ReviewNotes { get; set; }
}
