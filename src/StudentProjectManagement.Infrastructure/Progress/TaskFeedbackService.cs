using Microsoft.EntityFrameworkCore;
using StudentProjectManagement.Application.Common.Interfaces;
using StudentProjectManagement.Application.Progress.DTOs;
using StudentProjectManagement.Application.Progress.Interfaces;
using StudentProjectManagement.Domain.Entities;
using StudentProjectManagement.Domain.Enums;
using StudentProjectManagement.Infrastructure.Persistence;

namespace StudentProjectManagement.Infrastructure.Progress;

public sealed class TaskFeedbackService : ProgressServiceBase, ITaskFeedbackService
{
    public TaskFeedbackService(
        ApplicationDbContext context,
        ICurrentUserService currentUserService,
        IProjectAccessService accessService,
        IProgressNotifier notifier,
        TimeProvider timeProvider)
        : base(context, currentUserService, accessService, notifier, timeProvider)
    {
    }

    // BR-PRO-19: nhận xét hiển thị cho các thành viên (qua danh sách Feedbacks của Task).
    public async Task<TaskFeedbackDto> AddFeedbackAsync(
        Guid taskId,
        CreateTaskFeedbackRequest request,
        CancellationToken cancellationToken = default)
    {
        var task = await Context.ProjectTasks
            .AsNoTracking()
            .Include(t => t.Milestone)
            .FirstOrDefaultAsync(t => t.Id == taskId, cancellationToken)
            ?? throw new KeyNotFoundException($"Task with ID '{taskId}' was not found.");

        var topicId = task.Milestone!.TopicId;
        var access = await Access.EnsureCanManageAsync(topicId, cancellationToken);
        access.EnsureWritable();

        var feedback = new TaskFeedback
        {
            TaskId = task.Id,
            AuthorId = ActorId,
            Kind = FeedbackKind.Comment,
            Content = request.Content.Trim(),
            CreatedAt = Now
        };

        Context.TaskFeedbacks.Add(feedback);
        RecordHistory(topicId, ProgressAction.FeedbackAdded, task.MilestoneId, task.Id,
            previousStatus: task.Status.ToString(), newStatus: task.Status.ToString(),
            content: feedback.Content);

        await SaveChangesAsync(cancellationToken);

        await NotifyAsync(topicId, access.MemberIds, "FeedbackAdded",
            $"The supervisor left feedback on task '{task.Title}'.", cancellationToken);

        var saved = await Context.TaskFeedbacks
            .AsNoTracking()
            .Include(f => f.Author)
            .FirstAsync(f => f.Id == feedback.Id, cancellationToken);

        return ProgressMapper.MapFeedback(saved);
    }
}
