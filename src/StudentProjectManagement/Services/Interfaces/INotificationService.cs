using StudentProjectManagement.DTOs.Notifications;

namespace StudentProjectManagement.Services.Interfaces;

public interface INotificationService
{
    /// <summary>
    /// Adds an in-app notification to the shared DbContext change tracker. The calling
    /// business service persists it together with the business change in one SaveChanges call.
    /// </summary>
    void Queue(
        Guid recipientUserId,
        string title,
        string message,
        string category,
        string? targetUrl = null,
        string? relatedEntityType = null,
        Guid? relatedEntityId = null);

    void QueueForUsers(
        IEnumerable<Guid> recipientUserIds,
        string title,
        string message,
        string category,
        string? targetUrl = null,
        string? relatedEntityType = null,
        Guid? relatedEntityId = null);

    Task<NotificationInboxDto> GetMineAsync(CancellationToken cancellationToken = default);
    Task<NotificationDto> MarkAsReadAsync(Guid id, CancellationToken cancellationToken = default);
    Task<int> MarkAllAsReadAsync(CancellationToken cancellationToken = default);
    Task DeleteAsync(Guid id, CancellationToken cancellationToken = default);
}
