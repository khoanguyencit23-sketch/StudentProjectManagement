using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Logging;
using StudentProjectManagement.Services.Interfaces;
using StudentProjectManagement.DTOs.Milestones;

namespace StudentProjectManagement.Controller;

/// <summary>Route: /api/v1/submissions (theo tên controller).</summary>
[Authorize(Policy = "ApprovedAccount")]
public sealed class SubmissionsController : BaseApiController
{
    private readonly ISubmissionService _submissionService;

    public SubmissionsController(
        ICurrentUserService currentUserService,
        ILogger<SubmissionsController> logger,
        ISubmissionService submissionService) : base(currentUserService, logger)
    {
        _submissionService = submissionService;
    }

    /// <summary>Sinh viên nộp (hoặc nộp lại) đường dẫn URL cho một milestone trước deadline.</summary>
    [HttpPost]
    [Authorize(Roles = "Student")]
    public async Task<IActionResult> Submit(
        [FromBody] SubmitMilestoneRequest request,
        CancellationToken cancellationToken)
    {
        return await ExecuteAsync(
            () => _submissionService.SubmitAsync(request, cancellationToken),
            "Submission saved successfully.");
    }

    [HttpGet]
    public async Task<IActionResult> GetSubmissions(
        [FromQuery] Guid milestoneId,
        CancellationToken cancellationToken)
    {
        return await ExecuteAsync(() => _submissionService.GetSubmissionsAsync(milestoneId, cancellationToken));
    }

    [HttpGet("{id:guid}")]
    public async Task<IActionResult> GetSubmissionById(
        Guid id,
        CancellationToken cancellationToken)
    {
        return await ExecuteAsync(() => _submissionService.GetSubmissionByIdAsync(id, cancellationToken));
    }

    /// <summary>Giảng viên hướng dẫn xác nhận (Approved) hoặc từ chối (Rejected, bắt buộc ghi chú).</summary>
    [HttpPut("{id:guid}/review")]
    [Authorize(Roles = "Lecturer,Admin")]
    public async Task<IActionResult> Review(
        Guid id,
        [FromBody] ReviewSubmissionRequest request,
        CancellationToken cancellationToken)
    {
        return await ExecuteAsync(
            () => _submissionService.ReviewSubmissionAsync(id, request, cancellationToken),
            "Submission reviewed successfully.");
    }
}
