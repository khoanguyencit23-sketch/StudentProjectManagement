using System.ComponentModel.DataAnnotations;

namespace StudentProjectManagement.DTOs.Milestones;

public sealed class UpdateMilestoneRequest
{
    [Required(ErrorMessage = "Title is required.")]
    [MaxLength(250, ErrorMessage = "Title must not exceed 250 characters.")]
    public string Title { get; set; } = string.Empty;

    [MaxLength(1000, ErrorMessage = "Description must not exceed 1000 characters.")]
    public string? Description { get; set; }

    [Required(ErrorMessage = "Deadline is required.")]
    public DateTimeOffset Deadline { get; set; }

    [Required(ErrorMessage = "LastModifiedAt is required to prevent overwriting concurrent changes.")]
    public DateTimeOffset LastModifiedAt { get; set; }
}
