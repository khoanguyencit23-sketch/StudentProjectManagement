using Microsoft.AspNetCore.Authorization;
using System.Security.Claims;
using Microsoft.EntityFrameworkCore;
using StudentProjectManagement.Data;
using StudentProjectManagement.Models;

namespace StudentProjectManagement.Middleware;

/// <summary>
/// Revalidates account state and the current database role on every authenticated API request.
/// This makes account locks and role changes effective even while an access token is unexpired.
/// Pending/Rejected users may only access their own account-status/history/resubmission endpoints.
/// </summary>
public sealed class AccountAuthorizationMiddleware
{
    private readonly RequestDelegate _next;
    private readonly ILogger<AccountAuthorizationMiddleware> _logger;

    public AccountAuthorizationMiddleware(RequestDelegate next, ILogger<AccountAuthorizationMiddleware> logger)
    {
        _next = next;
        _logger = logger;
    }

    public async Task InvokeAsync(HttpContext context, ApplicationDbContext db)
    {
        var principal = context.User;
        if (principal.Identity?.IsAuthenticated != true ||
            context.GetEndpoint()?.Metadata.GetMetadata<IAllowAnonymous>() is not null)
        {
            await _next(context);
            return;
        }

        var userIdValue = principal.FindFirstValue(ClaimTypes.NameIdentifier)
                          ?? principal.FindFirstValue("sub");
        if (!Guid.TryParse(userIdValue, out var userId))
        {
            await Forbid(context, "The access token does not identify a valid account.");
            return;
        }

        var account = await db.Users.AsNoTracking()
            .Where(x => x.Id == userId)
            .Select(x => new
            {
                x.AccountStatus,
                x.EmailVerificationStatus,
                x.ApprovalStatus,
                CurrentRole = x.UserRoles.Select(r => r.Role.Name).OrderBy(n => n).FirstOrDefault()
            })
            .SingleOrDefaultAsync(context.RequestAborted);

        if (account is null || account.AccountStatus != AccountStatus.Active)
        {
            await Forbid(context, "This account is unavailable or locked.");
            return;
        }

        if (account.EmailVerificationStatus != EmailVerificationStatus.Verified)
        {
            await Forbid(context, "Email verification is required.");
            return;
        }

        var tokenRole = principal.FindFirstValue(ClaimTypes.Role)
                        ?? principal.FindFirstValue("role");
        var isAccountArea = context.Request.Path.StartsWithSegments("/api/v1/Account",
            StringComparison.OrdinalIgnoreCase);

        if (account.ApprovalStatus is ApprovalStatus.Pending or ApprovalStatus.Rejected)
        {
            var expectedRestrictedRole = account.ApprovalStatus.ToString();
            if (!isAccountArea || !string.Equals(tokenRole, expectedRestrictedRole, StringComparison.Ordinal))
            {
                await Forbid(context, account.ApprovalStatus == ApprovalStatus.Pending
                    ? "Your account is awaiting administrator approval."
                    : "Your account was rejected. Access is limited to account status and resubmission.");
                return;
            }
        }
        else if (account.ApprovalStatus != ApprovalStatus.Approved ||
                 string.IsNullOrWhiteSpace(account.CurrentRole) ||
                 !string.Equals(tokenRole, account.CurrentRole, StringComparison.Ordinal))
        {
            await Forbid(context, "Your account permissions have changed. Sign in again to refresh your access.");
            return;
        }

        await _next(context);
    }

    private async Task Forbid(HttpContext context, string message)
    {
        if (context.Response.HasStarted)
        {
            _logger.LogWarning("Could not return authorization response because the response has already started.");
            return;
        }

        context.Response.StatusCode = StatusCodes.Status403Forbidden;
        context.Response.ContentType = "application/json";
        await context.Response.WriteAsJsonAsync(new
        {
            success = false,
            code = "ACCOUNT_ACCESS_RESTRICTED",
            message,
            traceId = context.TraceIdentifier
        }, context.RequestAborted);
    }
}