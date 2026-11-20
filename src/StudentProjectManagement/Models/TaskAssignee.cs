namespace StudentProjectManagement.Models;

public sealed class TaskAssignee : BaseEntity
{
    public Guid TaskId { get; set; }
    public Guid StudentId { get; set; }
    public bool IsMainAssignee { get; set; }
    public ProjectTask? Task { get; set; }
    public User? Student { get; set; }
}
