using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using StudentProjectManagement.DTOs.Admin;
using StudentProjectManagement.Services.Interfaces;

namespace StudentProjectManagement.Controller;

[Authorize(Policy = "AccountSelfService")]
public sealed class AccountController : BaseApiController
{
    private readonly IAccountApprovalService _service;
    public AccountController(ICurrentUserService current, ILogger<AccountController> logger, IAccountApprovalService service)
        : base(current, logger) => _service = service;

    [HttpGet("me")]
    public async Task<IActionResult> Me(CancellationToken ct) =>
        CurrentUser.UserId is Guid id ? await ExecuteAsync(() => _service.GetMyAccountAsync(id, ct)) : UnauthorizedResponse();

    [HttpPut("me")]
    public async Task<IActionResult> Resubmit([FromBody] ResubmitAccountRequest request, CancellationToken ct) =>
        CurrentUser.UserId is Guid id ? await ExecuteAsync(() => _service.ResubmitAsync(id, request, ct)) : UnauthorizedResponse();

    [HttpGet("me/history")]
    public async Task<IActionResult> History(CancellationToken ct) =>
        CurrentUser.UserId is Guid id ? await ExecuteAsync(() => _service.GetHistoryAsync(id, ct)) : UnauthorizedResponse();
}