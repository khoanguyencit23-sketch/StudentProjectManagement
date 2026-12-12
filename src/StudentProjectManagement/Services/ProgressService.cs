using Microsoft.EntityFrameworkCore;
using StudentProjectManagement.Data;
using StudentProjectManagement.DTOs.Progress;
using StudentProjectManagement.Models;
using ProgressTaskStatus = StudentProjectManagement.Models.TaskStatus;
using StudentProjectManagement.Services.Interfaces;

namespace StudentProjectManagement.Services;

/// <summary>
/// Progress Management application service. Approved TopicRegistrations identify the
/// project, while GroupId/GroupMembers identify every active member of group-based
/// projects. Legacy individual registrations remain supported for existing records.
/// </summary>
public sealed class ProgressService : IProgressService
{
    private readonly ApplicationDbContext db;
    private readonly ICurrentUserService current;
    private readonly TimeProvider clock;

    private Guid UserId => current.UserId ?? throw new UnauthorizedAccessException("Authenticated user is required.");
    private bool IsStudent => string.Equals(current.Role, "Student", StringComparison.OrdinalIgnoreCase);
    private bool IsLecturer => string.Equals(current.Role, "Lecturer", StringComparison.OrdinalIgnoreCase);

    public ProgressService(ApplicationDbContext db, ICurrentUserService current, TimeProvider clock)
    {
        this.db = db;
        this.current = current;
        this.clock = clock;
    }

    public async Task ConfirmMilestoneAsync(Guid milestoneId, CancellationToken ct)
    {
        var milestone = await db.Milestones
            .Include(x => x.Topic)
            .Include(x => x.Tasks)
            .FirstOrDefaultAsync(x => x.Id == milestoneId, ct)
            ?? throw new KeyNotFoundException("Milestone not found.");

        EnsureSupervisor(milestone.Topic!);
        if (milestone.Tasks.Count == 0 || milestone.Tasks.Any(x => x.Status != ProgressTaskStatus.Completed))
            throw new InvalidOperationException("A milestone can be completed only when all its tasks are completed.");
        if (milestone.Status == MilestoneProgressStatus.Completed)
            return;

        var previousStatus = milestone.Status;
        milestone.Status = MilestoneProgressStatus.Completed;
        AddMilestoneHistory(milestone.Id, "MilestoneCompleted", previousStatus.ToString(), MilestoneProgressStatus.Completed.ToString());
        await db.SaveChangesAsync(ct);
    }

    /// <summary>Creates an unassigned task. Members select it through SelectTaskAsync.</summary>
    public async Task<TaskDto> CreateTaskAsync(Guid milestoneId, CreateTaskRequest request, CancellationToken ct)
    {
        var milestone = await db.Milestones.Include(x => x.Topic)
            .FirstOrDefaultAsync(x => x.Id == milestoneId, ct)
            ?? throw new KeyNotFoundException("Milestone not found.");

        await EnsureGroupLeaderAsync(milestone.Topic!, ct);
        ValidateTaskInput(request.Title, request.Deadline);

        var task = new ProjectTask
        {
            MilestoneId = milestoneId,
            Title = request.Title.Trim(),
            Description = request.Description?.Trim(),
            Deadline = request.Deadline.ToUniversalTime(),
            Status = ProgressTaskStatus.ToDo,
            CompletionPercent = 0
        };

        db.ProjectTasks.Add(task);
        AddTaskHistory(task.Id, "TaskCreated", null, $"{task.Title}|{task.Description}|{task.Deadline:O}");
        await db.SaveChangesAsync(ct);
        await RefreshMilestoneStatusAsync(milestoneId, ct);
        return Map(task);
    }

    public async Task<IReadOnlyList<TaskDto>> GetTasksAsync(Guid milestoneId, CancellationToken ct)
    {
        var milestone = await db.Milestones.Include(x => x.Topic)
            .FirstOrDefaultAsync(x => x.Id == milestoneId, ct)
            ?? throw new KeyNotFoundException("Milestone not found.");
        await EnsureCanViewAsync(milestone.Topic!, ct);

        var tasks = await db.ProjectTasks
            .Include(x => x.Assignees).ThenInclude(x => x.Student)
            .Where(x => x.MilestoneId == milestoneId)
            .OrderBy(x => x.Deadline)
            .ToListAsync(ct);
        return tasks.Select(Map).ToList();
    }

    public async Task<TaskDto> UpdateTaskAsync(Guid taskId, UpdateTaskRequest request, CancellationToken ct)
    {
        var task = await LoadTask(taskId, ct);
        await EnsureProgressManagerAsync(task.Milestone!.Topic!, ct);
        ValidateTaskInput(request.Title, request.Deadline);

        db.Entry(task).Property(x => x.RowVersion).OriginalValue = ParseRowVersion(request.RowVersion);
        var previous = $"{task.Title}|{task.Description}|{task.Deadline:O}";
        task.Title = request.Title.Trim();
        task.Description = request.Description?.Trim();
        task.Deadline = request.Deadline.ToUniversalTime();

        AddTaskHistory(task.Id, "TaskUpdated", previous, $"{task.Title}|{task.Description}|{task.Deadline:O}");
        await SaveWithConcurrencyAsync(ct);
        return Map(task);
    }

    /// <summary>Member self-selects a task that is currently unassigned.</summary>
    public async Task<TaskDto> SelectTaskAsync(Guid taskId, SelectTaskRequest request, CancellationToken ct)
    {
        if (!IsStudent)
            throw new UnauthorizedAccessException("Only a student project member may select a task.");

        var task = await LoadTask(taskId, ct);
        await EnsureApprovedMemberAsync(task.Milestone!.TopicId, UserId, ct);

        if (task.Assignees.Count > 0 || await db.TaskAssignees.AnyAsync(x => x.TaskId == task.Id, ct))
            throw new InvalidOperationException("This task has already been selected by another member.");
        if (task.Status != ProgressTaskStatus.ToDo)
            throw new InvalidOperationException("Only an unassigned ToDo task can be selected.");

        var expectedVersion = ParseRowVersion(request.RowVersion);
        // SQL Server generates and checks rowversion values. EF InMemory does not
        // emulate SQL Server rowversion generation, so the concurrency token must
        // only be applied when using a relational provider. Production concurrency
        // protection remains enforced by the database rowversion + unique index.
        if (db.Database.IsRelational())
            db.Entry(task).Property(x => x.RowVersion).OriginalValue = expectedVersion;

        // Keep the task transition, assignee insert, and audit history in one
        // SaveChanges call. For relational providers EF Core creates the required
        // implicit transaction automatically. This is important because the app
        // enables SQL Server EnableRetryOnFailure(): a manually opened transaction
        // outside CreateExecutionStrategy() is rejected by SqlServerRetryingExecutionStrategy.
        // The task rowversion and the filtered unique index on TaskId still protect
        // against two members selecting the same task concurrently.
        task.Status = ProgressTaskStatus.InProgress;
        try
        {
            var student = await db.Users.FirstAsync(x => x.Id == UserId, ct);
            // Add through DbSet so EF explicitly persists the dependent row. EF's
            // implicit SaveChanges transaction makes all three writes atomic.
            db.TaskAssignees.Add(new TaskAssignee
            {
                TaskId = task.Id,
                StudentId = UserId,
                Student = student,
                IsMainAssignee = true
            });
            AddTaskHistory(task.Id, "TaskSelected", null, UserId.ToString());
            await SaveWithConcurrencyAsync(ct);
        }
        catch (InvalidOperationException ex) when (ex.Message.Contains("another user", StringComparison.OrdinalIgnoreCase))
        {
            throw new InvalidOperationException("This task was selected or changed by another member. Refresh the task list and choose another task.");
        }
        catch (DbUpdateException ex) when (db.Database.IsRelational())
        {
            // On SQL Server, the filtered unique index on TaskId is the final guard
            // against two members selecting the same task concurrently. EF rolls
            // back the implicit SaveChanges transaction if either write fails.
            throw new InvalidOperationException("This task has already been selected by another member. Refresh the task list.", ex);
        }

        await RefreshMilestoneStatusAsync(task.MilestoneId, ct);
        return Map(task);
    }

    /// <summary>Supervisor changes a task's single assignee.</summary>
    public async Task<TaskDto> ReassignTaskAsync(Guid taskId, ReassignTaskRequest request, CancellationToken ct)
    {
        var task = await LoadTask(taskId, ct);
        await EnsureProgressManagerAsync(task.Milestone!.Topic!, ct);
        if (task.Status == ProgressTaskStatus.Completed)
            throw new InvalidOperationException("A completed task cannot be reassigned. Mark it Uncomplete first if further work is required.");
        if (request.StudentId == Guid.Empty)
            throw new ArgumentException("A valid student must be selected.");
        if (!await IsApprovedMemberAsync(task.Milestone.TopicId, request.StudentId, ct))
            throw new ArgumentException("The selected assignee is not an approved member of this project.");

        var expectedVersion = ParseRowVersion(request.RowVersion);
        db.Entry(task).Property(x => x.RowVersion).OriginalValue = expectedVersion;
        var existingAssignee = task.Assignees.SingleOrDefault();
        var previousAssignee = existingAssignee?.StudentId;
        if (previousAssignee == request.StudentId)
            return Map(task);

        var previousStatus = task.Status;
        var newStudent = await db.Users.FirstAsync(x => x.Id == request.StudentId, ct);

        if (existingAssignee is null)
        {
            task.Assignees.Add(new TaskAssignee { TaskId = task.Id, StudentId = request.StudentId, Student = newStudent, IsMainAssignee = true });
        }
        else
        {
            // Update the existing assignment row so the filtered unique index remains atomic.
            existingAssignee.StudentId = request.StudentId;
            existingAssignee.Student = newStudent;
        }
        if (task.Status == ProgressTaskStatus.ToDo)
            task.Status = ProgressTaskStatus.InProgress;
        // Force a parent-row update so SQL rowversion protects reassignment too.
        db.Entry(task).Property(x => x.Status).IsModified = true;

        AddTaskHistory(task.Id, "TaskReassigned", previousAssignee?.ToString(), request.StudentId.ToString());
        if (previousStatus != task.Status)
            AddTaskHistory(task.Id, "TaskStatusChanged", previousStatus.ToString(), task.Status.ToString());
        await SaveWithConcurrencyAsync(ct);
        if (previousStatus != task.Status)
            await RefreshMilestoneStatusAsync(task.MilestoneId, ct);
        return Map(task);
    }

    public async Task<TaskDto> UpdateProgressAsync(Guid taskId, UpdateTaskProgressRequest request, CancellationToken ct)
    {
        var task = await LoadTask(taskId, ct);
        await EnsureApprovedMemberAsync(task.Milestone!.TopicId, UserId, ct);
        EnsureAssigned(task);

        if (task.Status == ProgressTaskStatus.Completed)
            throw new InvalidOperationException("A completed task cannot be edited by its assignee. Ask the Supervisor to mark it Uncomplete if further work is required.");
        if (task.Status == ProgressTaskStatus.Uncomplete)
            throw new InvalidOperationException("An Uncomplete task can only be recovered by marking it Completed.");
        if (task.Status == ProgressTaskStatus.Blocked && request.Status != ProgressTaskStatus.Blocked)
            throw new InvalidOperationException("A Blocked task can only return to InProgress after Supervisor approval.");
        if (request.Status is not (ProgressTaskStatus.InProgress or ProgressTaskStatus.Blocked))
            throw new ArgumentException("Members may update a task to InProgress or Blocked. Completed and Uncomplete are handled by separate actions.");
        if (request.CompletionPercent is < 0 or > 100)
            throw new ArgumentException("CompletionPercent must be between 0 and 100.");
        var expectedVersion = ParseRowVersion(request.RowVersion);
        if (request.Status == ProgressTaskStatus.Blocked && string.IsNullOrWhiteSpace(request.BlockedReason))
            throw new ArgumentException("A reason is required when blocking a task.");

        db.Entry(task).Property(x => x.RowVersion).OriginalValue = expectedVersion;
        var old = $"{task.Status}|{task.CompletionPercent}|{task.Result}|{task.EvidenceUrl}|{task.BlockedReason}";
        task.Status = request.Status;
        task.CompletionPercent = request.CompletionPercent;
        task.Result = request.Result?.Trim();
        task.EvidenceUrl = request.EvidenceUrl?.Trim();
        task.BlockedReason = request.Status == ProgressTaskStatus.Blocked ? request.BlockedReason?.Trim() : null;

        AddTaskHistory(task.Id, "ProgressUpdated", old, $"{task.Status}|{task.CompletionPercent}|{task.Result}|{task.EvidenceUrl}|{task.BlockedReason}");
        await SaveWithConcurrencyAsync(ct);
        await RefreshMilestoneStatusAsync(task.MilestoneId, ct);
        return Map(task);
    }

    /// <summary>Assigned student marks the work complete directly, including recovery from Uncomplete.</summary>
    public async Task<TaskDto> CompleteTaskAsync(Guid taskId, TaskCompletionRequest request, CancellationToken ct)
    {
        var task = await LoadTask(taskId, ct);
        await EnsureApprovedMemberAsync(task.Milestone!.TopicId, UserId, ct);
        EnsureAssigned(task);
        if (task.Status == ProgressTaskStatus.Completed)
            throw new InvalidOperationException("This task is already completed.");
        if (task.Status is not (ProgressTaskStatus.InProgress or ProgressTaskStatus.Uncomplete))
            throw new InvalidOperationException("Only an assigned task in progress or uncomplete can be marked Completed. A Blocked task must first be released by the Supervisor.");

        db.Entry(task).Property(x => x.RowVersion).OriginalValue = ParseRowVersion(request.RowVersion);
        var previous = $"{task.Status}|{task.CompletionPercent}|{task.UncompleteReason}|{task.BlockedReason}";
        task.Status = ProgressTaskStatus.Completed;
        task.CompletionPercent = 100;
        task.UncompleteReason = null;
        task.BlockedReason = null;
        AddTaskHistory(task.Id, "TaskCompleted", previous, $"{task.Status}|100|RecoveredOrCompletedBy:{UserId}");

        await SaveWithConcurrencyAsync(ct);
        await RefreshMilestoneStatusAsync(task.MilestoneId, ct);
        return Map(task);
    }

    /// <summary>Supervisor records an Uncomplete decision and its reason. History is retained.</summary>
    public async Task<TaskDto> MarkTaskUncompleteAsync(Guid taskId, UncompleteTaskRequest request, CancellationToken ct)
    {
        var task = await LoadTask(taskId, ct);
        await EnsureProgressManagerAsync(task.Milestone!.Topic!, ct);
        if (task.Assignees.Count != 1)
            throw new InvalidOperationException("An Uncomplete task must have exactly one assigned member.");
        if (string.IsNullOrWhiteSpace(request.Reason))
            throw new ArgumentException("A reason is required when marking a task Uncomplete.");
        if (task.Status == ProgressTaskStatus.Uncomplete)
            throw new InvalidOperationException("This task is already Uncomplete.");

        db.Entry(task).Property(x => x.RowVersion).OriginalValue = ParseRowVersion(request.RowVersion);
        var old = $"{task.Status}|{task.CompletionPercent}";
        task.Status = ProgressTaskStatus.Uncomplete;
        task.UncompleteReason = request.Reason.Trim();
        AddTaskHistory(task.Id, "TaskUncomplete", old,
            $"{task.Status}|Assignee:{task.Assignees.Single().StudentId}|Reason:{task.UncompleteReason}");

        await SaveWithConcurrencyAsync(ct);
        await RefreshMilestoneStatusAsync(task.MilestoneId, ct);
        return Map(task);
    }

    /// <summary>The assigned Supervisor or Group Leader can approve a Blocked task to resume.</summary>
    public async Task<TaskDto> UnblockTaskAsync(Guid taskId, UnblockTaskRequest request, CancellationToken ct)
    {
        var task = await LoadTask(taskId, ct);
        await EnsureProgressManagerAsync(task.Milestone!.Topic!, ct);
        if (task.Status != ProgressTaskStatus.Blocked)
            throw new InvalidOperationException("Only a Blocked task can be returned to InProgress.");

        db.Entry(task).Property(x => x.RowVersion).OriginalValue = ParseRowVersion(request.RowVersion);
        var previous = $"{task.Status}|{task.BlockedReason}";
        task.Status = ProgressTaskStatus.InProgress;
        task.BlockedReason = null;
        AddTaskHistory(task.Id, "TaskUnblocked", previous, task.Status.ToString());
        await SaveWithConcurrencyAsync(ct);
        await RefreshMilestoneStatusAsync(task.MilestoneId, ct);
        return Map(task);
    }

    public async Task<ProjectProgressDto> GetProgressAsync(Guid topicId, CancellationToken ct)
    {
        var topic = await db.Topics.FirstOrDefaultAsync(x => x.Id == topicId, ct)
            ?? throw new KeyNotFoundException("Project/topic not found.");
        await EnsureCanViewAsync(topic, ct);

        var milestones = await db.Milestones
            .Where(x => x.TopicId == topicId)
            .Include(x => x.Tasks).ThenInclude(x => x.Assignees).ThenInclude(x => x.Student)
            .OrderBy(x => x.Deadline)
            .ToListAsync(ct);

        var allTasks = milestones.SelectMany(x => x.Tasks).ToList();
        var mappedMilestones = milestones.Select(m => new MilestoneProgressDto
        {
            Id = m.Id,
            Title = m.Title,
            Status = m.Status,
            Tasks = m.Tasks.Select(Map).ToList()
        }).ToList();
        foreach (var milestone in mappedMilestones)
            milestone.CompletionPercent = milestone.Tasks.Count == 0 ? 0 : Math.Round(milestone.Tasks.Average(x => x.CompletionPercent), 1);

        var registrations = await GetApprovedMembersAsync(topicId, ct);
        var members = BuildMemberProgress(registrations, allTasks);
        var uncompleteCount = allTasks.Count(x => x.Status == ProgressTaskStatus.Uncomplete);

        return new ProjectProgressDto
        {
            TopicId = topicId,
            TopicTitle = topic.Title,
            TotalTasks = allTasks.Count,
            CompletedTasks = allTasks.Count(x => x.Status == ProgressTaskStatus.Completed),
            UncompleteTasks = uncompleteCount,
            OverdueTasks = allTasks.Count(IsOverdue),
            GroupCompletionScore = Math.Max(0, 100 - uncompleteCount),
            CompletionPercent = allTasks.Count == 0 ? 0 : Math.Round(allTasks.Average(x => x.CompletionPercent), 1),
            // A normal member sees the group dashboard but only their own individual progress.
            Members = IsStudent ? members.Where(x => x.StudentId == UserId).ToList() : members,
            Milestones = mappedMilestones
        };
    }

    public async Task<IReadOnlyList<ProgressHistoryDto>> GetHistoryAsync(Guid topicId, CancellationToken ct)
    {
        var topic = await db.Topics.FirstOrDefaultAsync(x => x.Id == topicId, ct)
            ?? throw new KeyNotFoundException("Project/topic not found.");
        await EnsureCanViewAsync(topic, ct);

        // Ignore principal soft-delete filters so history remains accessible even after
        // a Task or Milestone is archived/soft-deleted; hide only deleted history rows.
        return await db.ProgressHistories.IgnoreQueryFilters().AsNoTracking()
            .Where(x => !x.IsDeleted &&
                        ((x.TaskId != null && x.Task!.Milestone!.TopicId == topicId) ||
                         (x.MilestoneId != null && x.Milestone!.TopicId == topicId)))
            .OrderByDescending(x => x.CreatedAt)
            .Select(x => new ProgressHistoryDto
            {
                Id = x.Id,
                TaskId = x.TaskId,
                MilestoneId = x.MilestoneId,
                ActorId = x.ActorId,
                ActorName = db.Users.Where(user => user.Id == x.ActorId).Select(user => user.FullName).FirstOrDefault() ?? string.Empty,
                Action = x.Action,
                PreviousValue = x.PreviousValue,
                NewValue = x.NewValue,
                CreatedAt = x.CreatedAt
            })
            .ToListAsync(ct);
    }

    public async Task<IReadOnlyList<MemberProgressDto>> GetMembersProgressAsync(Guid topicId, CancellationToken ct)
    {
        var topic = await db.Topics.FirstOrDefaultAsync(x => x.Id == topicId, ct)
            ?? throw new KeyNotFoundException("Project/topic not found.");
        await EnsureProgressManagerAsync(topic, ct);

        var registrations = await GetApprovedMembersAsync(topicId, ct);
        var tasks = await db.ProjectTasks.Include(x => x.Assignees)
            .Where(x => x.Milestone!.TopicId == topicId).ToListAsync(ct);
        return BuildMemberProgress(registrations, tasks);
    }

    public async Task<IReadOnlyList<TaskDto>> GetOverdueTasksAsync(Guid topicId, CancellationToken ct)
    {
        var topic = await db.Topics.FirstOrDefaultAsync(x => x.Id == topicId, ct)
            ?? throw new KeyNotFoundException("Project/topic not found.");
        await EnsureCanViewAsync(topic, ct);

        var now = clock.GetUtcNow();
        var tasks = await db.ProjectTasks.Include(x => x.Assignees).ThenInclude(x => x.Student)
            .Where(x => x.Milestone!.TopicId == topicId && x.Deadline < now && x.Status != ProgressTaskStatus.Completed)
            .OrderBy(x => x.Deadline)
            .ToListAsync(ct);
        return tasks.Select(Map).ToList();
    }

    public async Task<IReadOnlyList<MemberContributionDto>> GetContributionsAsync(Guid topicId, bool ownOnly, CancellationToken ct)
    {
        var topic = await db.Topics.FirstOrDefaultAsync(x => x.Id == topicId, ct)
            ?? throw new KeyNotFoundException("Project/topic not found.");
        await EnsureCanViewAsync(topic, ct);
        if (!ownOnly)
            await EnsureProgressManagerAsync(topic, ct);

        var members = await GetApprovedMembersAsync(topicId, ct);
        var tasks = await db.ProjectTasks.Include(x => x.Assignees)
            .Where(x => x.Milestone!.TopicId == topicId).ToListAsync(ct);
        var baseContribution = members.Count == 0 ? 0m : Math.Round(100m / members.Count, 2, MidpointRounding.AwayFromZero);

        var result = members.Select(member => new MemberContributionDto
        {
            StudentId = member.StudentId,
            StudentName = member.FullName,
            BaseContributionPercent = baseContribution,
            UncompleteTaskCount = tasks.Count(task => task.Status == ProgressTaskStatus.Uncomplete && task.Assignees.Any(a => a.StudentId == member.StudentId)),
            IndividualPenaltyPendingConfiguration = tasks.Any(task => task.Status == ProgressTaskStatus.Uncomplete && task.Assignees.Any(a => a.StudentId == member.StudentId))
        });

        if (ownOnly)
            result = result.Where(x => x.StudentId == UserId);
        return result.ToList();
    }

    public async Task<TaskFeedbackDto> AddFeedbackReplyAsync(Guid taskId, CreateFeedbackRequest request, CancellationToken ct)
    {
        var task = await LoadTask(taskId, ct);
        await EnsureApprovedMemberAsync(task.Milestone!.TopicId, UserId, ct);
        EnsureAssigned(task);
        var hasSupervisorFeedback = await db.TaskFeedbacks.AnyAsync(
            x => x.TaskId == taskId && x.AuthorId != UserId, ct);
        if (!hasSupervisorFeedback)
            throw new InvalidOperationException("A member can reply only after the Supervisor has sent feedback for this task.");

        var reply = new TaskFeedback { TaskId = taskId, AuthorId = UserId, Content = request.Content.Trim() };
        db.TaskFeedbacks.Add(reply);
        AddTaskHistory(taskId, "FeedbackReplied", null, reply.Content);
        await db.SaveChangesAsync(ct);
        return Map(reply);
    }

    public async Task<TaskFeedbackDto> AddFeedbackAsync(Guid taskId, CreateFeedbackRequest request, CancellationToken ct)
    {
        var task = await LoadTask(taskId, ct);
        EnsureSupervisor(task.Milestone!.Topic!);
        var feedback = new TaskFeedback { TaskId = taskId, AuthorId = UserId, Content = request.Content.Trim() };
        db.TaskFeedbacks.Add(feedback);
        AddTaskHistory(taskId, "FeedbackSent", null, feedback.Content);
        await db.SaveChangesAsync(ct);
        return Map(feedback);
    }

    public async Task<IReadOnlyList<TaskFeedbackDto>> GetFeedbackAsync(Guid taskId, CancellationToken ct)
    {
        var task = await LoadTask(taskId, ct);
        await EnsureCanViewAsync(task.Milestone!.Topic!, ct);
        return await db.TaskFeedbacks.AsNoTracking()
            .Where(x => x.TaskId == taskId)
            .OrderBy(x => x.CreatedAt)
            .Select(x => new TaskFeedbackDto { Id = x.Id, TaskId = x.TaskId, AuthorId = x.AuthorId, Content = x.Content, CreatedAt = x.CreatedAt })
            .ToListAsync(ct);
    }

    private async Task<ProjectTask> LoadTask(Guid id, CancellationToken ct) =>
        await db.ProjectTasks
            .Include(x => x.Milestone!).ThenInclude(x => x.Topic!)
            .Include(x => x.Assignees).ThenInclude(x => x.Student)
            .FirstOrDefaultAsync(x => x.Id == id, ct)
        ?? throw new KeyNotFoundException("Task not found.");

    private void EnsureSupervisor(Topic topic)
    {
        if (!IsLecturer || topic.SupervisorId != UserId)
            throw new UnauthorizedAccessException("Only the assigned Supervisor may perform this action.");
    }

    private async Task EnsureProgressManagerAsync(Topic topic, CancellationToken ct)
    {
        if (IsLecturer && topic.SupervisorId == UserId)
            return;

        if (await IsGroupLeaderAsync(topic.Id, UserId, ct))
            return;

        throw new UnauthorizedAccessException("Only the assigned Supervisor or Group Leader may manage project progress.");
    }

    private async Task EnsureGroupLeaderAsync(Topic topic, CancellationToken ct)
    {
        if (!await IsGroupLeaderAsync(topic.Id, UserId, ct))
            throw new UnauthorizedAccessException("Only the Group Leader may create tasks for this project.");
    }

    private async Task<bool> IsGroupLeaderAsync(Guid topicId, Guid studentId, CancellationToken ct) =>
        await db.StudentGroups.AnyAsync(g => g.LeaderId == studentId &&
            g.TopicRegistrations.Any(r => r.TopicId == topicId && r.Status == RegistrationStatus.Approved), ct);

    private async Task EnsureCanViewAsync(Topic topic, CancellationToken ct)
    {
        if (IsLecturer)
        {
            if (topic.SupervisorId == UserId)
                return;

            throw new UnauthorizedAccessException("You are not the assigned Supervisor of this project.");
        }

        await EnsureApprovedMemberAsync(topic.Id, UserId, ct);
    }

    private async Task EnsureApprovedMemberAsync(Guid topicId, Guid studentId, CancellationToken ct)
    {
        if (!IsStudent || !await IsApprovedMemberAsync(topicId, studentId, ct))
            throw new UnauthorizedAccessException("You are not an approved member of this project.");
    }

    private Task<bool> IsApprovedMemberAsync(Guid topicId, Guid studentId, CancellationToken ct) =>
        db.TopicRegistrations.AnyAsync(r =>
            r.TopicId == topicId && r.Status == RegistrationStatus.Approved &&
            (r.StudentId == studentId ||
             (r.GroupId != null && db.GroupMembers.Any(m => m.GroupId == r.GroupId && m.StudentId == studentId))), ct);

    private void EnsureAssigned(ProjectTask task)
    {
        if (task.Assignees.Count != 1 || task.Assignees.Single().StudentId != UserId)
            throw new UnauthorizedAccessException("Only the assigned member may update this task.");
    }

    private async Task<List<ProjectMember>> GetApprovedMembersAsync(Guid topicId, CancellationToken ct)
    {
        var registrations = await db.TopicRegistrations.AsNoTracking()
            .Where(r => r.TopicId == topicId && r.Status == RegistrationStatus.Approved)
            .Select(r => new { r.StudentId, r.GroupId })
            .ToListAsync(ct);

        var groupIds = registrations.Where(r => r.GroupId.HasValue).Select(r => r.GroupId!.Value).Distinct().ToList();
        var groupMembers = groupIds.Count == 0
            ? new List<ProjectMember>()
            : await db.GroupMembers.AsNoTracking()
                .Where(m => groupIds.Contains(m.GroupId))
                .Select(m => new ProjectMember(m.StudentId, m.Student!.FullName))
                .ToListAsync(ct);

        var byId = groupMembers.GroupBy(m => m.StudentId).ToDictionary(g => g.Key, g => g.First());
        foreach (var registration in registrations)
        {
            // Backward compatibility for legacy individual registrations or group
            // registrations whose membership rows have not been migrated yet.
            if (!registration.GroupId.HasValue && !byId.ContainsKey(registration.StudentId))
            {
                var user = await db.Users.AsNoTracking().Where(u => u.Id == registration.StudentId)
                    .Select(u => new { u.Id, u.FullName }).FirstOrDefaultAsync(ct);
                if (user is not null) byId[user.Id] = new ProjectMember(user.Id, user.FullName);
            }
            else if (registration.GroupId.HasValue && !groupMembers.Any(m => m.StudentId == registration.StudentId))
            {
                var user = await db.Users.AsNoTracking().Where(u => u.Id == registration.StudentId)
                    .Select(u => new { u.Id, u.FullName }).FirstOrDefaultAsync(ct);
                if (user is not null) byId[user.Id] = new ProjectMember(user.Id, user.FullName);
            }
        }

        return byId.Values.OrderBy(m => m.FullName).ToList();
    }

    private static List<MemberProgressDto> BuildMemberProgress(List<ProjectMember> members, List<ProjectTask> tasks)
    {
        return members.Select(member =>
        {
            var assigned = tasks.Where(task => task.Assignees.Any(a => a.StudentId == member.StudentId)).ToList();
            return new MemberProgressDto
            {
                StudentId = member.StudentId,
                StudentName = member.FullName,
                AssignedTaskCount = assigned.Count,
                CompletedTaskCount = assigned.Count(x => x.Status == ProgressTaskStatus.Completed),
                UncompleteTaskCount = assigned.Count(x => x.Status == ProgressTaskStatus.Uncomplete),
                CompletionPercent = assigned.Count == 0 ? 0 : Math.Round(assigned.Average(x => x.CompletionPercent), 1)
            };
        }).ToList();
    }

    private sealed record ProjectMember(Guid StudentId, string FullName);

    private bool IsOverdue(ProjectTask task) => task.Deadline < clock.GetUtcNow() && task.Status != ProgressTaskStatus.Completed;

    private void ValidateTaskInput(string title, DateTimeOffset deadline)
    {
        if (string.IsNullOrWhiteSpace(title) || title.Length > 250)
            throw new ArgumentException("Task title is required and must not exceed 250 characters.");
        if (deadline <= clock.GetUtcNow())
            throw new ArgumentException("Deadline must be in the future.");
    }

    private static byte[] ParseRowVersion(string rowVersion)
    {
        if (string.IsNullOrWhiteSpace(rowVersion))
            throw new ArgumentException("RowVersion is required for this update.");
        try
        {
            return Convert.FromBase64String(rowVersion);
        }
        catch (FormatException)
        {
            throw new ArgumentException("RowVersion must be a valid Base64 value.");
        }
    }

    private void AddTaskHistory(Guid taskId, string action, string? oldValue, string? newValue) =>
        db.ProgressHistories.Add(new ProgressHistory
        {
            TaskId = taskId,
            ActorId = UserId,
            Action = action,
            PreviousValue = oldValue,
            NewValue = newValue
        });

    private void AddMilestoneHistory(Guid milestoneId, string action, string? oldValue, string? newValue) =>
        db.ProgressHistories.Add(new ProgressHistory
        {
            MilestoneId = milestoneId,
            ActorId = UserId,
            Action = action,
            PreviousValue = oldValue,
            NewValue = newValue
        });

    private async Task SaveWithConcurrencyAsync(CancellationToken ct)
    {
        try
        {
            await db.SaveChangesAsync(ct);
        }
        catch (DbUpdateConcurrencyException)
        {
            throw new InvalidOperationException("This task was changed by another user. Reload the task and retry your update.");
        }
    }

    /// <summary>
    /// Keeps the milestone open until the Supervisor explicitly confirms it. If a task
    /// is reopened after confirmation, the milestone returns to InProgress/Planned.
    /// </summary>
    private async Task RefreshMilestoneStatusAsync(Guid milestoneId, CancellationToken ct)
    {
        var milestone = await db.Milestones.Include(x => x.Tasks).FirstAsync(x => x.Id == milestoneId, ct);
        var previousStatus = milestone.Status;
        if (milestone.Tasks.Any(x => x.Status != ProgressTaskStatus.Completed))
        {
            milestone.Status = milestone.Tasks.Any(x => x.Status != ProgressTaskStatus.ToDo)
                ? MilestoneProgressStatus.InProgress
                : MilestoneProgressStatus.Planned;
        }
        else if (milestone.Status != MilestoneProgressStatus.Completed)
        {
            // All tasks are done, but BR-PRO-04 still requires Supervisor confirmation.
            milestone.Status = MilestoneProgressStatus.InProgress;
        }

        if (previousStatus != milestone.Status)
            AddMilestoneHistory(milestone.Id, "MilestoneStatusChanged", previousStatus.ToString(), milestone.Status.ToString());
        await db.SaveChangesAsync(ct);
    }

    private TaskDto Map(ProjectTask task)
    {
        var isOverdue = IsOverdue(task);
        return new TaskDto
        {
            Id = task.Id,
            MilestoneId = task.MilestoneId,
            Title = task.Title,
            Description = task.Description,
            Deadline = task.Deadline,
            Status = task.Status,
            IsOverdue = isOverdue,
            IsUnassigned = task.Assignees.Count == 0,
            CompletionPercent = task.CompletionPercent,
            Result = task.Result,
            EvidenceUrl = task.EvidenceUrl,
            BlockedReason = task.BlockedReason,
            UncompleteReason = task.UncompleteReason,
            RowVersion = Convert.ToBase64String(task.RowVersion ?? Array.Empty<byte>()),
            Assignees = task.Assignees.Select(a => new TaskAssigneeDto
            {
                StudentId = a.StudentId,
                StudentName = a.Student?.FullName ?? string.Empty,
                IsMainAssignee = true
            }).ToList()
        };
    }

    private static TaskFeedbackDto Map(TaskFeedback feedback) => new()
    {
        Id = feedback.Id,
        TaskId = feedback.TaskId,
        AuthorId = feedback.AuthorId,
        Content = feedback.Content,
        CreatedAt = feedback.CreatedAt
    };
}
