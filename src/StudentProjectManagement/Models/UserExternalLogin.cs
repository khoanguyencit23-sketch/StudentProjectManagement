namespace StudentProjectManagement.Models;

/// <summary>
/// Maps an external identity (for example Google OIDC subject) to one local user.
/// OAuth access tokens and provider secrets must never be stored in this entity.
/// </summary>
public sealed class UserExternalLogin : BaseEntity
{
    public Guid UserId { get; set; }

    public string Provider { get; set; } = string.Empty;

    public string ProviderSubject { get; set; } = string.Empty;

    public string ProviderEmail { get; set; } = string.Empty;

    public bool IsEmailVerified { get; set; }

    public DateTimeOffset? LastUsedAt { get; set; }

    public User User { get; set; } = null!;
}
