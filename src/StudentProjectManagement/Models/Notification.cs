namespace StudentProjectManagement.Models;

/// <summary>A persistent, user-scoped in-app notification.</summary>
public sealed class Notification : BaseEntity
{
    public Guid RecipientUserId { get; set; }

    public User? Recipient { get; set; }

    public string Title { get; set; } = string.Empty;

    public string Message { get; set; } = string.Empty;

    /// <summary>Stable UI category such as Group, Topic, Milestone, Submission or Defense.</summary>
    public string Category { get; set; } = "System";

    /// <summary>Optional application route. Only server-authored local routes are stored.</summary>
    public string? TargetUrl { get; set; }

    public string? RelatedEntityType { get; set; }

    public Guid? RelatedEntityId { get; set; }

    public bool IsRead { get; set; }

    public DateTimeOffset? ReadAt { get; set; }
}
