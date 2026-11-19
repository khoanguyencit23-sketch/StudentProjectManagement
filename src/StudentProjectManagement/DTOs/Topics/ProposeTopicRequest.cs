using System.ComponentModel.DataAnnotations;

namespace StudentProjectManagement.DTOs.Topics;

public sealed class ProposeTopicRequest
{
    [Required]
    [StringLength(250, MinimumLength = 3)]
    public string Title { get; set; } = string.Empty;

    [Required]
    public string Description { get; set; } = string.Empty;

    [Required]
    [StringLength(50)]
    public string Major { get; set; } = string.Empty;

    [Required]
    [StringLength(100)]
    public string Domain { get; set; } = string.Empty;

    [Required]
    public Guid SupervisorId { get; set; }

    [Required]
    [Url]
    public string ProposalUrl { get; set; } = string.Empty;

    /// <summary>Danh sách Id các Category được chọn (Many-to-Many).</summary>
    public List<Guid> CategoryIds { get; set; } = new();
}
