using System.ComponentModel.DataAnnotations;

namespace StudentProjectManagement.Application.Topics.DTOs;

public sealed class ApplyTopicRequest
{
    [Required(ErrorMessage = "ProposalUrl is required.")]
    [MaxLength(1000, ErrorMessage = "ProposalUrl must not exceed 1000 characters.")]
    [Url(ErrorMessage = "ProposalUrl must be a valid URL.")]
    public string ProposalUrl { get; set; } = string.Empty;
}
