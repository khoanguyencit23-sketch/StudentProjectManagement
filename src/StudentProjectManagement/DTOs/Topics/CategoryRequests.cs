using System.ComponentModel.DataAnnotations;

namespace StudentProjectManagement.DTOs.Topics;

public sealed class CreateCategoryRequest
{
    [Required, StringLength(100, MinimumLength = 1)]
    public string Name { get; set; } = string.Empty;
}

public sealed class SetCategoryActiveRequest
{
    public bool IsActive { get; set; }
}
