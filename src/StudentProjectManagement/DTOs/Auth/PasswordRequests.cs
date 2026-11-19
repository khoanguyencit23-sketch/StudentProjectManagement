using System.ComponentModel.DataAnnotations;
namespace StudentProjectManagement.DTOs.Auth;
public sealed class SendPasswordOtpRequest
{
    [EmailAddress, MaxLength(256)]
    public string? Email { get; init; }
}
public sealed class ResetPasswordRequest
{
    [Required, EmailAddress, MaxLength(256)]
    public string Email { get; init; } = string.Empty;
    [Required, RegularExpression("^[0-9]{6}$")]
    public string Otp { get; init; } = string.Empty;
    [Required, MinLength(8), MaxLength(128)]
    public string NewPassword { get; init; } = string.Empty;
}
public sealed class PasswordOtpSentResponse
{
    public string Message { get; init; } = string.Empty;
    public DateTimeOffset? ExpiresAt { get; init; }
    public DateTimeOffset? ResendAvailableAt { get; init; }
}