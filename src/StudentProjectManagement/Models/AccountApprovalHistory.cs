namespace StudentProjectManagement.Models;

/// <summary>
/// Immutable business history for account approval, rejection, resubmission and role changes.
/// Rejection reasons are retained for the applicant and for audit purposes.
/// </summary>
public sealed class AccountApprovalHistory : BaseEntity
{
    public Guid UserId { get; set; }

    public Guid? ActorUserId { get; set; }

    public ApprovalHistoryAction Action { get; set; }

    public ApprovalStatus? PreviousApprovalStatus { get; set; }

    public ApprovalStatus? NewApprovalStatus { get; set; }

    public string? PreviousRole { get; set; }

    public string? NewRole { get; set; }

    public string? RequestedRole { get; set; }

    public string? RejectionReason { get; set; }

    public string? Notes { get; set; }

    public User User { get; set; } = null!;

    public User? ActorUser { get; set; }
}
