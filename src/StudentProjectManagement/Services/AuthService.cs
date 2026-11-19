using Microsoft.EntityFrameworkCore;
using StudentProjectManagement.DTOs.Auth;
using StudentProjectManagement.Services.Interfaces;
using StudentProjectManagement.Models;
using StudentProjectManagement.Data;

namespace StudentProjectManagement.Services;

public sealed class AuthService : IAuthService
{
    private readonly ApplicationDbContext _dbContext;
    private readonly IJwtTokenService _jwtTokenService;

    public AuthService(ApplicationDbContext dbContext, IJwtTokenService jwtTokenService)
    {
        _dbContext = dbContext;
        _jwtTokenService = jwtTokenService;
    }

    public async Task<AuthResponse> LoginAsync(LoginRequest request, CancellationToken cancellationToken = default)
    {
        var normalizedEmail = NormalizeEmail(request.Email);
        var user = await LoadUserByEmailAsync(normalizedEmail, cancellationToken);

        if (user is null || user.PasswordHash is null ||
            !BCrypt.Net.BCrypt.Verify(request.Password, user.PasswordHash))
            throw new UnauthorizedAccessException("Email or password is incorrect.");

        if (user.AccountStatus != AccountStatus.Active)
            throw new UnauthorizedAccessException("This account is locked.");
        if (user.EmailVerificationStatus != EmailVerificationStatus.Verified)
            throw new UnauthorizedAccessException("Please verify your email before signing in.");

        // BR-ACC-08/22: Pending and Rejected users can sign in, but receive only a restricted role claim.
        var roleName = GetAuthenticationRoleName(user);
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
        return await IssueTokensAsync(user, roleName, cancellationToken);
    }

    public async Task RevokeRefreshTokenAsync(Guid userId, CancellationToken cancellationToken = default)
    {
        var user = await _dbContext.Users.SingleOrDefaultAsync(x => x.Id == userId, cancellationToken);
        if (user is null)
            throw new KeyNotFoundException("User was not found.");

        user.RefreshTokenHash = null;
        user.RefreshTokenExpiresAt = null;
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
            EmailVerificationStatus = user.EmailVerificationStatus.ToString(),
            ApprovalStatus = user.ApprovalStatus.ToString(),
            AccountStatus = user.AccountStatus.ToString(),
            AccessToken = tokens.AccessToken,
            AccessTokenExpiresAt = tokens.AccessTokenExpiresAt,
            RefreshToken = tokens.RefreshToken,
            RefreshTokenExpiresAt = tokens.RefreshTokenExpiresAt
        };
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
