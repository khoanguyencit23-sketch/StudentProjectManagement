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

/// <summary>
/// Handles the email registration challenge. A User row is created only after a valid OTP.
/// The requested Student/Lecturer role is stored as RequestedRole and is not granted here.
/// </summary>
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

        if (_options.Length != 6 ||
            _options.ExpirationMinutes <= 0 ||
            _options.MaxAttempts <= 0 ||
            _options.ResendIntervalSeconds <= 0)
        {
            throw new InvalidOperationException("OTP configuration contains invalid values.");
        }

        var hashKey = _options.HashKey;
        if (string.IsNullOrWhiteSpace(hashKey) || Encoding.UTF8.GetByteCount(hashKey) < 32)
        {
            throw new InvalidOperationException("Otp:HashKey must contain at least 32 UTF-8 bytes.");
        }

        _hashKey = Encoding.UTF8.GetBytes(hashKey);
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

        var university = await LoadActiveUniversityAsync(request.UniversityId, cancellationToken);
        ValidateInstitutionalEmail(email, university);

        var alreadyRegistered = await _dbContext.Users.AnyAsync(
            x => x.NormalizedEmail == normalizedEmail,
            cancellationToken);

        if (alreadyRegistered)
        {
            throw new InvalidOperationException("This email is already registered.");
        }

        var now = _timeProvider.GetUtcNow();
        var code = GenerateOtp();
        var challenge = new OneTimePassword
        {
            UniversityId = university.Id,
            Email = email,
            NormalizedEmail = normalizedEmail,
            Purpose = OtpPurpose.RegistrationEmailVerification,
            CodeHash = HashOtp(normalizedEmail, OtpPurpose.RegistrationEmailVerification, code),
            ExpiresAt = now.AddMinutes(_options.ExpirationMinutes),
            FailedAttempts = 0,
            MaxAttempts = _options.MaxAttempts,
            ResendAvailableAt = now.AddSeconds(_options.ResendIntervalSeconds)
        };

        await ExecuteSerializableTransactionAsync(async () =>
        {
            var latestChallenge = await _dbContext.OneTimePasswords
                .Where(x => x.NormalizedEmail == normalizedEmail &&
                            x.Purpose == OtpPurpose.RegistrationEmailVerification)
                .OrderByDescending(x => x.CreatedAt)
                .FirstOrDefaultAsync(cancellationToken);

            if (latestChallenge?.LockedUntil is DateTimeOffset otpLockedUntil && otpLockedUntil > now)
            {
                var lockedSeconds = Math.Max(1, (int)Math.Ceiling((otpLockedUntil - now).TotalSeconds));
                throw new InvalidOperationException($"OTP verification is temporarily locked. Try again in {lockedSeconds} second(s).");
            }

            if (latestChallenge is not null && latestChallenge.ResendAvailableAt > now)
            {
                var remainingSeconds = Math.Max(
                    1,
                    (int)Math.Ceiling((latestChallenge.ResendAvailableAt - now).TotalSeconds));
                throw new InvalidOperationException(
                    $"Please wait {remainingSeconds} second(s) before requesting another OTP.");
            }

            var previousChallenges = await _dbContext.OneTimePasswords
                .Where(x => x.NormalizedEmail == normalizedEmail &&
                            x.Purpose == OtpPurpose.RegistrationEmailVerification &&
                            x.ConsumedAt == null &&
                            x.InvalidatedAt == null)
                .ToListAsync(cancellationToken);

            foreach (var previous in previousChallenges)
            {
                previous.InvalidatedAt = now;
            }

            _dbContext.OneTimePasswords.Add(challenge);
            _dbContext.AuditLogs.Add(new AuditLog
            {
                Action = "REGISTRATION_OTP_ISSUED",
                EntityName = "OneTimePassword",
                EntityId = challenge.Id,
                AfterData = JsonSerializer.Serialize(new { Purpose = challenge.Purpose.ToString(), challenge.ExpiresAt })
            });
            await _dbContext.SaveChangesAsync(cancellationToken);
        }, cancellationToken);

        try
        {
            var body =
                $"Your Student Project Management registration verification code is: {code}\n\n" +
                $"This code expires in {_options.ExpirationMinutes} minutes and can be used once. " +
                "Do not share this code with anyone. If you did not request this code, you can ignore this email.";

            await _emailSender.SendEmailAsync(
                email,
                "Verify your university email",
                body,
                cancellationToken);
        }
        catch
        {
            // Do not leave a code usable when delivery failed. Allow an immediate retry.
            challenge.InvalidatedAt = _timeProvider.GetUtcNow();
            challenge.ResendAvailableAt = _timeProvider.GetUtcNow();
            await _dbContext.SaveChangesAsync(CancellationToken.None);
            throw;
        }

        return new RegistrationOtpSentResponse
        {
            Email = email,
            ExpiresAt = challenge.ExpiresAt,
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

        var university = await LoadActiveUniversityAsync(request.UniversityId, cancellationToken);
        ValidateInstitutionalEmail(email, university);

        var now = _timeProvider.GetUtcNow();
        RegistrationCompletedResponse? completedResponse = null;
        string? validationError = null;

        await ExecuteSerializableTransactionAsync(async () =>
        {
            var challenge = await _dbContext.OneTimePasswords
                .Where(x => x.NormalizedEmail == normalizedEmail &&
                            x.UniversityId == university.Id &&
                            x.Purpose == OtpPurpose.RegistrationEmailVerification)
                .OrderByDescending(x => x.CreatedAt)
                .FirstOrDefaultAsync(cancellationToken);

            if (challenge is null)
            {
                validationError = "The OTP is invalid, expired, or has already been used.";
            }
            else if (challenge.LockedUntil is DateTimeOffset otpLockedUntil && otpLockedUntil > now)
            {
                var lockedSeconds = Math.Max(1, (int)Math.Ceiling((otpLockedUntil - now).TotalSeconds));
                validationError = $"OTP verification is temporarily locked. Try again in {lockedSeconds} second(s).";
            }
            else if (challenge.ConsumedAt is not null || challenge.InvalidatedAt is not null)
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
                challenge.InvalidatedAt = now;
                await _dbContext.SaveChangesAsync(cancellationToken);
                validationError = "The OTP has been locked. Request a new code.";
            }
            else if (!IsOtpValid(normalizedEmail, OtpPurpose.RegistrationEmailVerification,
                         request.Otp, challenge.CodeHash))
            {
                challenge.FailedAttempts++;
                _dbContext.AuditLogs.Add(new AuditLog
                {
                    Action = "REGISTRATION_OTP_FAILED",
                    EntityName = "OneTimePassword",
                    EntityId = challenge.Id,
                    AfterData = JsonSerializer.Serialize(new { challenge.FailedAttempts, challenge.MaxAttempts })
                });
                if (challenge.FailedAttempts >= challenge.MaxAttempts)
                {
                    challenge.LockedUntil = now.AddMinutes(5);
                    challenge.InvalidatedAt = now;
                }

                await _dbContext.SaveChangesAsync(cancellationToken);
                validationError = challenge.FailedAttempts >= challenge.MaxAttempts
                    ? "The maximum number of incorrect OTP attempts has been reached. Request a new code."
                    : "The OTP is incorrect.";
            }
            else if (await _dbContext.Users.AnyAsync(
                         x => x.NormalizedEmail == normalizedEmail,
                         cancellationToken))
            {
                challenge.InvalidatedAt = now;
                await _dbContext.SaveChangesAsync(cancellationToken);
                validationError = "This email is already registered.";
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
                _dbContext.Users.Add(user);
                _dbContext.AuditLogs.Add(new AuditLog
                {
                    ActorUserId = user.Id,
                    Action = "REGISTRATION_COMPLETED",
                    EntityName = "User",
                    EntityId = user.Id,
                    AfterData = JsonSerializer.Serialize(new
                    {
                        user.UniversityId,
                        user.RequestedRole,
                        EmailVerificationStatus = user.EmailVerificationStatus.ToString(),
                        ApprovalStatus = user.ApprovalStatus.ToString()
                    })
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
            {
                throw new InvalidOperationException(validationError);
            }

            throw new ArgumentException(validationError, nameof(request.Otp));
        }

        return completedResponse
            ?? throw new InvalidOperationException("Registration could not be completed.");
    }

    private async Task<University> LoadActiveUniversityAsync(
        Guid universityId,
        CancellationToken cancellationToken)
    {
        if (universityId == Guid.Empty)
        {
            throw new ArgumentException("A university must be selected.", nameof(universityId));
        }

        var university = await _dbContext.Universities
            .Include(x => x.EmailDomains)
            .SingleOrDefaultAsync(x => x.Id == universityId && x.IsActive, cancellationToken);

        return university
            ?? throw new ArgumentException("The selected university is unavailable for registration.", nameof(universityId));
    }

    private static void ValidateInstitutionalEmail(string email, University university)
    {
        var atIndex = email.LastIndexOf('@');
        if (atIndex <= 0 || atIndex == email.Length - 1)
        {
            throw new ArgumentException("A valid university email address is required.", nameof(email));
        }

        var submittedDomain = email[(atIndex + 1)..].Trim().TrimEnd('.').ToLowerInvariant();
        var isAccepted = university.EmailDomains.Any(domain =>
            domain.IsActive &&
            !domain.IsDeleted &&
            string.Equals(domain.NormalizedDomain, submittedDomain, StringComparison.OrdinalIgnoreCase));

        if (!isAccepted)
        {
            throw new ArgumentException(
                "The email domain does not belong to the selected university.",
                nameof(email));
        }
    }

    private static string ValidateFullName(string value)
    {
        var fullName = value?.Trim() ?? string.Empty;
        if (fullName.Length is < 2 or > 150)
        {
            throw new ArgumentException("Full name must contain 2-150 characters.", nameof(value));
        }

        return fullName;
    }

    private static string ValidateEmail(string value)
    {
        var email = value?.Trim() ?? string.Empty;
        if (email.Length > 256 || !new EmailAddressAttribute().IsValid(email))
        {
            throw new ArgumentException("A valid email address is required.", nameof(value));
        }

        return email;
    }

    private static string ValidateRequestedRole(string value)
    {
        if (!Enum.TryParse<UserRole>(value, true, out var role) ||
            role is not (UserRole.Student or UserRole.Lecturer))
        {
            throw new ArgumentException("Only Student or Lecturer can be requested during registration.", nameof(value));
        }

        return role.ToString();
    }

    private static void ValidatePassword(string password)
    {
        if (string.IsNullOrWhiteSpace(password) ||
            password.Length is < 8 or > 128 ||
            !password.Any(char.IsUpper) ||
            !password.Any(char.IsLower) ||
            !password.Any(char.IsDigit))
        {
            throw new ArgumentException(
                "Password must be 8-128 characters and include uppercase, lowercase, and a number.",
                nameof(password));
        }
    }

    private static string NormalizeEmail(string email) => email.Trim().ToUpperInvariant();

    private string GenerateOtp()
    {
        var upperBound = (int)Math.Pow(10, _options.Length);
        return RandomNumberGenerator.GetInt32(0, upperBound).ToString($"D{_options.Length}");
    }

    private string HashOtp(string normalizedEmail, OtpPurpose purpose, string otp)
    {
        var payload = Encoding.UTF8.GetBytes($"{normalizedEmail}|{purpose}|{otp}");
        return Convert.ToHexString(HMACSHA256.HashData(_hashKey, payload));
    }

    private bool IsOtpValid(string normalizedEmail, OtpPurpose purpose, string suppliedOtp, string storedHash)
    {
        var expected = Convert.FromHexString(storedHash);
        var actual = Convert.FromHexString(HashOtp(normalizedEmail, purpose, suppliedOtp));
        return CryptographicOperations.FixedTimeEquals(expected, actual);
    }

    /// <summary>
    /// Executes a serializable transaction through EF Core's execution strategy.
    /// SQL Server retry-on-failure requires explicit transactions to be executed
    /// as a retriable unit rather than opened directly by the application.
    /// </summary>
    private async Task ExecuteSerializableTransactionAsync(
        Func<Task> operation,
        CancellationToken cancellationToken)
    {
        if (!_dbContext.Database.IsRelational())
        {
            await operation();
            return;
        }

        var executionStrategy = _dbContext.Database.CreateExecutionStrategy();
        await executionStrategy.ExecuteAsync(async () =>
        {
            await using var transaction = await _dbContext.Database.BeginTransactionAsync(
                IsolationLevel.Serializable,
                cancellationToken);

            await operation();
            await transaction.CommitAsync(cancellationToken);
        });
    }
}
