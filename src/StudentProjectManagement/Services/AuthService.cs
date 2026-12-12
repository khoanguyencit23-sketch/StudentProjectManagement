using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Hosting;
using StudentProjectManagement.Data;
using StudentProjectManagement.DTOs.Auth;
using StudentProjectManagement.Models;
using StudentProjectManagement.Services.Interfaces;

namespace StudentProjectManagement.Services;

public sealed class AuthService : IAuthService
{
    private const int MaximumFailedLogins = 5;
    private static readonly TimeSpan LoginLockoutDuration = TimeSpan.FromMinutes(5);

    private readonly ApplicationDbContext _dbContext;
    private readonly IJwtTokenService _jwtTokenService;
    private readonly IGoogleIdTokenValidator _googleTokenValidator;
    private readonly ILogger<AuthService> _logger;
    private readonly TimeProvider _clock;
    private readonly IHostEnvironment? _hostEnvironment;

    public AuthService(
        ApplicationDbContext dbContext,
        IJwtTokenService jwtTokenService,
        IGoogleIdTokenValidator googleTokenValidator,
        ILogger<AuthService> logger,
        TimeProvider clock,
        IHostEnvironment? hostEnvironment = null)
    {
        _dbContext = dbContext;
        _jwtTokenService = jwtTokenService;
        _googleTokenValidator = googleTokenValidator;
        _logger = logger;
        _clock = clock;
        _hostEnvironment = hostEnvironment;
    }

    public async Task<AuthResponse> GoogleLoginAsync(
        GoogleLoginRequest request,
        CancellationToken cancellationToken = default)
    {
        var identity = await _googleTokenValidator.ValidateAsync(request.IdToken, cancellationToken);
        if (!identity.EmailVerified)
            throw new UnauthorizedAccessException("Google has not verified this email address.");

        if (string.IsNullOrWhiteSpace(identity.Subject) ||
            string.IsNullOrWhiteSpace(identity.Email) ||
            !new System.ComponentModel.DataAnnotations.EmailAddressAttribute().IsValid(identity.Email) ||
            !InstitutionalEmailPolicy.IsEiuEmail(identity.Email))
        {
            throw new UnauthorizedAccessException("Google sign-in requires a verified institutional email ending exactly in @eiu.edu.vn.");
        }

        var normalizedEmail = NormalizeEmail(identity.Email);
        var externalLogin = await _dbContext.UserExternalLogins
            .Include(x => x.User).ThenInclude(x => x.UserRoles).ThenInclude(x => x.Role)
            .SingleOrDefaultAsync(x => x.Provider == "Google" &&
                                       x.ProviderSubject == identity.Subject, cancellationToken);

        User? user = externalLogin?.User;
        if (user is not null && user.PasswordHash is not null)
        {
            // Legacy versions could auto-link Google to an existing local account.
            // Preserve the original Email/Password method instead of allowing both methods.
            throw new UnauthorizedAccessException(
                "This account was created for Email/Password sign-in. Continue using the original sign-in method; account linking is not supported.");
        }

        if (user is null)
        {
            // A local Email/Password account with this email is not a Google account.
            // Version 1 explicitly forbids automatically linking the two methods.
            var localAccount = await _dbContext.Users
                .SingleOrDefaultAsync(x => x.NormalizedEmail == normalizedEmail, cancellationToken);
            if (localAccount is not null)
            {
                throw new UnauthorizedAccessException(
                    "This email is already registered with another sign-in method. Please use the original sign-in method; automatic account linking is not supported.");
            }

            if (string.IsNullOrWhiteSpace(request.RequestedRole))
            {
                return new AuthResponse
                {
                    RequiresRegistration = true,
                    Message = "Choose Student or Lecturer to complete your EIU account registration.",
                    Email = identity.Email,
                    FullName = identity.FullName,
                    EmailVerificationStatus = EmailVerificationStatus.Verified.ToString()
                };
            }

            if (!Enum.TryParse<UserRole>(request.RequestedRole, true, out var requestedRole) ||
                requestedRole is not (UserRole.Student or UserRole.Lecturer))
            {
                throw new ArgumentException("Only Student or Lecturer can be requested during registration.");
            }

            var university = await InstitutionalEmailPolicy.LoadEiuUniversityAsync(_dbContext, cancellationToken);
            var googleFullName = string.IsNullOrWhiteSpace(identity.FullName)
                ? identity.Email[..identity.Email.IndexOf('@')]
                : identity.FullName.Trim();
            if (googleFullName.Length is < 2 or > 150)
                throw new ArgumentException("Google did not provide a usable name. Please update your Google profile and try again.");

            user = new User
            {
                FullName = googleFullName,
                Email = identity.Email.Trim(),
                NormalizedEmail = normalizedEmail,
                PasswordHash = null,
                EmailVerificationStatus = EmailVerificationStatus.Verified,
                ApprovalStatus = ApprovalStatus.Pending,
                AccountStatus = AccountStatus.Active,
                RequestedRole = requestedRole.ToString(),
                UniversityId = university.Id
            };

            _dbContext.Users.Add(user);
            _dbContext.UserExternalLogins.Add(new UserExternalLogin
            {
                User = user,
                Provider = "Google",
                ProviderSubject = identity.Subject,
                ProviderEmail = identity.Email,
                IsEmailVerified = true,
                LastUsedAt = _clock.GetUtcNow()
            });
            _dbContext.AccountApprovalHistories.Add(new AccountApprovalHistory
            {
                User = user,
                Action = ApprovalHistoryAction.Submitted,
                NewApprovalStatus = ApprovalStatus.Pending,
                RequestedRole = user.RequestedRole,
                Notes = "Initial Google registration submitted with a verified EIU identity."
            });
            AddAudit("GOOGLE_ACCOUNT_REGISTERED", null, new { UserId = user.Id, EmailFingerprint = Fingerprint(normalizedEmail), Provider = "Google", RequestedRole = requestedRole.ToString() }, user.Id);
        }
        else
        {
            if (!string.Equals(user.Email, identity.Email, StringComparison.OrdinalIgnoreCase) ||
                !InstitutionalEmailPolicy.IsEiuEmail(user.Email))
            {
                throw new UnauthorizedAccessException("Google identity does not match the EIU account registered for this sign-in method.");
            }

            var university = await InstitutionalEmailPolicy.LoadEiuUniversityAsync(_dbContext, cancellationToken);
            if (user.UniversityId != university.Id)
                throw new UnauthorizedAccessException("The Google account is not registered under the EIU institution.");

            externalLogin!.LastUsedAt = _clock.GetUtcNow();
            externalLogin.ProviderEmail = identity.Email;
            externalLogin.IsEmailVerified = true;
        }

        if (user.AccountStatus != AccountStatus.Active)
            throw new UnauthorizedAccessException("This account is not active.");
        if (user.EmailVerificationStatus != EmailVerificationStatus.Verified)
            throw new UnauthorizedAccessException("Please verify your email before signing in.");

        var roleName = GetAuthenticationRoleName(user);
        AddAudit("GOOGLE_LOGIN_SUCCEEDED", user.Id, new { Provider = "Google" });
        return await IssueTokensAsync(user, roleName, cancellationToken);
    }

    public async Task<AuthResponse> LoginAsync(LoginRequest request, CancellationToken cancellationToken = default)
    {
        var normalizedEmail = NormalizeEmail(request.Email);
        var user = await LoadUserByEmailAsync(normalizedEmail, cancellationToken);

        var isEiuEmail = InstitutionalEmailPolicy.IsEiuEmail(request.Email);
        var isDevelopmentAdmin = DevelopmentLocalAdminPolicy.IsAllowed(user, _hostEnvironment);

        if (!isEiuEmail && !isDevelopmentAdmin)
            throw new UnauthorizedAccessException("Version 1 accepts only institutional email addresses ending exactly in @eiu.edu.vn.");

        var now = _clock.GetUtcNow();

        if (user is not null && user.LoginLockedUntil is DateTimeOffset lockUntil && lockUntil > now)
        {
            var seconds = Math.Max(1, (int)Math.Ceiling((lockUntil - now).TotalSeconds));
            throw new UnauthorizedAccessException($"Email/Password sign-in is temporarily locked. Try again in {seconds} second(s).");
        }

        if (user is null || user.PasswordHash is null || !BCrypt.Net.BCrypt.Verify(request.Password, user.PasswordHash))
        {
            await RecordFailedLoginAsync(user, normalizedEmail, "INVALID_CREDENTIALS", cancellationToken);
            throw new UnauthorizedAccessException("Email or password is incorrect.");
        }

        // A lock that has expired is cleared before the next authentication attempt.
        if (user.LoginLockedUntil is not null && user.LoginLockedUntil <= now)
        {
            user.LoginLockedUntil = null;
            user.FailedLoginAttempts = 0;
        }

        if (user.AccountStatus != AccountStatus.Active)
            throw new UnauthorizedAccessException("This account is not active.");
        if (user.EmailVerificationStatus != EmailVerificationStatus.Verified)
            throw new UnauthorizedAccessException("Please verify your email before signing in.");

        user.FailedLoginAttempts = 0;
        user.LoginLockedUntil = null;
        var roleName = GetAuthenticationRoleName(user);
        AddAudit("LOGIN_SUCCEEDED", user.Id, new { Method = "Password" });
        return await IssueTokensAsync(user, roleName, cancellationToken);
    }

    public async Task<AuthResponse> RefreshAsync(string refreshToken, CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(refreshToken))
            throw new ArgumentException("Refresh token is required.", nameof(refreshToken));

        var tokenHash = _jwtTokenService.HashRefreshToken(refreshToken);
        var now = _clock.GetUtcNow();
        var user = await _dbContext.Users.Include(x => x.UserRoles).ThenInclude(x => x.Role)
            .SingleOrDefaultAsync(x => x.RefreshTokenHash == tokenHash && x.RefreshTokenExpiresAt > now, cancellationToken);

        if (user is null || user.AccountStatus != AccountStatus.Active ||
            user.EmailVerificationStatus != EmailVerificationStatus.Verified ||
            (!InstitutionalEmailPolicy.IsEiuEmail(user.Email) &&
             !DevelopmentLocalAdminPolicy.IsAllowed(user, _hostEnvironment)))
        {
            throw new UnauthorizedAccessException("Refresh token is invalid or account is not active.");
        }

        var roleName = GetAuthenticationRoleName(user);
        AddAudit("REFRESH_TOKEN_ROTATED", user.Id, new { Method = "RefreshToken" });
        return await IssueTokensAsync(user, roleName, cancellationToken);
    }

    public async Task RevokeRefreshTokenAsync(Guid userId, CancellationToken cancellationToken = default)
    {
        var user = await _dbContext.Users.SingleOrDefaultAsync(x => x.Id == userId, cancellationToken);
        if (user is null)
            throw new KeyNotFoundException("User was not found.");

        user.RefreshTokenHash = null;
        user.RefreshTokenExpiresAt = null;
        user.TokenVersion = Guid.NewGuid();
        AddAudit("LOGOUT_SUCCEEDED", user.Id, new { AccessTokensRevoked = true, RefreshTokensRevoked = true });
        await _dbContext.SaveChangesAsync(cancellationToken);
    }

    private async Task RecordFailedLoginAsync(
        User? user,
        string normalizedEmail,
        string reason,
        CancellationToken cancellationToken)
    {
        var now = _clock.GetUtcNow();
        string? lockoutReason = null;

        if (user is not null)
        {
            if (user.LoginLockedUntil is not null && user.LoginLockedUntil <= now)
            {
                user.LoginLockedUntil = null;
                user.FailedLoginAttempts = 0;
            }

            user.FailedLoginAttempts = Math.Min(MaximumFailedLogins, user.FailedLoginAttempts + 1);
            if (user.FailedLoginAttempts >= MaximumFailedLogins)
            {
                user.LoginLockedUntil = now.Add(LoginLockoutDuration);
                lockoutReason = "Five consecutive incorrect Email/Password attempts.";
            }
        }

        var fingerprint = Fingerprint(normalizedEmail);
        AddAudit("LOGIN_FAILED", user?.Id, new
        {
            Method = "Password",
            EmailFingerprint = fingerprint,
            Reason = reason,
            FailedAttempts = user?.FailedLoginAttempts,
            LockedUntil = user?.LoginLockedUntil
        });
        if (lockoutReason is not null && user is not null)
        {
            AddAudit("LOGIN_TEMPORARILY_LOCKED", user.Id, new
            {
                Method = "Password",
                user.FailedLoginAttempts,
                user.LoginLockedUntil,
                Reason = lockoutReason
            });
        }

        try
        {
            await _dbContext.SaveChangesAsync(cancellationToken);
        }
        catch (Exception exception)
        {
            _logger.LogError(exception, "Failed login attempt state could not be persisted; authentication is being stopped.");
            throw;
        }
    }

    private async Task<AuthResponse> IssueTokensAsync(
        User user,
        string roleName,
        CancellationToken cancellationToken)
    {
        var tokens = _jwtTokenService.GenerateTokens(user, roleName);
        user.RefreshTokenHash = _jwtTokenService.HashRefreshToken(tokens.RefreshToken);
        user.RefreshTokenExpiresAt = tokens.RefreshTokenExpiresAt;
        await _dbContext.SaveChangesAsync(cancellationToken);

        return new AuthResponse
        {
            UserId = user.Id,
            FullName = user.FullName,
            Email = user.Email,
            Role = roleName,
            RequestedRole = user.RequestedRole,
            EmailVerificationStatus = user.EmailVerificationStatus.ToString(),
            ApprovalStatus = user.ApprovalStatus.ToString(),
            AccountStatus = user.AccountStatus.ToString(),
            AccessToken = tokens.AccessToken,
            AccessTokenExpiresAt = tokens.AccessTokenExpiresAt,
            RefreshToken = tokens.RefreshToken,
            RefreshTokenExpiresAt = tokens.RefreshTokenExpiresAt
        };
    }

    private void AddAudit(string action, Guid? actorUserId, object details, Guid? entityId = null)
    {
        _dbContext.AuditLogs.Add(new AuditLog
        {
            ActorUserId = actorUserId,
            Action = action,
            EntityName = "Authentication",
            EntityId = entityId ?? actorUserId,
            AfterData = JsonSerializer.Serialize(details)
        });
    }

    private Task<User?> LoadUserByEmailAsync(string normalizedEmail, CancellationToken cancellationToken) =>
        _dbContext.Users.Include(x => x.UserRoles).ThenInclude(x => x.Role)
            .SingleOrDefaultAsync(x => x.NormalizedEmail == normalizedEmail, cancellationToken);

    private static string GetAuthenticationRoleName(User user) => user.ApprovalStatus switch
    {
        ApprovalStatus.Pending => "Pending",
        ApprovalStatus.Rejected => "Rejected",
        ApprovalStatus.Approved => user.UserRoles
            .Select(x => x.Role.Name)
            .OrderBy(x => x, StringComparer.Ordinal)
            .FirstOrDefault()
            ?? throw new InvalidOperationException("Approved user has no assigned system role."),
        _ => throw new InvalidOperationException("Unsupported approval status.")
    };

    private static string NormalizeEmail(string email) => email.Trim().ToUpperInvariant();

    private static string Fingerprint(string normalizedEmail) =>
        Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(normalizedEmail)));
}
