using Microsoft.EntityFrameworkCore;
using StudentProjectManagement.Application.Common.Interfaces;
using StudentProjectManagement.Application.Progress.Interfaces;
using StudentProjectManagement.Domain.Entities;
using StudentProjectManagement.Domain.Enums;
using StudentProjectManagement.Infrastructure.Persistence;

namespace StudentProjectManagement.Infrastructure.Progress;

public abstract class ProgressServiceBase
{
    protected ProgressServiceBase(
        ApplicationDbContext context,
        ICurrentUserService currentUserService,
        IProjectAccessService accessService,
        IProgressNotifier notifier,
        TimeProvider timeProvider)
    {
        Context = context;
        CurrentUser = currentUserService;
        Access = accessService;
        Notifier = notifier;
        Time = timeProvider;
    }

    protected ApplicationDbContext Context { get; }

    protected ICurrentUserService CurrentUser { get; }

    protected IProjectAccessService Access { get; }

    protected IProgressNotifier Notifier { get; }

    protected TimeProvider Time { get; }

    protected DateTimeOffset Now => Time.GetUtcNow();

    protected Guid ActorId => CurrentUser.UserId
        ?? throw new UnauthorizedAccessException("User is not authenticated.");

    protected static byte[] RequireRowVersion(byte[]? rowVersion) =>
        rowVersion ?? throw new ArgumentException("RowVersion is required.");

    /// <summary>EX-PRO-10: so sánh với phiên bản client đã đọc; không âm thầm ghi đè dữ liệu mới.</summary>
    protected void UseClientRowVersion(object entity, byte[] rowVersion)
    {
        Context.Entry(entity).Property("RowVersion").OriginalValue = rowVersion;
    }

    protected async Task SaveChangesAsync(CancellationToken cancellationToken)
    {
        try
        {
            await Context.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateConcurrencyException)
        {
            throw new InvalidOperationException(
                "The data was modified by another user. Reload the latest version and try again.");
        }
    }

    /// <summary>Ghi lịch sử trong cùng lần SaveChanges với thay đổi nghiệp vụ (BR-PRO-11).</summary>
    protected void RecordHistory(
        Guid projectId,
        ProgressAction action,
        Guid? milestoneId = null,
        Guid? taskId = null,
        string? previousStatus = null,
        string? newStatus = null,
        int? previousProgress = null,
        int? newProgress = null,
        DateTimeOffset? previousDeadline = null,
        DateTimeOffset? newDeadline = null,
        string? content = null)
    {
        Context.ProgressHistories.Add(new ProgressHistory
        {
            TopicId = projectId,
            MilestoneId = milestoneId,
            TaskId = taskId,
            Action = action,
            ActorId = ActorId,
            PreviousStatus = previousStatus,
            NewStatus = newStatus,
            PreviousProgress = previousProgress,
            NewProgress = newProgress,
            PreviousDeadline = previousDeadline,
            NewDeadline = newDeadline,
            Content = content,
            CreatedAt = Now
        });
    }

    protected Task NotifyAsync(
        Guid projectId,
        IEnumerable<Guid> recipients,
        string type,
        string message,
        CancellationToken cancellationToken)
    {
        var distinct = recipients.Distinct().ToList();
        return Notifier.NotifyAsync(new ProgressNotification(projectId, distinct, type, message), cancellationToken);
    }
}
