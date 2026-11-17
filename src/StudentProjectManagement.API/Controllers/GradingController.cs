using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using StudentProjectManagement.Application.Common.Interfaces;
using StudentProjectManagement.Application.Grading.DTOs;
using StudentProjectManagement.Application.Grading.Interfaces;
using StudentProjectManagement.Domain.Enums; // Gọi UserRole

namespace StudentProjectManagement.API.Controllers;

[Authorize]
public sealed class GradingController : BaseApiController
{
    private readonly IGradingService _gradingService;

    public GradingController(ICurrentUserService currentUserService, IGradingService gradingService)
        : base(currentUserService)
    {
        _gradingService = gradingService;
    }

    [HttpGet("criteria")]
    public async Task<IActionResult> GetAllCriteria(CancellationToken cancellationToken)
    {
        var criteria = await _gradingService.GetAllCriteriaAsync(cancellationToken);
        return OkResponse(criteria, "Criteria retrieved successfully.");
    }

    [Authorize(Roles = "Admin,Lecturer")]
    [HttpPost("criteria")]
    public async Task<IActionResult> CreateCriteria([FromBody] CreateCriteriaRequest request, CancellationToken cancellationToken)
    {
        var criteriaId = await _gradingService.CreateCriteriaAsync(request, cancellationToken);
        return CreatedResponse(criteriaId, "Criteria created successfully.");
    }

    [Authorize(Roles = "Admin,Lecturer")]
    [HttpPost("submit")]
    public async Task<IActionResult> SubmitGrade([FromBody] SubmitGradeRequest request, CancellationToken cancellationToken)
    {
        if (CurrentUser.UserId is not Guid userId)
            return UnauthorizedResponse("User ID claim is missing.");

        var gradeId = await _gradingService.SubmitGradeAsync(request, userId, cancellationToken);
        return CreatedResponse(gradeId, "Grade submitted successfully.");
    }

    [HttpGet("student/{studentId}")]
    public async Task<IActionResult> GetStudentGrade(Guid studentId, CancellationToken cancellationToken)
    {
        var currentRole = User.Claims.FirstOrDefault(c => c.Type == System.Security.Claims.ClaimTypes.Role)?.Value;
        if (currentRole == UserRole.Student.ToString() && CurrentUser.UserId != studentId)
        {
            return UnauthorizedResponse("You cannot view other's results.");
        }

        var grade = await _gradingService.GetStudentGradeAsync(studentId, cancellationToken);
        if (grade == null)
            return NotFound("Grade not found for this student.");
        return OkResponse(grade, "Student grade retrieved successfully.");
    }
}
