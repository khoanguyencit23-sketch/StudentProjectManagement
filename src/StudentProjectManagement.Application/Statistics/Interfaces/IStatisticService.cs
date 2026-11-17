using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace StudentProjectManagement.Application.Statistics.Interfaces;

public interface IStatisticService
{
    Task<object> GetDashboardStatsAsync(CancellationToken cancellationToken = default);
    Task<object> GetStudentResultsAsync(CancellationToken cancellationToken = default);
    Task<byte[]> GenerateStudentGradeReportPdfAsync(Guid studentId, CancellationToken cancellationToken = default);
}
