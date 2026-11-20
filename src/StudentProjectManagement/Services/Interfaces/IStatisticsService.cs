using StudentProjectManagement.DTOs.Statistics;

namespace StudentProjectManagement.Services.Interfaces;

public interface IStatisticsService
{
    Task<DashboardStatsDto> GetDashboardStatsAsync(StatisticsFilterRequest? filter = null, CancellationToken cancellationToken = default);
    Task<IReadOnlyCollection<TopicSummaryDto>> GetTopicSummariesAsync(StatisticsFilterRequest? filter = null, CancellationToken cancellationToken = default);
    Task<byte[]> GeneratePdfReportAsync(StatisticsFilterRequest? filter = null, CancellationToken cancellationToken = default);
    Task<byte[]> GenerateStudentGradeReportPdfAsync(Guid studentId, CancellationToken cancellationToken = default);
}