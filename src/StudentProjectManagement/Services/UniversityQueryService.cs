using Microsoft.EntityFrameworkCore;
using StudentProjectManagement.Data;
using StudentProjectManagement.DTOs.University;
using StudentProjectManagement.Services.Interfaces;

namespace StudentProjectManagement.Services;

public sealed class UniversityQueryService : IUniversityQueryService
{
    private readonly ApplicationDbContext _dbContext;

    public UniversityQueryService(ApplicationDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public async Task<IReadOnlyList<UniversityOptionDto>> GetActiveUniversitiesAsync(
        CancellationToken cancellationToken = default)
    {
        var universities = await _dbContext.Universities
            .AsNoTracking()
            .Include(x => x.EmailDomains)
            .Where(x => x.IsActive)
            .OrderBy(x => x.Name)
            .ToListAsync(cancellationToken);

        return universities.Select(x => new UniversityOptionDto
        {
            Id = x.Id,
            Name = x.Name,
            IsActive = x.IsActive,
            EmailDomains = x.EmailDomains
                .Where(d => d.IsActive && !d.IsDeleted)
                .OrderBy(d => d.NormalizedDomain)
                .Select(d => d.Domain)
                .ToArray()
        }).ToArray();
    }
}
