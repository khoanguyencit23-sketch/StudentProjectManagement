namespace StudentProjectManagement.Models;

/// <summary>
/// Append-only audit record. Callers must never put passwords, OTP values,
/// OAuth access tokens, refresh tokens or other credentials in the payload fields.
/// </summary>
public sealed class AuditLog : BaseEntity
{
    public Guid? ActorUserId { get; set; }

    public string Action { get; set; } = string.Empty;

    public string EntityName { get; set; } = string.Empty;

    public Guid? EntityId { get; set; }

    public string? BeforeData { get; set; }

    public string? AfterData { get; set; }

    public string? IpAddress { get; set; }

    public string? UserAgent { get; set; }

    public User? ActorUser { get; set; }
}
