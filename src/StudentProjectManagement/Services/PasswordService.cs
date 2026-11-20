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
        if (_options.Length != 6 || _options.ExpirationMinutes <= 0 || _options.MaxAttempts <= 0 || _options.ResendIntervalSeconds <= 0)
            throw new InvalidOperationException("OTP configuration contains invalid values.");
        if (string.IsNullOrWhiteSpace(_options.HashKey) || Encoding.UTF8.GetByteCount(_options.HashKey) < 32)
            throw new InvalidOperationException("Otp:HashKey must contain at least 32 UTF-8 bytes.");
        _key = Encoding.UTF8.GetBytes(_options.HashKey);
    }

    public async Task<PasswordOtpSentResponse> SendPasswordOtpAsync(SendPasswordOtpRequest request, Guid? authenticatedUserId, CancellationToken ct = default)
    {
        var supplied = request.Email?.Trim();
        User? user;
        if (authenticatedUserId.HasValue)
        {
            user = await _db.Users.SingleOrDefaultAsync(x => x.Id == authenticatedUserId.Value, ct);
            if (user is null) throw new UnauthorizedAccessException("The authenticated account could not be found.");
            if (!string.IsNullOrWhiteSpace(supplied) && user.NormalizedEmail != Normalize(supplied))
                throw new UnauthorizedAccessException("The email does not match the authenticated account.");
        }
        else
        {
            if (string.IsNullOrWhiteSpace(supplied) || !new System.ComponentModel.DataAnnotations.EmailAddressAttribute().IsValid(supplied))
                throw new ArgumentException("A valid university email address is required.", nameof(request.Email));
            user = await _db.Users.SingleOrDefaultAsync(x => x.NormalizedEmail == Normalize(supplied), ct);
        }

        // Generic response avoids exposing whether an email is registered.
        if (user is null)
            return new PasswordOtpSentResponse { Message = "If the account exists and is eligible, a verification code will be sent." };
        if (user.AccountStatus != AccountStatus.Active || user.EmailVerificationStatus != EmailVerificationStatus.Verified)
            throw new InvalidOperationException("This account is not eligible for password setup or recovery.");

        var now = _clock.GetUtcNow();
        var purpose = user.PasswordHash is null ? OtpPurpose.PasswordSetup : OtpPurpose.PasswordRecovery;
        var latest = await _db.OneTimePasswords.Where(x => x.NormalizedEmail == user.NormalizedEmail && x.Purpose == purpose)
            .OrderByDescending(x => x.CreatedAt).FirstOrDefaultAsync(ct);
        if (latest?.LockedUntil is DateTimeOffset otpLockedUntil && otpLockedUntil > now)
        {
            var lockedSeconds = Math.Max(1, (int)Math.Ceiling((otpLockedUntil - now).TotalSeconds));
            throw new InvalidOperationException($"OTP verification is temporarily locked. Try again in {lockedSeconds} second(s).");
        }

        if (latest is not null && latest.ResendAvailableAt > now)
        {
            var seconds = Math.Max(1, (int)Math.Ceiling((latest.ResendAvailableAt - now).TotalSeconds));
            throw new InvalidOperationException($"Please wait {seconds} second(s) before requesting another OTP.");
        }

        var old = await _db.OneTimePasswords.Where(x => x.NormalizedEmail == user.NormalizedEmail && x.Purpose == purpose && x.ConsumedAt == null && x.InvalidatedAt == null).ToListAsync(ct);
        foreach (var item in old) item.InvalidatedAt = now;

        var code = RandomNumberGenerator.GetInt32(0, 1_000_000).ToString("D6");
        var challenge = new OneTimePassword
        {
            UserId = user.Id, UniversityId = user.UniversityId, Email = user.Email, NormalizedEmail = user.NormalizedEmail,
            Purpose = purpose, CodeHash = Hash(user.NormalizedEmail, purpose, code),
            ExpiresAt = now.AddMinutes(_options.ExpirationMinutes), MaxAttempts = _options.MaxAttempts,
            ResendAvailableAt = now.AddSeconds(_options.ResendIntervalSeconds)
        };
        _db.OneTimePasswords.Add(challenge);
        _db.AuditLogs.Add(new AuditLog
        {
            ActorUserId = user.Id,
            Action = purpose == OtpPurpose.PasswordSetup ? "PASSWORD_SETUP_OTP_ISSUED" : "PASSWORD_RECOVERY_OTP_ISSUED",
            EntityName = "OneTimePassword",
            EntityId = challenge.Id,
            AfterData = JsonSerializer.Serialize(new { Purpose = purpose.ToString(), challenge.ExpiresAt })
        });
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
        return new PasswordOtpSentResponse { Message = "If the account exists and is eligible, a verification code has been sent.", ExpiresAt = challenge.ExpiresAt, ResendAvailableAt = challenge.ResendAvailableAt };
    }

    public async Task ResetPasswordAsync(ResetPasswordRequest request, Guid? authenticatedUserId, CancellationToken ct = default)
    {
        ValidatePassword(request.NewPassword);
        var normalized = Normalize(request.Email);
        var user = await _db.Users.SingleOrDefaultAsync(x => x.NormalizedEmail == normalized, ct);
        if (user is null) throw new ArgumentException("The OTP is invalid, expired, or has already been used.");
        if (authenticatedUserId.HasValue && user.Id != authenticatedUserId.Value)
            throw new UnauthorizedAccessException("The email does not match the authenticated account.");
        if (user.AccountStatus != AccountStatus.Active || user.EmailVerificationStatus != EmailVerificationStatus.Verified)
            throw new InvalidOperationException("This account is not eligible for password setup or recovery.");

        var now = _clock.GetUtcNow();
        var otp = await _db.OneTimePasswords.Where(x => x.UserId == user.Id && x.NormalizedEmail == normalized &&
                (x.Purpose == OtpPurpose.PasswordSetup || x.Purpose == OtpPurpose.PasswordRecovery))
            .OrderByDescending(x => x.CreatedAt).FirstOrDefaultAsync(ct);
        if (otp is null) throw new ArgumentException("The OTP is invalid, expired, or has already been used.");
        if (otp.LockedUntil is DateTimeOffset otpLockedUntil && otpLockedUntil > now)
        {
            var lockedSeconds = Math.Max(1, (int)Math.Ceiling((otpLockedUntil - now).TotalSeconds));
            throw new InvalidOperationException($"OTP verification is temporarily locked. Try again in {lockedSeconds} second(s).");
        }
        if (otp.ConsumedAt is not null || otp.InvalidatedAt is not null)
            throw new ArgumentException("The OTP is invalid, expired, or has already been used.");
        if (otp.ExpiresAt <= now)
        {
            otp.InvalidatedAt = now; await _db.SaveChangesAsync(ct);
            throw new ArgumentException("The OTP has expired. Request a new code.");
        }
        if (otp.FailedAttempts >= otp.MaxAttempts)
        {
            otp.InvalidatedAt = now; await _db.SaveChangesAsync(ct);
            throw new ArgumentException("The OTP has been locked. Request a new code.");
        }
        if (!Verify(normalized, otp.Purpose, request.Otp, otp.CodeHash))
        {
            otp.FailedAttempts++;
            if (otp.FailedAttempts >= otp.MaxAttempts)
            {
                otp.LockedUntil = now.AddMinutes(5);
                otp.InvalidatedAt = now;
            }
            _db.AuditLogs.Add(new AuditLog
            {
                ActorUserId = user.Id,
                Action = "PASSWORD_OTP_FAILED",
                EntityName = "OneTimePassword",
                EntityId = otp.Id,
                AfterData = JsonSerializer.Serialize(new { otp.FailedAttempts, otp.MaxAttempts })
            });
            await _db.SaveChangesAsync(ct);
            throw new ArgumentException(otp.FailedAttempts >= otp.MaxAttempts
                ? "The maximum number of incorrect OTP attempts has been reached. Request a new code."
                : "The OTP is incorrect.");
        }
        if (otp.Purpose == OtpPurpose.PasswordSetup && user.PasswordHash is not null)
            throw new InvalidOperationException("A password is already configured. Use password recovery instead.");
        if (otp.Purpose == OtpPurpose.PasswordRecovery && user.PasswordHash is null)
            throw new InvalidOperationException("No password is configured. Use password setup instead.");

        user.PasswordHash = BCrypt.Net.BCrypt.HashPassword(request.NewPassword, BcryptWorkFactor);
        user.PasswordLoginFailedAttempts = 0;
        user.PasswordLoginLockedUntil = null;
        user.TokenVersion = Guid.NewGuid();
        user.RefreshTokenHash = null;
        user.RefreshTokenExpiresAt = null;
        otp.ConsumedAt = now;
        var others = await _db.OneTimePasswords.Where(x => x.UserId == user.Id && x.Id != otp.Id &&
            (x.Purpose == OtpPurpose.PasswordSetup || x.Purpose == OtpPurpose.PasswordRecovery) &&
            x.ConsumedAt == null && x.InvalidatedAt == null).ToListAsync(ct);
        foreach (var item in others) item.InvalidatedAt = now;
        _db.AuditLogs.Add(new AuditLog
        {
            ActorUserId = user.Id,
            Action = otp.Purpose == OtpPurpose.PasswordSetup ? "PASSWORD_SETUP_COMPLETED" : "PASSWORD_RECOVERY_COMPLETED",
            EntityName = "User",
            EntityId = user.Id,
            BeforeData = System.Text.Json.JsonSerializer.Serialize(new { PasswordConfigured = otp.Purpose == OtpPurpose.PasswordRecovery }),
            AfterData = System.Text.Json.JsonSerializer.Serialize(new { PasswordChanged = true, AccessTokensRevoked = true, RefreshTokensRevoked = true })
        });
        await _db.SaveChangesAsync(ct);

        try
        {
            await _email.SendEmailAsync(user.Email, "Your password was changed",
                "The password for your Student Project Management account was successfully changed. All existing sessions have been revoked. If you did not make this change, contact the administrator immediately.",
                ct);
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Password-change notification could not be delivered for user {UserId}.", user.Id);
        }
    }

    private string Hash(string email, OtpPurpose purpose, string code)
    {
        var data = Encoding.UTF8.GetBytes($"{email}|{purpose}|{code}");
        return Convert.ToHexString(HMACSHA256.HashData(_key, data));
    }
    private bool Verify(string email, OtpPurpose purpose, string code, string stored)
    {
        try { return CryptographicOperations.FixedTimeEquals(Convert.FromHexString(stored), Convert.FromHexString(Hash(email, purpose, code))); }
        catch (FormatException) { return false; }
    }
    private static string Normalize(string email) => email.Trim().ToUpperInvariant();
    private static void ValidatePassword(string password)
    {
        if (string.IsNullOrWhiteSpace(password) || password.Length is < 8 or > 128 ||
            !password.Any(char.IsUpper) || !password.Any(char.IsLower) || !password.Any(char.IsDigit))
            throw new ArgumentException("Password must be 8-128 characters and include uppercase, lowercase, and a number.", nameof(password));
    }
}
