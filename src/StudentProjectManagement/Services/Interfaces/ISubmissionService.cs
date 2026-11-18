using StudentProjectManagement.DTOs.Milestones;

namespace StudentProjectManagement.Services.Interfaces;

public interface ISubmissionService
{
    Task<SubmissionDto> SubmitAsync(SubmitMilestoneRequest request, CancellationToken cancellationToken = default);

    Task<IReadOnlyCollection<SubmissionDto>> GetSubmissionsAsync(Guid milestoneId, CancellationToken cancellationToken = default);

    Task<SubmissionDto> GetSubmissionByIdAsync(Guid id, CancellationToken cancellationToken = default);

    Task<SubmissionDto> ReviewSubmissionAsync(Guid id, ReviewSubmissionRequest request, CancellationToken cancellationToken = default);
}
