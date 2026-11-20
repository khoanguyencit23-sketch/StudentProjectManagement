namespace StudentProjectManagement.Models;

/// <summary>
/// Stores only a one-way hash of an OTP. A row may exist before account creation,
/// so UserId and UniversityId are optional during registration verification.
/// </summary>
public sealed class OneTimePassword : BaseEntity
{
    public Guid? UserId { get; set; }

    public Guid? UniversityId { get; set; }

    public string Email { get; set; } = string.Empty;

    public string NormalizedEmail { get; set; } = string.Empty;

    public OtpPurpose Purpose { get; set; }

    public string CodeHash { get; set; } = string.Empty;

    public DateTimeOffset ExpiresAt { get; set; }

    public int FailedAttempts { get; set; }

    /// <summary>Purpose-specific lockout after the maximum number of incorrect OTP attempts.</summary>
    public DateTimeOffset? LockedUntil { get; set; }

    public int MaxAttempts { get; set; } = 5;

    public DateTimeOffset ResendAvailableAt { get; set; }

    public DateTimeOffset? ConsumedAt { get; set; }

    public DateTimeOffset? InvalidatedAt { get; set; }

    public User? User { get; set; }

    public University? University { get; set; }
}
