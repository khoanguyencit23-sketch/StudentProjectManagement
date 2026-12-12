using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Moq;
using StudentProjectManagement.Data;
using StudentProjectManagement.DTOs.Auth;
using StudentProjectManagement.Models;
using StudentProjectManagement.Services;
using StudentProjectManagement.Services.Interfaces;

namespace StudentProjectManagement.UnitTests.Accounts;

public sealed class AuthServiceLockoutTests
{
    [Fact]
    public async Task Login_LocksEmailPasswordAfterFiveConsecutiveFailures()
    {
        var options = new DbContextOptionsBuilder<ApplicationDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString()).Options;
        var currentUser = new Mock<ICurrentUserService>();
        currentUser.SetupGet(x => x.UserId).Returns((Guid?)null);
        await using var db = new ApplicationDbContext(options, currentUser.Object);
        var user = new User
        {
            FullName = "Test Student", Email = "student@eiu.edu.vn",
            NormalizedEmail = "STUDENT@EIU.EDU.VN",
            PasswordHash = BCrypt.Net.BCrypt.HashPassword("CorrectPassword123")
        };
        db.Users.Add(user);
        await db.SaveChangesAsync();

        var service = new AuthService(db, Mock.Of<IJwtTokenService>(), Mock.Of<IGoogleIdTokenValidator>(),
            Mock.Of<ILogger<AuthService>>(), TimeProvider.System);

        for (var attempt = 0; attempt < 5; attempt++)
        {
            await Assert.ThrowsAsync<UnauthorizedAccessException>(() => service.LoginAsync(
                new LoginRequest { Email = user.Email, Password = "WrongPassword123" }));
        }

        var stored = await db.Users.SingleAsync(x => x.Id == user.Id);
        Assert.Equal(5, stored.FailedLoginAttempts);
        Assert.True(stored.LoginLockedUntil.HasValue && stored.LoginLockedUntil.Value > DateTimeOffset.UtcNow);

        var lockedException = await Assert.ThrowsAsync<UnauthorizedAccessException>(() => service.LoginAsync(
            new LoginRequest { Email = user.Email, Password = "CorrectPassword123" }));
        Assert.Contains("temporarily locked", lockedException.Message, StringComparison.OrdinalIgnoreCase);
        Assert.Equal(5, stored.FailedLoginAttempts);
    }
}
