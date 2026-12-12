using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Hosting;
using Moq;
using StudentProjectManagement.Authorization;
using StudentProjectManagement.Data;
using StudentProjectManagement.Models;
using StudentProjectManagement.Services.Interfaces;

namespace StudentProjectManagement.UnitTests.Accounts;

public sealed class AccountAuthorizationHandlerTests
{
    [Fact]
    public async Task ApprovedActiveVerifiedAccount_WithCurrentRoleAndTokenVersion_IsAuthorized()
    {
        await using var db = CreateDbContext();
        var user = await SeedUserAsync(db, ApprovalStatus.Approved, AccountStatus.Active, "Student");
        var result = await AuthorizeAsync(db, user, "Student", user.TokenVersion,
            allowPendingOrRejected: false);

        Assert.True(result);
    }

    [Fact]
    public async Task PendingAccount_CanUseSelfServicePolicy_ButCannotUseBusinessPolicy()
    {
        await using var db = CreateDbContext();
        var user = await SeedUserAsync(db, ApprovalStatus.Pending, AccountStatus.Active, null);

        var selfService = await AuthorizeAsync(db, user, "Pending", user.TokenVersion,
            allowPendingOrRejected: true);
        var business = await AuthorizeAsync(db, user, "Pending", user.TokenVersion,
            allowPendingOrRejected: false);

        Assert.True(selfService);
        Assert.False(business);
    }

    [Fact]
    public async Task RejectedAccount_CannotUseBusinessPolicy()
    {
        await using var db = CreateDbContext();
        var user = await SeedUserAsync(db, ApprovalStatus.Rejected, AccountStatus.Active, null);

        var result = await AuthorizeAsync(db, user, "Rejected", user.TokenVersion,
            allowPendingOrRejected: false);

        Assert.False(result);
    }

    [Fact]
    public async Task RejectedAccount_CanUseOnlySelfServicePolicy()
    {
        await using var db = CreateDbContext();
        var user = await SeedUserAsync(db, ApprovalStatus.Rejected, AccountStatus.Active, null);

        var selfService = await AuthorizeAsync(db, user, "Rejected", user.TokenVersion,
            allowPendingOrRejected: true);
        var previousPendingToken = await AuthorizeAsync(db, user, "Pending", user.TokenVersion,
            allowPendingOrRejected: true);
        var business = await AuthorizeAsync(db, user, "Rejected", user.TokenVersion,
            allowPendingOrRejected: false);

        Assert.True(selfService);
        Assert.True(previousPendingToken);
        Assert.False(business);
    }

    [Fact]
    public async Task LockedAccount_IsDeniedEvenWithMatchingTokenClaims()
    {
        await using var db = CreateDbContext();
        var user = await SeedUserAsync(db, ApprovalStatus.Approved, AccountStatus.Locked, "Student");

        var result = await AuthorizeAsync(db, user, "Student", user.TokenVersion,
            allowPendingOrRejected: false);

        Assert.False(result);
    }

    [Fact]
    public async Task OldTokenVersion_IsDeniedAfterSecuritySensitiveChange()
    {
        await using var db = CreateDbContext();
        var user = await SeedUserAsync(db, ApprovalStatus.Approved, AccountStatus.Active, "Student");

        var result = await AuthorizeAsync(db, user, "Student", Guid.NewGuid(),
            allowPendingOrRejected: false);

        Assert.False(result);
    }


    [Fact]
    public async Task DevelopmentLocalAdmin_WithApprovedActiveVerifiedAccount_IsAuthorized()
    {
        await using var db = CreateDbContext();
        var user = await SeedUserAsync(db, ApprovalStatus.Approved, AccountStatus.Active, "Admin",
            "admin@cpms.local");

        var result = await AuthorizeAsync(db, user, "Admin", user.TokenVersion,
            allowPendingOrRejected: false, hostEnvironment: CreateEnvironment(Environments.Development));

        Assert.True(result);
    }

    [Fact]
    public async Task DevelopmentLocalAccountWithoutAdminRole_IsDenied()
    {
        await using var db = CreateDbContext();
        var user = await SeedUserAsync(db, ApprovalStatus.Approved, AccountStatus.Active, "Student",
            "admin@cpms.local");

        var result = await AuthorizeAsync(db, user, "Student", user.TokenVersion,
            allowPendingOrRejected: false, hostEnvironment: CreateEnvironment(Environments.Development));

        Assert.False(result);
    }

    [Fact]
    public async Task LocalAdmin_IsDeniedOutsideDevelopment()
    {
        await using var db = CreateDbContext();
        var user = await SeedUserAsync(db, ApprovalStatus.Approved, AccountStatus.Active, "Admin",
            "admin@cpms.local");

        var result = await AuthorizeAsync(db, user, "Admin", user.TokenVersion,
            allowPendingOrRejected: false, hostEnvironment: CreateEnvironment(Environments.Production));

        Assert.False(result);
    }

    [Fact]
    public async Task ChangedDatabaseRole_DoesNotHonorOldRoleClaim()
    {
        await using var db = CreateDbContext();
        var user = await SeedUserAsync(db, ApprovalStatus.Approved, AccountStatus.Active, "Lecturer");

        var result = await AuthorizeAsync(db, user, "Student", user.TokenVersion,
            allowPendingOrRejected: false);

        Assert.False(result);
    }

    private static ApplicationDbContext CreateDbContext()
    {
        var options = new DbContextOptionsBuilder<ApplicationDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options;
        var currentUser = new Mock<ICurrentUserService>();
        currentUser.SetupGet(x => x.UserId).Returns((Guid?)null);
        return new ApplicationDbContext(options, currentUser.Object);
    }

    private static async Task<User> SeedUserAsync(
        ApplicationDbContext db,
        ApprovalStatus approval,
        AccountStatus accountStatus,
        string? roleName,
        string email = "policy-test@eiu.edu.vn")
    {
        var user = new User
        {
            FullName = "Policy Test User",
            Email = email,
            NormalizedEmail = email.Trim().ToUpperInvariant(),
            EmailVerificationStatus = EmailVerificationStatus.Verified,
            ApprovalStatus = approval,
            AccountStatus = accountStatus
        };

        if (roleName is not null)
        {
            var role = new Role { Name = roleName, Description = "Test role" };
            user.UserRoles.Add(new UserRoleAssignment
            {
                User = user,
                UserId = user.Id,
                Role = role,
                RoleId = role.Id
            });
            db.Roles.Add(role);
        }

        db.Users.Add(user);
        await db.SaveChangesAsync();
        return user;
    }

    private static async Task<bool> AuthorizeAsync(
        ApplicationDbContext db,
        User user,
        string role,
        Guid tokenVersion,
        bool allowPendingOrRejected,
        IHostEnvironment? hostEnvironment = null)
    {
        var claims = new[]
        {
            new Claim(ClaimTypes.NameIdentifier, user.Id.ToString()),
            new Claim(ClaimTypes.Role, role),
            new Claim("token_version", tokenVersion.ToString())
        };
        var principal = new ClaimsPrincipal(new ClaimsIdentity(claims, "UnitTest"));
        var requirement = new AccountAccessRequirement(allowPendingOrRejected);
        var authorizationContext = new AuthorizationHandlerContext([requirement], principal, null);
        var handler = new AccountAuthorizationHandler(
            db,
            new HttpContextAccessor { HttpContext = new DefaultHttpContext() },
            hostEnvironment);

        await handler.HandleAsync(authorizationContext);
        return authorizationContext.HasSucceeded;
    }

    private static IHostEnvironment CreateEnvironment(string environmentName)
    {
        var environment = new Mock<IHostEnvironment>();
        environment.SetupGet(x => x.EnvironmentName).Returns(environmentName);
        return environment.Object;
    }
}
