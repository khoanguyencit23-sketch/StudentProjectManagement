using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using StudentProjectManagement.DTOs.University;
using StudentProjectManagement.Services.Interfaces;

namespace StudentProjectManagement.Controller;

public sealed class UniversitiesController : BaseApiController
{
    private readonly IUniversityQueryService _universityQueryService;
    private readonly IUniversityManagementService _universityManagementService;

    public UniversitiesController(
        ICurrentUserService currentUserService,
        ILogger<UniversitiesController> logger,
        IUniversityQueryService universityQueryService,
        IUniversityManagementService universityManagementService)
        : base(currentUserService, logger)
    {
        _universityQueryService = universityQueryService;
        _universityManagementService = universityManagementService;
    }

    [AllowAnonymous]
    [HttpGet]
    [ProducesResponseType(StatusCodes.Status200OK)]
    public async Task<IActionResult> GetActiveUniversities(CancellationToken cancellationToken)
    {
        return await ExecuteAsync(
            () => _universityQueryService.GetActiveUniversitiesAsync(cancellationToken),
            "Active universities retrieved successfully.");
    }

    [Authorize(Policy = "ApprovedAccount", Roles = "Admin")]
    [HttpGet("manage")]
    public async Task<IActionResult> GetAllForAdmin(CancellationToken cancellationToken)
    {
        return await ExecuteAsync(() => _universityManagementService.GetAllAsync(cancellationToken));
    }

    [Authorize(Policy = "ApprovedAccount", Roles = "Admin")]
    [HttpPost]
    public async Task<IActionResult> Create(
        [FromBody] UpsertUniversityRequest request,
        CancellationToken cancellationToken)
    {
        return await ExecuteAsync(
            () => _universityManagementService.CreateAsync(request, CurrentUser.UserId, cancellationToken),
            "University created successfully.",
            created: true);
    }

    [Authorize(Policy = "ApprovedAccount", Roles = "Admin")]
    [HttpPut("{id:guid}")]
    public async Task<IActionResult> Update(
        Guid id,
        [FromBody] UpsertUniversityRequest request,
        CancellationToken cancellationToken)
    {
        return await ExecuteAsync(
            () => _universityManagementService.UpdateAsync(id, request, CurrentUser.UserId, cancellationToken),
            "University updated successfully.");
    }
}
