using StudentProjectManagement.Application.Common;
using StudentProjectManagement.Application.Progress.DTOs;

namespace StudentProjectManagement.Application.Progress.Interfaces;

public interface IMilestoneService
{
    Task<IReadOnlyCollection<MilestoneDto>> GetMilestonesAsync(Guid projectId, CancellationToken cancellationToken = default);

    Task<MilestoneDto> CreateMilestoneAsync(Guid projectId, CreateMilestoneRequest request, CancellationToken cancellationToken = default);

    Task<MilestoneDto> UpdateMilestoneAsync(Guid id, UpdateMilestoneRequest request, CancellationToken cancellationToken = default);

    Task<MilestoneDto> CompleteMilestoneAsync(Guid id, CompleteMilestoneRequest request, CancellationToken cancellationToken = default);
}

public interface ITaskService
{
    Task<ProjectTaskDto> CreateTaskAsync(Guid milestoneId, CreateTaskRequest request, CancellationToken cancellationToken = default);

    Task<ProjectTaskDto> UpdateTaskAsync(Guid id, UpdateTaskRequest request, CancellationToken cancellationToken = default);

    Task<ProjectTaskDto> UpdateTaskProgressAsync(Guid id, UpdateTaskProgressRequest request, CancellationToken cancellationToken = default);

    Task<ProjectTaskDto> SubmitForReviewAsync(Guid id, SubmitTaskReviewRequest request, CancellationToken cancellationToken = default);

    Task<ProjectTaskDto> ReviewTaskAsync(Guid id, ReviewTaskRequest request, CancellationToken cancellationToken = default);
}

public interface ITaskFeedbackService
{
    Task<TaskFeedbackDto> AddFeedbackAsync(Guid taskId, CreateTaskFeedbackRequest request, CancellationToken cancellationToken = default);
}

public interface IProgressService
{
    Task<ProjectProgressDto> GetProjectProgressAsync(Guid projectId, CancellationToken cancellationToken = default);

    Task<PagedResult<ProgressHistoryDto>> GetProgressHistoryAsync(
        Guid projectId,
        Guid? taskId,
        int pageIndex,
        int pageSize,
        CancellationToken cancellationToken = default);
}
