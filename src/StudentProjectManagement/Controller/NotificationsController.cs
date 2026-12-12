using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using StudentProjectManagement.Services.Interfaces;

namespace StudentProjectManagement.Controller;

[Authorize(Policy = "ApprovedAccount")]
public sealed class NotificationsController : BaseApiController
{
    private readonly INotificationService _notificationService;

    public NotificationsController(
        ICurrentUserService currentUserService,
        ILogger<NotificationsController> logger,
        INotificationService notificationService) : base(currentUserService, logger)
    {
        _notificationService = notificationService;
    }

    [HttpGet]
    public Task<IActionResult> GetMine(CancellationToken cancellationToken) =>
        ExecuteAsync(() => _notificationService.GetMineAsync(cancellationToken));

    [HttpPatch("{id:guid}/read")]
    public Task<IActionResult> MarkAsRead(Guid id, CancellationToken cancellationToken) =>
        ExecuteAsync(() => _notificationService.MarkAsReadAsync(id, cancellationToken), "Notification marked as read.");

    [HttpPatch("read-all")]
    public Task<IActionResult> MarkAllAsRead(CancellationToken cancellationToken) =>
        ExecuteAsync(() => _notificationService.MarkAllAsReadAsync(cancellationToken), "Notifications marked as read.");

    [HttpDelete("{id:guid}")]
    public Task<IActionResult> Delete(Guid id, CancellationToken cancellationToken) =>
        ExecuteAsync(() => _notificationService.DeleteAsync(id, cancellationToken), "Notification deleted.");
}
