using Microsoft.EntityFrameworkCore;
using StudentProjectManagement.Data;
using StudentProjectManagement.DTOs.Progress;
using StudentProjectManagement.Models;
using ProgressTaskStatus = StudentProjectManagement.Models.TaskStatus;
using StudentProjectManagement.Services.Interfaces;

namespace StudentProjectManagement.Services;

public sealed class ProgressService : IProgressService
{
    private readonly ApplicationDbContext db;
    private readonly ICurrentUserService current;
    private readonly TimeProvider clock;
    private Guid UserId => current.UserId ?? throw new UnauthorizedAccessException("Authenticated user is required.");
    private bool IsAdmin => string.Equals(current.Role, "Admin", StringComparison.OrdinalIgnoreCase);

    public ProgressService(ApplicationDbContext db, ICurrentUserService current, TimeProvider clock)
    { this.db = db; this.current = current; this.clock = clock; }

    public async Task ConfirmMilestoneAsync(Guid milestoneId, CancellationToken ct)
    {
        var milestone = await db.Milestones.Include(x => x.Topic).Include(x => x.Tasks)
            .FirstOrDefaultAsync(x => x.Id == milestoneId, ct) ?? throw new KeyNotFoundException("Milestone not found.");
        EnsureSupervisor(milestone.Topic!);
        if (milestone.Tasks.Count == 0 || milestone.Tasks.Any(x => x.Status != ProgressTaskStatus.Completed))
            throw new InvalidOperationException("A milestone can be completed only when all its tasks are completed.");
        milestone.Status = MilestoneProgressStatus.Completed;
        await db.SaveChangesAsync(ct);
    }

    public async Task<TaskDto> CreateTaskAsync(Guid milestoneId, CreateTaskRequest request, CancellationToken ct)
    {
        var milestone = await db.Milestones.Include(x => x.Topic).FirstOrDefaultAsync(x => x.Id == milestoneId, ct)
            ?? throw new KeyNotFoundException("Milestone not found.");
        EnsureSupervisor(milestone.Topic!);
        ValidateTaskInput(request.Title, request.Deadline, request.Assignees);
        if (request.Weight is <= 0) throw new ArgumentException("Task weight must be greater than zero when configured.");
        await EnsureApprovedMembers(milestone.TopicId, request.Assignees.Select(x => x.StudentId).Distinct().ToList(), ct);
        var task = new ProjectTask { MilestoneId = milestoneId, Title = request.Title.Trim(), Description = request.Description?.Trim(), Deadline = request.Deadline.ToUniversalTime(), Weight = request.Weight };
        foreach (var a in request.Assignees.DistinctBy(x => x.StudentId)) task.Assignees.Add(new TaskAssignee { StudentId = a.StudentId, IsMainAssignee = a.IsMainAssignee });
        if (!task.Assignees.Any(x => x.IsMainAssignee)) throw new ArgumentException("At least one main assignee is required.");
        db.ProjectTasks.Add(task);
        AddHistory(task.Id, "TaskCreated", null, $"{task.Title}|{task.Deadline:O}|{string.Join(",", task.Assignees.Select(x => x.StudentId))}");
        await db.SaveChangesAsync(ct); return Map(task);
    }

    public async Task<TaskDto> UpdateTaskAsync(Guid taskId, UpdateTaskRequest request, CancellationToken ct)
    {
        var task = await LoadTask(taskId, ct); EnsureSupervisor(task.Milestone!.Topic!);
        ValidateTaskInput(request.Title, request.Deadline, request.Assignees);
        if (request.Weight is <= 0) throw new ArgumentException("Task weight must be greater than zero when configured.");
        await EnsureApprovedMembers(task.Milestone.TopicId, request.Assignees.Select(x => x.StudentId).Distinct().ToList(), ct);
        var previous = $"{task.Title}|{task.Description}|{task.Deadline:O}|{task.Weight}|{string.Join(",", task.Assignees.Select(x => x.StudentId))}";
        task.Title = request.Title.Trim(); task.Description = request.Description?.Trim(); task.Deadline = request.Deadline.ToUniversalTime(); task.Weight = request.Weight;
        foreach (var old in task.Assignees.ToList()) db.TaskAssignees.Remove(old);
        task.Assignees.Clear();
        foreach (var a in request.Assignees.DistinctBy(x => x.StudentId)) task.Assignees.Add(new TaskAssignee { StudentId = a.StudentId, IsMainAssignee = a.IsMainAssignee });
        if (!task.Assignees.Any(x => x.IsMainAssignee)) throw new ArgumentException("At least one main assignee is required.");
        AddHistory(task.Id, "TaskUpdated", previous, $"{task.Title}|{task.Description}|{task.Deadline:O}|{string.Join(",", task.Assignees.Select(x => x.StudentId))}");
        await SaveWithConcurrency(ct); return Map(task);
    }

    public async Task<TaskDto> UpdateProgressAsync(Guid taskId, UpdateTaskProgressRequest request, CancellationToken ct)
    {
        var task = await LoadTask(taskId, ct); EnsureAssigned(task);
        if (!Enum.IsDefined(request.Status) ||
            request.Status is ProgressTaskStatus.SubmittedForReview or ProgressTaskStatus.Overdue or ProgressTaskStatus.Uncomplete)
            throw new ArgumentException("Members may update to ToDo, InProgress, Completed, RevisionRequired or Blocked.");
        if (task.Status == ProgressTaskStatus.Completed)
            throw new InvalidOperationException("A completed task is read-only. Only a Supervisor or Admin may mark it Uncomplete.");
        if (task.Status == ProgressTaskStatus.Blocked && request.Status != ProgressTaskStatus.Blocked)
            throw new InvalidOperationException("A blocked task can only be reopened by its Supervisor or an administrator.");
        if (request.CompletionPercent is < 0 or > 100)
            throw new ArgumentException("CompletionPercent must be between 0 and 100.");
        if (request.Status == ProgressTaskStatus.Completed && request.CompletionPercent != 100)
            throw new InvalidOperationException("A task can be marked Completed only when progress is exactly 100%.");
        if (string.IsNullOrWhiteSpace(request.RowVersion))
            throw new ArgumentException("RowVersion is required for progress updates.");
        if (request.Status == ProgressTaskStatus.Blocked && string.IsNullOrWhiteSpace(request.BlockedReason))
            throw new ArgumentException("A reason is required when blocking a task.");
        var old = $"{task.Status}|{task.CompletionPercent}|{task.Result}|{task.EvidenceUrl}|{task.BlockedReason}|{task.UncompleteReason}";
        byte[] expectedVersion;
        try { expectedVersion = Convert.FromBase64String(request.RowVersion); }
        catch (FormatException) { throw new ArgumentException("RowVersion must be a valid Base64 value."); }
        db.Entry(task).Property(x => x.RowVersion).OriginalValue = expectedVersion;
        task.Status = request.Status;
        task.CompletionPercent = request.CompletionPercent;
        task.Result = request.Result?.Trim();
        task.EvidenceUrl = request.EvidenceUrl?.Trim();
        task.BlockedReason = request.Status == ProgressTaskStatus.Blocked ? request.BlockedReason?.Trim() : null;
        if (request.Status == ProgressTaskStatus.Completed)
            task.UncompleteReason = null; // Current Uncomplete count decreases; historical rows remain.
        AddHistory(task.Id, request.Status == ProgressTaskStatus.Completed ? "TaskCompletedByAssignee" : "ProgressUpdated",
            old, $"{task.Status}|{task.CompletionPercent}|{task.Result}|{task.EvidenceUrl}|{task.BlockedReason}|{task.UncompleteReason}");
        await SaveWithConcurrency(ct);
        await RecalculateMilestone(task.MilestoneId, ct);
        return Map(task);
    }

    public async Task<TaskDto> UnblockTaskAsync(Guid taskId, CancellationToken ct)
    {
        var task = await LoadTask(taskId, ct);
        EnsureSupervisor(task.Milestone!.Topic!);
        if (task.Status != ProgressTaskStatus.Blocked)
            throw new InvalidOperationException("Only a blocked task can be reopened.");

        var previous = $"{task.Status}|{task.BlockedReason}";
        task.Status = ProgressTaskStatus.InProgress;
        task.BlockedReason = null;
        AddHistory(task.Id, "TaskUnblocked", previous, task.Status.ToString());
        await SaveWithConcurrency(ct);
        await RecalculateMilestone(task.MilestoneId, ct);
        return Map(task);
    }

    public async Task<TaskDto> MarkTaskUncompleteAsync(
        Guid taskId,
        MarkTaskUncompleteRequest request,
        CancellationToken ct)
    {
        var task = await LoadTask(taskId, ct);
        EnsureSupervisor(task.Milestone!.Topic!);

        var reason = request.Reason?.Trim();
        if (string.IsNullOrWhiteSpace(reason))
            throw new ArgumentException("A reason is required when marking a task Uncomplete.");
        if (reason.Length > 1000)
            throw new ArgumentException("Uncomplete reason cannot exceed 1000 characters.");
        if (task.Status == ProgressTaskStatus.Uncomplete)
            throw new InvalidOperationException("This task is already Uncomplete.");
        if (task.Status == ProgressTaskStatus.Blocked)
            throw new InvalidOperationException("A Blocked task must be reopened before it can be marked Uncomplete.");

        var previous = $"{task.Status}|{task.CompletionPercent}|{task.UncompleteReason}";
        task.Status = ProgressTaskStatus.Uncomplete;
        task.UncompleteReason = reason;
        AddHistory(task.Id, "TaskMarkedUncomplete", previous,
            $"{task.Status}|{task.CompletionPercent}|{task.UncompleteReason}");
        await SaveWithConcurrency(ct);
        await RecalculateMilestone(task.MilestoneId, ct);
        return Map(task);
    }

    public async Task<TaskDto> SubmitForReviewAsync(Guid taskId, CancellationToken ct)
    {
        var task = await LoadTask(taskId, ct); EnsureAssigned(task);
        if (task.CompletionPercent != 100) throw new InvalidOperationException("A task must be exactly 100% complete before it can be submitted for review.");
        if (task.Status is not (ProgressTaskStatus.ToDo or ProgressTaskStatus.InProgress or ProgressTaskStatus.RevisionRequired))
            throw new InvalidOperationException("Only an open task can be submitted for review.");
        var old = task.Status.ToString(); task.Status = ProgressTaskStatus.SubmittedForReview;
        AddHistory(task.Id, "SubmittedForReview", old, task.Status.ToString()); await SaveWithConcurrency(ct); return Map(task);
    }

    public async Task<TaskDto> ReviewTaskAsync(Guid taskId, ReviewTaskRequest request, CancellationToken ct)
    {
        var task = await LoadTask(taskId, ct); EnsureSupervisor(task.Milestone!.Topic!);
        if (task.Status != ProgressTaskStatus.SubmittedForReview)
            throw new InvalidOperationException("Only tasks submitted for review can be approved or returned for revision.");
        if (request.Approve && task.Assignees.Count == 0) throw new InvalidOperationException("Task has no assignees.");
        if (!request.Approve && string.IsNullOrWhiteSpace(request.Comment)) throw new ArgumentException("A comment is required when requesting revision.");
        var old = task.Status.ToString(); task.Status = request.Approve ? ProgressTaskStatus.Completed : ProgressTaskStatus.RevisionRequired;
        if (request.Approve) task.CompletionPercent = 100;
        AddHistory(task.Id, request.Approve ? "TaskCompleted" : "RevisionRequired", old, $"{task.Status}: {request.Comment}");
        await SaveWithConcurrency(ct); await RecalculateMilestone(task.MilestoneId, ct); return Map(task);
    }

    public async Task<ProjectProgressDto> GetProgressAsync(Guid topicId, CancellationToken ct)
    {
        var topic = await db.Topics.FirstOrDefaultAsync(x => x.Id == topicId, ct) ?? throw new KeyNotFoundException("Project/topic not found.");
        await EnsureCanView(topic, ct);
        var milestones = await db.Milestones.Where(x => x.TopicId == topicId).Include(x => x.Topic).Include(x => x.Tasks).ThenInclude(x => x.Assignees).ThenInclude(x => x.Student).OrderBy(x => x.Deadline).ToListAsync(ct);
        var visible = milestones.Select(m => new MilestoneProgressDto {
            Id = m.Id, Title = m.Title, Status = m.Status,
            Tasks = m.Tasks.Where(t => CanSeeTask(t)).Select(Map).ToList(),
            CompletionPercent = CalculateWeightedProgress(m.Tasks)
        }).ToList();

        // Weighted progress and the completion score are intentionally independent metrics.
        var allProjectTasks = milestones.SelectMany(m => m.Tasks).ToList();
        var uncompleteTaskCount = allProjectTasks.Count(x => x.Status == ProgressTaskStatus.Uncomplete);
        return new ProjectProgressDto {
            TopicId = topicId,
            TopicTitle = topic.Title,
            UncompleteTaskCount = uncompleteTaskCount,
            GroupCompletionScore = Math.Max(0m, 100m - uncompleteTaskCount),
            TotalTasks = allProjectTasks.Count,
            CompletedTasks = allProjectTasks.Count(x => x.Status == ProgressTaskStatus.Completed),
            OverdueTasks = allProjectTasks.Count(x => x.Deadline <= clock.GetUtcNow() && x.Status != ProgressTaskStatus.Completed),
            CompletionPercent = CalculateWeightedProgress(allProjectTasks),
            Milestones = visible
        };
    }

    public async Task<IReadOnlyList<ProgressHistoryDto>> GetHistoryAsync(Guid topicId, CancellationToken ct)
    {
        var topic = await db.Topics.FirstOrDefaultAsync(x => x.Id == topicId, ct) ?? throw new KeyNotFoundException("Project/topic not found.");
        await EnsureCanView(topic, ct);
        var ids = await db.ProjectTasks.Where(x => x.Milestone!.TopicId == topicId).Select(x => x.Id).ToListAsync(ct);
        var query = db.ProgressHistories.AsNoTracking().Where(x => ids.Contains(x.TaskId));
        if (!IsAdmin && topic.SupervisorId != UserId) query = query.Where(x => db.TaskAssignees.Any(a => a.TaskId == x.TaskId && a.StudentId == UserId));
        return await query.OrderByDescending(x => x.CreatedAt).Select(x => new ProgressHistoryDto { Id=x.Id, TaskId=x.TaskId, ActorId=x.ActorId, Action=x.Action, PreviousValue=x.PreviousValue, NewValue=x.NewValue, CreatedAt=x.CreatedAt }).ToListAsync(ct);
    }

    public async Task<TaskFeedbackDto> AddFeedbackReplyAsync(Guid taskId, CreateFeedbackRequest request, CancellationToken ct)
    {
        var task = await LoadTask(taskId, ct);
        if (!await IsApprovedMember(task.Milestone!.TopicId, UserId, ct))
            throw new UnauthorizedAccessException("Only an approved project member may reply to feedback.");
        var reply = new TaskFeedback { TaskId = taskId, AuthorId = UserId, Content = request.Content.Trim() };
        db.TaskFeedbacks.Add(reply); AddHistory(taskId, "FeedbackReplied", null, reply.Content);
        await db.SaveChangesAsync(ct); return Map(reply);
    }

    public async Task<TaskFeedbackDto> AddFeedbackAsync(Guid taskId, CreateFeedbackRequest request, CancellationToken ct)
    {
        var task = await LoadTask(taskId, ct); EnsureSupervisor(task.Milestone!.Topic!);
        var feedback = new TaskFeedback { TaskId = taskId, AuthorId = UserId, Content = request.Content.Trim() };
        db.TaskFeedbacks.Add(feedback); AddHistory(taskId, "FeedbackSent", null, feedback.Content);
        await db.SaveChangesAsync(ct); return Map(feedback);
    }

    public async Task<IReadOnlyList<TaskFeedbackDto>> GetFeedbackAsync(Guid taskId, CancellationToken ct)
    {
        var task = await LoadTask(taskId, ct); await EnsureCanView(task.Milestone!.Topic!, ct);
        return await db.TaskFeedbacks.AsNoTracking().Where(x => x.TaskId == taskId).OrderBy(x => x.CreatedAt)
            .Select(x => new TaskFeedbackDto { Id=x.Id, TaskId=x.TaskId, AuthorId=x.AuthorId, Content=x.Content, CreatedAt=x.CreatedAt }).ToListAsync(ct);
    }

    private async Task<ProjectTask> LoadTask(Guid id, CancellationToken ct) => await db.ProjectTasks.Include(x => x.Milestone!).ThenInclude(x => x.Topic!).Include(x => x.Assignees).ThenInclude(x => x.Student).FirstOrDefaultAsync(x => x.Id == id, ct) ?? throw new KeyNotFoundException("Task not found.");
    private void EnsureSupervisor(Topic topic) { if (!IsAdmin && topic.SupervisorId != UserId) throw new UnauthorizedAccessException("Only the assigned supervisor or Admin may perform this action."); }
    private async Task EnsureCanView(Topic topic, CancellationToken ct) { if (IsAdmin || topic.SupervisorId == UserId) return; if (await IsApprovedMember(topic.Id, UserId, ct)) return; throw new UnauthorizedAccessException("You are not an approved member of this project."); }
    private async Task<bool> IsApprovedMember(Guid topicId, Guid studentId, CancellationToken ct) => await db.TopicRegistrations.AnyAsync(x => x.TopicId == topicId && x.StudentId == studentId && x.Status == RegistrationStatus.Approved, ct);
    private async Task EnsureApprovedMembers(Guid topicId, List<Guid> ids, CancellationToken ct) { if (ids.Count == 0 || (await db.TopicRegistrations.Where(x => x.TopicId == topicId && x.Status == RegistrationStatus.Approved && ids.Contains(x.StudentId)).Select(x => x.StudentId).Distinct().CountAsync(ct)) != ids.Distinct().Count()) throw new ArgumentException("Every assignee must be an approved student registered for this topic."); }
    private void EnsureAssigned(ProjectTask task) { if (!task.Assignees.Any(x => x.StudentId == UserId)) throw new UnauthorizedAccessException("Only an assigned member may update this task."); }
    private bool CanSeeTask(ProjectTask task) => IsAdmin || task.Milestone?.Topic?.SupervisorId == UserId || task.Assignees.Any(x => x.StudentId == UserId);
    private static decimal CalculateWeightedProgress(IEnumerable<ProjectTask> tasks)
    {
        var items = tasks.ToList();
        if (items.Count == 0) return 0m;
        var totalWeight = items.Sum(t => t.Weight ?? 1m);
        if (totalWeight <= 0) return 0m;
        var weightedTotal = items.Sum(t => t.CompletionPercent * (t.Weight ?? 1m));
        return Math.Round(weightedTotal / totalWeight, 1, MidpointRounding.AwayFromZero);
    }

    private void ValidateTaskInput(string title, DateTimeOffset deadline, List<TaskAssigneeRequest> assignees)
    {
        if (string.IsNullOrWhiteSpace(title) || title.Length > 250)
            throw new ArgumentException("Task title is required and must not exceed 250 characters.");
        if (deadline <= clock.GetUtcNow())
            throw new ArgumentException("Deadline must be in the future.");
        if (assignees is null || assignees.Count != 1 || !assignees[0].IsMainAssignee)
            throw new ArgumentException("Each task must have exactly one assigned member, marked as the primary assignee.");
    }
    private void AddHistory(Guid taskId, string action, string? oldValue, string? newValue) => db.ProgressHistories.Add(new ProgressHistory { TaskId=taskId, ActorId=UserId, Action=action, PreviousValue=oldValue, NewValue=newValue });
    private async Task SaveWithConcurrency(CancellationToken ct) { try { await db.SaveChangesAsync(ct); } catch (DbUpdateConcurrencyException) { throw new InvalidOperationException("This task was changed by another user. Reload the task and retry your update."); } }
    private async Task RecalculateMilestone(Guid milestoneId, CancellationToken ct) { var m = await db.Milestones.Include(x => x.Tasks).FirstAsync(x => x.Id == milestoneId, ct); m.Status = m.Tasks.Count > 0 && m.Tasks.All(x => x.Status == ProgressTaskStatus.Completed) ? MilestoneProgressStatus.Completed : m.Tasks.Any(x => x.Status != ProgressTaskStatus.ToDo) ? MilestoneProgressStatus.InProgress : MilestoneProgressStatus.Planned; await db.SaveChangesAsync(ct); }
    private TaskDto Map(ProjectTask t) => new() { Id=t.Id, MilestoneId=t.MilestoneId, Title=t.Title, Description=t.Description, Deadline=t.Deadline, Weight=t.Weight, Status=t.Status, IsOverdue=t.Deadline <= clock.GetUtcNow() && t.Status != ProgressTaskStatus.Completed, CompletionPercent=t.CompletionPercent, Result=t.Result, EvidenceUrl=t.EvidenceUrl, BlockedReason=t.BlockedReason, UncompleteReason=t.UncompleteReason, RowVersion=Convert.ToBase64String(t.RowVersion), Assignees=t.Assignees.Select(a => new TaskAssigneeDto { StudentId=a.StudentId, StudentName=a.Student?.FullName ?? string.Empty, IsMainAssignee=a.IsMainAssignee }).ToList() };
    private static TaskFeedbackDto Map(TaskFeedback f) => new() { Id=f.Id, TaskId=f.TaskId, AuthorId=f.AuthorId, Content=f.Content, CreatedAt=f.CreatedAt };
}
