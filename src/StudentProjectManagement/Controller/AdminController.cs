using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Logging;
using StudentProjectManagement.DTOs.Admin;
using StudentProjectManagement.Services.Interfaces;

namespace StudentProjectManagement.Controller;

[Authorize(Policy = "ApprovedAccount", Roles = "Admin")]
public sealed class AdminController : BaseApiController
{
    private readonly IAdminService _adminService;

    public AdminController(
        ICurrentUserService currentUserService,
        ILogger<AdminController> logger,
        IAdminService adminService) : base(currentUserService, logger)
    {
        _adminService = adminService;
    }

    [HttpGet("users")]
    public async Task<IActionResult> GetUsers(
        [FromQuery] string? role,
        [FromQuery] string? search,
        CancellationToken cancellationToken)
    {
        return await ExecuteAsync(() => _adminService.GetUsersAsync(role, search, cancellationToken));
    }

    [HttpGet("users/{id:guid}")]
    public async Task<IActionResult> GetUserById(Guid id, CancellationToken cancellationToken)
    {
        return await ExecuteAsync(() => _adminService.GetUserByIdAsync(id, cancellationToken));
    }

    [HttpPut("users/{id:guid}")]
    public async Task<IActionResult> UpdateUser(
        Guid id,
        [FromBody] UpdateUserRequest request,
        CancellationToken cancellationToken)
    {
        return await ExecuteAsync(
            () => _adminService.UpdateUserAsync(id, request, cancellationToken),
            "User updated successfully.");
    }

}
