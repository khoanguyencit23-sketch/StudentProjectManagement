using StudentProjectManagement.DTOs.Progress;

namespace StudentProjectManagement.Services.Interfaces;

public interface IProgressService
{
    Task ConfirmMilestoneAsync(Guid milestoneId, CancellationToken ct);
    Task<TaskDto> CreateTaskAsync(Guid milestoneId, CreateTaskRequest request, CancellationToken ct);
    Task<IReadOnlyList<TaskDto>> GetTasksAsync(Guid milestoneId, CancellationToken ct);
    Task<TaskDto> UpdateTaskAsync(Guid taskId, UpdateTaskRequest request, CancellationToken ct);
    Task<TaskDto> SelectTaskAsync(Guid taskId, SelectTaskRequest request, CancellationToken ct);
    Task<TaskDto> ReassignTaskAsync(Guid taskId, ReassignTaskRequest request, CancellationToken ct);
    Task<TaskDto> UpdateProgressAsync(Guid taskId, UpdateTaskProgressRequest request, CancellationToken ct);
    Task<TaskDto> CompleteTaskAsync(Guid taskId, TaskCompletionRequest request, CancellationToken ct);
    Task<TaskDto> MarkTaskUncompleteAsync(Guid taskId, UncompleteTaskRequest request, CancellationToken ct);
    Task<TaskDto> UnblockTaskAsync(Guid taskId, UnblockTaskRequest request, CancellationToken ct);
    Task<ProjectProgressDto> GetProgressAsync(Guid topicId, CancellationToken ct);
    Task<IReadOnlyList<ProgressHistoryDto>> GetHistoryAsync(Guid topicId, CancellationToken ct);
    Task<IReadOnlyList<MemberProgressDto>> GetMembersProgressAsync(Guid topicId, CancellationToken ct);
    Task<IReadOnlyList<TaskDto>> GetOverdueTasksAsync(Guid topicId, CancellationToken ct);
    Task<IReadOnlyList<MemberContributionDto>> GetContributionsAsync(Guid topicId, bool ownOnly, CancellationToken ct);
    Task<TaskFeedbackDto> AddFeedbackReplyAsync(Guid taskId, CreateFeedbackRequest request, CancellationToken ct);
    Task<TaskFeedbackDto> AddFeedbackAsync(Guid taskId, CreateFeedbackRequest request, CancellationToken ct);
    Task<IReadOnlyList<TaskFeedbackDto>> GetFeedbackAsync(Guid taskId, CancellationToken ct);
}
