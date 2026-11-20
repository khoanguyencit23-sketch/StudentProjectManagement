using System.ComponentModel.DataAnnotations;

namespace StudentProjectManagement.DTOs.Topics;

public sealed class CreateTopicRequest
{
    [Required(ErrorMessage = "Title is required.")]
    [MaxLength(250, ErrorMessage = "Title must not exceed 250 characters.")]
    public string Title { get; set; } = string.Empty;

    [Required(ErrorMessage = "Description is required.")]
    public string Description { get; set; } = string.Empty;

    [Required(ErrorMessage = "Major is required.")]
    [MaxLength(50, ErrorMessage = "Major must not exceed 50 characters.")]
    public string Major { get; set; } = string.Empty;

    [Required(ErrorMessage = "Domain is required.")]
    [MaxLength(100, ErrorMessage = "Domain must not exceed 100 characters.")]
    public string Domain { get; set; } = string.Empty;

    [Range(1, 100, ErrorMessage = "MaxSlots must be between 1 and 100.")]
    public int MaxSlots { get; set; } = 1;

    /// <summary>Lecturer selected by Admin as the official topic supervisor.</summary>
    public Guid SupervisorId { get; set; }

    [MinLength(1, ErrorMessage = "Select at least one active category.")]
    public List<Guid> CategoryIds { get; set; } = new();
}
