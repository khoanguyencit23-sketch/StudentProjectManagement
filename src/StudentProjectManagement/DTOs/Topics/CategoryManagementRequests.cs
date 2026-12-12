using System.ComponentModel.DataAnnotations;
using StudentProjectManagement.Models;

namespace StudentProjectManagement.DTOs.Topics;

public sealed class CreateCategoryRequest
{
    [Required, StringLength(100, MinimumLength = 2)]
    public string Name { get; set; } = string.Empty;
}

public sealed class UpdateCategoryRequest
{
    [Required, StringLength(100, MinimumLength = 2)]
    public string Name { get; set; } = string.Empty;
    public bool IsActive { get; set; }
}

public sealed class ProposeLecturerTopicRequest
{
    [Required, StringLength(250, MinimumLength = 3)]
    public string Title { get; set; } = string.Empty;
    [Required]
    public string Description { get; set; } = string.Empty;
    [Required, StringLength(50)]
    public string Major { get; set; } = string.Empty;
    [Required, StringLength(100)]
    public string Domain { get; set; } = string.Empty;
    [Range(1, 100)]
    public int MaxSlots { get; set; } = 1;
    [Required, Url, StringLength(1000)]
    public string ProposalUrl { get; set; } = string.Empty;
    public List<Guid> CategoryIds { get; set; } = new();
}

public sealed class ReviewTopicProposalRequest
{
    public TopicProposalReviewAction Action { get; set; }
    /// <summary>Admin-selected Supervisor; required when approving a Student Proposal.</summary>
    public Guid? SupervisorId { get; set; }
    [StringLength(1000)]
    public string? ReviewNotes { get; set; }
}

public sealed class ReviseTopicProposalRequest
{
    [Required, StringLength(250, MinimumLength = 3)]
    public string Title { get; set; } = string.Empty;
    [Required]
    public string Description { get; set; } = string.Empty;
    [Required, StringLength(50)]
    public string Major { get; set; } = string.Empty;
    [Required, StringLength(100)]
    public string Domain { get; set; } = string.Empty;
    [Required, Url, StringLength(1000)]
    public string ProposalUrl { get; set; } = string.Empty;
    public List<Guid> CategoryIds { get; set; } = new();
}
