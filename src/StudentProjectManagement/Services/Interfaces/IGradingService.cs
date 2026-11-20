using StudentProjectManagement.DTOs.Grading;

namespace StudentProjectManagement.Services.Interfaces;

public interface IGradingService
{
    // Evaluation Criteria
    Task<IReadOnlyCollection<EvaluationCriteriaDto>> GetCriteriaAsync(CancellationToken cancellationToken = default);
    Task<EvaluationCriteriaDto> CreateCriteriaAsync(CreateEvaluationCriteriaRequest request, CancellationToken cancellationToken = default);
    Task<EvaluationCriteriaDto> UpdateCriteriaAsync(Guid id, CreateEvaluationCriteriaRequest request, CancellationToken cancellationToken = default);
    Task DeleteCriteriaAsync(Guid id, CancellationToken cancellationToken = default);

    // Grading
    Task<GradeDto> GetGradeByRegistrationAsync(Guid topicRegistrationId, CancellationToken cancellationToken = default);
    Task<FinalGradeSummaryDto> GetFinalGradeByRegistrationAsync(Guid topicRegistrationId, CancellationToken cancellationToken = default);
    Task<IReadOnlyCollection<GradeDto>> GetGradesByTopicAsync(Guid topicId, CancellationToken cancellationToken = default);
    Task<IReadOnlyCollection<GradeDto>> GetMyGradesByTopicAsync(Guid topicId, CancellationToken cancellationToken = default);
    Task<GradeDto> CreateGradeAsync(CreateGradeRequest request, CancellationToken cancellationToken = default);
    Task<GradeDto> UpdateGradeAsync(Guid gradeId, UpdateGradeRequest request, CancellationToken cancellationToken = default);
    Task DeleteGradeAsync(Guid gradeId, CancellationToken cancellationToken = default);
    Task<GradeDto> LockGradeAsync(Guid gradeId, CancellationToken cancellationToken = default);
}
