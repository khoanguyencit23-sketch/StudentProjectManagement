using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Logging;
using StudentProjectManagement.DTOs.Topics;
using StudentProjectManagement.Services.Interfaces;

namespace StudentProjectManagement.Controller;

[Authorize(Policy = "ApprovedAccount")]
public sealed class SupervisorAssignmentsController : BaseApiController
{
    private readonly ISupervisorAssignmentService _service;

    public SupervisorAssignmentsController(
        ICurrentUserService currentUserService,
        ILogger<SupervisorAssignmentsController> logger,
        ISupervisorAssignmentService service) : base(currentUserService, logger)
    {
        _service = service;
    }

    [HttpPost("registrations/{registrationId:guid}/assign")]
    [Authorize(Roles = "Admin")]
    public Task<IActionResult> Assign(Guid registrationId, [FromBody] AssignSupervisorRequest request, CancellationToken cancellationToken)
        => ExecuteAsync(() => _service.AssignAsync(registrationId, request, cancellationToken), "Supervisor assigned successfully.");

    [HttpGet("mine")]
    [Authorize(Roles = "Lecturer")]
    public Task<IActionResult> GetMine(CancellationToken cancellationToken)
        => ExecuteAsync(() => _service.GetMineAsync(cancellationToken));

    [HttpPost("{assignmentId:guid}/accept")]
    [Authorize(Roles = "Lecturer")]
    public Task<IActionResult> Accept(Guid assignmentId, CancellationToken cancellationToken)
        => ExecuteAsync(() => _service.AcceptAsync(assignmentId, cancellationToken), "Supervisor assignment accepted.");
}
