using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Logging;
using StudentProjectManagement.DTOs.Department;
using StudentProjectManagement.Services.Interfaces;

namespace StudentProjectManagement.Controller;

[Authorize(Policy = "ApprovedAccount")]
public sealed class DepartmentController : BaseApiController
{
    private readonly IDepartmentService _departmentService;

    public DepartmentController(
        ICurrentUserService currentUserService,
        ILogger<DepartmentController> logger,
        IDepartmentService departmentService) : base(currentUserService, logger)
    {
        _departmentService = departmentService;
    }

    [HttpGet]
    public async Task<IActionResult> GetDepartments(CancellationToken cancellationToken)
    {
        return await ExecuteAsync(() => _departmentService.GetDepartmentsAsync(cancellationToken));
    }

    [HttpGet("{id:guid}")]
    public async Task<IActionResult> GetDepartmentById(Guid id, CancellationToken cancellationToken)
    {
        return await ExecuteAsync(() => _departmentService.GetDepartmentByIdAsync(id, cancellationToken));
    }

    [HttpPost]
    [Authorize(Roles = "Admin")]
    public async Task<IActionResult> Create(
        [FromBody] CreateDepartmentRequest request,
        CancellationToken cancellationToken)
    {
        return await ExecuteAsync(
            () => _departmentService.CreateDepartmentAsync(request, cancellationToken),
            "Department created successfully.",
            created: true);
    }

    [HttpPut("{id:guid}")]
    [Authorize(Roles = "Admin")]
    public async Task<IActionResult> Update(
        Guid id,
        [FromBody] UpdateDepartmentRequest request,
        CancellationToken cancellationToken)
    {
        return await ExecuteAsync(
            () => _departmentService.UpdateDepartmentAsync(id, request, cancellationToken),
            "Department updated successfully.");
    }

    [HttpDelete("{id:guid}")]
    [Authorize(Roles = "Admin")]
    public async Task<IActionResult> Delete(
        Guid id,
        CancellationToken cancellationToken)
    {
        return await ExecuteAsync(
            () => _departmentService.DeleteDepartmentAsync(id, cancellationToken),
            "Department deleted successfully.");
    }
}
