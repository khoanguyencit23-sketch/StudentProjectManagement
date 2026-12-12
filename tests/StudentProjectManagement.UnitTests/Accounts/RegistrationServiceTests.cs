using System.Text.RegularExpressions;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using Moq;
using StudentProjectManagement.Data;
using StudentProjectManagement.DTOs.Auth;
using StudentProjectManagement.Models;
using StudentProjectManagement.Services;
using StudentProjectManagement.Services.Interfaces;

namespace StudentProjectManagement.UnitTests.Accounts;

public sealed class RegistrationServiceTests
{
    private static readonly Guid UniversityId = Guid.Parse("a1d9c10b-35a2-4c55-8b19-87d0f70d5f41");

    [Fact]
    public async Task VerifyRegistrationOtp_CreatesVerifiedPendingAccount_WithoutGrantingSystemRole()
    {
        await using var db = CreateDbContext();
        await SeedUniversityAsync(db);
        var emailSender = new CapturingEmailSender();
        var service = CreateService(db, emailSender);

        await service.SendRegistrationOtpAsync(CreateRequest());
        var code = ExtractOtp(emailSender.LastBody);

        var result = await service.VerifyRegistrationOtpAsync(new VerifyRegistrationOtpRequest
        {
            FullName = "Test Student",
            Email = "student@eiu.edu.vn",
            RequestedRole = "Student",
            Password = "Student@12345",
            Otp = code
        });

        var user = await db.Users.SingleAsync(x => x.NormalizedEmail == "STUDENT@EIU.EDU.VN");
        Assert.Equal(user.Id, result.UserId);
        Assert.Equal(EmailVerificationStatus.Verified, user.EmailVerificationStatus);
        Assert.Equal(ApprovalStatus.Pending, user.ApprovalStatus);
        Assert.Equal(AccountStatus.Active, user.AccountStatus);
        Assert.Equal("Student", user.RequestedRole);
        Assert.Empty(user.UserRoles);
        Assert.Null(user.RefreshTokenHash);
        Assert.NotNull(user.PasswordHash);
        var initialHistory = await db.AccountApprovalHistories.SingleAsync(x => x.UserId == user.Id);
        Assert.Equal(ApprovalHistoryAction.Submitted, initialHistory.Action);
        Assert.Equal(ApprovalStatus.Pending, initialHistory.NewApprovalStatus);
        Assert.NotEqual("Student@12345", user.PasswordHash);
        Assert.Equal("Verified", result.EmailVerificationStatus);
        Assert.Equal("Pending", result.ApprovalStatus);
    }

    [Fact]
    public async Task VerifyRegistrationOtp_AllowsReRegistrationWhenPreviousAccountWasSoftDeleted_AndCreatesPendingAccount()
    {
        await using var db = CreateDbContext();
        await SeedUniversityAsync(db);

        var deletedAccount = new User
        {
            FullName = "Former Student",
            Email = "student@eiu.edu.vn",
            NormalizedEmail = "STUDENT@EIU.EDU.VN",
            PasswordHash = BCrypt.Net.BCrypt.HashPassword("Former@12345"),
            EmailVerificationStatus = EmailVerificationStatus.Verified,
            ApprovalStatus = ApprovalStatus.Approved,
            AccountStatus = AccountStatus.Active,
            IsDeleted = true,
            UniversityId = UniversityId
        };
        db.Users.Add(deletedAccount);
        await db.SaveChangesAsync();

        var sender = new CapturingEmailSender();
        var service = CreateService(db, sender);
        await service.SendRegistrationOtpAsync(CreateRequest());
        var code = ExtractOtp(sender.LastBody);

        var result = await service.VerifyRegistrationOtpAsync(new VerifyRegistrationOtpRequest
        {
            FullName = "Re-Registered Student",
            Email = "student@eiu.edu.vn",
            RequestedRole = "Student",
            Password = "NewStudent@12345",
            Otp = code
        });

        var accounts = await db.Users.IgnoreQueryFilters()
            .Where(x => x.NormalizedEmail == "STUDENT@EIU.EDU.VN")
            .OrderBy(x => x.CreatedAt)
            .ToListAsync();

        Assert.Equal(2, accounts.Count);
        Assert.Contains(accounts, x => x.Id == deletedAccount.Id && x.IsDeleted);

        var newAccount = Assert.Single(accounts, x => !x.IsDeleted);
        Assert.NotEqual(deletedAccount.Id, newAccount.Id);
        Assert.Equal(result.UserId, newAccount.Id);
        Assert.Equal("Re-Registered Student", newAccount.FullName);
        Assert.Equal(ApprovalStatus.Pending, newAccount.ApprovalStatus);
        Assert.Equal(AccountStatus.Active, newAccount.AccountStatus);
        Assert.Equal(EmailVerificationStatus.Verified, newAccount.EmailVerificationStatus);
        Assert.Equal("Student", newAccount.RequestedRole);
        Assert.Empty(await db.UserRoles.Where(x => x.UserId == newAccount.Id).ToListAsync());

        var submission = await db.AccountApprovalHistories.SingleAsync(x => x.UserId == newAccount.Id);
        Assert.Equal(ApprovalHistoryAction.Submitted, submission.Action);
        Assert.Equal(ApprovalStatus.Pending, submission.NewApprovalStatus);
    }

    [Fact]
    public async Task UserEmailUniqueIndex_IsFilteredToActiveAccountsOnly()
    {
        await using var db = CreateDbContext();
        var emailIndex = db.Model.FindEntityType(typeof(User))!
            .GetIndexes()
            .Single(x => x.Properties.Any(p => p.Name == nameof(User.NormalizedEmail)));

        Assert.True(emailIndex.IsUnique);
        Assert.Equal("[IsDeleted] = 0", emailIndex.GetFilter());
    }

    [Fact]
    public async Task SendRegistrationOtp_RejectsEmailFromAnotherUniversityDomain()
    {
        await using var db = CreateDbContext();
        await SeedUniversityAsync(db);
        var service = CreateService(db, new CapturingEmailSender());
        var request = new SendRegistrationOtpRequest
        {
            FullName = "Test Student",
            Email = "student@gmail.com",
            RequestedRole = "Student",
            Password = "Student@12345"
        };

        await Assert.ThrowsAsync<ArgumentException>(() => service.SendRegistrationOtpAsync(request));
    }

    [Fact]
    public async Task VerifyRegistrationOtp_InvalidCode_IncrementsFailedAttempts()
    {
        await using var db = CreateDbContext();
        await SeedUniversityAsync(db);
        var sender = new CapturingEmailSender();
        var service = CreateService(db, sender);
        await service.SendRegistrationOtpAsync(CreateRequest());
        var generatedCode = ExtractOtp(sender.LastBody);
        var invalidCode = generatedCode == "000000" ? "999999" : "000000";

        var exception = await Assert.ThrowsAsync<ArgumentException>(() =>
            service.VerifyRegistrationOtpAsync(new VerifyRegistrationOtpRequest
            {
                FullName = "Test Student",
                Email = "student@eiu.edu.vn",
                    RequestedRole = "Student",
                Password = "Student@12345",
                Otp = invalidCode
            }));

        Assert.Contains("incorrect", exception.Message, StringComparison.OrdinalIgnoreCase);
        var challenge = await db.OneTimePasswords.SingleAsync();
        Assert.Equal(1, challenge.FailedAttempts);
        Assert.Null(challenge.ConsumedAt);
        Assert.Empty(await db.Users.ToListAsync());
    }

    [Fact]
    public async Task VerifyRegistrationOtp_LocksChallengeAfterMaximumIncorrectAttempts()
    {
        await using var db = CreateDbContext();
        await SeedUniversityAsync(db);
        var sender = new CapturingEmailSender();
        var service = CreateService(db, sender);
        await service.SendRegistrationOtpAsync(CreateRequest());
        var generatedCode = ExtractOtp(sender.LastBody);
        var invalidCode = generatedCode == "000000" ? "999999" : "000000";

        for (var attempt = 0; attempt < 5; attempt++)
        {
            await Assert.ThrowsAsync<ArgumentException>(() =>
                service.VerifyRegistrationOtpAsync(new VerifyRegistrationOtpRequest
                {
                    FullName = "Test Student",
                    Email = "student@eiu.edu.vn",
                            RequestedRole = "Student",
                    Password = "Student@12345",
                    Otp = invalidCode
                }));
        }

        var challenge = await db.OneTimePasswords.SingleAsync();
        Assert.Equal(5, challenge.FailedAttempts);
        Assert.NotNull(challenge.InvalidatedAt);
        Assert.NotNull(challenge.LockedUntil);
        Assert.True(challenge.LockedUntil.HasValue && challenge.LockedUntil.Value > DateTimeOffset.UtcNow);
        await Assert.ThrowsAsync<InvalidOperationException>(() => service.SendRegistrationOtpAsync(CreateRequest()));
    }

    [Fact]
    public async Task SendRegistrationOtp_RejectsResendBeforeCooldownExpires()
    {
        await using var db = CreateDbContext();
        await SeedUniversityAsync(db);
        var service = CreateService(db, new CapturingEmailSender());
        await service.SendRegistrationOtpAsync(CreateRequest());

        var exception = await Assert.ThrowsAsync<InvalidOperationException>(() =>
            service.SendRegistrationOtpAsync(CreateRequest()));

        Assert.Contains("wait", exception.Message, StringComparison.OrdinalIgnoreCase);
        Assert.Single(await db.OneTimePasswords.ToListAsync());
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

    private static async Task SeedUniversityAsync(ApplicationDbContext db)
    {
        var university = new University
        {
            Id = UniversityId,
            Name = "Eastern International University",
            IsActive = true
        };
        university.EmailDomains.Add(new UniversityEmailDomain
        {
            Domain = "eiu.edu.vn",
            NormalizedDomain = "eiu.edu.vn",
            IsActive = true
        });
        db.Universities.Add(university);
        await db.SaveChangesAsync();
    }

    private static RegistrationService CreateService(ApplicationDbContext db, CapturingEmailSender sender)
    {
        var options = Options.Create(new OtpOptions
        {
            Length = 6,
            ExpirationMinutes = 5,
            MaxAttempts = 5,
            ResendIntervalSeconds = 60,
            HashKey = "TEST_ONLY_OTP_HASH_KEY_WITH_AT_LEAST_32_BYTES_123456789"
        });
        return new RegistrationService(db, sender, options, TimeProvider.System);
    }

    private static SendRegistrationOtpRequest CreateRequest() => new()
    {
        FullName = "Test Student",
        Email = "student@eiu.edu.vn",
        RequestedRole = "Student",
        Password = "Student@12345"
    };

    private static string ExtractOtp(string? body)
    {
        var match = Regex.Match(body ?? string.Empty, @"(?<!\d)\d{6}(?!\d)");
        Assert.True(match.Success, "The fake email should contain a six-digit OTP.");
        return match.Value;
    }

    private sealed class CapturingEmailSender : IEmailSender
    {
        public string? LastBody { get; private set; }

        public Task SendEmailAsync(string recipient, string subject, string plainTextBody,
            CancellationToken cancellationToken = default)
        {
            LastBody = plainTextBody;
            return Task.CompletedTask;
        }
    }
}
