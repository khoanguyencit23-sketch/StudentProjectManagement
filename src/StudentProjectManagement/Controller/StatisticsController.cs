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
    private readonly ILogger<StatisticsController> _logger;

    public StatisticsController(
        ICurrentUserService currentUserService,
        ILogger<StatisticsController> logger,
        IStatisticsService statisticsService) : base(currentUserService, logger)
    {
        _statisticsService = statisticsService;
        _logger = logger;
    }

    // Global statistics and exports are Admin-only. Hiding a dashboard card is not an access control.
    [HttpGet("dashboard")]
    [Authorize(Roles = nameof(UserRole.Admin))]
    public Task<IActionResult> GetDashboardStats([FromQuery] StatisticsFilterRequest filter, CancellationToken cancellationToken)
        => ExecuteAsync(() => _statisticsService.GetAdminDashboardStatsAsync(filter, cancellationToken));

    [HttpGet("topics-summary")]
    [Authorize(Roles = nameof(UserRole.Admin))]
    public Task<IActionResult> GetTopicSummaries([FromQuery] StatisticsFilterRequest filter, CancellationToken cancellationToken)
        => ExecuteAsync(() => _statisticsService.GetAdminTopicSummariesAsync(filter, cancellationToken));

    [HttpGet("lecturer/me/dashboard")]
    [Authorize(Roles = nameof(UserRole.Lecturer))]
    public Task<IActionResult> GetLecturerDashboardStats([FromQuery] StatisticsFilterRequest filter, CancellationToken cancellationToken)
    {
        if (!CurrentUser.UserId.HasValue) return Task.FromResult(UnauthorizedResponse("A signed-in Lecturer account is required."));
        var lecturerId = CurrentUser.UserId.Value;
        return ExecuteAsync(() => _statisticsService.GetLecturerDashboardStatsAsync(lecturerId, filter, cancellationToken));
    }

    [HttpGet("lecturer/me/topics-summary")]
    [Authorize(Roles = nameof(UserRole.Lecturer))]
    public Task<IActionResult> GetLecturerTopicSummaries([FromQuery] StatisticsFilterRequest filter, CancellationToken cancellationToken)
    {
        if (!CurrentUser.UserId.HasValue) return Task.FromResult(UnauthorizedResponse("A signed-in Lecturer account is required."));
        var lecturerId = CurrentUser.UserId.Value;
        return ExecuteAsync(() => _statisticsService.GetLecturerTopicSummariesAsync(lecturerId, filter, cancellationToken));
    }

    [HttpGet("students/me/dashboard")]
    [Authorize(Roles = nameof(UserRole.Student))]
    public Task<IActionResult> GetStudentDashboardStats(CancellationToken cancellationToken)
    {
        if (!CurrentUser.UserId.HasValue) return Task.FromResult(UnauthorizedResponse("A signed-in Student account is required."));
        var studentId = CurrentUser.UserId.Value;
        return ExecuteAsync(() => _statisticsService.GetStudentDashboardStatsAsync(studentId, cancellationToken));
    }

    [HttpGet("report/pdf")]
    [Authorize(Roles = nameof(UserRole.Admin))]
    public Task<IActionResult> DownloadPdfReport([FromQuery] StatisticsFilterRequest filter, CancellationToken cancellationToken)
        => DownloadAdminReport("pdf", filter, cancellationToken);

    [HttpGet("report/excel")]
    [Authorize(Roles = nameof(UserRole.Admin))]
    public Task<IActionResult> DownloadExcelReport([FromQuery] StatisticsFilterRequest filter, CancellationToken cancellationToken)
        => DownloadAdminReport("xlsx", filter, cancellationToken);

    [HttpGet("report/csv")]
    [Authorize(Roles = nameof(UserRole.Admin))]
    public Task<IActionResult> DownloadCsvReport([FromQuery] StatisticsFilterRequest filter, CancellationToken cancellationToken)
        => DownloadAdminReport("csv", filter, cancellationToken);

    [HttpGet("reports/history")]
    [Authorize(Roles = nameof(UserRole.Admin))]
    public Task<IActionResult> GetReportHistory(CancellationToken cancellationToken)
        => ExecuteAsync(() => _statisticsService.GetReportHistoryAsync(cancellationToken));

    [HttpGet("reports/history/{reportId:guid}/download")]
    [Authorize(Roles = nameof(UserRole.Admin))]
    public Task<IActionResult> DownloadHistoricalReport(Guid reportId, CancellationToken cancellationToken)
        => DownloadFileAsync(() => _statisticsService.GetReportExportAsync(reportId, cancellationToken));

    [HttpGet("academic-periods")]
    [Authorize(Roles = "Admin,Lecturer,Student")]
    public Task<IActionResult> GetAcademicPeriods(CancellationToken cancellationToken)
        => ExecuteAsync(() => _statisticsService.GetAcademicPeriodsAsync(cancellationToken));

    [HttpPost("academic-periods")]
    [Authorize(Roles = nameof(UserRole.Admin))]
    public Task<IActionResult> CreateAcademicPeriod([FromBody] SaveAcademicPeriodRequest request, CancellationToken cancellationToken)
    {
        if (!CurrentUser.UserId.HasValue) return Task.FromResult(UnauthorizedResponse("A signed-in Admin account is required."));
        var actorId = CurrentUser.UserId.Value;
        return ExecuteAsync(() => _statisticsService.CreateAcademicPeriodAsync(request, actorId, cancellationToken),
            successMessage: "Academic period created successfully.", created: true);
    }

    [HttpPut("academic-periods/{id:guid}")]
    [Authorize(Roles = nameof(UserRole.Admin))]
    public Task<IActionResult> UpdateAcademicPeriod(Guid id, [FromBody] SaveAcademicPeriodRequest request, CancellationToken cancellationToken)
    {
        if (!CurrentUser.UserId.HasValue) return Task.FromResult(UnauthorizedResponse("A signed-in Admin account is required."));
        var actorId = CurrentUser.UserId.Value;
        return ExecuteAsync(() => _statisticsService.UpdateAcademicPeriodAsync(id, request, actorId, cancellationToken));
    }

    [HttpDelete("academic-periods/{id:guid}")]
    [Authorize(Roles = nameof(UserRole.Admin))]
    public Task<IActionResult> DeleteAcademicPeriod(Guid id, CancellationToken cancellationToken)
    {
        if (!CurrentUser.UserId.HasValue) return Task.FromResult(UnauthorizedResponse("A signed-in Admin account is required."));
        var actorId = CurrentUser.UserId.Value;
        return ExecuteAsync(() => _statisticsService.DeleteAcademicPeriodAsync(id, actorId, cancellationToken));
    }

    // The route resolves the current student's ID from the authenticated principal; clients cannot choose another ID.
    [HttpGet("students/me/report-pdf")]
    [Authorize(Roles = nameof(UserRole.Student))]
    public Task<IActionResult> ExportMyStudentReport(CancellationToken cancellationToken)
    {
        if (!CurrentUser.UserId.HasValue) return Task.FromResult(UnauthorizedResponse("A signed-in Student account is required."));
        var studentId = CurrentUser.UserId.Value;
        return DownloadFileAsync(async () => new ReportFileDto
        {
            FileName = $"Student_{studentId}_Report.pdf",
            ContentType = "application/pdf",
            Content = await _statisticsService.GenerateStudentGradeReportPdfAsync(studentId, cancellationToken)
        });
    }

    // Backward-compatible route: Student can only export themselves; Admin may export a selected student.
    [HttpGet("student/{studentId:guid}/report-pdf")]
    [Authorize(Roles = "Admin,Student")]
    [HttpGet("/api/statistics/student/{studentId:guid}/report-pdf")]
    [HttpGet("/api/v1/statistics/student/{studentId:guid}/report-pdf")]
    public Task<IActionResult> ExportStudentReport(Guid studentId, CancellationToken cancellationToken)
    {
        if (User.IsInRole(nameof(UserRole.Student)) && CurrentUser.UserId != studentId)
            return Task.FromResult(UnauthorizedResponse("You cannot view another student's results."));

        return DownloadFileAsync(async () => new ReportFileDto
        {
            FileName = $"Student_{studentId}_Report.pdf",
            ContentType = "application/pdf",
            Content = await _statisticsService.GenerateStudentGradeReportPdfAsync(studentId, cancellationToken)
        });
    }

    private async Task<IActionResult> DownloadAdminReport(
        string format,
        StatisticsFilterRequest filter,
        CancellationToken cancellationToken)
    {
        var actorId = CurrentUser.UserId;
        if (!actorId.HasValue)
            return UnauthorizedResponse("A signed-in Admin account is required.");

        return await DownloadFileAsync(() => _statisticsService.GenerateAdminReportAsync(format, filter, actorId.Value, cancellationToken));
    }

    private async Task<IActionResult> DownloadFileAsync(Func<Task<ReportFileDto>> action)
    {
        try
        {
            var file = await action();
            return File(file.Content, file.ContentType, file.FileName);
        }
        catch (ArgumentException exception)
        {
            return BadRequestResponse(exception.Message, code: "BAD_REQUEST");
        }
        catch (UnauthorizedAccessException exception)
        {
            return UnauthorizedResponse(exception.Message);
        }
        catch (KeyNotFoundException exception)
        {
            return NotFound(ApiResponse<object?>.FailureResponse("NOT_FOUND", exception.Message,
                new ApiError(HttpContext.TraceIdentifier)));
        }
        catch (InvalidOperationException exception)
        {
            return Conflict(ApiResponse<object?>.FailureResponse("CONFLICT", exception.Message,
                new ApiError(HttpContext.TraceIdentifier)));
        }
        catch (OperationCanceledException) when (HttpContext.RequestAborted.IsCancellationRequested)
        {
            throw;
        }
        catch (Exception exception)
        {
            _logger.LogError(exception, "Failed to generate or download a CPMS report.");
            return StatusCode(StatusCodes.Status500InternalServerError,
                ApiResponse<object?>.FailureResponse("INTERNAL_SERVER_ERROR", "The report could not be generated.",
                    new ApiError(HttpContext.TraceIdentifier)));
        }
    }
}
