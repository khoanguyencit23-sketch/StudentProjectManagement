using System.ComponentModel.DataAnnotations.Schema;

namespace StudentProjectManagement.Models;

public sealed class User : BaseEntity
{
    public string FullName { get; set; } = string.Empty;

    public string Email { get; set; } = string.Empty;

    /// <summary>Address normalized for case-insensitive uniqueness checks.</summary>
    public string NormalizedEmail { get; set; } = string.Empty;

    /// <summary>
    /// Nullable to support users authenticating exclusively through an external provider.
    /// When present, this must contain a password hash only.
    /// </summary>
    public string? PasswordHash { get; set; }

    public EmailVerificationStatus EmailVerificationStatus { get; set; } =
        global::StudentProjectManagement.Models.EmailVerificationStatus.Verified;

    public ApprovalStatus ApprovalStatus { get; set; } = global::StudentProjectManagement.Models.ApprovalStatus.Approved;

    public AccountStatus AccountStatus { get; set; } = global::StudentProjectManagement.Models.AccountStatus.Active;

    /// <summary>The role requested by the registrant; not an authorization grant.</summary>
    public string? RequestedRole { get; set; }

    public string? RejectionReason { get; set; }

    public DateTimeOffset? ApprovedAt { get; set; }

    public Guid? ApprovedByUserId { get; set; }

    public User? ApprovedByUser { get; set; }

    public Guid? UniversityId { get; set; }

    public University? University { get; set; }

    /// <summary>
    /// Compatibility facade for existing modules and services.
    /// AccountStatus is the sole persisted source of truth.
    /// </summary>
    [NotMapped]
    public bool IsActive
    {
        get => AccountStatus == global::StudentProjectManagement.Models.AccountStatus.Active;
        set => AccountStatus = value ? global::StudentProjectManagement.Models.AccountStatus.Active : global::StudentProjectManagement.Models.AccountStatus.Locked;
    }

    public string? Department { get; set; }

    /// <summary>Only SHA-256 hash of a refresh token is stored.</summary>
    public string? RefreshTokenHash { get; set; }

    public DateTimeOffset? RefreshTokenExpiresAt { get; set; }

    public ICollection<UserRoleAssignment> UserRoles { get; set; } = new List<UserRoleAssignment>();

    public ICollection<UserExternalLogin> ExternalLogins { get; set; } = new List<UserExternalLogin>();

    public ICollection<OneTimePassword> OneTimePasswords { get; set; } = new List<OneTimePassword>();

    public ICollection<AccountApprovalHistory> ApprovalHistory { get; set; } =
        new List<AccountApprovalHistory>();
}
