using StudentProjectManagement.DTOs.University;

namespace StudentProjectManagement.Services.Interfaces;

public interface IUniversityManagementService
{
    Task<IReadOnlyList<UniversityOptionDto>> GetAllAsync(CancellationToken cancellationToken = default);
    Task<UniversityOptionDto> CreateAsync(UpsertUniversityRequest request, Guid? actorUserId, CancellationToken cancellationToken = default);
    Task<UniversityOptionDto> UpdateAsync(Guid id, UpsertUniversityRequest request, Guid? actorUserId, CancellationToken cancellationToken = default);
}
