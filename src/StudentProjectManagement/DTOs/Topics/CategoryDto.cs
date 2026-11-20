namespace StudentProjectManagement.DTOs.Topics;

public sealed class CategoryDto
{
    public Guid Id { get; init; }
    public string Name { get; init; } = string.Empty;
}

public sealed class UpdateCategoryStatusRequest
{
    public bool IsActive { get; set; }
}
