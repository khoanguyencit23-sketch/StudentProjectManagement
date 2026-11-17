using System.ComponentModel.DataAnnotations;
using StudentProjectManagement.Domain.Enums;

namespace StudentProjectManagement.Application.Milestones.DTOs;

public sealed class CreateMilestoneRequest
{
    [Required(ErrorMessage = "TopicId is required.")]
    public Guid TopicId { get; set; }

    [EnumDataType(typeof(MilestoneType), ErrorMessage = "Type must be Proposal (1), Midterm (2) or Final (3).")]
    public MilestoneType Type { get; set; }

    [Required(ErrorMessage = "Title is required.")]
    [MaxLength(250, ErrorMessage = "Title must not exceed 250 characters.")]
    public string Title { get; set; } = string.Empty;

    [MaxLength(1000, ErrorMessage = "Description must not exceed 1000 characters.")]
    public string? Description { get; set; }

    [Required(ErrorMessage = "Deadline is required.")]
    public DateTimeOffset Deadline { get; set; }
}
