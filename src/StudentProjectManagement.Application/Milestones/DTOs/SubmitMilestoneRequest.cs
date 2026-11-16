using System.ComponentModel.DataAnnotations;
using StudentProjectManagement.Application.Common.Validation;

namespace StudentProjectManagement.Application.Milestones.DTOs;

public sealed class SubmitMilestoneRequest
{
    [Required(ErrorMessage = "MilestoneId is required.")]
    public Guid MilestoneId { get; set; }

    [Required(ErrorMessage = "SubmissionUrl is required.")]
    [MaxLength(1000, ErrorMessage = "SubmissionUrl must not exceed 1000 characters.")]
    [HttpUrl(ErrorMessage = "SubmissionUrl must be a valid http or https URL.")]
    public string SubmissionUrl { get; set; } = string.Empty;

    [MaxLength(1000, ErrorMessage = "Note must not exceed 1000 characters.")]
    public string? Note { get; set; }
}
