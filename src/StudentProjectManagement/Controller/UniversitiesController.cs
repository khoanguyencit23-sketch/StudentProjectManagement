using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using StudentProjectManagement.Services.Interfaces;

namespace StudentProjectManagement.Controller;

public sealed class UniversitiesController : BaseApiController
{
    private readonly IUniversityQueryService _universityQueryService;

    public UniversitiesController(
        ICurrentUserService currentUserService,
        ILogger<UniversitiesController> logger,
        IUniversityQueryService universityQueryService)
        : base(currentUserService, logger)
    {
        _universityQueryService = universityQueryService;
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
}
