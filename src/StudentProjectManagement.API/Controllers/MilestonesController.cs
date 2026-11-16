using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using StudentProjectManagement.Application.Common.Interfaces;
using StudentProjectManagement.Application.Milestones.DTOs;
using StudentProjectManagement.Application.Milestones.Interfaces;

namespace StudentProjectManagement.API.Controllers;

/// <summary>Route: /api/v1/milestones (theo tên controller).</summary>
[Authorize]
public sealed class MilestonesController : BaseApiController
{
    private readonly IMilestoneService _milestoneService;

    public MilestonesController(
        ICurrentUserService currentUserService,
        IMilestoneService milestoneService) : base(currentUserService)
    {
        _milestoneService = milestoneService;
    }

    [HttpGet]
    public async Task<IActionResult> GetMilestones(
        [FromQuery] Guid? topicId,
        CancellationToken cancellationToken)
    {
        var result = await _milestoneService.GetMilestonesAsync(topicId, cancellationToken);
        return OkResponse(result);
    }

    [HttpGet("{id:guid}")]
    public async Task<IActionResult> GetMilestoneById(
        Guid id,
        CancellationToken cancellationToken)
    {
        var result = await _milestoneService.GetMilestoneByIdAsync(id, cancellationToken);
        return OkResponse(result);
    }

    /// <summary>Tổng hợp tiến độ của đề tài: số milestone đã được xác nhận và % hoàn thành theo từng sinh viên.</summary>
    [HttpGet("progress")]
    public async Task<IActionResult> GetTopicProgress(
        [FromQuery] Guid topicId,
        CancellationToken cancellationToken)
    {
        var result = await _milestoneService.GetTopicProgressAsync(topicId, cancellationToken);
        return OkResponse(result);
    }

    [HttpPost]
    [Authorize(Roles = "Lecturer,Admin")]
    public async Task<IActionResult> Create(
        [FromBody] CreateMilestoneRequest request,
        CancellationToken cancellationToken)
    {
        var result = await _milestoneService.CreateMilestoneAsync(request, cancellationToken);
        return CreatedResponse(result, "Milestone created successfully.");
    }

    [HttpPut("{id:guid}")]
    [Authorize(Roles = "Lecturer,Admin")]
    public async Task<IActionResult> Update(
        Guid id,
        [FromBody] UpdateMilestoneRequest request,
        CancellationToken cancellationToken)
    {
        var result = await _milestoneService.UpdateMilestoneAsync(id, request, cancellationToken);
        return OkResponse(result, "Milestone updated successfully.");
    }

    [HttpDelete("{id:guid}")]
    [Authorize(Roles = "Lecturer,Admin")]
    public async Task<IActionResult> Delete(
        Guid id,
        CancellationToken cancellationToken)
    {
        await _milestoneService.DeleteMilestoneAsync(id, cancellationToken);
        return OkResponse<object?>(null, "Milestone deleted successfully.");
    }
}
