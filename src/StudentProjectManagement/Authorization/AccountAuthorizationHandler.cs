using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Hosting;
using StudentProjectManagement.Data;
using StudentProjectManagement.Models;
using StudentProjectManagement.Services;

namespace StudentProjectManagement.Authorization;

/// <summary>
/// Revalidates current account state, token version, approval status and role
/// from the database whenever a policy-protected endpoint is authorized.
/// </summary>
public sealed class AccountAuthorizationHandler : AuthorizationHandler<AccountAccessRequirement>
{
    private readonly ApplicationDbContext _db;
    private readonly IHttpContextAccessor _httpContextAccessor;
    private readonly IHostEnvironment? _hostEnvironment;

    public AccountAuthorizationHandler(
        ApplicationDbContext db,
        IHttpContextAccessor httpContextAccessor,
        IHostEnvironment? hostEnvironment = null)
    {
        _db = db;
        _httpContextAccessor = httpContextAccessor;
        _hostEnvironment = hostEnvironment;
    }

    protected override async Task HandleRequirementAsync(
        AuthorizationHandlerContext context,
        AccountAccessRequirement requirement)
    {
        var principal = context.User;
        if (principal.Identity?.IsAuthenticated != true)
            return;

        var userIdValue = principal.FindFirstValue(ClaimTypes.NameIdentifier)
                         ?? principal.FindFirstValue("sub");
        var tokenVersionValue = principal.FindFirstValue("token_version");
        var tokenRole = principal.FindFirstValue(ClaimTypes.Role)
                        ?? principal.FindFirstValue("role");

        if (!Guid.TryParse(userIdValue, out var userId) ||
            !Guid.TryParse(tokenVersionValue, out var tokenVersion) ||
            string.IsNullOrWhiteSpace(tokenRole))
            return;

        var cancellationToken = _httpContextAccessor.HttpContext?.RequestAborted ?? CancellationToken.None;
        var user = await _db.Users
            .AsNoTracking()
            .Include(x => x.UserRoles)
                .ThenInclude(x => x.Role)
            .SingleOrDefaultAsync(x => x.Id == userId, cancellationToken);

        if (user is null ||
            user.AccountStatus != AccountStatus.Active ||
            user.EmailVerificationStatus != EmailVerificationStatus.Verified ||
            user.TokenVersion != tokenVersion)
            return;

        // The only non-EIU exception is the two existing local Admin accounts,
        // and only while the API is running in the Development environment.
        if (!InstitutionalEmailPolicy.IsEiuEmail(user.Email) &&
            !DevelopmentLocalAdminPolicy.IsAllowed(user, _hostEnvironment))
            return;

        if (user.ApprovalStatus is ApprovalStatus.Pending or ApprovalStatus.Rejected)
        {
            // Both token labels remain limited to self-service. This also lets a
            // Rejected user keep editing the same profile after resubmitting as Pending.
            var limitedRoleToken = string.Equals(tokenRole, nameof(ApprovalStatus.Pending), StringComparison.Ordinal) ||
                                   string.Equals(tokenRole, nameof(ApprovalStatus.Rejected), StringComparison.Ordinal);
            if (requirement.AllowPendingOrRejected && limitedRoleToken)
                context.Succeed(requirement);

            return;
        }

        if (user.ApprovalStatus != ApprovalStatus.Approved)
            return;

        var currentRole = user.UserRoles
            .Select(x => x.Role.Name)
            .OrderBy(x => x, StringComparer.Ordinal)
            .FirstOrDefault();

        if (!string.IsNullOrWhiteSpace(currentRole) &&
            string.Equals(tokenRole, currentRole, StringComparison.Ordinal))
        {
            context.Succeed(requirement);
        }
    }
}
