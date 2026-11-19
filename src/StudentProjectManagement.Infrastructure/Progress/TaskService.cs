using Microsoft.EntityFrameworkCore;
using StudentProjectManagement.Application.Common.Interfaces;
using StudentProjectManagement.Application.Common.Validation;
using StudentProjectManagement.Application.Progress.DTOs;
using StudentProjectManagement.Application.Progress.Interfaces;
using StudentProjectManagement.Domain.Entities;
using StudentProjectManagement.Domain.Enums;
using StudentProjectManagement.Infrastructure.Persistence;

namespace StudentProjectManagement.Infrastructure.Progress;

public sealed class TaskService : ProgressServiceBase, ITaskService
{
    public TaskService(
        ApplicationDbContext context,
        ICurrentUserService currentUserService,
        IProjectAccessService accessService,
        IProgressNotifier notifier,
        TimeProvider timeProvider)
        : base(context, currentUserService, accessService, notifier, timeProvider)
    {
    }

    // BR-PRO-05, BR-PRO-06
    public async Task<ProjectTaskDto> CreateTaskAsync(
        Guid milestoneId,
        CreateTaskRequest request,
        CancellationToken cancellationToken = default)
    {
        var milestone = await Context.Milestones
            .FirstOrDefaultAsync(m => m.Id == milestoneId, cancellationToken)
            ?? throw new KeyNotFoundException($"Milestone with ID '{milestoneId}' was not found.");

        var access = await Access.EnsureCanManageAsync(milestone.TopicId, cancellationToken);
        access.EnsureWritable();

        if (milestone.Status == MilestoneStatus.Completed)
        {
            throw new InvalidOperationException("Cannot add tasks to a completed milestone.");
        }

        if (request.Deadline <= Now)
        {
            throw new ArgumentException("Deadline must be in the future.");
        }

        ValidateAssignees(request.Assignees, access);

        var task = new ProjectTask
        {
            MilestoneId = milestone.Id,
            Title = request.Title.Trim(),
            Description = request.Description.Trim(),
            Deadline = request.Deadline.ToUniversalTime(),
            Weight = request.Weight,
            Status = ProjectTaskStatus.ToDo,
            ProgressPercent = 0
        };

        foreach (var assignee in request.Assignees)
        {
            task.Assignees.Add(new ProjectTaskAssignee
            {
                TaskId = task.Id,
                StudentId = assignee.StudentId,
                IsPrimary = assignee.IsPrimary
            });
        }

        Context.ProjectTasks.Add(task);
        RecordHistory(
            milestone.TopicId,
            ProgressAction.TaskCreated,
            milestoneId: milestone.Id,
            taskId: task.Id,
            newStatus: task.Status.ToString(),
            newProgress: 0,
            newDeadline: task.Deadline,
            content: $"{task.Title} (assigned to {request.Assignees.Count} member(s))");

        await SaveChangesAsync(cancellationToken);

        await NotifyAsync(milestone.TopicId, request.Assignees.Select(a => a.StudentId), "TaskAssigned",
            $"You were assigned the task '{task.Title}'.", cancellationToken);

        return await GetTaskDtoAsync(task.Id, cancellationToken);
    }

    // BR-PRO-07, BR-PRO-20, EX-PRO-01, EX-PRO-04
    public async Task<ProjectTaskDto> UpdateTaskAsync(
        Guid id,
        UpdateTaskRequest request,
        CancellationToken cancellationToken = default)
    {
        var rowVersion = RequireRowVersion(request.RowVersion);
        var task = await LoadTrackedTaskAsync(id, cancellationToken);
        var topicId = task.Milestone!.TopicId;

        var access = await Access.EnsureCanManageAsync(topicId, cancellationToken);
        access.EnsureWritable();

        if (task.Status == ProjectTaskStatus.Completed)
        {
            throw new InvalidOperationException("A completed task can no longer be modified.");
        }

        var deadline = request.Deadline.ToUniversalTime();
        var deadlineChanged = deadline != task.Deadline;
        if (deadlineChanged && deadline <= Now)
        {
            throw new ArgumentException("Deadline must be in the future.");
        }

        ValidateAssignees(request.Assignees, access);

        var previousDeadline = task.Deadline;
        var contentChanged = task.Title != request.Title.Trim()
                             || task.Description != request.Description.Trim()
                             || task.Weight != request.Weight;

        // So sánh tập người được giao để chỉ thêm/xóa phần thay đổi (tránh xung đột unique index).
        var existing = task.Assignees.ToList();
        var removed = existing.Where(e => request.Assignees.All(r => r.StudentId != e.StudentId)).ToList();
        var added = request.Assignees.Where(r => existing.All(e => e.StudentId != r.StudentId)).ToList();
        var primaryChanged = existing.Any(e =>
            request.Assignees.Any(r => r.StudentId == e.StudentId && r.IsPrimary != e.IsPrimary));
        var assigneesChanged = removed.Count > 0 || added.Count > 0 || primaryChanged;

        UseClientRowVersion(task, rowVersion);
        task.Title = request.Title.Trim();
        task.Description = request.Description.Trim();
        task.Weight = request.Weight;
        task.Deadline = deadline;

        foreach (var assignee in removed)
        {
            Context.ProjectTaskAssignees.Remove(assignee);
        }

        foreach (var assignee in existing.Except(removed))
        {
            assignee.IsPrimary = request.Assignees.First(r => r.StudentId == assignee.StudentId).IsPrimary;
        }

        foreach (var assignee in added)
        {
            task.Assignees.Add(new ProjectTaskAssignee
            {
                TaskId = task.Id,
                StudentId = assignee.StudentId,
                IsPrimary = assignee.IsPrimary
            });
        }

        if (deadlineChanged)
        {
            RecordHistory(topicId, ProgressAction.TaskDeadlineChanged, task.MilestoneId, task.Id,
                previousStatus: task.Status.ToString(), newStatus: task.Status.ToString(),
                previousDeadline: previousDeadline, newDeadline: deadline, content: task.Title);
        }

        if (assigneesChanged)
        {
            RecordHistory(topicId, ProgressAction.TaskReassigned, task.MilestoneId, task.Id,
                content: $"Assignees changed: +{added.Count} / -{removed.Count}");
        }

        if (contentChanged)
        {
            RecordHistory(topicId, ProgressAction.TaskUpdated, task.MilestoneId, task.Id, content: task.Title);
        }

        await SaveChangesAsync(cancellationToken);

        var recipients = request.Assignees.Select(a => a.StudentId).Concat(removed.Select(r => r.StudentId));
        await NotifyAsync(topicId, recipients, "TaskUpdated",
            $"Task '{task.Title}' was updated by the supervisor.", cancellationToken);

        return await GetTaskDtoAsync(task.Id, cancellationToken);
    }

    // BR-PRO-09, BR-PRO-10, EX-PRO-02
    public async Task<ProjectTaskDto> UpdateTaskProgressAsync(
        Guid id,
        UpdateTaskProgressRequest request,
        CancellationToken cancellationToken = default)
    {
        var rowVersion = RequireRowVersion(request.RowVersion);
        var task = await LoadTrackedTaskAsync(id, cancellationToken);
        var topicId = task.Milestone!.TopicId;

        var access = await Access.EnsureCanViewAsync(topicId, cancellationToken);
        access.EnsureWritable();

        // Chỉ người được giao (còn thuộc nhóm) hoặc Supervisor mới được cập nhật.
        var isAssignee = access.UserId.HasValue && task.Assignees.Any(a => a.StudentId == access.UserId.Value);
        if (!access.CanManage && !isAssignee)
        {
            throw new UnauthorizedAccessException("Only the assigned members of this task can update its progress.");
        }

        if (task.Status == ProjectTaskStatus.Completed)
        {
            throw new InvalidOperationException("This task is already Completed and can no longer be updated.");
        }

        if (task.Status == ProjectTaskStatus.SubmittedForReview && !access.CanManage)
        {
            throw new InvalidOperationException("This task is waiting for the supervisor's review and cannot be updated.");
        }

        if (request.Status is not (ProjectTaskStatus.InProgress or ProjectTaskStatus.Blocked))
        {
            throw new ArgumentException(
                "Status must be InProgress (1) or Blocked (5). Completed can only be confirmed by the supervisor.");
        }

        if (request.Status == ProjectTaskStatus.Blocked && string.IsNullOrWhiteSpace(request.BlockedReason))
        {
            throw new ArgumentException("BlockedReason is required when the task is Blocked.");
        }

        if (request.EvidenceUrl is not null && !SubmissionUrlRules.IsValid(request.EvidenceUrl))
        {
            throw new ArgumentException("EvidenceUrl must be a valid http or https URL.");
        }

        var previousStatus = task.Status;
        var previousProgress = task.ProgressPercent;

        UseClientRowVersion(task, rowVersion);
        task.Status = request.Status;
        task.ProgressPercent = request.ProgressPercent;
        task.BlockedReason = request.Status == ProjectTaskStatus.Blocked ? request.BlockedReason!.Trim() : null;

        if (request.ResultNote is not null)
        {
            task.ResultNote = request.ResultNote.Trim();
        }

        if (request.EvidenceUrl is not null)
        {
            task.EvidenceUrl = request.EvidenceUrl.Trim();
        }

        var blocked = request.Status == ProjectTaskStatus.Blocked;
        RecordHistory(topicId,
            blocked ? ProgressAction.TaskBlocked : ProgressAction.TaskProgressUpdated,
            task.MilestoneId, task.Id,
            previousStatus: previousStatus.ToString(), newStatus: task.Status.ToString(),
            previousProgress: previousProgress, newProgress: task.ProgressPercent,
            content: blocked ? task.BlockedReason : task.ResultNote);

        await SaveChangesAsync(cancellationToken);

        await NotifyAsync(topicId, new[] { access.SupervisorId },
            blocked ? "TaskBlocked" : "TaskProgressUpdated",
            $"Task '{task.Title}' is now {task.Status} ({task.ProgressPercent}%).", cancellationToken);

        return await GetTaskDtoAsync(task.Id, cancellationToken);
    }

    // BR-PRO-14
    public async Task<ProjectTaskDto> SubmitForReviewAsync(
        Guid id,
        SubmitTaskReviewRequest request,
        CancellationToken cancellationToken = default)
    {
        var rowVersion = RequireRowVersion(request.RowVersion);
        var task = await LoadTrackedTaskAsync(id, cancellationToken);
        var topicId = task.Milestone!.TopicId;

        var access = await Access.EnsureCanViewAsync(topicId, cancellationToken);
        access.EnsureWritable();

        if (!access.IsLeader && !access.CanManage)
        {
            throw new UnauthorizedAccessException("Only the group leader (or the supervisor) can submit a task for review.");
        }

        if (task.Status != ProjectTaskStatus.InProgress)
        {
            throw new InvalidOperationException(
                $"Only InProgress tasks can be submitted for review (current status: {task.Status}).");
        }

        if (task.ProgressPercent < 100)
        {
            throw new InvalidOperationException("The task must reach 100% progress before it is submitted for review.");
        }

        var previousStatus = task.Status;

        UseClientRowVersion(task, rowVersion);
        task.Status = ProjectTaskStatus.SubmittedForReview;
        task.SubmittedForReviewAt = Now;
        task.SubmittedForReviewBy = ActorId;

        RecordHistory(topicId, ProgressAction.TaskSubmittedForReview, task.MilestoneId, task.Id,
            previousStatus: previousStatus.ToString(), newStatus: task.Status.ToString(),
            previousProgress: task.ProgressPercent, newProgress: task.ProgressPercent,
            content: request.Note?.Trim());

        await SaveChangesAsync(cancellationToken);

        await NotifyAsync(topicId, new[] { access.SupervisorId }, "TaskSubmittedForReview",
            $"Task '{task.Title}' was submitted for completion review.", cancellationToken);

        return await GetTaskDtoAsync(task.Id, cancellationToken);
    }

    // BR-PRO-15, BR-PRO-16, BR-PRO-17, EX-PRO-03
    public async Task<ProjectTaskDto> ReviewTaskAsync(
        Guid id,
        ReviewTaskRequest request,
        CancellationToken cancellationToken = default)
    {
        var rowVersion = RequireRowVersion(request.RowVersion);

        if (request.Decision is not (ProjectTaskStatus.Completed or ProjectTaskStatus.RevisionRequired))
        {
            throw new ArgumentException("Decision must be Completed (4) or RevisionRequired (3).");
        }

        var comment = request.Comment?.Trim();
        if (request.Decision == ProjectTaskStatus.RevisionRequired && string.IsNullOrWhiteSpace(comment))
        {
            throw new ArgumentException("Comment is required when requesting a revision.");
        }

        var task = await LoadTrackedTaskAsync(id, cancellationToken);
        var topicId = task.Milestone!.TopicId;

        var access = await Access.EnsureCanManageAsync(topicId, cancellationToken);
        access.EnsureWritable();

        if (task.Status == ProjectTaskStatus.Completed)
        {
            throw new InvalidOperationException("This task has already been confirmed as Completed.");
        }

        var previousStatus = task.Status;
        var previousProgress = task.ProgressPercent;
        var now = Now;

        UseClientRowVersion(task, rowVersion);
        task.Status = request.Decision;

        if (request.Decision == ProjectTaskStatus.Completed)
        {
            task.ProgressPercent = 100;
            task.BlockedReason = null;
            task.CompletedAt = now;
            task.CompletedBy = ActorId;
        }

        if (!string.IsNullOrWhiteSpace(comment))
        {
            Context.TaskFeedbacks.Add(new TaskFeedback
            {
                TaskId = task.Id,
                AuthorId = ActorId,
                Kind = request.Decision == ProjectTaskStatus.Completed ? FeedbackKind.Approval : FeedbackKind.RevisionRequest,
                Content = comment,
                CreatedAt = now
            });
        }

        RecordHistory(topicId,
            request.Decision == ProjectTaskStatus.Completed ? ProgressAction.TaskCompleted : ProgressAction.TaskRevisionRequested,
            task.MilestoneId, task.Id,
            previousStatus: previousStatus.ToString(), newStatus: task.Status.ToString(),
            previousProgress: previousProgress, newProgress: task.ProgressPercent,
            content: comment);

        await SaveChangesAsync(cancellationToken);

        await NotifyAsync(topicId, task.Assignees.Select(a => a.StudentId),
            request.Decision == ProjectTaskStatus.Completed ? "TaskCompleted" : "TaskRevisionRequested",
            request.Decision == ProjectTaskStatus.Completed
                ? $"Task '{task.Title}' was confirmed as Completed."
                : $"Task '{task.Title}' needs revision.", cancellationToken);

        return await GetTaskDtoAsync(task.Id, cancellationToken);
    }

    /// <summary>BR-PRO-06: người được giao phải thuộc nhóm; mỗi Task có ít nhất một người chịu trách nhiệm chính.</summary>
    private static void ValidateAssignees(IReadOnlyCollection<TaskAssigneeRequest> assignees, ProjectAccess access)
    {
        if (assignees.Count == 0)
        {
            throw new ArgumentException("A task must be assigned to at least one member.");
        }

        if (assignees.Select(a => a.StudentId).Distinct().Count() != assignees.Count)
        {
            throw new ArgumentException("Assignees must not contain duplicated students.");
        }

        var outsider = assignees.FirstOrDefault(a => !access.MemberIds.Contains(a.StudentId));
        if (outsider is not null)
        {
            throw new ArgumentException($"Student '{outsider.StudentId}' is not an approved member of this project.");
        }

        if (!assignees.Any(a => a.IsPrimary))
        {
            throw new ArgumentException("A task must have at least one primary assignee.");
        }
    }

    private async Task<ProjectTask> LoadTrackedTaskAsync(Guid id, CancellationToken cancellationToken)
    {
        return await Context.ProjectTasks
            .Include(t => t.Milestone)
            .Include(t => t.Assignees)
            .FirstOrDefaultAsync(t => t.Id == id, cancellationToken)
            ?? throw new KeyNotFoundException($"Task with ID '{id}' was not found.");
    }

    private async Task<ProjectTaskDto> GetTaskDtoAsync(Guid id, CancellationToken cancellationToken)
    {
        var task = await Context.ProjectTasks
            .AsNoTracking()
            .WithDetails()
            .FirstAsync(t => t.Id == id, cancellationToken);

        return ProgressMapper.MapTask(task, Now);
    }
}
