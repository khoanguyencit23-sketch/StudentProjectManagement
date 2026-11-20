using StudentProjectManagement.Domain.Enums;

namespace StudentProjectManagement.Application.Progress.DTOs;

public sealed class ProjectProgressDto
{
    public Guid ProjectId { get; init; }

    public string TopicTitle { get; init; } = string.Empty;

    public TopicStatus TopicStatus { get; init; }

    public Guid SupervisorId { get; init; }

    public Guid? GroupLeaderId { get; init; }

    /// <summary>Vai trò của người đang xem trong dự án: Member, Leader, Supervisor hoặc Admin.</summary>
    public string YourRole { get; init; } = string.Empty;

    /// <summary>Tiến độ tổng thể = Σ(trọng số × % Task) / Σ trọng số của toàn bộ Task.</summary>
    public double OverallProgressPercent { get; init; }

    public int TotalTasks { get; init; }

    public int CompletedTasks { get; init; }

    public int OverdueTasks { get; init; }

    public IReadOnlyCollection<MilestoneProgressDto> Milestones { get; init; } = Array.Empty<MilestoneProgressDto>();

    /// <summary>Chỉ có dữ liệu với Group Leader, Supervisor, Admin (BR-PRO-12).</summary>
    public IReadOnlyCollection<MemberProgressDto> Members { get; init; } = Array.Empty<MemberProgressDto>();

    /// <summary>Task quá hạn chưa Completed. Chỉ có dữ liệu với Group Leader, Supervisor, Admin.</summary>
    public IReadOnlyCollection<TaskSummaryDto> OverdueTaskList { get; init; } = Array.Empty<TaskSummaryDto>();

    /// <summary>Task chưa Completed sẽ đến hạn trong 3 ngày tới. Chỉ có dữ liệu với Group Leader, Supervisor, Admin.</summary>
    public IReadOnlyCollection<TaskSummaryDto> DueSoonTaskList { get; init; } = Array.Empty<TaskSummaryDto>();
}

public sealed class MilestoneProgressDto
{
    public Guid MilestoneId { get; init; }

    public string Title { get; init; } = string.Empty;

    public DateTimeOffset Deadline { get; init; }

    public MilestoneStatus Status { get; init; }

    public bool IsOverdue { get; init; }

    public double ProgressPercent { get; init; }

    public int TotalTasks { get; init; }

    public int CompletedTasks { get; init; }
}

public sealed class MemberProgressDto
{
    public Guid StudentId { get; init; }

    public string StudentName { get; init; } = string.Empty;

    public bool IsLeader { get; init; }

    public int AssignedTasks { get; init; }

    public int CompletedTasks { get; init; }

    public int OverdueTasks { get; init; }

    public double ProgressPercent { get; init; }
}

public sealed class TaskSummaryDto
{
    public Guid TaskId { get; init; }

    public Guid MilestoneId { get; init; }

    public string Title { get; init; } = string.Empty;

    public DateTimeOffset Deadline { get; init; }

    public ProjectTaskStatus Status { get; init; }

    public int ProgressPercent { get; init; }

    public IReadOnlyCollection<string> AssigneeNames { get; init; } = Array.Empty<string>();
}

public sealed class ProgressHistoryDto
{
    public Guid Id { get; init; }

    public Guid? MilestoneId { get; init; }

    public Guid? TaskId { get; init; }

    public ProgressAction Action { get; init; }

    public Guid ActorId { get; init; }

    public string ActorName { get; init; } = string.Empty;

    public string? PreviousStatus { get; init; }

    public string? NewStatus { get; init; }

    public int? PreviousProgress { get; init; }

    public int? NewProgress { get; init; }

    public DateTimeOffset? PreviousDeadline { get; init; }

    public DateTimeOffset? NewDeadline { get; init; }

    public string? Content { get; init; }

    public DateTimeOffset CreatedAt { get; init; }
}
