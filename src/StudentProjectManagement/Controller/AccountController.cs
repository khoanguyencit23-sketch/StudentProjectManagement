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
    public async Task<IActionResult> UpdateMe([FromBody] UpdateMyProfileRequest request, CancellationToken ct) =>
        CurrentUser.UserId is Guid id
            ? await ExecuteAsync(() => _service.UpdateMyAccountAsync(
                id,
                request,
                HttpContext.Connection.RemoteIpAddress?.ToString(),
                Request.Headers["User-Agent"].ToString(),
                ct),
                "Account information updated successfully. If the account was Rejected, the request has been resubmitted for administrator review.")
            : UnauthorizedResponse();
}
