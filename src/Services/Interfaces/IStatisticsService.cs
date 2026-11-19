using StudentProjectManagement.DTOs.Statistics;

namespace StudentProjectManagement.Services.Interfaces;

public interface IStatisticsService
{
    Task<DashboardStatsDto> GetDashboardStatsAsync(CancellationToken cancellationToken = default);
    Task<IReadOnlyCollection<TopicSummaryDto>> GetTopicSummariesAsync(CancellationToken cancellationToken = default);
    Task<byte[]> GeneratePdfReportAsync(CancellationToken cancellationToken = default);
    Task<byte[]> GenerateStudentGradeReportPdfAsync(Guid studentId, CancellationToken cancellationToken = default);
}
