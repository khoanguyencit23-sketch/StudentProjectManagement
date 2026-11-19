using System.ComponentModel.DataAnnotations;

namespace StudentProjectManagement.DTOs.Auth;

public sealed class RefreshTokenRequest
{
    [Required]
    public string RefreshToken { get; init; } = string.Empty;
}
