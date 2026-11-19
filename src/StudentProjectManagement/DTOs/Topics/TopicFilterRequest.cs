using System.ComponentModel.DataAnnotations;

namespace StudentProjectManagement.DTOs.Topics;

public sealed class TopicFilterRequest
{
    public string? Keyword { get; set; }

    public string? Major { get; set; }

    public string? Domain { get; set; }

    public Guid? SupervisorId { get; set; }

    public bool? OnlyAvailable { get; set; }

    /// <summary>
    /// Lọc theo điều kiện OR: topic có ít nhất một trong các Category này.
    /// </summary>
    public List<Guid>? CategoryIds { get; set; }

    public string? SortBy { get; set; }

    public string? SortOrder { get; set; } = "desc";

    [Range(1, int.MaxValue, ErrorMessage = "PageIndex must be at least 1.")]
    public int PageIndex { get; set; } = 1;

    [Range(1, 100, ErrorMessage = "PageSize must be between 1 and 100.")]
    public int PageSize { get; set; } = 10;
}

