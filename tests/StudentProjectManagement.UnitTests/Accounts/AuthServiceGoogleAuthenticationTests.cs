using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Moq;
using StudentProjectManagement.Data;
using StudentProjectManagement.DTOs.Auth;
using StudentProjectManagement.Models;
using StudentProjectManagement.Services;
using StudentProjectManagement.Services.Interfaces;

namespace StudentProjectManagement.UnitTests.Accounts;

public sealed class AuthServiceGoogleAuthenticationTests
{
    [Fact]
    public async Task GoogleLogin_DoesNotLinkToExistingEmailPasswordAccount()
    {
        await using var db = CreateDb();
        db.Users.Add(CreatePasswordUser());
        await db.SaveChangesAsync();
        var service = CreateService(db);

        var exception = await Assert.ThrowsAsync<UnauthorizedAccessException>(() =>
            service.GoogleLoginAsync(new GoogleLoginRequest { IdToken = "valid-google-id-token" }));

        Assert.Contains("not supported", exception.Message, StringComparison.OrdinalIgnoreCase);
        Assert.Empty(await db.UserExternalLogins.ToListAsync());
    }

    [Fact]
    public async Task GoogleLogin_RejectsLegacyAutoLinkedEmailPasswordAccount()
    {
        await using var db = CreateDb();
        var user = CreatePasswordUser();
        db.Users.Add(user);
        db.UserExternalLogins.Add(new UserExternalLogin
        {
            UserId = user.Id,
            Provider = "Google",
            ProviderSubject = "legacy-google-subject",
            ProviderEmail = user.Email,
            IsEmailVerified = true
        });
        await db.SaveChangesAsync();
        var service = CreateService(db, "legacy-google-subject");

        var exception = await Assert.ThrowsAsync<UnauthorizedAccessException>(() =>
            service.GoogleLoginAsync(new GoogleLoginRequest { IdToken = "valid-google-id-token" }));

        Assert.Contains("original sign-in method", exception.Message, StringComparison.OrdinalIgnoreCase);
    }

    private static ApplicationDbContext CreateDb()
    {
        var options = new DbContextOptionsBuilder<ApplicationDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString()).Options;
        var currentUser = new Mock<ICurrentUserService>();
        currentUser.SetupGet(x => x.UserId).Returns((Guid?)null);
        return new ApplicationDbContext(options, currentUser.Object);
    }

    private static User CreatePasswordUser() => new()
    {
        FullName = "Email Password User",
        Email = "user@eiu.edu.vn",
        NormalizedEmail = "USER@EIU.EDU.VN",
        PasswordHash = BCrypt.Net.BCrypt.HashPassword("Password123")
    };

    private static AuthService CreateService(ApplicationDbContext db, string subject = "new-google-subject")
    {
        var validator = new Mock<IGoogleIdTokenValidator>();
        validator.Setup(x => x.ValidateAsync(It.IsAny<string>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new GoogleIdentity(subject, "user@eiu.edu.vn", "Test User", true));

        return new AuthService(db, Mock.Of<IJwtTokenService>(), validator.Object,
            Mock.Of<ILogger<AuthService>>(), TimeProvider.System);
    }
}
