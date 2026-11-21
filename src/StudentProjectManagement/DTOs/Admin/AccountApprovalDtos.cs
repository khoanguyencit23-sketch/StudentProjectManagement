using System.ComponentModel.DataAnnotations;
using StudentProjectManagement.Models;

namespace StudentProjectManagement.DTOs.Admin;

public sealed class PendingAccountDto
{
    public Guid Id { get; init; }
    public string FullName { get; init; } = "";
    public string Email { get; init; } = "";
    public string? UniversityName { get; init; }
    public string RequestedRole { get; init; } = "";
    public ApprovalStatus ApprovalStatus { get; init; }
    public DateTimeOffset SubmittedAt { get; init; }
}

public sealed class ReviewAccountRequest
{
    public bool Approve { get; init; }
    [MaxLength(1000)]
    public string? RejectionReason { get; init; }
    public string? ApprovedRole { get; init; }
}

public sealed class UpdateAccountStatusRequest
{
    public bool IsActive { get; init; }
    [MaxLength(500)]
    public string? Reason { get; init; }
}

public sealed class ResubmitAccountRequest
{
    [Required, MinLength(2), MaxLength(150)]
    public string FullName { get; init; } = "";
    [Required, MaxLength(100)]
    public string? Department { get; init; }
}

public sealed class MyAccountDto
{
    public Guid Id { get; init; }
    public string FullName { get; init; } = "";
    public string Email { get; init; } = "";
    public string? Department { get; init; }
    public string? UniversityName { get; init; }
    public string? RequestedRole { get; init; }
    public ApprovalStatus ApprovalStatus { get; init; }
    public AccountStatus AccountStatus { get; init; }
    public string? RejectionReason { get; init; }
    public DateTimeOffset CreatedAt { get; init; }
}

public sealed class UpdateMyProfileRequest
{
    [Required, MinLength(2), MaxLength(150)]
    public string FullName { get; init; } = "";

    [MaxLength(100)]
    public string? Department { get; init; }
}

public sealed class AccountHistoryDto
{
    public Guid Id { get; init; }
    public string Action { get; init; } = "";
    public string? ActorEmail { get; init; }
    public string? PreviousStatus { get; init; }
    public string? NewStatus { get; init; }
    public string? PreviousRole { get; init; }
    public string? NewRole { get; init; }
    public string? RejectionReason { get; init; }
    public DateTimeOffset CreatedAt { get; init; }
}