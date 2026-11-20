using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using StudentProjectManagement.Application.Common.Interfaces;
using StudentProjectManagement.Application.Progress.Interfaces;

namespace StudentProjectManagement.API.Controllers;

/// <summary>Progress Monitoring API (BR-PRO-10 → BR-PRO-13).</summary>
[Authorize]
public sealed class ProgressController : BaseApiController
{
    private readonly IProgressService _progressService;

    public ProgressController(
        ICurrentUserService currentUserService,
        IProgressService progressService) : base(currentUserService)
    {
        _progressService = progressService;
    }

    /// <summary>Dashboard: tiến độ tổng thể, từng Milestone, từng thành viên, Task quá hạn/sắp đến hạn.</summary>
    [HttpGet("~/api/v1/projects/{projectId:guid}/progress")]
    public async Task<IActionResult> GetProjectProgress(
        Guid projectId,
        CancellationToken cancellationToken)
    {
        var result = await _progressService.GetProjectProgressAsync(projectId, cancellationToken);
        return OkResponse(result);
    }

    /// <summary>Lịch sử cập nhật tiến độ (mới nhất trước), có thể lọc theo taskId.</summary>
    [HttpGet("~/api/v1/projects/{projectId:guid}/progresshistory")]
    public async Task<IActionResult> GetProgressHistory(
        Guid projectId,
        [FromQuery] Guid? taskId,
        [FromQuery] int pageIndex = 1,
        [FromQuery] int pageSize = 20,
        CancellationToken cancellationToken = default)
    {
        var result = await _progressService.GetProgressHistoryAsync(projectId, taskId, pageIndex, pageSize, cancellationToken);
        return OkResponse(result);
    }
}
