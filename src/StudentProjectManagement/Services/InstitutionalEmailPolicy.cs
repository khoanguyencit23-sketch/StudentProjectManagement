using Microsoft.EntityFrameworkCore;
using StudentProjectManagement.Data;
using StudentProjectManagement.Models;

namespace StudentProjectManagement.Services;

/// <summary>
/// Version 1 institution policy. The public API deliberately does not expose
/// university/domain management; all new accounts belong to EIU.
/// </summary>
public static class InstitutionalEmailPolicy
{
    public const string UniversityName = "Eastern International University";
    public const string Domain = "eiu.edu.vn";

    public static bool IsEiuEmail(string? email)
    {
        if (string.IsNullOrWhiteSpace(email))
            return false;

        var normalized = email.Trim();
        var atIndex = normalized.IndexOf('@');
        if (atIndex <= 0 || atIndex != normalized.LastIndexOf('@') || atIndex == normalized.Length - 1)
            return false;

        // Exact domain comparison is intentional: no subdomains, suffix matches,
        // trailing dots, or whitespace after the '@' are accepted.
        var domain = normalized[(atIndex + 1)..];
        return string.Equals(domain, Domain, StringComparison.OrdinalIgnoreCase);
    }

    public static async Task<University> LoadEiuUniversityAsync(
        ApplicationDbContext dbContext,
        CancellationToken cancellationToken = default)
    {
        var university = await dbContext.Universities
            .Include(x => x.EmailDomains)
            .SingleOrDefaultAsync(x => x.Name == UniversityName && x.IsActive &&
                x.EmailDomains.Any(d => d.IsActive && !d.IsDeleted && d.NormalizedDomain == Domain),
                cancellationToken);

        return university ?? throw new InvalidOperationException(
            "Eastern International University (EIU) with the eiu.edu.vn email domain has not been initialized. Run database initialization before accepting registrations.");
    }
}
