namespace StudentProjectManagement.Models;

public sealed class ProgressHistory : BaseEntity
{
    public Guid? TaskId { get; set; }
    public Guid? MilestoneId { get; set; }
    public Guid ActorId { get; set; }
    public string Action { get; set; } = string.Empty;
    public string? PreviousValue { get; set; }
    public string? NewValue { get; set; }
    public ProjectTask? Task { get; set; }
    public Milestone? Milestone { get; set; }
}
