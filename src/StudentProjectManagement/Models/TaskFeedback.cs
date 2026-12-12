namespace StudentProjectManagement.Models;

public sealed class TaskFeedback : BaseEntity
{
    public Guid TaskId { get; set; }
    public Guid AuthorId { get; set; }
    public string Content { get; set; } = string.Empty;
    public ProjectTask? Task { get; set; }
}
