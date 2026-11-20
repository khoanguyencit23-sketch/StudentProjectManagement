using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using StudentProjectManagement.Application.Common.Interfaces;
using StudentProjectManagement.Application.Progress.DTOs;
using StudentProjectManagement.Application.Progress.Interfaces;

namespace StudentProjectManagement.API.Controllers;

/// <summary>Milestone Management API (BR-PRO-01 → BR-PRO-04). Route tuyệt đối theo tài liệu, có tiền tố /api/v1.</summary>
[Authorize]
public sealed class MilestoneController : BaseApiController
{
    private readonly IMilestoneService _milestoneService;

    public MilestoneController(
        ICurrentUserService currentUserService,
        IMilestoneService milestoneService) : base(currentUserService)
    {
        _milestoneService = milestoneService;
    }

    /// <summary>Danh sách Milestone cùng các Task của dự án (Supervisor, Group Leader, Member).</summary>
    [HttpGet("~/api/v1/projects/{projectId:guid}/milestones")]
    public async Task<IActionResult> GetMilestones(
        Guid projectId,
        CancellationToken cancellationToken)
    {
        var result = await _milestoneService.GetMilestonesAsync(projectId, cancellationToken);
        return OkResponse(result);
    }

    [HttpPost("~/api/v1/projects/{projectId:guid}/milestones")]
    [Authorize(Roles = "Lecturer,Admin")]
    public async Task<IActionResult> CreateMilestone(
        Guid projectId,
        [FromBody] CreateMilestoneRequest request,
        CancellationToken cancellationToken)
    {
        var result = await _milestoneService.CreateMilestoneAsync(projectId, request, cancellationToken);
        return CreatedResponse(result, "Milestone created successfully.");
    }

    [HttpPut("~/api/v1/milestones/{id:guid}")]
    [Authorize(Roles = "Lecturer,Admin")]
    public async Task<IActionResult> UpdateMilestone(
        Guid id,
        [FromBody] UpdateMilestoneRequest request,
        CancellationToken cancellationToken)
    {
        var result = await _milestoneService.UpdateMilestoneAsync(id, request, cancellationToken);
        return OkResponse(result, "Milestone updated successfully.");
    }

    /// <summary>Supervisor xác nhận Milestone hoàn thành (chỉ khi mọi Task đã Completed).</summary>
    [HttpPatch("~/api/v1/milestones/{id:guid}/completion")]
    [Authorize(Roles = "Lecturer,Admin")]
    public async Task<IActionResult> CompleteMilestone(
        Guid id,
        [FromBody] CompleteMilestoneRequest request,
        CancellationToken cancellationToken)
    {
        var result = await _milestoneService.CompleteMilestoneAsync(id, request, cancellationToken);
        return OkResponse(result, "Milestone confirmed as completed.");
    }
}
