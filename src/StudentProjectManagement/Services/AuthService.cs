using Microsoft.EntityFrameworkCore;
using System.Text.Json;
using StudentProjectManagement.DTOs.Auth;
using StudentProjectManagement.Services.Interfaces;
using StudentProjectManagement.Models;
using StudentProjectManagement.Data;

namespace StudentProjectManagement.Services;

public sealed class AuthService : IAuthService
{
    private readonly ApplicationDbContext _dbContext;
    private readonly IJwtTokenService _jwtTokenService;
    private readonly IGoogleIdTokenValidator _googleTokenValidator;
    private readonly ILogger<AuthService> _logger;

    public AuthService(
        ApplicationDbContext dbContext,
        IJwtTokenService jwtTokenService,
        IGoogleIdTokenValidator googleTokenValidator,
        ILogger<AuthService> logger)
    {
        _dbContext = dbContext;
        _jwtTokenService = jwtTokenService;
        _googleTokenValidator = googleTokenValidator;
        _logger = logger;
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
            !new System.ComponentModel.DataAnnotations.EmailAddressAttribute().IsValid(identity.Email))
            throw new UnauthorizedAccessException("Google identity does not contain a valid subject and email.");

        var normalizedEmail = NormalizeEmail(identity.Email);
        var externalLogin = await _dbContext.UserExternalLogins
            .Include(x => x.User).ThenInclude(x => x.UserRoles).ThenInclude(x => x.Role)
            .SingleOrDefaultAsync(x => x.Provider == "Google" &&
                                       x.ProviderSubject == identity.Subject, cancellationToken);

        User? user = externalLogin?.User;
        if (user is null)
        {
            user = await _dbContext.Users
                .Include(x => x.UserRoles).ThenInclude(x => x.Role)
                .SingleOrDefaultAsync(x => x.NormalizedEmail == normalizedEmail, cancellationToken);

            if (user is not null)
            {
                if (!string.Equals(user.Email, identity.Email, StringComparison.OrdinalIgnoreCase))
                    throw new UnauthorizedAccessException("Google email does not match the existing account.");

                if (user.UniversityId is not Guid existingUniversityId)
                    throw new InvalidOperationException("The existing account is not associated with a university.");

                var existingUniversity = await _dbContext.Universities
                    .Include(x => x.EmailDomains)
                    .SingleOrDefaultAsync(x => x.Id == existingUniversityId, cancellationToken);

                if (existingUniversity is null || !IsUniversityEmail(identity.Email, existingUniversity))
                    throw new UnauthorizedAccessException("Google email domain does not match the account's university.");

                externalLogin = new UserExternalLogin
                {
                    UserId = user.Id,
                    Provider = "Google",
                    ProviderSubject = identity.Subject,
                    ProviderEmail = identity.Email,
                    IsEmailVerified = true,
                    LastUsedAt = DateTimeOffset.UtcNow
                };
                AddAudit("GOOGLE_ACCOUNT_LINKED", user.Id, new { Provider = "Google" });
                _dbContext.UserExternalLogins.Add(externalLogin);
            }
            else
            {
                if (request.UniversityId is null || string.IsNullOrWhiteSpace(request.RequestedRole))
                {
                    return new AuthResponse
                    {
                        RequiresRegistration = true,
                        Message = "Select your university and requested role to complete registration.",
                        Email = identity.Email,
                        FullName = identity.FullName,
                        EmailVerificationStatus = EmailVerificationStatus.Verified.ToString()
                    };
                }

                if (!Enum.TryParse<UserRole>(request.RequestedRole, true, out var requestedRole) ||
                    requestedRole is not (UserRole.Student or UserRole.Lecturer))
                    throw new ArgumentException("Only Student or Lecturer can be requested during registration.");

                var university = await _dbContext.Universities
                    .Include(x => x.EmailDomains)
                    .SingleOrDefaultAsync(x => x.Id == request.UniversityId.Value && x.IsActive, cancellationToken);

                if (university is null || !IsUniversityEmail(identity.Email, university))
                    throw new ArgumentException("Google email domain does not belong to the selected active university.");

                user = new User
                {
                    FullName = string.IsNullOrWhiteSpace(identity.FullName) ? identity.Email : identity.FullName,
                    Email = identity.Email,
                    NormalizedEmail = normalizedEmail,
                    PasswordHash = null,
                    EmailVerificationStatus = EmailVerificationStatus.Verified,
                    ApprovalStatus = ApprovalStatus.Pending,
                    AccountStatus = AccountStatus.Active,
                    RequestedRole = requestedRole.ToString(),
                    UniversityId = university.Id
                };

                _dbContext.Users.Add(user);
                AddAudit("GOOGLE_ACCOUNT_REGISTERED", user.Id, new { Provider = "Google" });
                _dbContext.UserExternalLogins.Add(new UserExternalLogin
                {
                    User = user,
                    Provider = "Google",
                    ProviderSubject = identity.Subject,
                    ProviderEmail = identity.Email,
                    IsEmailVerified = true,
                    LastUsedAt = DateTimeOffset.UtcNow
                });
            }
        }
        else
        {
            if (!string.Equals(user!.Email, identity.Email, StringComparison.OrdinalIgnoreCase))
                throw new UnauthorizedAccessException("Google email does not match the linked local account.");

            if (user.UniversityId is not Guid linkedUniversityId)
                throw new InvalidOperationException("The linked account is not associated with a university.");

            var linkedUniversity = await _dbContext.Universities
                .Include(x => x.EmailDomains)
                .SingleOrDefaultAsync(x => x.Id == linkedUniversityId, cancellationToken);

            if (linkedUniversity is null || !IsUniversityEmail(identity.Email, linkedUniversity, requireActive: false))
                throw new UnauthorizedAccessException("Google email domain does not match the linked account's university.");

            externalLogin!.LastUsedAt = DateTimeOffset.UtcNow;
            externalLogin.ProviderEmail = identity.Email;
            externalLogin.IsEmailVerified = true;
        }

        if (user is null)
            throw new UnauthorizedAccessException("Google identity could not be mapped to a local account.");

        if (user.AccountStatus != AccountStatus.Active)
            throw new UnauthorizedAccessException("This account is locked.");
        if (user.EmailVerificationStatus != EmailVerificationStatus.Verified)
            throw new UnauthorizedAccessException("Please verify your email before signing in.");

        var roleName = GetAuthenticationRoleName(user);
        AddAudit("GOOGLE_LOGIN_SUCCEEDED", user.Id, new { Provider = "Google" });
        return await IssueTokensAsync(user, roleName, cancellationToken);
    }

    private static bool IsUniversityEmail(string email, University university, bool requireActive = true)
    {
        var atIndex = email.LastIndexOf('@');
        if (atIndex <= 0 || atIndex == email.Length - 1)
            return false;

        var domain = email[(atIndex + 1)..].Trim().TrimEnd('.').ToLowerInvariant();
        return (!requireActive || university.IsActive) && university.EmailDomains.Any(x =>
            x.IsActive && !x.IsDeleted &&
            string.Equals(x.NormalizedDomain, domain, StringComparison.OrdinalIgnoreCase));
    }

    public async Task<AuthResponse> LoginAsync(LoginRequest request, CancellationToken cancellationToken = default)
    {
        var normalizedEmail = NormalizeEmail(request.Email);
        var user = await LoadUserByEmailAsync(normalizedEmail, cancellationToken);

        if (user is null || user.PasswordHash is null)
        {
            await RecordFailedLoginAsync(normalizedEmail, user?.Id, "INVALID_CREDENTIALS", cancellationToken);
            throw new UnauthorizedAccessException("Email or password is incorrect.");
        }

        if (user.AccountStatus != AccountStatus.Active)
            throw new UnauthorizedAccessException("This account is locked.");

        if (user.EmailVerificationStatus != EmailVerificationStatus.Verified)
            throw new UnauthorizedAccessException("Please verify your email before signing in.");

        var now = DateTimeOffset.UtcNow;
        if (user.PasswordLoginLockedUntil is DateTimeOffset lockedUntil)
        {
            if (lockedUntil > now)
                throw new UnauthorizedAccessException("Email/Password login is temporarily locked. Try again in five minutes.");

            // Start a new sequence after the five-minute lockout expires.
            user.PasswordLoginLockedUntil = null;
            user.PasswordLoginFailedAttempts = 0;
        }

        if (!BCrypt.Net.BCrypt.Verify(request.Password, user.PasswordHash))
        {
            user.PasswordLoginFailedAttempts++;
            if (user.PasswordLoginFailedAttempts >= 5)
                user.PasswordLoginLockedUntil = now.AddMinutes(5);

            AddAudit("LOGIN_FAILED", user.Id, new
            {
                Method = "Password",
                user.PasswordLoginFailedAttempts,
                LockedUntil = user.PasswordLoginLockedUntil
            });
            await _dbContext.SaveChangesAsync(cancellationToken);

            throw new UnauthorizedAccessException(
                user.PasswordLoginLockedUntil.HasValue
                    ? "The maximum number of incorrect passwords has been reached. Email/Password login is locked for five minutes."
                    : "Email or password is incorrect.");
        }

        // Only a successful Email/Password login resets this counter; Google is independent.
        user.PasswordLoginFailedAttempts = 0;
        user.PasswordLoginLockedUntil = null;

        // BR-ACC-08/22: Pending and Rejected users can sign in, but receive only a restricted role claim.
        var roleName = GetAuthenticationRoleName(user);
        AddAudit("LOGIN_SUCCEEDED", user.Id, new { Method = "Password" });
        return await IssueTokensAsync(user, roleName, cancellationToken);
    }

    public async Task<AuthResponse> RefreshAsync(string refreshToken, CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(refreshToken))
            throw new ArgumentException("Refresh token is required.", nameof(refreshToken));

        var tokenHash = _jwtTokenService.HashRefreshToken(refreshToken);
        var now = DateTimeOffset.UtcNow;
        var user = await _dbContext.Users.Include(x => x.UserRoles).ThenInclude(x => x.Role)
            .SingleOrDefaultAsync(x => x.RefreshTokenHash == tokenHash && x.RefreshTokenExpiresAt > now, cancellationToken);

        if (user is null || user.AccountStatus != AccountStatus.Active ||
            user.EmailVerificationStatus != EmailVerificationStatus.Verified)
            throw new UnauthorizedAccessException("Refresh token is invalid or account is not active.");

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

    private async Task RecordFailedLoginAsync(string normalizedEmail, Guid? userId, string reason, CancellationToken cancellationToken)
    {
        try
        {
            AddAudit("LOGIN_FAILED", userId, new
            {
                EmailFingerprint = Convert.ToHexString(System.Security.Cryptography.SHA256.HashData(System.Text.Encoding.UTF8.GetBytes(normalizedEmail))),
                Reason = reason
            });
            await _dbContext.SaveChangesAsync(cancellationToken);
        }
        catch (Exception exception)
        {
            _logger.LogWarning(exception, "Failed login audit could not be persisted.");
        }
    }

    private void AddAudit(string action, Guid? actorUserId, object details)
    {
        _dbContext.AuditLogs.Add(new AuditLog
        {
            ActorUserId = actorUserId,
            Action = action,
            EntityName = "Authentication",
            EntityId = actorUserId,
            AfterData = JsonSerializer.Serialize(details)
        });
    }

    private Task<User?> LoadUserByEmailAsync(string normalizedEmail, CancellationToken cancellationToken) =>
        _dbContext.Users.Include(x => x.UserRoles).ThenInclude(x => x.Role)
            .SingleOrDefaultAsync(x => x.NormalizedEmail == normalizedEmail, cancellationToken);

    private static string GetAuthenticationRoleName(User user)
    {
        return user.ApprovalStatus switch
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
    }

    private static string NormalizeEmail(string email) => email.Trim().ToUpperInvariant();
}
