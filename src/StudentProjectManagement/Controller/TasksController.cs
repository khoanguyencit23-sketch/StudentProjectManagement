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
    public TasksController(ICurrentUserService current, ILogger<TasksController> logger, IProgressService service) : base(current, logger) => this.service = service;

    [HttpPatch("milestones/{milestoneId:guid}/completion")]
    [Authorize(Roles = "Lecturer,Admin")]
    public Task<IActionResult> CompleteMilestone(Guid milestoneId, CancellationToken ct) => ExecuteAsync(() => service.ConfirmMilestoneAsync(milestoneId, ct), "Milestone completed successfully.");

    [HttpPost("milestones/{milestoneId:guid}/tasks")]
    [Authorize(Roles = "Lecturer,Admin")]
    public Task<IActionResult> Create(Guid milestoneId, [FromBody] CreateTaskRequest request, CancellationToken ct) => ExecuteAsync(() => service.CreateTaskAsync(milestoneId, request, ct), "Task created successfully.", true);

    [HttpPut("tasks/{id:guid}")]
    [Authorize(Roles = "Lecturer,Admin")]
    public Task<IActionResult> Update(Guid id, [FromBody] UpdateTaskRequest request, CancellationToken ct) => ExecuteAsync(() => service.UpdateTaskAsync(id, request, ct), "Task updated successfully.");

    [HttpPatch("tasks/{id:guid}/progress")]
    [Authorize(Roles = "Student")]
    public Task<IActionResult> UpdateProgress(Guid id, [FromBody] UpdateTaskProgressRequest request, CancellationToken ct) => ExecuteAsync(() => service.UpdateProgressAsync(id, request, ct), "Progress updated successfully.");

    [HttpPatch("tasks/{id:guid}/unblock")]
    [Authorize(Roles = "Lecturer,Admin")]
    public Task<IActionResult> Unblock(Guid id, CancellationToken ct) =>
        ExecuteAsync(() => service.UnblockTaskAsync(id, ct), "Blocked task reopened successfully.");

    [HttpPatch("tasks/{id:guid}/uncomplete")]
    [Authorize(Roles = "Lecturer,Admin")]
    public Task<IActionResult> MarkUncomplete(Guid id, [FromBody] MarkTaskUncompleteRequest request, CancellationToken ct) =>
        ExecuteAsync(() => service.MarkTaskUncompleteAsync(id, request, ct), "Task marked Uncomplete successfully.");

    [HttpPost("tasks/{id:guid}/submit-review")]
    [Authorize(Roles = "Student")]
    public Task<IActionResult> SubmitForReview(Guid id, CancellationToken ct) => ExecuteAsync(() => service.SubmitForReviewAsync(id, ct), "Task submitted for review.");

    [HttpPatch("tasks/{id:guid}/review")]
    [Authorize(Roles = "Lecturer,Admin")]
    public Task<IActionResult> Review(Guid id, [FromBody] ReviewTaskRequest request, CancellationToken ct) => ExecuteAsync(() => service.ReviewTaskAsync(id, request, ct), "Task review saved successfully.");

    [HttpPost("tasks/{id:guid}/feedback")]
    [Authorize(Roles = "Lecturer,Admin")]
    public Task<IActionResult> AddFeedback(Guid id, [FromBody] CreateFeedbackRequest request, CancellationToken ct) => ExecuteAsync(() => service.AddFeedbackAsync(id, request, ct), "Feedback sent successfully.", true);

    [HttpPost("tasks/{id:guid}/feedback/replies")]
    [Authorize(Roles = "Student")]
    public Task<IActionResult> ReplyFeedback(Guid id, [FromBody] CreateFeedbackRequest request, CancellationToken ct) => ExecuteAsync(() => service.AddFeedbackReplyAsync(id, request, ct), "Feedback reply added successfully.", true);

    [HttpGet("tasks/{id:guid}/feedback")]
    public Task<IActionResult> GetFeedback(Guid id, CancellationToken ct) => ExecuteAsync(() => service.GetFeedbackAsync(id, ct));

    [HttpGet("projects/{topicId:guid}/progress")]
    public Task<IActionResult> GetProgress(Guid topicId, CancellationToken ct) => ExecuteAsync(() => service.GetProgressAsync(topicId, ct));

    [HttpGet("projects/{topicId:guid}/progress-history")]
    public Task<IActionResult> GetHistory(Guid topicId, CancellationToken ct) => ExecuteAsync(() => service.GetHistoryAsync(topicId, ct));
}
