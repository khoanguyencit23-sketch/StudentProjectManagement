using Microsoft.EntityFrameworkCore;
using StudentProjectManagement.Application.Progress.DTOs;
using StudentProjectManagement.Domain.Entities;
using StudentProjectManagement.Domain.Enums;

namespace StudentProjectManagement.Infrastructure.Progress;

internal static class ProgressMapper
{
    /// <summary>Σ(trọng số × % tiến độ Task) / Σ trọng số Task. Task chưa đặt trọng số mặc định là 1.</summary>
    public static double CalculateProgress(IEnumerable<ProjectTask> tasks)
    {
        var list = tasks.ToList();
        var totalWeight = list.Sum(t => t.Weight);
        if (totalWeight <= 0)
        {
            return 0;
        }

        var weighted = list.Sum(t => (double)t.Weight * t.ProgressPercent);
        return Math.Round(weighted / totalWeight, 1);
    }

    public static bool IsTaskOverdue(ProjectTask task, DateTimeOffset now) =>
        task.Status != ProjectTaskStatus.Completed && now > task.Deadline;

    public static bool IsMilestoneOverdue(Milestone milestone, DateTimeOffset now) =>
        milestone.Status != MilestoneStatus.Completed && now > milestone.Deadline;

    /// <summary>Nạp Task kèm người được giao và nhận xét để map DTO.</summary>
    public static IQueryable<ProjectTask> WithDetails(this IQueryable<ProjectTask> query) =>
        query
            .Include(t => t.Assignees).ThenInclude(a => a.Student)
            .Include(t => t.Feedbacks).ThenInclude(f => f.Author);

    public static ProjectTaskDto MapTask(ProjectTask task, DateTimeOffset now) => new()
    {
        Id = task.Id,
        MilestoneId = task.MilestoneId,
        Title = task.Title,
        Description = task.Description,
        Deadline = task.Deadline,
        Weight = task.Weight,
        Status = task.Status,
        ProgressPercent = task.ProgressPercent,
        IsOverdue = IsTaskOverdue(task, now),
        ResultNote = task.ResultNote,
        EvidenceUrl = task.EvidenceUrl,
        BlockedReason = task.BlockedReason,
        SubmittedForReviewAt = task.SubmittedForReviewAt,
        CompletedAt = task.CompletedAt,
        RowVersion = task.RowVersion,
        Assignees = task.Assignees
            .OrderByDescending(a => a.IsPrimary)
            .ThenBy(a => a.Student?.FullName)
            .Select(a => new TaskAssigneeDto
            {
                StudentId = a.StudentId,
                StudentName = a.Student?.FullName ?? string.Empty,
                IsPrimary = a.IsPrimary
            })
            .ToList(),
        Feedbacks = task.Feedbacks
            .OrderBy(f => f.CreatedAt)
            .Select(MapFeedback)
            .ToList()
    };

    public static TaskFeedbackDto MapFeedback(TaskFeedback feedback) => new()
    {
        Id = feedback.Id,
        TaskId = feedback.TaskId,
        AuthorId = feedback.AuthorId,
        AuthorName = feedback.Author?.FullName ?? string.Empty,
        Kind = feedback.Kind,
        Content = feedback.Content,
        CreatedAt = feedback.CreatedAt
    };

    public static MilestoneDto MapMilestone(Milestone milestone, IReadOnlyCollection<ProjectTask> tasks, DateTimeOffset now) => new()
    {
        Id = milestone.Id,
        ProjectId = milestone.TopicId,
        Title = milestone.Title,
        Description = milestone.Description,
        Deadline = milestone.Deadline,
        Status = milestone.Status,
        IsOverdue = IsMilestoneOverdue(milestone, now),
        ProgressPercent = CalculateProgress(tasks),
        CompletedAt = milestone.CompletedAt,
        RowVersion = milestone.RowVersion,
        Tasks = tasks.OrderBy(t => t.Deadline).Select(t => MapTask(t, now)).ToList()
    };
}
