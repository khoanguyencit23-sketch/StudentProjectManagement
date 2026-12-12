using System.ComponentModel.DataAnnotations;
using System.Data;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage;
using Microsoft.Extensions.Options;
using StudentProjectManagement.Data;
using StudentProjectManagement.DTOs.Auth;
using StudentProjectManagement.Models;
using StudentProjectManagement.Services.Interfaces;

namespace StudentProjectManagement.Services;

/// <summary>Creates a Pending account only after the EIU email OTP has been verified.</summary>
public sealed class RegistrationService : IRegistrationService
{
    private const int BcryptWorkFactor = 12;
    private readonly ApplicationDbContext _dbContext;
    private readonly IEmailSender _emailSender;
    private readonly OtpOptions _options;
    private readonly TimeProvider _timeProvider;
    private readonly byte[] _hashKey;

    public RegistrationService(
        ApplicationDbContext dbContext,
        IEmailSender emailSender,
        IOptions<OtpOptions> options,
        TimeProvider timeProvider)
    {
        _dbContext = dbContext;
        _emailSender = emailSender;
        _options = options.Value;
        _timeProvider = timeProvider;

        if (_options.Length != 6 || _options.ExpirationMinutes != 5 || _options.MaxAttempts != 5 ||
            _options.ResendIntervalSeconds < 60 || _options.LockoutMinutes != 5)
        {
            throw new InvalidOperationException("Version 1 OTP settings must use 6 digits, 5-minute expiry, 5 attempts, 60-second resend interval and 5-minute lockout.");
        }

        if (string.IsNullOrWhiteSpace(_options.HashKey) || Encoding.UTF8.GetByteCount(_options.HashKey) < 32)
            throw new InvalidOperationException("Otp:HashKey must contain at least 32 UTF-8 bytes.");

        _hashKey = Encoding.UTF8.GetBytes(_options.HashKey);
    }

    public async Task<RegistrationOtpSentResponse> SendRegistrationOtpAsync(
        SendRegistrationOtpRequest request,
        CancellationToken cancellationToken = default)
    {
        var fullName = ValidateFullName(request.FullName);
        var email = ValidateEmail(request.Email);
        var normalizedEmail = NormalizeEmail(email);
        var requestedRole = ValidateRequestedRole(request.RequestedRole);
        ValidatePassword(request.Password);
        if (!InstitutionalEmailPolicy.IsEiuEmail(email))
            throw new ArgumentException("Registration requires an institutional email ending exactly in @eiu.edu.vn.", nameof(request.Email));

        var university = await InstitutionalEmailPolicy.LoadEiuUniversityAsync(_dbContext, cancellationToken);
        if (await _dbContext.Users.AnyAsync(x => x.NormalizedEmail == normalizedEmail, cancellationToken))
            throw new InvalidOperationException("This email is already registered. Use the original sign-in method.");

        var now = _timeProvider.GetUtcNow();
        var code = GenerateOtp();
        OneTimePassword? challenge = null;

        await ExecuteSerializableTransactionAsync(async () =>
        {
            var latestChallenge = await _dbContext.OneTimePasswords
                .Where(x => x.NormalizedEmail == normalizedEmail && x.Purpose == OtpPurpose.RegistrationEmailVerification)
                .OrderByDescending(x => x.CreatedAt)
                .FirstOrDefaultAsync(cancellationToken);

            EnsureOtpNotLocked(latestChallenge, now);
            if (latestChallenge is not null && latestChallenge.ResendAvailableAt > now)
            {
                var remainingSeconds = Math.Max(1, (int)Math.Ceiling((latestChallenge.ResendAvailableAt - now).TotalSeconds));
                throw new InvalidOperationException($"Please wait {remainingSeconds} second(s) before requesting another OTP.");
            }

            var carriedAttempts = latestChallenge is not null &&
                                  latestChallenge.ConsumedAt is null &&
                                  latestChallenge.ExpiresAt > now &&
                                  latestChallenge.LockedUntil is null
                ? latestChallenge.FailedAttempts
                : 0;

            var previousChallenges = await _dbContext.OneTimePasswords
                .Where(x => x.NormalizedEmail == normalizedEmail &&
                            x.Purpose == OtpPurpose.RegistrationEmailVerification &&
                            x.ConsumedAt == null && x.InvalidatedAt == null)
                .ToListAsync(cancellationToken);
            foreach (var previous in previousChallenges)
                previous.InvalidatedAt = now;

            challenge = new OneTimePassword
            {
                UniversityId = university.Id,
                Email = email,
                NormalizedEmail = normalizedEmail,
                Purpose = OtpPurpose.RegistrationEmailVerification,
                CodeHash = HashOtp(normalizedEmail, OtpPurpose.RegistrationEmailVerification, code),
                ExpiresAt = now.AddMinutes(_options.ExpirationMinutes),
                FailedAttempts = carriedAttempts,
                MaxAttempts = _options.MaxAttempts,
                ResendAvailableAt = now.AddSeconds(_options.ResendIntervalSeconds)
            };
            _dbContext.OneTimePasswords.Add(challenge);
            AddAudit("REGISTRATION_OTP_ISSUED", null, challenge.Id, null,
                new { Purpose = challenge.Purpose.ToString(), challenge.ExpiresAt, challenge.ResendAvailableAt });
            await _dbContext.SaveChangesAsync(cancellationToken);
        }, cancellationToken);

        try
        {
            await _emailSender.SendEmailAsync(
                email,
                "Verify your EIU email",
                $"Your Student Project Management registration verification code is: {code}\n\n" +
                $"This code expires in {_options.ExpirationMinutes} minutes and can be used once. Do not share it with anyone.",
                cancellationToken);
        }
        catch
        {
            challenge!.InvalidatedAt = _timeProvider.GetUtcNow();
            challenge.ResendAvailableAt = _timeProvider.GetUtcNow();
            await _dbContext.SaveChangesAsync(CancellationToken.None);
            throw;
        }

        return new RegistrationOtpSentResponse
        {
            Email = email,
            ExpiresAt = challenge!.ExpiresAt,
            ResendAvailableAt = challenge.ResendAvailableAt,
            OtpLength = _options.Length
        };
    }

    public async Task<RegistrationCompletedResponse> VerifyRegistrationOtpAsync(
        VerifyRegistrationOtpRequest request,
        CancellationToken cancellationToken = default)
    {
        var fullName = ValidateFullName(request.FullName);
        var email = ValidateEmail(request.Email);
        var normalizedEmail = NormalizeEmail(email);
        var requestedRole = ValidateRequestedRole(request.RequestedRole);
        ValidatePassword(request.Password);
        if (!InstitutionalEmailPolicy.IsEiuEmail(email))
            throw new ArgumentException("Registration requires an institutional email ending exactly in @eiu.edu.vn.", nameof(request.Email));

        var university = await InstitutionalEmailPolicy.LoadEiuUniversityAsync(_dbContext, cancellationToken);
        var now = _timeProvider.GetUtcNow();
        RegistrationCompletedResponse? completedResponse = null;
        string? validationError = null;

        await ExecuteSerializableTransactionAsync(async () =>
        {
            var latestChallenge = await _dbContext.OneTimePasswords
                .Where(x => x.NormalizedEmail == normalizedEmail && x.Purpose == OtpPurpose.RegistrationEmailVerification)
                .OrderByDescending(x => x.CreatedAt)
                .FirstOrDefaultAsync(cancellationToken);

            if (latestChallenge?.LockedUntil is DateTimeOffset lockedUntil && lockedUntil > now)
            {
                var seconds = Math.Max(1, (int)Math.Ceiling((lockedUntil - now).TotalSeconds));
                validationError = $"OTP verification is temporarily locked. Try again in {seconds} second(s).";
                return;
            }

            var challenge = latestChallenge is not null &&
                            latestChallenge.UniversityId == university.Id &&
                            latestChallenge.ConsumedAt is null &&
                            latestChallenge.InvalidatedAt is null
                ? latestChallenge
                : null;

            if (challenge is null)
            {
                validationError = "The OTP is invalid, expired, or has already been used.";
            }
            else if (challenge.ExpiresAt <= now)
            {
                challenge.InvalidatedAt = now;
                await _dbContext.SaveChangesAsync(cancellationToken);
                validationError = "The OTP has expired. Request a new code.";
            }
            else if (challenge.FailedAttempts >= challenge.MaxAttempts)
            {
                challenge.LockedUntil = now.AddMinutes(_options.LockoutMinutes);
                challenge.InvalidatedAt = now;
                AddAudit("REGISTRATION_OTP_TEMPORARILY_LOCKED", null, challenge.Id, null,
                    new { Purpose = challenge.Purpose.ToString(), challenge.LockedUntil });
                await _dbContext.SaveChangesAsync(cancellationToken);
                validationError = "The maximum number of incorrect OTP attempts has been reached. OTP verification and resend are locked for 5 minutes.";
            }
            else if (!IsOtpValid(normalizedEmail, OtpPurpose.RegistrationEmailVerification, request.Otp, challenge.CodeHash))
            {
                challenge.FailedAttempts++;
                AddAudit("REGISTRATION_OTP_FAILED", null, challenge.Id, null,
                    new { challenge.FailedAttempts, challenge.MaxAttempts });

                if (challenge.FailedAttempts >= challenge.MaxAttempts)
                {
                    challenge.LockedUntil = now.AddMinutes(_options.LockoutMinutes);
                    challenge.InvalidatedAt = now;
                    AddAudit("REGISTRATION_OTP_TEMPORARILY_LOCKED", null, challenge.Id, null,
                        new { Purpose = challenge.Purpose.ToString(), challenge.LockedUntil });
                }

                await _dbContext.SaveChangesAsync(cancellationToken);
                validationError = challenge.FailedAttempts >= challenge.MaxAttempts
                    ? "The maximum number of incorrect OTP attempts has been reached. OTP verification and resend are locked for 5 minutes."
                    : "The OTP is incorrect.";
            }
            else if (await _dbContext.Users.AnyAsync(x => x.NormalizedEmail == normalizedEmail, cancellationToken))
            {
                challenge.InvalidatedAt = now;
                await _dbContext.SaveChangesAsync(cancellationToken);
                validationError = "This email is already registered. Use the original sign-in method.";
            }
            else
            {
                var user = new User
                {
                    FullName = fullName,
                    Email = email,
                    NormalizedEmail = normalizedEmail,
                    PasswordHash = BCrypt.Net.BCrypt.HashPassword(request.Password, BcryptWorkFactor),
                    EmailVerificationStatus = EmailVerificationStatus.Verified,
                    ApprovalStatus = ApprovalStatus.Pending,
                    AccountStatus = AccountStatus.Active,
                    RequestedRole = requestedRole,
                    UniversityId = university.Id
                };

                challenge.ConsumedAt = now;
                var otherChallenges = await _dbContext.OneTimePasswords
                    .Where(x => x.NormalizedEmail == normalizedEmail &&
                                x.Purpose == OtpPurpose.RegistrationEmailVerification &&
                                x.Id != challenge.Id && x.ConsumedAt == null && x.InvalidatedAt == null)
                    .ToListAsync(cancellationToken);
                foreach (var other in otherChallenges)
                    other.InvalidatedAt = now;

                _dbContext.Users.Add(user);
                _dbContext.AccountApprovalHistories.Add(new AccountApprovalHistory
                {
                    UserId = user.Id,
                    Action = ApprovalHistoryAction.Submitted,
                    NewApprovalStatus = ApprovalStatus.Pending,
                    RequestedRole = user.RequestedRole,
                    Notes = "Initial registration submitted after successful institutional email verification."
                });
                AddAudit("REGISTRATION_COMPLETED", null, user.Id, null, new
                {
                    user.UniversityId,
                    user.RequestedRole,
                    EmailVerificationStatus = user.EmailVerificationStatus.ToString(),
                    ApprovalStatus = user.ApprovalStatus.ToString()
                });
                await _dbContext.SaveChangesAsync(cancellationToken);

                completedResponse = new RegistrationCompletedResponse
                {
                    UserId = user.Id,
                    FullName = user.FullName,
                    Email = user.Email,
                    RequestedRole = requestedRole,
                    EmailVerificationStatus = user.EmailVerificationStatus.ToString(),
                    ApprovalStatus = user.ApprovalStatus.ToString(),
                    AccountStatus = user.AccountStatus.ToString()
                };
            }
        }, cancellationToken);

        if (validationError is not null)
        {
            if (validationError.Contains("already registered", StringComparison.OrdinalIgnoreCase))
                throw new InvalidOperationException(validationError);
            throw new ArgumentException(validationError, nameof(request.Otp));
        }

        return completedResponse ?? throw new InvalidOperationException("Registration could not be completed.");
    }

    private static void EnsureOtpNotLocked(OneTimePassword? latest, DateTimeOffset now)
    {
        if (latest?.LockedUntil is DateTimeOffset lockedUntil && lockedUntil > now)
        {
            var seconds = Math.Max(1, (int)Math.Ceiling((lockedUntil - now).TotalSeconds));
            throw new InvalidOperationException($"OTP verification and resend are temporarily locked. Try again in {seconds} second(s).");
        }
    }

    private static string ValidateFullName(string value)
    {
        var fullName = value?.Trim() ?? string.Empty;
        if (fullName.Length is < 2 or > 150)
            throw new ArgumentException("Full name must contain 2-150 characters.", nameof(value));
        return fullName;
    }

    private static string ValidateEmail(string value)
    {
        var email = value?.Trim() ?? string.Empty;
        if (email.Length > 256 || !new EmailAddressAttribute().IsValid(email))
            throw new ArgumentException("A valid email address is required.", nameof(value));
        return email;
    }

    private static string ValidateRequestedRole(string value)
    {
        if (!Enum.TryParse<UserRole>(value, true, out var role) || role is not (UserRole.Student or UserRole.Lecturer))
            throw new ArgumentException("Only Student or Lecturer can be requested during registration.", nameof(value));
        return role.ToString();
    }

    private static void ValidatePassword(string password)
    {
        if (string.IsNullOrWhiteSpace(password) || password.Length is < 8 or > 128 ||
            !password.Any(char.IsUpper) || !password.Any(char.IsLower) || !password.Any(char.IsDigit))
        {
            throw new ArgumentException("Password must be 8-128 characters and include uppercase, lowercase, and a number.", nameof(password));
        }
    }

    private static string NormalizeEmail(string email) => email.Trim().ToUpperInvariant();

    private string GenerateOtp() => RandomNumberGenerator.GetInt32(0, 1_000_000).ToString("D6");

    private string HashOtp(string normalizedEmail, OtpPurpose purpose, string otp)
    {
        var payload = Encoding.UTF8.GetBytes($"{normalizedEmail}|{purpose}|{otp}");
        return Convert.ToHexString(HMACSHA256.HashData(_hashKey, payload));
    }

    private bool IsOtpValid(string normalizedEmail, OtpPurpose purpose, string suppliedOtp, string storedHash)
    {
        try
        {
            var expected = Convert.FromHexString(storedHash);
            var actual = Convert.FromHexString(HashOtp(normalizedEmail, purpose, suppliedOtp));
            return CryptographicOperations.FixedTimeEquals(expected, actual);
        }
        catch (FormatException)
        {
            return false;
        }
    }

    private void AddAudit(string action, Guid? actorUserId, Guid? entityId, object? before, object? after)
    {
        _dbContext.AuditLogs.Add(new AuditLog
        {
            ActorUserId = actorUserId,
            Action = action,
            EntityName = "Authentication",
            EntityId = entityId,
            BeforeData = before is null ? null : JsonSerializer.Serialize(before),
            AfterData = after is null ? null : JsonSerializer.Serialize(after)
        });
    }

    private async Task ExecuteSerializableTransactionAsync(Func<Task> operation, CancellationToken cancellationToken)
    {
        if (!_dbContext.Database.IsRelational())
        {
            await operation();
            return;
        }

        var executionStrategy = _dbContext.Database.CreateExecutionStrategy();
        await executionStrategy.ExecuteAsync(async () =>
        {
            await using var transaction = await _dbContext.Database.BeginTransactionAsync(IsolationLevel.Serializable, cancellationToken);
            await operation();
            await transaction.CommitAsync(cancellationToken);
        });
    }
}
