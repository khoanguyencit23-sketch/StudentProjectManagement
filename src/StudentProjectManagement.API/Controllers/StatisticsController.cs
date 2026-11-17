using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using StudentProjectManagement.Application.Common.Interfaces;
using StudentProjectManagement.Application.Statistics.Interfaces;
using StudentProjectManagement.Domain.Enums;

namespace StudentProjectManagement.API.Controllers;

[Authorize]
public sealed class StatisticsController : BaseApiController
{
    private readonly IStatisticService _statisticService;

    public StatisticsController(ICurrentUserService currentUserService, IStatisticService statisticService)
        : base(currentUserService)
    {
        _statisticService = statisticService;
    }

    [Authorize(Roles = "Admin,Lecturer")]
    [HttpGet("dashboard")]
    public async Task<IActionResult> GetDashboard(CancellationToken cancellationToken)
    {
        var stats = await _statisticService.GetDashboardStatsAsync(cancellationToken);
        return OkResponse(stats, "Dashboard statistics retrieved successfully.");
    }

    [Authorize(Roles = "Admin,Lecturer")]
    [HttpGet("results")]
    public async Task<IActionResult> GetStudentResults(CancellationToken cancellationToken)
    {
        var results = await _statisticService.GetStudentResultsAsync(cancellationToken);
        return OkResponse(results, "Student results retrieved successfully.");
    }

    [HttpGet("student/{studentId}/report-pdf")]
    public async Task<IActionResult> ExportStudentReport(Guid studentId, CancellationToken cancellationToken)
    {
        var currentRole = User.Claims.FirstOrDefault(c => c.Type == System.Security.Claims.ClaimTypes.Role)?.Value;
        if (currentRole == UserRole.Student.ToString() && CurrentUser.UserId != studentId)
        {
            return UnauthorizedResponse("You cannot view other's results.");
        }

        var pdfBytes = await _statisticService.GenerateStudentGradeReportPdfAsync(studentId, cancellationToken);
        return File(pdfBytes, "application/pdf", $"Student_{studentId}_Report.pdf");
    }
}
