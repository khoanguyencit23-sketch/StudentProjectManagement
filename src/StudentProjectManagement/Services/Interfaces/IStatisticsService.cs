using StudentProjectManagement.DTOs.Statistics;

namespace StudentProjectManagement.Services.Interfaces;

public interface IStatisticsService
{
    Task<DashboardStatsDto> GetAdminDashboardStatsAsync(StatisticsFilterRequest filter, CancellationToken cancellationToken = default);
    Task<IReadOnlyCollection<TopicSummaryDto>> GetAdminTopicSummariesAsync(StatisticsFilterRequest filter, CancellationToken cancellationToken = default);
    Task<DashboardStatsDto> GetLecturerDashboardStatsAsync(Guid lecturerId, StatisticsFilterRequest filter, CancellationToken cancellationToken = default);
    Task<IReadOnlyCollection<TopicSummaryDto>> GetLecturerTopicSummariesAsync(Guid lecturerId, StatisticsFilterRequest filter, CancellationToken cancellationToken = default);
    Task<StudentDashboardStatsDto> GetStudentDashboardStatsAsync(Guid studentId, CancellationToken cancellationToken = default);

    Task<ReportFileDto> GenerateAdminReportAsync(string format, StatisticsFilterRequest filter, Guid generatedByUserId, CancellationToken cancellationToken = default);
    Task<byte[]> GenerateStudentGradeReportPdfAsync(Guid studentId, CancellationToken cancellationToken = default);
    Task<IReadOnlyCollection<ReportExportHistoryDto>> GetReportHistoryAsync(CancellationToken cancellationToken = default);
    Task<ReportFileDto> GetReportExportAsync(Guid reportId, CancellationToken cancellationToken = default);

    Task<IReadOnlyCollection<AcademicPeriodDto>> GetAcademicPeriodsAsync(CancellationToken cancellationToken = default);
    Task<AcademicPeriodDto> CreateAcademicPeriodAsync(SaveAcademicPeriodRequest request, Guid actorUserId, CancellationToken cancellationToken = default);
    Task<AcademicPeriodDto> UpdateAcademicPeriodAsync(Guid id, SaveAcademicPeriodRequest request, Guid actorUserId, CancellationToken cancellationToken = default);
    Task DeleteAcademicPeriodAsync(Guid id, Guid actorUserId, CancellationToken cancellationToken = default);
}
