using System.Text.Json;
using System.Text.RegularExpressions;
using Microsoft.EntityFrameworkCore;
using StudentProjectManagement.Data;
using StudentProjectManagement.DTOs.University;
using StudentProjectManagement.Models;
using StudentProjectManagement.Services.Interfaces;

namespace StudentProjectManagement.Services;

/// <summary>Admin write operations for universities and their accepted email domains.</summary>
public sealed class UniversityManagementService : IUniversityManagementService
{
    private static readonly Regex DomainPattern = new(
        @"^(?=.{1,253}$)(?:[a-zA-Z0-9](?:[a-zA-Z0-9-]{0,61}[a-zA-Z0-9])?\.)+[a-zA-Z]{2,63}$",
        RegexOptions.Compiled | RegexOptions.CultureInvariant);

    private readonly ApplicationDbContext _db;
    private readonly ILogger<UniversityManagementService> _logger;

    public UniversityManagementService(ApplicationDbContext db, ILogger<UniversityManagementService> logger)
    {
        _db = db;
        _logger = logger;
    }

    public async Task<IReadOnlyList<UniversityOptionDto>> GetAllAsync(CancellationToken cancellationToken = default)
    {
        var universities = await _db.Universities
            .AsNoTracking()
            .Include(x => x.EmailDomains)
            .OrderBy(x => x.Name)
            .ToListAsync(cancellationToken);

        return universities.Select(Map).ToArray();
    }

    public async Task<UniversityOptionDto> CreateAsync(
        UpsertUniversityRequest request,
        Guid? actorUserId,
        CancellationToken cancellationToken = default)
    {
        var name = ValidateName(request.Name);
        var domains = NormalizeDomains(request.EmailDomains);
        await EnsureDomainsAvailableAsync(domains, null, cancellationToken);

        var university = new University { Name = name, IsActive = request.IsActive };
        foreach (var domain in domains)
        {
            university.EmailDomains.Add(new UniversityEmailDomain
            {
                Domain = domain,
                NormalizedDomain = domain,
                IsActive = true
            });
        }

        _db.Universities.Add(university);
        AddAudit(actorUserId, "UNIVERSITY_CREATED", university.Id, null, new { university.Name, university.IsActive, Domains = domains });
        await SaveChangesAsync(cancellationToken);
        return Map(university);
    }

    public async Task<UniversityOptionDto> UpdateAsync(
        Guid id,
        UpsertUniversityRequest request,
        Guid? actorUserId,
        CancellationToken cancellationToken = default)
    {
        var university = await _db.Universities
            .Include(x => x.EmailDomains)
            .SingleOrDefaultAsync(x => x.Id == id, cancellationToken)
            ?? throw new KeyNotFoundException("University was not found.");

        var name = ValidateName(request.Name);
        var domains = NormalizeDomains(request.EmailDomains);
        await EnsureDomainsAvailableAsync(domains, id, cancellationToken);

        var before = new
        {
            university.Name,
            university.IsActive,
            Domains = university.EmailDomains.Where(x => x.IsActive && !x.IsDeleted).Select(x => x.NormalizedDomain).ToArray()
        };

        university.Name = name;
        university.IsActive = request.IsActive;

        foreach (var existing in university.EmailDomains)
        {
            if (!domains.Contains(existing.NormalizedDomain, StringComparer.OrdinalIgnoreCase))
            {
                existing.IsActive = false;
                existing.IsDeleted = true;
            }
            else
            {
                existing.IsActive = true;
            }
        }

        var currentDomains = university.EmailDomains.Select(x => x.NormalizedDomain).ToHashSet(StringComparer.OrdinalIgnoreCase);
        foreach (var domain in domains.Where(x => !currentDomains.Contains(x)))
        {
            university.EmailDomains.Add(new UniversityEmailDomain
            {
                UniversityId = university.Id,
                Domain = domain,
                NormalizedDomain = domain,
                IsActive = true
            });
        }

        AddAudit(actorUserId, "UNIVERSITY_UPDATED", university.Id, before,
            new { university.Name, university.IsActive, Domains = domains });
        await SaveChangesAsync(cancellationToken);
        return Map(university);
    }

    private async Task EnsureDomainsAvailableAsync(
        IReadOnlyCollection<string> domains,
        Guid? currentUniversityId,
        CancellationToken cancellationToken)
    {
        var conflict = await _db.UniversityEmailDomains.IgnoreQueryFilters()
            .AnyAsync(x => !x.IsDeleted &&
                           (!currentUniversityId.HasValue || x.UniversityId != currentUniversityId.Value) &&
                           domains.Contains(x.NormalizedDomain),
                cancellationToken);
        if (conflict)
            throw new InvalidOperationException("One or more email domains are already assigned to another university.");
    }

    private static string ValidateName(string value)
    {
        var name = value?.Trim() ?? string.Empty;
        if (name.Length is < 2 or > 200)
            throw new ArgumentException("University name must contain 2-200 characters.", nameof(value));
        return name;
    }

    private static List<string> NormalizeDomains(IEnumerable<string>? values)
    {
        var domains = (values ?? []).Select(value => (value ?? string.Empty).Trim().TrimStart('@').TrimEnd('.').ToLowerInvariant())
            .ToList();
        if (domains.Count == 0 || domains.Any(x => !DomainPattern.IsMatch(x)))
            throw new ArgumentException("Provide at least one valid email domain, for example university.edu.vn.", nameof(values));
        if (domains.Distinct(StringComparer.OrdinalIgnoreCase).Count() != domains.Count)
            throw new ArgumentException("Email domains must not contain duplicates.", nameof(values));
        return domains;
    }

    private void AddAudit(Guid? actor, string action, Guid universityId, object? before, object after)
    {
        _db.AuditLogs.Add(new AuditLog
        {
            ActorUserId = actor,
            Action = action,
            EntityName = "University",
            EntityId = universityId,
            BeforeData = before is null ? null : JsonSerializer.Serialize(before),
            AfterData = JsonSerializer.Serialize(after)
        });
    }

    private async Task SaveChangesAsync(CancellationToken cancellationToken)
    {
        try
        {
            await _db.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateException exception)
        {
            _logger.LogWarning(exception, "A university update could not be saved.");
            throw new InvalidOperationException("The university or one of its email domains conflicts with existing data.");
        }
    }

    private static UniversityOptionDto Map(University university) => new()
    {
        Id = university.Id,
        Name = university.Name,
        IsActive = university.IsActive,
        EmailDomains = university.EmailDomains
            .Where(x => x.IsActive && !x.IsDeleted)
            .Select(x => x.Domain)
            .OrderBy(x => x)
            .ToArray()
    };
}
