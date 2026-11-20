using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using StudentProjectManagement.DTOs.Admin;
using StudentProjectManagement.Services.Interfaces;

namespace StudentProjectManagement.Controller;

[Authorize(Policy = "ApprovedAccount", Roles = "Admin")]
public sealed class AdminAccountController : BaseApiController
{
    private readonly IAccountApprovalService _service;
    public AdminAccountController(ICurrentUserService current, ILogger<AdminAccountController> logger, IAccountApprovalService service)
        : base(current, logger) => _service = service;

    [HttpGet("pending")]
    public async Task<IActionResult> Pending(CancellationToken ct) =>
        await ExecuteAsync(() => _service.GetPendingAsync(ct));

    [HttpPatch("{id:guid}/approval")]
    public async Task<IActionResult> Review(Guid id, [FromBody] ReviewAccountRequest request, CancellationToken ct)
    {
        if (CurrentUser.UserId is not Guid actor) return UnauthorizedResponse();
        return await ExecuteAsync(() => _service.ReviewAsync(id, request, actor,
            HttpContext.Connection.RemoteIpAddress?.ToString(), Request.Headers.UserAgent.ToString(), ct));
    }

    [HttpPatch("{id:guid}/status")]
    public async Task<IActionResult> Status(Guid id, [FromBody] UpdateAccountStatusRequest request, CancellationToken ct)
    {
        if (CurrentUser.UserId is not Guid actor) return UnauthorizedResponse();
        return await ExecuteAsync(() => _service.SetAccountStatusAsync(id, request, actor,
            HttpContext.Connection.RemoteIpAddress?.ToString(), Request.Headers.UserAgent.ToString(), ct));
    }

    [HttpGet("{id:guid}/history")]
    public async Task<IActionResult> History(Guid id, CancellationToken ct) =>
        await ExecuteAsync(() => _service.GetHistoryAsync(id, ct));
}