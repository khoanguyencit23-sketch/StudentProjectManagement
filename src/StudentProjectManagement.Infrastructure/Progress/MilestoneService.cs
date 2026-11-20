using Microsoft.EntityFrameworkCore;
using StudentProjectManagement.Application.Common.Interfaces;
using StudentProjectManagement.Application.Progress.DTOs;
using StudentProjectManagement.Application.Progress.Interfaces;
using StudentProjectManagement.Domain.Entities;
using StudentProjectManagement.Domain.Enums;
using StudentProjectManagement.Infrastructure.Persistence;

namespace StudentProjectManagement.Infrastructure.Progress;

public sealed class MilestoneService : ProgressServiceBase, IMilestoneService
{
    public MilestoneService(
        ApplicationDbContext context,
        ICurrentUserService currentUserService,
        IProjectAccessService accessService,
        IProgressNotifier notifier,
        TimeProvider timeProvider)
        : base(context, currentUserService, accessService, notifier, timeProvider)
    {
    }

    // BR-PRO-03: mọi thành viên của nhóm và Supervisor được xem Milestone cùng Task.
    public async Task<IReadOnlyCollection<MilestoneDto>> GetMilestonesAsync(
        Guid projectId,
        CancellationToken cancellationToken = default)
    {
        await Access.EnsureCanViewAsync(projectId, cancellationToken);

        var milestones = await Context.Milestones
            .AsNoTracking()
            .Where(m => m.TopicId == projectId)
            .OrderBy(m => m.Deadline)
            .ToListAsync(cancellationToken);

        return await BuildDtosAsync(milestones, cancellationToken);
    }

    // BR-PRO-01
    public async Task<MilestoneDto> CreateMilestoneAsync(
        Guid projectId,
        CreateMilestoneRequest request,
        CancellationToken cancellationToken = default)
    {
        var access = await Access.EnsureCanManageAsync(projectId, cancellationToken);
        access.EnsureWritable();

        var now = Now;
        if (request.Deadline <= now)
        {
            throw new ArgumentException("Deadline must be in the future.");
        }

        var milestone = new Milestone
        {
            TopicId = projectId,
            Title = request.Title.Trim(),
            Description = request.Description.Trim(),
            Deadline = request.Deadline.ToUniversalTime(),
            Status = MilestoneStatus.Planned
        };

        Context.Milestones.Add(milestone);
        RecordHistory(
            projectId,
            ProgressAction.MilestoneCreated,
            milestoneId: milestone.Id,
            newStatus: milestone.Status.ToString(),
            newDeadline: milestone.Deadline,
            content: milestone.Title);

        await SaveChangesAsync(cancellationToken);

        await NotifyAsync(projectId, access.MemberIds, "MilestoneCreated",
            $"Milestone '{milestone.Title}' was created.", cancellationToken);

        return await GetSingleAsync(milestone.Id, cancellationToken);
    }

    // BR-PRO-02, EX-PRO-06
    public async Task<MilestoneDto> UpdateMilestoneAsync(
        Guid id,
        UpdateMilestoneRequest request,
        CancellationToken cancellationToken = default)
    {
        var rowVersion = RequireRowVersion(request.RowVersion);
        var milestone = await LoadMilestoneAsync(id, cancellationToken);

        var access = await Access.EnsureCanManageAsync(milestone.TopicId, cancellationToken);
        access.EnsureWritable();

        if (milestone.Status == MilestoneStatus.Completed)
        {
            throw new InvalidOperationException("A completed milestone can no longer be modified.");
        }

        if (request.Status == MilestoneStatus.Completed)
        {
            throw new ArgumentException("Use PATCH /milestones/{id}/completion to complete a milestone.");
        }

        var deadline = request.Deadline.ToUniversalTime();
        var deadlineChanged = deadline != milestone.Deadline;
        if (deadlineChanged && deadline <= Now)
        {
            throw new ArgumentException("Deadline must be in the future.");
        }

        var previousStatus = milestone.Status;
        var previousDeadline = milestone.Deadline;

        UseClientRowVersion(milestone, rowVersion);
        milestone.Title = request.Title.Trim();
        milestone.Description = request.Description.Trim();
        milestone.Deadline = deadline;
        milestone.Status = request.Status;

        RecordHistory(
            milestone.TopicId,
            deadlineChanged ? ProgressAction.MilestoneDeadlineChanged : ProgressAction.MilestoneUpdated,
            milestoneId: milestone.Id,
            previousStatus: previousStatus.ToString(),
            newStatus: milestone.Status.ToString(),
            previousDeadline: previousDeadline,
            newDeadline: deadline,
            content: milestone.Title);

        await SaveChangesAsync(cancellationToken);

        await NotifyAsync(milestone.TopicId, access.MemberIds,
            deadlineChanged ? "MilestoneDeadlineChanged" : "MilestoneUpdated",
            $"Milestone '{milestone.Title}' was updated.", cancellationToken);

        return await GetSingleAsync(milestone.Id, cancellationToken);
    }

    // BR-PRO-04, EX-PRO-07, EX-PRO-08
    public async Task<MilestoneDto> CompleteMilestoneAsync(
        Guid id,
        CompleteMilestoneRequest request,
        CancellationToken cancellationToken = default)
    {
        var rowVersion = RequireRowVersion(request.RowVersion);
        var milestone = await Context.Milestones
            .Include(m => m.Tasks)
            .FirstOrDefaultAsync(m => m.Id == id, cancellationToken)
            ?? throw new KeyNotFoundException($"Milestone with ID '{id}' was not found.");

        var access = await Access.EnsureCanManageAsync(milestone.TopicId, cancellationToken);
        access.EnsureWritable();

        if (milestone.Status == MilestoneStatus.Completed)
        {
            throw new InvalidOperationException("This milestone has already been completed.");
        }

        if (milestone.Tasks.Count == 0)
        {
            throw new InvalidOperationException("A milestone must contain at least one task before it can be completed.");
        }

        var incomplete = milestone.Tasks.Count(t => t.Status != ProjectTaskStatus.Completed);
        if (incomplete > 0)
        {
            throw new InvalidOperationException(
                $"Cannot complete the milestone: {incomplete} task(s) are not Completed yet.");
        }

        var previousStatus = milestone.Status;
        var now = Now;

        UseClientRowVersion(milestone, rowVersion);
        milestone.Status = MilestoneStatus.Completed;
        milestone.CompletedAt = now;
        milestone.CompletedBy = ActorId;

        RecordHistory(
            milestone.TopicId,
            ProgressAction.MilestoneCompleted,
            milestoneId: milestone.Id,
            previousStatus: previousStatus.ToString(),
            newStatus: MilestoneStatus.Completed.ToString(),
            content: request.Note?.Trim());

        await SaveChangesAsync(cancellationToken);

        await NotifyAsync(milestone.TopicId, access.MemberIds, "MilestoneCompleted",
            $"Milestone '{milestone.Title}' was confirmed as completed.", cancellationToken);

        return await GetSingleAsync(milestone.Id, cancellationToken);
    }

    private async Task<Milestone> LoadMilestoneAsync(Guid id, CancellationToken cancellationToken)
    {
        return await Context.Milestones.FirstOrDefaultAsync(m => m.Id == id, cancellationToken)
               ?? throw new KeyNotFoundException($"Milestone with ID '{id}' was not found.");
    }

    private async Task<MilestoneDto> GetSingleAsync(Guid id, CancellationToken cancellationToken)
    {
        var milestone = await Context.Milestones
            .AsNoTracking()
            .FirstAsync(m => m.Id == id, cancellationToken);

        var list = await BuildDtosAsync(new[] { milestone }, cancellationToken);
        return list.First();
    }

    private async Task<IReadOnlyCollection<MilestoneDto>> BuildDtosAsync(
        IReadOnlyCollection<Milestone> milestones,
        CancellationToken cancellationToken)
    {
        var ids = milestones.Select(m => m.Id).ToList();

        var tasks = await Context.ProjectTasks
            .AsNoTracking()
            .WithDetails()
            .Where(t => ids.Contains(t.MilestoneId))
            .ToListAsync(cancellationToken);

        var now = Now;
        return milestones
            .Select(m => ProgressMapper.MapMilestone(
                m,
                tasks.Where(t => t.MilestoneId == m.Id).ToList(),
                now))
            .ToList();
    }
}
