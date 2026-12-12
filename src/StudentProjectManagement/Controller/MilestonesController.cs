using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Logging;
using StudentProjectManagement.Services.Interfaces;
using StudentProjectManagement.DTOs.Milestones;

namespace StudentProjectManagement.Controller;

/// <summary>Route: /api/v1/milestones (theo tên controller).</summary>
[Authorize(Policy = "ApprovedAccount")]
public sealed class MilestonesController : BaseApiController
{
    private readonly IMilestoneService _milestoneService;

    public MilestonesController(
        ICurrentUserService currentUserService,
        ILogger<MilestonesController> logger,
        IMilestoneService milestoneService) : base(currentUserService, logger)
    {
        _milestoneService = milestoneService;
    }

    [HttpGet]
    public async Task<IActionResult> GetMilestones(
        [FromQuery] Guid? topicId,
        CancellationToken cancellationToken)
    {
        return await ExecuteAsync(() => _milestoneService.GetMilestonesAsync(topicId, cancellationToken));
    }

    [HttpGet("{id:guid}")]
    public async Task<IActionResult> GetMilestoneById(
        Guid id,
        CancellationToken cancellationToken)
    {
        return await ExecuteAsync(() => _milestoneService.GetMilestoneByIdAsync(id, cancellationToken));
    }

    /// <summary>Tổng hợp tiến độ của đề tài: số milestone đã được xác nhận và % hoàn thành theo từng sinh viên.</summary>
    [HttpGet("progress")]
    public async Task<IActionResult> GetTopicProgress(
        [FromQuery] Guid topicId,
        CancellationToken cancellationToken)
    {
        return await ExecuteAsync(() => _milestoneService.GetTopicProgressAsync(topicId, cancellationToken));
    }

    [HttpPost]
    [Authorize(Roles = "Lecturer,Student")]
    public async Task<IActionResult> Create(
        [FromBody] CreateMilestoneRequest request,
        CancellationToken cancellationToken)
    {
        return await ExecuteAsync(
            () => _milestoneService.CreateMilestoneAsync(request, cancellationToken),
            "Milestone created successfully.",
            created: true);
    }

    [HttpPut("{id:guid}")]
    [Authorize(Roles = "Lecturer,Student")]
    public async Task<IActionResult> Update(
        Guid id,
        [FromBody] UpdateMilestoneRequest request,
        CancellationToken cancellationToken)
    {
        return await ExecuteAsync(
            () => _milestoneService.UpdateMilestoneAsync(id, request, cancellationToken),
            "Milestone updated successfully.");
    }

    [HttpDelete("{id:guid}")]
    [Authorize(Roles = "Lecturer,Student")]
    public async Task<IActionResult> Delete(
        Guid id,
        CancellationToken cancellationToken)
    {
        return await ExecuteAsync(
            () => _milestoneService.DeleteMilestoneAsync(id, cancellationToken),
            "Milestone deleted successfully.");
    }
}
