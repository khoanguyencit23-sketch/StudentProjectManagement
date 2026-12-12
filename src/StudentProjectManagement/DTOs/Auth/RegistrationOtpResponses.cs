namespace StudentProjectManagement.DTOs.Auth;

public sealed class RegistrationOtpSentResponse
{
    public string Email { get; init; } = string.Empty;
    public DateTimeOffset ExpiresAt { get; init; }
    public DateTimeOffset ResendAvailableAt { get; init; }
    public int OtpLength { get; init; }
}

public sealed class RegistrationCompletedResponse
{
    public Guid UserId { get; init; }
    public string FullName { get; init; } = string.Empty;
    public string Email { get; init; } = string.Empty;
    public string RequestedRole { get; init; } = string.Empty;
    public string EmailVerificationStatus { get; init; } = string.Empty;
    public string ApprovalStatus { get; init; } = string.Empty;
    public string AccountStatus { get; init; } = string.Empty;
}
