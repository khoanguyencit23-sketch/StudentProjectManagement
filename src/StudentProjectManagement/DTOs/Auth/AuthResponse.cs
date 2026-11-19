namespace StudentProjectManagement.DTOs.Auth;

public sealed class AuthResponse
{
    /// <summary>
    /// True when this verified Google identity is new and must select a University and requested role.
    /// No application tokens are issued until the registration details are submitted.
    /// </summary>
    public bool RequiresRegistration { get; init; }

    public string? Message { get; init; }
    public Guid UserId { get; init; }
    public string FullName { get; init; } = string.Empty;
    public string Email { get; init; } = string.Empty;
    public string Role { get; init; } = string.Empty;
    public string? RequestedRole { get; init; }
    public string EmailVerificationStatus { get; init; } = string.Empty;
    public string ApprovalStatus { get; init; } = string.Empty;
    public string AccountStatus { get; init; } = string.Empty;
    public string AccessToken { get; init; } = string.Empty;
    public DateTimeOffset AccessTokenExpiresAt { get; init; }
    public string RefreshToken { get; init; } = string.Empty;
    public DateTimeOffset RefreshTokenExpiresAt { get; init; }
}
