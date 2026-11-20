using Microsoft.EntityFrameworkCore;
using StudentProjectManagement.Application.Common;
using StudentProjectManagement.Application.Common.Interfaces;
using StudentProjectManagement.Application.Progress.DTOs;
using StudentProjectManagement.Application.Progress.Interfaces;
using StudentProjectManagement.Domain.Entities;
using StudentProjectManagement.Domain.Enums;
using StudentProjectManagement.Infrastructure.Persistence;

namespace StudentProjectManagement.Infrastructure.Progress;

public sealed class ProgressService : ProgressServiceBase, IProgressService
{
    private static readonly TimeSpan DueSoonWindow = TimeSpan.FromDays(3);

    public ProgressService(
        ApplicationDbContext context,
        ICurrentUserService currentUserService,
        IProjectAccessService accessService,
        IProgressNotifier notifier,
        TimeProvider timeProvider)
        : base(context, currentUserService, accessService, notifier, timeProvider)
    {
    }

    // BR-PRO-12, BR-PRO-13
    public async Task<ProjectProgressDto> GetProjectProgressAsync(
        Guid projectId,
        CancellationToken cancellationToken = default)
    {
        var access = await Access.EnsureCanViewAsync(projectId, cancellationToken);
        var now = Now;

        var milestones = await Context.Milestones
            .AsNoTracking()
            .Where(m => m.TopicId == projectId)
            .OrderBy(m => m.Deadline)
            .ToListAsync(cancellationToken);

        var milestoneIds = milestones.Select(m => m.Id).ToList();

        var tasks = await Context.ProjectTasks
            .AsNoTracking()
            .Include(t => t.Assignees).ThenInclude(a => a.Student)
            .Where(t => milestoneIds.Contains(t.MilestoneId))
            .ToListAsync(cancellationToken);

        var milestoneItems = milestones.Select(m =>
        {
            var milestoneTasks = tasks.Where(t => t.MilestoneId == m.Id).ToList();
            return new MilestoneProgressDto
            {
                MilestoneId = m.Id,
                Title = m.Title,
                Deadline = m.Deadline,
                Status = m.Status,
                IsOverdue = ProgressMapper.IsMilestoneOverdue(m, now),
                ProgressPercent = ProgressMapper.CalculateProgress(milestoneTasks),
                TotalTasks = milestoneTasks.Count,
                CompletedTasks = milestoneTasks.Count(t => t.Status == ProjectTaskStatus.Completed)
            };
        }).ToList();

        var members = new List<MemberProgressDto>();
        var overdueList = new List<TaskSummaryDto>();
        var dueSoonList = new List<TaskSummaryDto>();

        if (access.CanSeeDetail)
        {
            var users = await Context.Users
                .AsNoTracking()
                .Where(u => access.MemberIds.Contains(u.Id))
                .ToDictionaryAsync(u => u.Id, u => u.FullName, cancellationToken);

            members = access.MemberIds.Select(memberId =>
            {
                var memberTasks = tasks.Where(t => t.Assignees.Any(a => a.StudentId == memberId)).ToList();
                return new MemberProgressDto
                {
                    StudentId = memberId,
                    StudentName = users.TryGetValue(memberId, out var memberName) ? memberName : string.Empty,
                    IsLeader = memberId == access.GroupLeaderId,
                    AssignedTasks = memberTasks.Count,
                    CompletedTasks = memberTasks.Count(t => t.Status == ProjectTaskStatus.Completed),
                    OverdueTasks = memberTasks.Count(t => ProgressMapper.IsTaskOverdue(t, now)),
                    ProgressPercent = ProgressMapper.CalculateProgress(memberTasks)
                };
            }).ToList();

            overdueList = tasks
                .Where(t => ProgressMapper.IsTaskOverdue(t, now))
                .OrderBy(t => t.Deadline)
                .Select(ToSummary)
                .ToList();

            dueSoonList = tasks
                .Where(t => t.Status != ProjectTaskStatus.Completed && t.Deadline > now && t.Deadline <= now.Add(DueSoonWindow))
                .OrderBy(t => t.Deadline)
                .Select(ToSummary)
                .ToList();
        }

        return new ProjectProgressDto
        {
            ProjectId = projectId,
            TopicTitle = access.TopicTitle,
            TopicStatus = access.TopicStatus,
            SupervisorId = access.SupervisorId,
            GroupLeaderId = access.GroupLeaderId,
            YourRole = access.Role.ToString(),
            OverallProgressPercent = ProgressMapper.CalculateProgress(tasks),
            TotalTasks = tasks.Count,
            CompletedTasks = tasks.Count(t => t.Status == ProjectTaskStatus.Completed),
            OverdueTasks = tasks.Count(t => ProgressMapper.IsTaskOverdue(t, now)),
            Milestones = milestoneItems,
            Members = members,
            OverdueTaskList = overdueList,
            DueSoonTaskList = dueSoonList
        };
    }

    // BR-PRO-11
    public async Task<PagedResult<ProgressHistoryDto>> GetProgressHistoryAsync(
        Guid projectId,
        Guid? taskId,
        int pageIndex,
        int pageSize,
        CancellationToken cancellationToken = default)
    {
        await Access.EnsureCanViewAsync(projectId, cancellationToken);

        pageIndex = Math.Max(pageIndex, 1);
        pageSize = Math.Clamp(pageSize, 1, 100);

        var query = Context.ProgressHistories
            .AsNoTracking()
            .Where(h => h.TopicId == projectId);

        if (taskId.HasValue)
        {
            query = query.Where(h => h.TaskId == taskId.Value);
        }

        var totalCount = await query.CountAsync(cancellationToken);

        var items = await query
            .Include(h => h.Actor)
            .OrderByDescending(h => h.CreatedAt)
            .ThenByDescending(h => h.Id)
            .Skip((pageIndex - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync(cancellationToken);

        return new PagedResult<ProgressHistoryDto>
        {
            Items = items.Select(h => new ProgressHistoryDto
            {
                Id = h.Id,
                MilestoneId = h.MilestoneId,
                TaskId = h.TaskId,
                Action = h.Action,
                ActorId = h.ActorId,
                ActorName = h.Actor?.FullName ?? string.Empty,
                PreviousStatus = h.PreviousStatus,
                NewStatus = h.NewStatus,
                PreviousProgress = h.PreviousProgress,
                NewProgress = h.NewProgress,
                PreviousDeadline = h.PreviousDeadline,
                NewDeadline = h.NewDeadline,
                Content = h.Content,
                CreatedAt = h.CreatedAt
            }).ToList(),
            TotalCount = totalCount,
            PageIndex = pageIndex,
            PageSize = pageSize
        };
    }

    private static TaskSummaryDto ToSummary(ProjectTask task) => new()
    {
        TaskId = task.Id,
        MilestoneId = task.MilestoneId,
        Title = task.Title,
        Deadline = task.Deadline,
        Status = task.Status,
        ProgressPercent = task.ProgressPercent,
        AssigneeNames = task.Assignees.Select(a => a.Student?.FullName ?? string.Empty).ToList()
    };
}
