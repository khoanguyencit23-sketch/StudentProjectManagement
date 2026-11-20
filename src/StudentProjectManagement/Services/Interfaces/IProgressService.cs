using StudentProjectManagement.DTOs.Progress;

namespace StudentProjectManagement.Services.Interfaces;

public interface IProgressService
{
    Task ConfirmMilestoneAsync(Guid milestoneId, CancellationToken ct);
    Task<TaskDto> CreateTaskAsync(Guid milestoneId, CreateTaskRequest request, CancellationToken ct);
    Task<TaskDto> UpdateTaskAsync(Guid taskId, UpdateTaskRequest request, CancellationToken ct);
    Task<TaskDto> UpdateProgressAsync(Guid taskId, UpdateTaskProgressRequest request, CancellationToken ct);
    Task<TaskDto> UnblockTaskAsync(Guid taskId, CancellationToken ct);
    Task<TaskDto> MarkTaskUncompleteAsync(Guid taskId, MarkTaskUncompleteRequest request, CancellationToken ct);
    Task<TaskDto> SubmitForReviewAsync(Guid taskId, CancellationToken ct);
    Task<TaskDto> ReviewTaskAsync(Guid taskId, ReviewTaskRequest request, CancellationToken ct);
    Task<ProjectProgressDto> GetProgressAsync(Guid topicId, CancellationToken ct);
    Task<IReadOnlyList<ProgressHistoryDto>> GetHistoryAsync(Guid topicId, CancellationToken ct);
    Task<TaskFeedbackDto> AddFeedbackReplyAsync(Guid taskId, CreateFeedbackRequest request, CancellationToken ct);
    Task<TaskFeedbackDto> AddFeedbackAsync(Guid taskId, CreateFeedbackRequest request, CancellationToken ct);
    Task<IReadOnlyList<TaskFeedbackDto>> GetFeedbackAsync(Guid taskId, CancellationToken ct);
}
