namespace StudentProjectManagement.Models;

/// <summary>
/// Bảng nối Many-to-Many giữa Topic và Category.
/// </summary>
public sealed class TopicCategory
{
    public Guid TopicId { get; set; }

    public Topic Topic { get; set; } = null!;

    public Guid CategoryId { get; set; }

    public Category Category { get; set; } = null!;
}
