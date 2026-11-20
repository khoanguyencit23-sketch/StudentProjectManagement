using Microsoft.Extensions.Logging;
using StudentProjectManagement.Application.Progress.Interfaces;

namespace StudentProjectManagement.Infrastructure.Progress;

/// <summary>Bản triển khai tạm: ghi log sự kiện thông báo. Thay bằng in-app/email khi có module Notification.</summary>
public sealed class LoggingProgressNotifier : IProgressNotifier
{
    private readonly ILogger<LoggingProgressNotifier> _logger;

    public LoggingProgressNotifier(ILogger<LoggingProgressNotifier> logger)
    {
        _logger = logger;
    }

    public Task NotifyAsync(ProgressNotification notification, CancellationToken cancellationToken = default)
    {
        _logger.LogInformation(
            "Progress notification {Type} for project {ProjectId} to {RecipientCount} recipient(s): {Message}",
            notification.Type,
            notification.ProjectId,
            notification.RecipientIds.Count,
            notification.Message);

        return Task.CompletedTask;
    }
}
