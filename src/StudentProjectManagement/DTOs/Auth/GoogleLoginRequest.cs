using System.ComponentModel.DataAnnotations;

namespace StudentProjectManagement.DTOs.Auth;

public sealed class GoogleLoginRequest
{
    [Required, MaxLength(10_000)]
    public string IdToken { get; init; } = string.Empty;

    /// <summary>Required only when a verified Google identity is registering for the first time.</summary>
    public Guid? UniversityId { get; init; }

    /// <summary>Student or Lecturer; required only for a new local account.</summary>
    [MaxLength(50)]
    public string? RequestedRole { get; init; }
}
