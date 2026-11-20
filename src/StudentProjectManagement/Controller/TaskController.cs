using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using StudentProjectManagement.Application.Common.Interfaces;
using StudentProjectManagement.Application.Progress.DTOs;
using StudentProjectManagement.Application.Progress.Interfaces;

namespace StudentProjectManagement.API.Controllers;

/// <summary>Task Management API (BR-PRO-05 → BR-PRO-09, BR-PRO-14 → BR-PRO-17).</summary>
[Authorize]
public sealed class TaskController : BaseApiController
{
    private readonly ITaskService _taskService;

    public TaskController(
        ICurrentUserService currentUserService,
        ITaskService taskService) : base(currentUserService)
    {
        _taskService = taskService;
    }

    [HttpPost("~/api/v1/milestones/{milestoneId:guid}/tasks")]
    [Authorize(Roles = "Lecturer,Admin")]
    public async Task<IActionResult> CreateTask(
        Guid milestoneId,
        [FromBody] CreateTaskRequest request,
        CancellationToken cancellationToken)
    {
        var result = await _taskService.CreateTaskAsync(milestoneId, request, cancellationToken);
        return CreatedResponse(result, "Task created successfully.");
    }

    /// <summary>Supervisor chỉnh sửa Task, deadline hoặc phân công lại.</summary>
    [HttpPut("~/api/v1/tasks/{id:guid}")]
    [Authorize(Roles = "Lecturer,Admin")]
    public async Task<IActionResult> UpdateTask(
        Guid id,
        [FromBody] UpdateTaskRequest request,
        CancellationToken cancellationToken)
    {
        var result = await _taskService.UpdateTaskAsync(id, request, cancellationToken);
        return OkResponse(result, "Task updated successfully.");
    }

    /// <summary>Thành viên được giao cập nhật trạng thái, phần trăm và kết quả công việc.</summary>
    [HttpPatch("~/api/v1/tasks/{id:guid}/progress")]
    public async Task<IActionResult> UpdateTaskProgress(
        Guid id,
        [FromBody] UpdateTaskProgressRequest request,
        CancellationToken cancellationToken)
    {
        var result = await _taskService.UpdateTaskProgressAsync(id, request, cancellationToken);
        return OkResponse(result, "Task progress updated successfully.");
    }

    /// <summary>Group Leader gửi yêu cầu xác nhận hoàn thành Task cho Supervisor.</summary>
    [HttpPost("~/api/v1/tasks/{id:guid}/submit-review")]
    public async Task<IActionResult> SubmitForReview(
        Guid id,
        [FromBody] SubmitTaskReviewRequest request,
        CancellationToken cancellationToken)
    {
        var result = await _taskService.SubmitForReviewAsync(id, request, cancellationToken);
        return OkResponse(result, "Task submitted for review.");
    }

    /// <summary>Supervisor xác nhận Completed hoặc yêu cầu chỉnh sửa (RevisionRequired).</summary>
    [HttpPatch("~/api/v1/tasks/{id:guid}/review")]
    [Authorize(Roles = "Lecturer,Admin")]
    public async Task<IActionResult> ReviewTask(
        Guid id,
        [FromBody] ReviewTaskRequest request,
        CancellationToken cancellationToken)
    {
        var result = await _taskService.ReviewTaskAsync(id, request, cancellationToken);
        return OkResponse(result, "Task reviewed successfully.");
    }
}
