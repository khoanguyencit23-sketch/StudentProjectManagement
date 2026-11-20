using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Logging;
using StudentProjectManagement.DTOs.Common;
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
    public async Task<IActionResult> GetDashboardStats(CancellationToken cancellationToken)
    {
        return await ExecuteAsync(() => _statisticsService.GetDashboardStatsAsync(cancellationToken));
    }

    [HttpGet("topics-summary")]
    [Authorize(Roles = "Admin")]
    public async Task<IActionResult> GetTopicSummaries(CancellationToken cancellationToken)
    {
        return await ExecuteAsync(() => _statisticsService.GetTopicSummariesAsync(cancellationToken));
    }

    [HttpGet("report/pdf")]
    [Authorize(Roles = "Admin")]
    public async Task<IActionResult> DownloadPdfReport(CancellationToken cancellationToken)
    {
        var pdfBytes = await _statisticsService.GeneratePdfReportAsync(cancellationToken);
        return File(pdfBytes, "application/pdf", $"SPM_Evaluation_Report_{DateTime.UtcNow:yyyyMMdd_HHmmss}.pdf");
    }

    [HttpGet("student/{studentId:guid}/report-pdf")]
    [HttpGet("/api/statistics/student/{studentId:guid}/report-pdf")]
    [HttpGet("/api/v1/statistics/student/{studentId:guid}/report-pdf")]
    [Authorize(Roles = "Admin,Student")]
    public async Task<IActionResult> ExportStudentReport(Guid studentId, CancellationToken cancellationToken)
    {
        var currentRole = CurrentUser.Role;
        if (string.Equals(currentRole, nameof(UserRole.Student), StringComparison.OrdinalIgnoreCase))
        {
            // Never trust a StudentId supplied by the browser for a self-service result.
            if (CurrentUser.UserId is not Guid authenticatedStudentId)
                return UnauthorizedResponse("The access token does not contain a valid user ID.");

            studentId = authenticatedStudentId;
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
