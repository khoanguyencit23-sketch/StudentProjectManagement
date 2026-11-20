using StudentProjectManagement.DTOs.Statistics;

namespace StudentProjectManagement.Services.Interfaces;

public interface IStatisticsService
{
    Task<DashboardStatsDto> GetDashboardStatsAsync(CancellationToken cancellationToken = default, StatisticsFilterRequest? filter = null);
    Task<IReadOnlyCollection<TopicSummaryDto>> GetTopicSummariesAsync(CancellationToken cancellationToken = default, StatisticsFilterRequest? filter = null);
    Task<byte[]> GeneratePdfReportAsync(CancellationToken cancellationToken = default, StatisticsFilterRequest? filter = null);
    Task<byte[]> GenerateStudentGradeReportPdfAsync(Guid studentId, CancellationToken cancellationToken = default);
}