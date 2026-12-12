using System.Text.RegularExpressions;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Moq;
using StudentProjectManagement.Data;
using StudentProjectManagement.DTOs.Auth;
using StudentProjectManagement.Models;
using StudentProjectManagement.Services;
using StudentProjectManagement.Services.Interfaces;

namespace StudentProjectManagement.UnitTests.Accounts;

public sealed class PasswordServiceTests
{
    [Fact]
    public async Task GoogleOnlyAccount_CannotSetPasswordOrLinkEmailPasswordAuthentication()
    {
        await using var db = CreateDb();
        var user = new User
        {
            FullName = "Google User",
            Email = "google@eiu.edu.vn",
            NormalizedEmail = "GOOGLE@EIU.EDU.VN",
            PasswordHash = null,
            RefreshTokenHash = "old-refresh-hash",
            RefreshTokenExpiresAt = DateTimeOffset.UtcNow.AddDays(2)
        };
        db.Users.Add(user);
        db.UserExternalLogins.Add(new UserExternalLogin
        {
            UserId = user.Id, Provider = "Google", ProviderSubject = "google-subject-1",
            ProviderEmail = user.Email, IsEmailVerified = true
        });
        await db.SaveChangesAsync();

        var sender = new FakeEmailSender();
        var service = CreateService(db, sender);
        var response = await service.SendPasswordOtpAsync(new SendPasswordOtpRequest { Email = user.Email }, null);

        Assert.NotNull(response.Message);
        Assert.Null(sender.Body);
        Assert.Empty(await db.OneTimePasswords.ToListAsync());
        await Assert.ThrowsAsync<UnauthorizedAccessException>(() => service.ResetPasswordAsync(
            new ResetPasswordRequest { Email = user.Email, Otp = "123456", NewPassword = "NewPassword123" }, null));
        Assert.Null((await db.Users.SingleAsync(x => x.Id == user.Id)).PasswordHash);
    }

    [Fact]
    public async Task ExistingPasswordAccount_UsesRecoveryPurpose()
    {
        await using var db = CreateDb();
        var user = CreateUser("student@eiu.edu.vn", "OldPassword123");
        db.Users.Add(user);
        await db.SaveChangesAsync();

        var sender = new FakeEmailSender();
        var service = CreateService(db, sender);
        await service.SendPasswordOtpAsync(new SendPasswordOtpRequest { Email = user.Email }, null);

        var challenge = await db.OneTimePasswords.SingleAsync();
        Assert.Equal(OtpPurpose.PasswordRecovery, challenge.Purpose);
        Assert.DoesNotContain(ExtractOtp(sender.Body), challenge.CodeHash);
    }

    [Fact]
    public async Task InvalidOtp_IncrementsAttemptCount_AndDoesNotChangePassword()
    {
        await using var db = CreateDb();
        var user = CreateUser("student@eiu.edu.vn", "OldPassword123");
        var originalHash = user.PasswordHash;
        db.Users.Add(user);
        await db.SaveChangesAsync();

        var sender = new FakeEmailSender();
        var service = CreateService(db, sender);
        await service.SendPasswordOtpAsync(new SendPasswordOtpRequest { Email = user.Email }, null);
        var generated = ExtractOtp(sender.Body);
        var invalid = generated == "000000" ? "999999" : "000000";

        await Assert.ThrowsAsync<ArgumentException>(() => service.ResetPasswordAsync(
            new ResetPasswordRequest { Email = user.Email, Otp = invalid, NewPassword = "NewPassword123" }, null));

        var challenge = await db.OneTimePasswords.SingleAsync();
        Assert.Equal(1, challenge.FailedAttempts);
        Assert.Equal(originalHash, (await db.Users.SingleAsync(x => x.Id == user.Id)).PasswordHash);
    }


    [Fact]
    public async Task PasswordOtp_LocksVerificationAndResendAfterFiveIncorrectAttempts()
    {
        await using var db = CreateDb();
        var user = CreateUser("student@eiu.edu.vn", "OldPassword123");
        db.Users.Add(user);
        await db.SaveChangesAsync();

        var sender = new FakeEmailSender();
        var service = CreateService(db, sender);
        await service.SendPasswordOtpAsync(new SendPasswordOtpRequest { Email = user.Email }, null);
        var generated = ExtractOtp(sender.Body);
        var invalid = generated == "000000" ? "999999" : "000000";
        var request = new ResetPasswordRequest { Email = user.Email, Otp = invalid, NewPassword = "NewPassword123" };

        for (var attempt = 0; attempt < 5; attempt++)
        {
            await Assert.ThrowsAsync<ArgumentException>(() => service.ResetPasswordAsync(request, null));
        }

        var challenge = await db.OneTimePasswords.SingleAsync();
        Assert.Equal(5, challenge.FailedAttempts);
        Assert.NotNull(challenge.InvalidatedAt);
        Assert.True(challenge.LockedUntil.HasValue && challenge.LockedUntil.Value > DateTimeOffset.UtcNow);
        await Assert.ThrowsAsync<InvalidOperationException>(() =>
            service.SendPasswordOtpAsync(new SendPasswordOtpRequest { Email = user.Email }, null));
    }

    [Fact]
    public async Task PasswordSetupOtp_CannotBeReused()
    {
        await using var db = CreateDb();
        var user = CreateUser("student@eiu.edu.vn", null);
        db.Users.Add(user);
        await db.SaveChangesAsync();

        var sender = new FakeEmailSender();
        var service = CreateService(db, sender);
        await service.SendPasswordOtpAsync(new SendPasswordOtpRequest { Email = user.Email }, null);
        var otp = ExtractOtp(sender.Body);
        var request = new ResetPasswordRequest { Email = user.Email, Otp = otp, NewPassword = "NewPassword123" };

        await service.ResetPasswordAsync(request, null);
        await Assert.ThrowsAsync<ArgumentException>(() => service.ResetPasswordAsync(request, null));
    }

    [Fact]
    public async Task AuthenticatedUser_CannotRequestOtpForAnotherEmail()
    {
        await using var db = CreateDb();
        var user = CreateUser("student@eiu.edu.vn", null);
        db.Users.Add(user);
        await db.SaveChangesAsync();
        var service = CreateService(db, new FakeEmailSender());

        await Assert.ThrowsAsync<UnauthorizedAccessException>(() =>
            service.SendPasswordOtpAsync(
                new SendPasswordOtpRequest { Email = "other@eiu.edu.vn" }, user.Id));
    }

    private static ApplicationDbContext CreateDb()
    {
        var options = new DbContextOptionsBuilder<ApplicationDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString()).Options;
        var currentUser = new Mock<ICurrentUserService>();
        currentUser.SetupGet(x => x.UserId).Returns((Guid?)null);
        return new ApplicationDbContext(options, currentUser.Object);
    }

    private static User CreateUser(string email, string? password)
    {
        return new User
        {
            FullName = "Test User",
            Email = email,
            NormalizedEmail = email.Trim().ToUpperInvariant(),
            PasswordHash = password is null ? null : BCrypt.Net.BCrypt.HashPassword(password)
        };
    }

    private static PasswordService CreateService(ApplicationDbContext db, FakeEmailSender sender)
    {
        var options = Options.Create(new OtpOptions
        {
            Length = 6, ExpirationMinutes = 5, MaxAttempts = 5, ResendIntervalSeconds = 60,
            HashKey = "TEST_ONLY_OTP_HASH_KEY_WITH_AT_LEAST_32_BYTES_123456789"
        });
        var logger = new Mock<ILogger<PasswordService>>().Object;
        return new PasswordService(db, sender, options, TimeProvider.System, logger);
    }

    private static string ExtractOtp(string? body)
    {
        var match = Regex.Match(body ?? string.Empty, @"(?<!\d)\d{6}(?!\d)");
        Assert.True(match.Success, "The fake email should contain a six-digit OTP.");
        return match.Value;
    }

    private sealed class FakeEmailSender : IEmailSender
    {
        public string? Body { get; private set; }
        public Task SendEmailAsync(string recipient, string subject, string plainTextBody,
            CancellationToken cancellationToken = default)
        {
            Body = plainTextBody;
            return Task.CompletedTask;
        }
    }
}
