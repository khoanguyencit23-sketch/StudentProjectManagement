namespace StudentProjectManagement.DTOs.Notifications;

public sealed class NotificationDto
{
    public Guid Id { get; init; }
    public string Title { get; init; } = string.Empty;
    public string Message { get; init; } = string.Empty;
    public string Category { get; init; } = "System";
    public string? TargetUrl { get; init; }
    public string? RelatedEntityType { get; init; }
    public Guid? RelatedEntityId { get; init; }
    public bool IsRead { get; init; }
    public DateTimeOffset CreatedAt { get; init; }
    public DateTimeOffset? ReadAt { get; init; }
}

public sealed class NotificationInboxDto
{
    public IReadOnlyCollection<NotificationDto> Items { get; init; } = Array.Empty<NotificationDto>();
    public int TotalCount { get; init; }
    public int UnreadCount { get; init; }
    public int ReadCount { get; init; }
}
