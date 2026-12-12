using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using StudentProjectManagement.DTOs.Progress;
using StudentProjectManagement.Services.Interfaces;

namespace StudentProjectManagement.Controller;

[Authorize(Policy = "ApprovedAccount")]
[Route("api/v1")]
public sealed class TasksController : BaseApiController
{
    private readonly IProgressService service;

    public TasksController(ICurrentUserService current, ILogger<TasksController> logger, IProgressService service)
        : base(current, logger) => this.service = service;

    [HttpPatch("milestones/{milestoneId:guid}/completion")]
    [Authorize(Roles = "Lecturer")]
    public Task<IActionResult> CompleteMilestone(Guid milestoneId, CancellationToken ct) =>
        ExecuteAsync(() => service.ConfirmMilestoneAsync(milestoneId, ct), "Milestone completed successfully.");

    [HttpGet("milestones/{milestoneId:guid}/tasks")]
    public Task<IActionResult> GetTasks(Guid milestoneId, CancellationToken ct) =>
        ExecuteAsync(() => service.GetTasksAsync(milestoneId, ct));

    [HttpPost("milestones/{milestoneId:guid}/tasks")]
    [Authorize(Roles = "Student")]
    public Task<IActionResult> Create(Guid milestoneId, [FromBody] CreateTaskRequest request, CancellationToken ct) =>
        ExecuteAsync(() => service.CreateTaskAsync(milestoneId, request, ct), "Task created successfully.", true);

    [HttpPut("tasks/{id:guid}")]
    [Authorize(Roles = "Lecturer,Student")]
    public Task<IActionResult> Update(Guid id, [FromBody] UpdateTaskRequest request, CancellationToken ct) =>
        ExecuteAsync(() => service.UpdateTaskAsync(id, request, ct), "Task updated successfully.");

    [HttpPost("tasks/{id:guid}/select")]
    [Authorize(Roles = "Student")]
    public Task<IActionResult> Select(Guid id, [FromBody] SelectTaskRequest request, CancellationToken ct) =>
        ExecuteAsync(() => service.SelectTaskAsync(id, request, ct), "Task selected successfully.");

    [HttpPatch("tasks/{id:guid}/assignee")]
    [Authorize(Roles = "Lecturer,Student")]
    public Task<IActionResult> Reassign(Guid id, [FromBody] ReassignTaskRequest request, CancellationToken ct) =>
        ExecuteAsync(() => service.ReassignTaskAsync(id, request, ct), "Task reassigned successfully.");

    [HttpPatch("tasks/{id:guid}/progress")]
    [Authorize(Roles = "Student")]
    public Task<IActionResult> UpdateProgress(Guid id, [FromBody] UpdateTaskProgressRequest request, CancellationToken ct) =>
        ExecuteAsync(() => service.UpdateProgressAsync(id, request, ct), "Progress updated successfully.");

    [HttpPatch("tasks/{id:guid}/completion")]
    [Authorize(Roles = "Student")]
    public Task<IActionResult> CompleteTask(Guid id, [FromBody] TaskCompletionRequest request, CancellationToken ct) =>
        ExecuteAsync(() => service.CompleteTaskAsync(id, request, ct), "Task marked as completed.");

    [HttpPatch("tasks/{id:guid}/uncomplete")]
    [Authorize(Roles = "Lecturer,Student")]
    public Task<IActionResult> MarkUncomplete(Guid id, [FromBody] UncompleteTaskRequest request, CancellationToken ct) =>
        ExecuteAsync(() => service.MarkTaskUncompleteAsync(id, request, ct), "Task marked as Uncomplete.");

    [HttpPatch("tasks/{id:guid}/unblock")]
    [Authorize(Roles = "Lecturer,Student")]
    public Task<IActionResult> Unblock(Guid id, [FromBody] UnblockTaskRequest request, CancellationToken ct) =>
        ExecuteAsync(() => service.UnblockTaskAsync(id, request, ct), "Task returned to InProgress.");

    [HttpPost("tasks/{id:guid}/feedback")]
    [Authorize(Roles = "Lecturer")]
    public Task<IActionResult> AddFeedback(Guid id, [FromBody] CreateFeedbackRequest request, CancellationToken ct) =>
        ExecuteAsync(() => service.AddFeedbackAsync(id, request, ct), "Feedback sent successfully.", true);

    [HttpPost("tasks/{id:guid}/feedback/replies")]
    [Authorize(Roles = "Student")]
    public Task<IActionResult> ReplyFeedback(Guid id, [FromBody] CreateFeedbackRequest request, CancellationToken ct) =>
        ExecuteAsync(() => service.AddFeedbackReplyAsync(id, request, ct), "Feedback reply added successfully.", true);

    [HttpGet("tasks/{id:guid}/feedback")]
    public Task<IActionResult> GetFeedback(Guid id, CancellationToken ct) => ExecuteAsync(() => service.GetFeedbackAsync(id, ct));

    [HttpGet("projects/{topicId:guid}/progress")]
    public Task<IActionResult> GetProgress(Guid topicId, CancellationToken ct) => ExecuteAsync(() => service.GetProgressAsync(topicId, ct));

    [HttpGet("projects/{topicId:guid}/progress-history")]
    public Task<IActionResult> GetHistory(Guid topicId, CancellationToken ct) => ExecuteAsync(() => service.GetHistoryAsync(topicId, ct));

    [HttpGet("projects/{topicId:guid}/members-progress")]
    [Authorize(Roles = "Lecturer,Student")]
    public Task<IActionResult> GetMembersProgress(Guid topicId, CancellationToken ct) => ExecuteAsync(() => service.GetMembersProgressAsync(topicId, ct));

    [HttpGet("projects/{topicId:guid}/overdue-tasks")]
    public Task<IActionResult> GetOverdueTasks(Guid topicId, CancellationToken ct) => ExecuteAsync(() => service.GetOverdueTasksAsync(topicId, ct));

    [HttpGet("projects/{topicId:guid}/contributions")]
    [Authorize(Roles = "Lecturer,Student")]
    public Task<IActionResult> GetContributions(Guid topicId, CancellationToken ct) => ExecuteAsync(() => service.GetContributionsAsync(topicId, false, ct));

    [HttpGet("projects/{topicId:guid}/contributions/me")]
    [Authorize(Roles = "Student")]
    public Task<IActionResult> GetMyContribution(Guid topicId, CancellationToken ct) => ExecuteAsync(() => service.GetContributionsAsync(topicId, true, ct));
}
