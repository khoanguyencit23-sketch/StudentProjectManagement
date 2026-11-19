using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using StudentProjectManagement.Application.Common.Interfaces;
using StudentProjectManagement.Application.Progress.DTOs;
using StudentProjectManagement.Application.Progress.Interfaces;

namespace StudentProjectManagement.API.Controllers;

/// <summary>Feedback API (BR-PRO-19).</summary>
[Authorize]
public sealed class TaskFeedbackController : BaseApiController
{
    private readonly ITaskFeedbackService _feedbackService;

    public TaskFeedbackController(
        ICurrentUserService currentUserService,
        ITaskFeedbackService feedbackService) : base(currentUserService)
    {
        _feedbackService = feedbackService;
    }

    [HttpPost("~/api/v1/tasks/{id:guid}/feedback")]
    [Authorize(Roles = "Lecturer,Admin")]
    public async Task<IActionResult> AddFeedback(
        Guid id,
        [FromBody] CreateTaskFeedbackRequest request,
        CancellationToken cancellationToken)
    {
        var result = await _feedbackService.AddFeedbackAsync(id, request, cancellationToken);
        return CreatedResponse(result, "Feedback added successfully.");
    }
}
