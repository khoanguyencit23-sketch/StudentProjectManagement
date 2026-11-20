using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using StudentProjectManagement.DTOs.Admin;
using StudentProjectManagement.Services.Interfaces;

namespace StudentProjectManagement.Controller;

[Authorize(Policy = "ApprovedAccount", Roles = "Admin")]
public sealed class AdminSystemSettingsController : BaseApiController
{
    private readonly IAdminSystemSettingsService _settingsService;

    public AdminSystemSettingsController(
        ICurrentUserService currentUserService,
        ILogger<AdminSystemSettingsController> logger,
        IAdminSystemSettingsService settingsService)
        : base(currentUserService, logger)
    {
        _settingsService = settingsService;
    }

    [HttpGet]
    public async Task<IActionResult> Get(CancellationToken cancellationToken)
    {
        return await ExecuteAsync(
            () => _settingsService.GetAsync(cancellationToken),
            "System settings retrieved successfully.");
    }

    [HttpPut]
    public async Task<IActionResult> Update(
        [FromBody] UpdateSystemSettingsRequest request,
        CancellationToken cancellationToken)
    {
        return await ExecuteAsync(
            () => _settingsService.UpdateAsync(request, CurrentUser.UserId, cancellationToken),
            "System settings saved successfully.");
    }
}
