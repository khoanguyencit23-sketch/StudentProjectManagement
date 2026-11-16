using System.ComponentModel.DataAnnotations;

namespace StudentProjectManagement.Application.Topics.DTOs;

public sealed class TopicFilterRequest
{
    public string? Keyword { get; set; }

    public string? Major { get; set; }

    public string? Domain { get; set; }

    public Guid? SupervisorId { get; set; }

    public bool? OnlyAvailable { get; set; }

    public string? SortBy { get; set; }

    public string? SortOrder { get; set; } = "desc";

    [Range(1, int.MaxValue, ErrorMessage = "PageIndex must be at least 1.")]
    public int PageIndex { get; set; } = 1;

    [Range(1, 100, ErrorMessage = "PageSize must be between 1 and 100.")]
    public int PageSize { get; set; } = 10;
}
