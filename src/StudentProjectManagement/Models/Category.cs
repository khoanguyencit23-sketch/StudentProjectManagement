namespace StudentProjectManagement.Models;

public sealed class Category
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public string Name { get; set; } = string.Empty;
    public bool IsActive { get; set; } = true;
    public ICollection<TopicCategory> TopicCategories { get; set; } = new List<TopicCategory>();
}
