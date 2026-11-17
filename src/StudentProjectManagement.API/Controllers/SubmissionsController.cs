using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using StudentProjectManagement.Application.Common.Interfaces;
using StudentProjectManagement.Application.Milestones.DTOs;
using StudentProjectManagement.Application.Milestones.Interfaces;

namespace StudentProjectManagement.API.Controllers;

/// <summary>Route: /api/v1/submissions (theo tên controller).</summary>
[Authorize]
public sealed class SubmissionsController : BaseApiController
{
    private readonly ISubmissionService _submissionService;

    public SubmissionsController(
        ICurrentUserService currentUserService,
        ISubmissionService submissionService) : base(currentUserService)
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
        var result = await _submissionService.SubmitAsync(request, cancellationToken);
        return OkResponse(result, "Submission saved successfully.");
    }

    [HttpGet]
    public async Task<IActionResult> GetSubmissions(
        [FromQuery] Guid milestoneId,
        CancellationToken cancellationToken)
    {
        var result = await _submissionService.GetSubmissionsAsync(milestoneId, cancellationToken);
        return OkResponse(result);
    }

    [HttpGet("{id:guid}")]
    public async Task<IActionResult> GetSubmissionById(
        Guid id,
        CancellationToken cancellationToken)
    {
        var result = await _submissionService.GetSubmissionByIdAsync(id, cancellationToken);
        return OkResponse(result);
    }

    /// <summary>Giảng viên hướng dẫn xác nhận (Approved) hoặc từ chối (Rejected, bắt buộc ghi chú).</summary>
    [HttpPut("{id:guid}/review")]
    [Authorize(Roles = "Lecturer,Admin")]
    public async Task<IActionResult> Review(
        Guid id,
        [FromBody] ReviewSubmissionRequest request,
        CancellationToken cancellationToken)
    {
        var result = await _submissionService.ReviewSubmissionAsync(id, request, cancellationToken);
        return OkResponse(result, "Submission reviewed successfully.");
    }
}
