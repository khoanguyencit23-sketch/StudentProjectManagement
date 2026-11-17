using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

using StudentProjectManagement.Application.Grading.DTOs;

namespace StudentProjectManagement.Application.Grading.Interfaces;

public interface IGradingService
{
    Task<Guid> SubmitGradeAsync(SubmitGradeRequest request, Guid evaluatorId, CancellationToken cancellationToken = default);
    Task<Guid> CreateCriteriaAsync(CreateCriteriaRequest request, CancellationToken cancellationToken = default);
    Task<List<CriteriaDto>> GetAllCriteriaAsync(CancellationToken cancellationToken = default);
    Task<GradeResultDto?> GetStudentGradeAsync(Guid studentId, CancellationToken cancellationToken = default);
}
