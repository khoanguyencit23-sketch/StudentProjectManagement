using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using StudentProjectManagement.Data;
using StudentProjectManagement.DTOs.Auth;
using StudentProjectManagement.Models;
using StudentProjectManagement.Services.Interfaces;

namespace StudentProjectManagement.Services;

public sealed class PasswordService : IPasswordService
{
    private const int BcryptWorkFactor = 12;
    private readonly ApplicationDbContext _db;
    private readonly IEmailSender _email;
    private readonly OtpOptions _options;
    private readonly TimeProvider _clock;
    private readonly ILogger<PasswordService> _logger;
    private readonly byte[] _key;

    public PasswordService(
        ApplicationDbContext db,
        IEmailSender email,
        IOptions<OtpOptions> options,
        TimeProvider clock,
        ILogger<PasswordService> logger)
    {
        _db = db;
        _email = email;
        _options = options.Value;
        _clock = clock;
        _logger = logger;

        if (_options.Length != 6 || _options.ExpirationMinutes != 5 || _options.MaxAttempts != 5 ||
            _options.ResendIntervalSeconds < 60 || _options.LockoutMinutes != 5)
        {
            throw new InvalidOperationException("Version 1 OTP settings must use 6 digits, 5-minute expiry, 5 attempts, 60-second resend interval and 5-minute lockout.");
        }
        if (string.IsNullOrWhiteSpace(_options.HashKey) || Encoding.UTF8.GetByteCount(_options.HashKey) < 32)
            throw new InvalidOperationException("Otp:HashKey must contain at least 32 UTF-8 bytes.");
        _key = Encoding.UTF8.GetBytes(_options.HashKey);
    }

    public async Task<PasswordOtpSentResponse> SendPasswordOtpAsync(
        SendPasswordOtpRequest request,
        Guid? authenticatedUserId,
        CancellationToken ct = default)
    {
        var supplied = request.Email?.Trim();
        User? user;
        if (authenticatedUserId.HasValue)
        {
            user = await _db.Users.SingleOrDefaultAsync(x => x.Id == authenticatedUserId.Value, ct);
            if (user is null)
                throw new UnauthorizedAccessException("The authenticated account could not be found.");
            if (!string.IsNullOrWhiteSpace(supplied) && user.NormalizedEmail != Normalize(supplied))
                throw new UnauthorizedAccessException("The email does not match the authenticated account.");
        }
        else
        {
            if (string.IsNullOrWhiteSpace(supplied) || !new System.ComponentModel.DataAnnotations.EmailAddressAttribute().IsValid(supplied))
                throw new ArgumentException("A valid institutional email address is required.", nameof(request.Email));
            user = await _db.Users.SingleOrDefaultAsync(x => x.NormalizedEmail == Normalize(supplied), ct);
        }

        // Never disclose whether an email exists or whether its login method is eligible.
        var generic = new PasswordOtpSentResponse { Message = "If the account exists and is eligible, a verification code will be sent." };
        if (user is null || !InstitutionalEmailPolicy.IsEiuEmail(user.Email) ||
            user.AccountStatus != AccountStatus.Active ||
            user.EmailVerificationStatus != EmailVerificationStatus.Verified)
        {
            return generic;
        }

        // A Google-created account must continue using Google in V1. Do not turn
        // Password Setup into an implicit link between independent auth methods.
        if (user.PasswordHash is null && await HasGoogleLoginAsync(user.Id, ct))
            return generic;

        var now = _clock.GetUtcNow();
        var purpose = user.PasswordHash is null ? OtpPurpose.PasswordSetup : OtpPurpose.PasswordRecovery;
        var latest = await _db.OneTimePasswords
            .Where(x => x.NormalizedEmail == user.NormalizedEmail && x.Purpose == purpose)
            .OrderByDescending(x => x.CreatedAt)
            .FirstOrDefaultAsync(ct);
        EnsureOtpNotLocked(latest, now);

        if (latest is not null && latest.ResendAvailableAt > now)
        {
            var seconds = Math.Max(1, (int)Math.Ceiling((latest.ResendAvailableAt - now).TotalSeconds));
            throw new InvalidOperationException($"Please wait {seconds} second(s) before requesting another OTP.");
        }

        var carriedAttempts = latest is not null && latest.ConsumedAt is null &&
                              latest.ExpiresAt > now && latest.LockedUntil is null
            ? latest.FailedAttempts
            : 0;
        var old = await _db.OneTimePasswords
            .Where(x => x.NormalizedEmail == user.NormalizedEmail && x.Purpose == purpose &&
                        x.ConsumedAt == null && x.InvalidatedAt == null)
            .ToListAsync(ct);
        foreach (var item in old)
            item.InvalidatedAt = now;

        var code = RandomNumberGenerator.GetInt32(0, 1_000_000).ToString("D6");
        var challenge = new OneTimePassword
        {
            UserId = user.Id,
            UniversityId = user.UniversityId,
            Email = user.Email,
            NormalizedEmail = user.NormalizedEmail,
            Purpose = purpose,
            CodeHash = Hash(user.NormalizedEmail, purpose, code),
            ExpiresAt = now.AddMinutes(_options.ExpirationMinutes),
            FailedAttempts = carriedAttempts,
            MaxAttempts = _options.MaxAttempts,
            ResendAvailableAt = now.AddSeconds(_options.ResendIntervalSeconds)
        };
        _db.OneTimePasswords.Add(challenge);
        AddAudit(user.Id, purpose == OtpPurpose.PasswordSetup ? "PASSWORD_SETUP_OTP_ISSUED" : "PASSWORD_RECOVERY_OTP_ISSUED",
            challenge.Id, new { Purpose = purpose.ToString(), challenge.ExpiresAt, challenge.ResendAvailableAt });
        await _db.SaveChangesAsync(ct);

        try
        {
            var action = purpose == OtpPurpose.PasswordSetup ? "set up" : "reset";
            await _email.SendEmailAsync(user.Email, "Password verification code",
                $"Your password {action} verification code is: {code}\n\nThis code expires in {_options.ExpirationMinutes} minutes and can be used once. Do not share it with anyone.", ct);
        }
        catch
        {
            challenge.InvalidatedAt = _clock.GetUtcNow();
            challenge.ResendAvailableAt = _clock.GetUtcNow();
            await _db.SaveChangesAsync(CancellationToken.None);
            throw;
        }

        return new PasswordOtpSentResponse
        {
            Message = generic.Message,
            ExpiresAt = challenge.ExpiresAt,
            ResendAvailableAt = challenge.ResendAvailableAt
        };
    }

    public async Task ResetPasswordAsync(ResetPasswordRequest request, Guid? authenticatedUserId, CancellationToken ct = default)
    {
        ValidatePassword(request.NewPassword);
        var normalized = Normalize(request.Email);
        var user = await _db.Users.SingleOrDefaultAsync(x => x.NormalizedEmail == normalized, ct);
        if (user is null || !InstitutionalEmailPolicy.IsEiuEmail(user.Email))
            throw new ArgumentException("The OTP is invalid, expired, or has already been used.");
        if (authenticatedUserId.HasValue && user.Id != authenticatedUserId.Value)
            throw new UnauthorizedAccessException("The email does not match the authenticated account.");
        if (user.AccountStatus != AccountStatus.Active || user.EmailVerificationStatus != EmailVerificationStatus.Verified)
            throw new InvalidOperationException("This account is not eligible for password setup or recovery.");
        if (user.PasswordHash is null && await HasGoogleLoginAsync(user.Id, ct))
            throw new UnauthorizedAccessException("This account was created for Google sign-in. Continue using the original sign-in method; account linking is not supported.");

        var now = _clock.GetUtcNow();
        var purpose = user.PasswordHash is null ? OtpPurpose.PasswordSetup : OtpPurpose.PasswordRecovery;
        var latest = await _db.OneTimePasswords
            .Where(x => x.UserId == user.Id && x.NormalizedEmail == normalized && x.Purpose == purpose)
            .OrderByDescending(x => x.CreatedAt)
            .FirstOrDefaultAsync(ct);
        EnsureOtpNotLocked(latest, now);

        var otp = latest is not null && latest.ConsumedAt is null && latest.InvalidatedAt is null
            ? latest
            : null;
        if (otp is null)
            throw new ArgumentException("The OTP is invalid, expired, or has already been used.");
        if (otp.ExpiresAt <= now)
        {
            otp.InvalidatedAt = now;
            await _db.SaveChangesAsync(ct);
            throw new ArgumentException("The OTP has expired. Request a new code.");
        }
        if (otp.FailedAttempts >= otp.MaxAttempts)
        {
            otp.LockedUntil = now.AddMinutes(_options.LockoutMinutes);
            otp.InvalidatedAt = now;
            AddAudit(user.Id, "PASSWORD_OTP_TEMPORARILY_LOCKED", otp.Id,
                new { Purpose = purpose.ToString(), otp.LockedUntil });
            await _db.SaveChangesAsync(ct);
            throw new ArgumentException("The maximum number of incorrect OTP attempts has been reached. OTP verification and resend are locked for 5 minutes.");
        }

        if (!Verify(normalized, purpose, request.Otp, otp.CodeHash))
        {
            otp.FailedAttempts++;
            AddAudit(user.Id, "PASSWORD_OTP_FAILED", otp.Id, new { otp.FailedAttempts, otp.MaxAttempts });
            if (otp.FailedAttempts >= otp.MaxAttempts)
            {
                otp.LockedUntil = now.AddMinutes(_options.LockoutMinutes);
                otp.InvalidatedAt = now;
                AddAudit(user.Id, "PASSWORD_OTP_TEMPORARILY_LOCKED", otp.Id,
                    new { Purpose = purpose.ToString(), otp.LockedUntil });
            }
            await _db.SaveChangesAsync(ct);
            throw new ArgumentException(otp.FailedAttempts >= otp.MaxAttempts
                ? "The maximum number of incorrect OTP attempts has been reached. OTP verification and resend are locked for 5 minutes."
                : "The OTP is incorrect.");
        }

        user.PasswordHash = BCrypt.Net.BCrypt.HashPassword(request.NewPassword, BcryptWorkFactor);
        user.TokenVersion = Guid.NewGuid();
        user.RefreshTokenHash = null;
        user.RefreshTokenExpiresAt = null;
        otp.ConsumedAt = now;
        var others = await _db.OneTimePasswords
            .Where(x => x.UserId == user.Id && x.Id != otp.Id &&
                        (x.Purpose == OtpPurpose.PasswordSetup || x.Purpose == OtpPurpose.PasswordRecovery) &&
                        x.ConsumedAt == null && x.InvalidatedAt == null)
            .ToListAsync(ct);
        foreach (var item in others)
            item.InvalidatedAt = now;

        AddAudit(user.Id, purpose == OtpPurpose.PasswordSetup ? "PASSWORD_SETUP_COMPLETED" : "PASSWORD_RECOVERY_COMPLETED",
            user.Id, new { PasswordConfigured = true, PasswordChanged = true, AccessTokensRevoked = true, RefreshTokensRevoked = true },
            new { PasswordConfigured = purpose == OtpPurpose.PasswordRecovery });
        await _db.SaveChangesAsync(ct);

        try
        {
            await _email.SendEmailAsync(user.Email, "Your password was changed",
                "The password for your Student Project Management account was successfully changed. All existing sessions have been revoked. If you did not make this change, contact the administrator immediately.", ct);
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Password-change notification could not be delivered for user {UserId}.", user.Id);
        }
    }

    private Task<bool> HasGoogleLoginAsync(Guid userId, CancellationToken ct) =>
        _db.UserExternalLogins.AnyAsync(x => x.UserId == userId && x.Provider == "Google", ct);

    private static void EnsureOtpNotLocked(OneTimePassword? latest, DateTimeOffset now)
    {
        if (latest?.LockedUntil is DateTimeOffset lockedUntil && lockedUntil > now)
        {
            var seconds = Math.Max(1, (int)Math.Ceiling((lockedUntil - now).TotalSeconds));
            throw new InvalidOperationException($"OTP verification and resend are temporarily locked. Try again in {seconds} second(s).");
        }
    }

    private string Hash(string email, OtpPurpose purpose, string code)
    {
        var data = Encoding.UTF8.GetBytes($"{email}|{purpose}|{code}");
        return Convert.ToHexString(HMACSHA256.HashData(_key, data));
    }

    private bool Verify(string email, OtpPurpose purpose, string code, string stored)
    {
        try
        {
            return CryptographicOperations.FixedTimeEquals(Convert.FromHexString(stored), Convert.FromHexString(Hash(email, purpose, code)));
        }
        catch (FormatException)
        {
            return false;
        }
    }

    private void AddAudit(Guid? actorUserId, string action, Guid entityId, object? after, object? before = null)
    {
        _db.AuditLogs.Add(new AuditLog
        {
            ActorUserId = actorUserId,
            Action = action,
            EntityName = "Authentication",
            EntityId = entityId,
            BeforeData = before is null ? null : JsonSerializer.Serialize(before),
            AfterData = after is null ? null : JsonSerializer.Serialize(after)
        });
    }

    private static string Normalize(string email) => email.Trim().ToUpperInvariant();

    private static void ValidatePassword(string password)
    {
        if (string.IsNullOrWhiteSpace(password) || password.Length is < 8 or > 128 ||
            !password.Any(char.IsUpper) || !password.Any(char.IsLower) || !password.Any(char.IsDigit))
        {
            throw new ArgumentException("Password must be 8-128 characters and include uppercase, lowercase, and a number.", nameof(password));
        }
    }
}
