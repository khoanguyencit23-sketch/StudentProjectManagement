using StudentProjectManagement.DTOs.University;

namespace StudentProjectManagement.Services.Interfaces;

public interface IUniversityQueryService
{
    Task<IReadOnlyList<UniversityOptionDto>> GetActiveUniversitiesAsync(
        CancellationToken cancellationToken = default);
}
