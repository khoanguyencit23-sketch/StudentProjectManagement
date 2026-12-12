using Microsoft.Extensions.Hosting;
using StudentProjectManagement.Models;

namespace StudentProjectManagement.Services;

/// <summary>
/// Allows only the two pre-seeded local Admin accounts during Development.
/// This exception must never be used in Production or grant a role to an account.
/// </summary>
public static class DevelopmentLocalAdminPolicy
{
    private static readonly HashSet<string> AllowedEmails = new(StringComparer.Ordinal)
    {
        "ADMIN@SPM.LOCAL",
        "ADMIN@CPMS.LOCAL"
    };

    public static bool IsAllowed(User? user, IHostEnvironment? environment)
    {
        if (environment?.IsDevelopment() != true || user is null)
            return false;

        var normalizedEmail = string.IsNullOrWhiteSpace(user.NormalizedEmail)
            ? user.Email.Trim().ToUpperInvariant()
            : user.NormalizedEmail.Trim().ToUpperInvariant();

        return AllowedEmails.Contains(normalizedEmail) &&
               user.UserRoles.Any(x => string.Equals(
                   x.Role.Name, nameof(UserRole.Admin), StringComparison.OrdinalIgnoreCase));
    }
}
