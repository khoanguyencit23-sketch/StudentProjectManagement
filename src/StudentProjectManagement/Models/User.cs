using System.ComponentModel.DataAnnotations.Schema;

namespace StudentProjectManagement.Models;

public sealed class User : BaseEntity
{
    public string FullName { get; set; } = string.Empty;

    public string Email { get; set; } = string.Empty;

    /// <summary>Normalized email used for case-insensitive uniqueness checks.</summary>
    public string NormalizedEmail { get; set; } = string.Empty;

    /// <summary>
    /// Nullable to support accounts that authenticate exclusively through an external provider.
    /// When present, this property must contain a password hash, never a raw password.
    /// </summary>
    public string? PasswordHash { get; set; }

    public EmailVerificationStatus EmailVerificationStatus { get; set; } =
        global::StudentProjectManagement.Models.EmailVerificationStatus.Verified;

    public ApprovalStatus ApprovalStatus { get; set; } =
        global::StudentProjectManagement.Models.ApprovalStatus.Approved;

    public AccountStatus AccountStatus { get; set; } =
        global::StudentProjectManagement.Models.AccountStatus.Active;

    /// <summary>Consecutive failed Email/Password login attempts; Google failures never change this value.</summary>
    public int FailedLoginAttempts { get; set; }

    /// <summary>Temporary Email/Password-only lockout. Does not change AccountStatus.</summary>
    public DateTimeOffset? LoginLockedUntil { get; set; }

    /// <summary>The role requested by the applicant; it is not an authorization grant.</summary>
    public string? RequestedRole { get; set; }

    public string? RejectionReason { get; set; }

    public DateTimeOffset? ApprovedAt { get; set; }

    public Guid? ApprovedByUserId { get; set; }

    public User? ApprovedByUser { get; set; }

    public Guid? UniversityId { get; set; }

    public University? University { get; set; }

    /// <summary>
    /// Backward-compatible facade for existing services and modules.
    /// AccountStatus remains the only persisted source of truth.
    /// </summary>
    [NotMapped]
    public bool IsActive
    {
        get => AccountStatus == global::StudentProjectManagement.Models.AccountStatus.Active;
        set => AccountStatus = value
            ? global::StudentProjectManagement.Models.AccountStatus.Active
            : global::StudentProjectManagement.Models.AccountStatus.Locked;
    }

    public string? Department { get; set; }

    /// <summary>Only the SHA-256 hash of a refresh token is stored.</summary>
    public string? RefreshTokenHash { get; set; }

    public DateTimeOffset? RefreshTokenExpiresAt { get; set; }

    /// <summary>Invalidates access tokens issued before a security-sensitive account change.</summary>
    public Guid TokenVersion { get; set; } = Guid.NewGuid();

    public ICollection<UserRoleAssignment> UserRoles { get; set; } =
        new List<UserRoleAssignment>();

    public ICollection<UserExternalLogin> ExternalLogins { get; set; } =
        new List<UserExternalLogin>();

    public ICollection<OneTimePassword> OneTimePasswords { get; set; } =
        new List<OneTimePassword>();

    public ICollection<AccountApprovalHistory> ApprovalHistory { get; set; } =
        new List<AccountApprovalHistory>();
}
