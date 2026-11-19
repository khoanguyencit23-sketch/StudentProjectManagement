using System.ComponentModel.DataAnnotations;

namespace StudentProjectManagement.DTOs.Auth;

public sealed class SendRegistrationOtpRequest
{
    [Required, StringLength(150, MinimumLength = 2)]
    public string FullName { get; init; } = string.Empty;

    [Required, EmailAddress, MaxLength(256)]
    public string Email { get; init; } = string.Empty;

    [Required]
    public Guid UniversityId { get; init; }

    [Required, RegularExpression("^(Student|Lecturer)$")]
    public string RequestedRole { get; init; } = string.Empty;

    [Required, MinLength(8), MaxLength(128)]
    public string Password { get; init; } = string.Empty;
}

public sealed class VerifyRegistrationOtpRequest
{
    [Required, StringLength(150, MinimumLength = 2)]
    public string FullName { get; init; } = string.Empty;

    [Required, EmailAddress, MaxLength(256)]
    public string Email { get; init; } = string.Empty;

    [Required]
    public Guid UniversityId { get; init; }

    [Required, RegularExpression("^(Student|Lecturer)$")]
    public string RequestedRole { get; init; } = string.Empty;

    [Required, MinLength(8), MaxLength(128)]
    public string Password { get; init; } = string.Empty;

    [Required, RegularExpression("^[0-9]{6}$")]
    public string Otp { get; init; } = string.Empty;
}
