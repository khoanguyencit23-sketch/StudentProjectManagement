using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Logging;
using StudentProjectManagement.DTOs.Common;
using StudentProjectManagement.DTOs.Statistics;
using StudentProjectManagement.Models;
using StudentProjectManagement.Services.Interfaces;

namespace StudentProjectManagement.Controller;

[Authorize(Policy = "ApprovedAccount")]
public sealed class StatisticsController : BaseApiController
{
    private readonly IStatisticsService _statisticsService;

    public StatisticsController(
        ICurrentUserService currentUserService,
        ILogger<StatisticsController> logger,
        IStatisticsService statisticsService) : base(currentUserService, logger)
    {
        _statisticsService = statisticsService;
    }

    [HttpGet("dashboard")]
    [Authorize(Roles = "Admin")]
    public async Task<IActionResult> GetDashboardStats([FromQuery] StatisticsFilterRequest filter, CancellationToken cancellationToken)
    {
        return await ExecuteAsync(() => _statisticsService.GetDashboardStatsAsync(cancellationToken, filter));
    }

    [HttpGet("topics-summary")]
    [Authorize(Roles = "Admin")]
    public async Task<IActionResult> GetTopicSummaries([FromQuery] StatisticsFilterRequest filter, CancellationToken cancellationToken)
    {
        return await ExecuteAsync(() => _statisticsService.GetTopicSummariesAsync(cancellationToken, filter));
    }

    [HttpGet("report/pdf")]
    [Authorize(Roles = "Admin")]
    public async Task<IActionResult> DownloadPdfReport([FromQuery] StatisticsFilterRequest filter, CancellationToken cancellationToken)
    {
        var pdfBytes = await _statisticsService.GeneratePdfReportAsync(cancellationToken, filter);
        return File(pdfBytes, "application/pdf", $"SPM_Evaluation_Report_{DateTime.UtcNow:yyyyMMdd_HHmmss}.pdf");
    }

    [HttpGet("student/{studentId:guid}/report-pdf")]
    [HttpGet("/api/statistics/student/{studentId:guid}/report-pdf")]
    [HttpGet("/api/v1/statistics/student/{studentId:guid}/report-pdf")]
    [Authorize(Roles = "Admin,Student")]
    public async Task<IActionResult> ExportStudentReport(Guid studentId, CancellationToken cancellationToken)
    {
        var currentRole = User.Claims.FirstOrDefault(c => c.Type == System.Security.Claims.ClaimTypes.Role)?.Value;
        if (string.Equals(currentRole, nameof(UserRole.Student), StringComparison.OrdinalIgnoreCase) &&
            CurrentUser.UserId != studentId)
        {
            return UnauthorizedResponse("You can export only your own defense result.");
        }

        try
        {
            var pdfBytes = await _statisticsService.GenerateStudentGradeReportPdfAsync(studentId, cancellationToken);
            return File(pdfBytes, "application/pdf", $"Student_{studentId}_Report.pdf");
        }
        catch (KeyNotFoundException ex)
        {
            return NotFound(ApiResponse<object?>.FailureResponse("NOT_FOUND", ex.Message, new ApiError(HttpContext.TraceIdentifier)));
        }
    }
}
