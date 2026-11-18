using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Logging;
using StudentProjectManagement.Services.Interfaces;

namespace StudentProjectManagement.Controller;

[Authorize]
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
    public async Task<IActionResult> GetDashboardStats(CancellationToken cancellationToken)
    {
        return await ExecuteAsync(() => _statisticsService.GetDashboardStatsAsync(cancellationToken));
    }

    [HttpGet("topics-summary")]
    public async Task<IActionResult> GetTopicSummaries(CancellationToken cancellationToken)
    {
        return await ExecuteAsync(() => _statisticsService.GetTopicSummariesAsync(cancellationToken));
    }

    [HttpGet("report/pdf")]
    public async Task<IActionResult> DownloadPdfReport(CancellationToken cancellationToken)
    {
        var pdfBytes = await _statisticsService.GeneratePdfReportAsync(cancellationToken);
        return File(pdfBytes, "application/pdf", $"SPM_Evaluation_Report_{DateTime.UtcNow:yyyyMMdd_HHmmss}.pdf");
    }
}
