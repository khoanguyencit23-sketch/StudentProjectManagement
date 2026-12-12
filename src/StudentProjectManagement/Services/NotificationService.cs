using Microsoft.EntityFrameworkCore;
using StudentProjectManagement.Data;
using StudentProjectManagement.DTOs.Notifications;
using StudentProjectManagement.Models;
using StudentProjectManagement.Services.Interfaces;

namespace StudentProjectManagement.Services;

public sealed class NotificationService : INotificationService
{
    private const int InboxLimit = 100;
    private readonly ApplicationDbContext _context;
    private readonly ICurrentUserService _currentUserService;

    public NotificationService(ApplicationDbContext context, ICurrentUserService currentUserService)
    {
        _context = context;
        _currentUserService = currentUserService;
    }

    public void Queue(
        Guid recipientUserId,
        string title,
        string message,
        string category,
        string? targetUrl = null,
        string? relatedEntityType = null,
        Guid? relatedEntityId = null)
    {
        if (recipientUserId == Guid.Empty)
            return;

        if (string.IsNullOrWhiteSpace(title) || string.IsNullOrWhiteSpace(message) ||
            string.IsNullOrWhiteSpace(category))
            throw new ArgumentException("Notification title, message and category are required.");

        _context.Notifications.Add(new Notification
        {
            RecipientUserId = recipientUserId,
            Title = Limit(title.Trim(), 180),
            Message = Limit(message.Trim(), 1200),
            Category = Limit(category.Trim(), 40),
            TargetUrl = NormalizeOptional(targetUrl, 500),
            RelatedEntityType = NormalizeOptional(relatedEntityType, 80),
            RelatedEntityId = relatedEntityId
        });
    }

    public void QueueForUsers(
        IEnumerable<Guid> recipientUserIds,
        string title,
        string message,
        string category,
        string? targetUrl = null,
        string? relatedEntityType = null,
        Guid? relatedEntityId = null)
    {
        foreach (var userId in recipientUserIds.Where(id => id != Guid.Empty).Distinct())
        {
            Queue(userId, title, message, category, targetUrl, relatedEntityType, relatedEntityId);
        }
    }

    public async Task<NotificationInboxDto> GetMineAsync(CancellationToken cancellationToken = default)
    {
        var userId = RequireUserId();
        var query = _context.Notifications.AsNoTracking()
            .Where(x => x.RecipientUserId == userId && !x.IsDeleted);

        var totalCount = await query.CountAsync(cancellationToken);
        var unreadCount = await query.CountAsync(x => !x.IsRead, cancellationToken);
        var notifications = await query
            .OrderByDescending(x => x.CreatedAt)
            .ThenByDescending(x => x.Id)
            .Take(InboxLimit)
            .ToListAsync(cancellationToken);
        var items = notifications.Select(Map).ToList();

        return new NotificationInboxDto
        {
            Items = items,
            TotalCount = totalCount,
            UnreadCount = unreadCount,
            ReadCount = totalCount - unreadCount
        };
    }

    public async Task<NotificationDto> MarkAsReadAsync(Guid id, CancellationToken cancellationToken = default)
    {
        var userId = RequireUserId();
        var notification = await _context.Notifications.FirstOrDefaultAsync(
            x => x.Id == id && x.RecipientUserId == userId && !x.IsDeleted,
            cancellationToken);

        if (notification is null)
            throw new KeyNotFoundException("Notification was not found.");

        if (!notification.IsRead)
        {
            notification.IsRead = true;
            notification.ReadAt = DateTimeOffset.UtcNow;
            await _context.SaveChangesAsync(cancellationToken);
        }

        return Map(notification);
    }

    public async Task<int> MarkAllAsReadAsync(CancellationToken cancellationToken = default)
    {
        var userId = RequireUserId();
        var unread = await _context.Notifications
            .Where(x => x.RecipientUserId == userId && !x.IsDeleted && !x.IsRead)
            .ToListAsync(cancellationToken);

        var now = DateTimeOffset.UtcNow;
        foreach (var notification in unread)
        {
            notification.IsRead = true;
            notification.ReadAt = now;
        }

        if (unread.Count > 0)
            await _context.SaveChangesAsync(cancellationToken);

        return unread.Count;
    }

    public async Task DeleteAsync(Guid id, CancellationToken cancellationToken = default)
    {
        var userId = RequireUserId();
        var notification = await _context.Notifications.FirstOrDefaultAsync(
            x => x.Id == id && x.RecipientUserId == userId && !x.IsDeleted,
            cancellationToken);

        if (notification is null)
            throw new KeyNotFoundException("Notification was not found.");

        notification.IsDeleted = true;
        await _context.SaveChangesAsync(cancellationToken);
    }

    private Guid RequireUserId() => _currentUserService.UserId
        ?? throw new UnauthorizedAccessException("Authenticated user is required.");

    private static string? NormalizeOptional(string? value, int maxLength) =>
        string.IsNullOrWhiteSpace(value) ? null : Limit(value.Trim(), maxLength);

    private static string Limit(string value, int maxLength) =>
        value.Length <= maxLength ? value : value[..maxLength];

    private static NotificationDto Map(Notification notification) => new()
    {
        Id = notification.Id,
        Title = notification.Title,
        Message = notification.Message,
        Category = notification.Category,
        TargetUrl = notification.TargetUrl,
        RelatedEntityType = notification.RelatedEntityType,
        RelatedEntityId = notification.RelatedEntityId,
        IsRead = notification.IsRead,
        CreatedAt = notification.CreatedAt,
        ReadAt = notification.ReadAt
    };
}
