using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using StudentProjectManagement.Data;
using StudentProjectManagement.DTOs.Admin;
using StudentProjectManagement.Models;
using StudentProjectManagement.Services.Interfaces;

namespace StudentProjectManagement.Services;

public sealed class AccountApprovalService : IAccountApprovalService
{
    private readonly ApplicationDbContext _db;
    private readonly IEmailSender _email;
    private readonly ILogger<AccountApprovalService> _logger;
    private readonly INotificationService? _notificationService;

    public AccountApprovalService(
        ApplicationDbContext db,
        IEmailSender email,
        ILogger<AccountApprovalService> logger,
        INotificationService? notificationService = null)
    {
        _db = db;
        _email = email;
        _logger = logger;
        _notificationService = notificationService;
    }

    public async Task<IReadOnlyList<PendingAccountDto>> GetPendingAsync(CancellationToken ct = default)
    {
        var users = await _db.Users.AsNoTracking().Include(x => x.University)
            .Where(x => x.ApprovalStatus == ApprovalStatus.Pending &&
                        x.EmailVerificationStatus == EmailVerificationStatus.Verified &&
                        x.AccountStatus == AccountStatus.Active)
            .OrderBy(x => x.CreatedAt).ToListAsync(ct);
        return users.Where(x => InstitutionalEmailPolicy.IsEiuEmail(x.Email)).Select(MapPending).ToList();
    }

    public async Task<PendingAccountDto> ReviewAsync(Guid userId, ReviewAccountRequest request, Guid actorId,
        string? ip, string? agent, CancellationToken ct = default)
    {
        var user = await _db.Users.Include(x => x.UserRoles).ThenInclude(x => x.Role)
            .Include(x => x.University).SingleOrDefaultAsync(x => x.Id == userId, ct)
            ?? throw new KeyNotFoundException("Account not found.");
        if (!InstitutionalEmailPolicy.IsEiuEmail(user.Email))
            throw new InvalidOperationException("Only EIU institutional email accounts can be reviewed in Version 1.");
        if (user.ApprovalStatus != ApprovalStatus.Pending)
            throw new InvalidOperationException("Only Pending accounts can be reviewed.");
        if (user.AccountStatus != AccountStatus.Active)
            throw new InvalidOperationException("Locked accounts cannot be approved or rejected.");

        var oldStatus = user.ApprovalStatus;
        var oldRole = user.UserRoles.Select(x => x.Role.Name).FirstOrDefault();
        string? approvedRole = null;
        if (request.Approve)
        {
            var roleName = string.IsNullOrWhiteSpace(request.ApprovedRole)
                ? user.RequestedRole : request.ApprovedRole.Trim();
            if (roleName is not ("Student" or "Lecturer"))
                throw new ArgumentException("Approved role must be Student or Lecturer.");
            var role = await _db.Roles.SingleOrDefaultAsync(x => x.Name == roleName, ct)
                ?? throw new InvalidOperationException("The requested system role is not configured.");
            approvedRole = role.Name;
            _db.UserRoles.RemoveRange(user.UserRoles);
            user.UserRoles.Clear();
            user.UserRoles.Add(new UserRoleAssignment { UserId = user.Id, RoleId = role.Id });
            user.ApprovalStatus = ApprovalStatus.Approved;
            user.RejectionReason = null;
            user.ApprovedAt = DateTimeOffset.UtcNow;
            user.ApprovedByUserId = actorId;
        }
        else
        {
            var reason = request.RejectionReason?.Trim();
            if (string.IsNullOrWhiteSpace(reason))
                throw new ArgumentException("A rejection reason is required.");
            if (reason.Length > 1000)
                throw new ArgumentException("Rejection reason cannot exceed 1000 characters.");
            user.ApprovalStatus = ApprovalStatus.Rejected;
            user.RejectionReason = reason;
            user.ApprovedAt = null;
            user.ApprovedByUserId = actorId;
        }

        var action = request.Approve ? ApprovalHistoryAction.Approved : ApprovalHistoryAction.Rejected;
        if (request.Approve)
        {
            // Approval changes the effective role, so force the applicant to sign in
            // again with a token carrying the newly assigned Student/Lecturer role.
            user.TokenVersion = Guid.NewGuid();
            user.RefreshTokenHash = null;
            user.RefreshTokenExpiresAt = null;
        }
        // Rejection keeps the existing token/refresh session, but the authorization
        // handler immediately restricts it to AccountSelfService while status=Rejected.
        _db.AccountApprovalHistories.Add(new AccountApprovalHistory {
            UserId = user.Id, ActorUserId = actorId, Action = action,
            PreviousApprovalStatus = oldStatus, NewApprovalStatus = user.ApprovalStatus,
            PreviousRole = oldRole, NewRole = request.Approve ? approvedRole : oldRole,
            RequestedRole = user.RequestedRole, RejectionReason = user.RejectionReason
        });
        AddAudit(actorId, request.Approve ? "ACCOUNT_APPROVED" : "ACCOUNT_REJECTED", user.Id,
            new { ApprovalStatus = oldStatus.ToString(), Role = oldRole },
            new { ApprovalStatus = user.ApprovalStatus.ToString(), Role = user.RequestedRole, Reason = user.RejectionReason }, ip, agent);

        if (request.Approve)
        {
            var targetUrl = approvedRole == nameof(UserRole.Student)
                ? "/student/dashboard"
                : "/lecturer/dashboard";
            _notificationService?.Queue(
                user.Id,
                "Your CPMS account has been approved",
                $"Your EIU account has been approved as {approvedRole}. You can now access the CPMS workspace.",
                "Account",
                targetUrl,
                "User",
                user.Id);
        }

        await _db.SaveChangesAsync(ct);

        await NotifySafely(user.Email, request.Approve ? "Your account has been approved" : "Your registration was not approved",
            request.Approve
                ? $"Hello {user.FullName}, your account has been approved. You can now sign in and access your {user.RequestedRole} features."
                : $"Hello {user.FullName}, your registration was not approved. Reason: {user.RejectionReason}");
        return MapPending(user);
    }

    public async Task<MyAccountDto> GetMyAccountAsync(Guid userId, CancellationToken ct = default)
    {
        var user = await _db.Users.AsNoTracking().Include(x => x.University)
            .Include(x => x.UserRoles).ThenInclude(x => x.Role)
            .SingleOrDefaultAsync(x => x.Id == userId, ct) ?? throw new KeyNotFoundException("Account not found.");
        return MapMe(user);
    }

    public async Task<MyAccountDto> UpdateMyAccountAsync(
        Guid userId,
        UpdateMyProfileRequest request,
        string? ip,
        string? agent,
        CancellationToken ct = default)
    {
        var user = await _db.Users.Include(x => x.University)
            .Include(x => x.UserRoles).ThenInclude(x => x.Role)
            .SingleOrDefaultAsync(x => x.Id == userId, ct)
            ?? throw new KeyNotFoundException("Account not found.");
        if (!InstitutionalEmailPolicy.IsEiuEmail(user.Email))
            throw new InvalidOperationException("Only EIU institutional email accounts can update their profiles in Version 1.");

        var fullName = request.FullName?.Trim() ?? string.Empty;
        if (fullName.Length is < 2 or > 150)
            throw new ArgumentException("Full name must contain 2-150 characters.");

        var department = request.Department?.Trim();
        if (department?.Length > 100)
            throw new ArgumentException("Department cannot exceed 100 characters.");

        var previousStatus = user.ApprovalStatus;
        var before = new { user.FullName, user.Department, ApprovalStatus = previousStatus.ToString() };
        user.FullName = fullName;
        user.Department = string.IsNullOrWhiteSpace(department) ? null : department;

        if (previousStatus == ApprovalStatus.Rejected)
        {
            user.ApprovalStatus = ApprovalStatus.Pending;
            user.RejectionReason = null;
            user.ApprovedAt = null;
            user.ApprovedByUserId = null;
            _db.AccountApprovalHistories.Add(new AccountApprovalHistory
            {
                UserId = user.Id,
                ActorUserId = userId,
                Action = ApprovalHistoryAction.Resubmitted,
                PreviousApprovalStatus = ApprovalStatus.Rejected,
                NewApprovalStatus = ApprovalStatus.Pending,
                RequestedRole = user.RequestedRole,
                Notes = "Applicant updated personal information and resubmitted the rejected request."
            });
        }

        AddAudit(userId, previousStatus == ApprovalStatus.Rejected ? "ACCOUNT_RESUBMITTED" : "ACCOUNT_PROFILE_UPDATED",
            user.Id, before,
            new { user.FullName, user.Department, ApprovalStatus = user.ApprovalStatus.ToString() },
            ip, agent);

        await _db.SaveChangesAsync(ct);
        return MapMe(user);
    }

    private void AddAudit(Guid actor, string action, Guid entityId, object before, object after, string? ip, string? agent) =>
        _db.AuditLogs.Add(new AuditLog { ActorUserId = actor, Action = action, EntityName = "User", EntityId = entityId,
            BeforeData = JsonSerializer.Serialize(before), AfterData = JsonSerializer.Serialize(after),
            IpAddress = ip, UserAgent = agent is { Length: > 512 } ? agent[..512] : agent });

    private async Task NotifySafely(string recipient, string subject, string body)
    {
        try { await _email.SendEmailAsync(recipient, subject, body); }
        catch (Exception ex) { _logger.LogWarning(ex, "Account notification email could not be delivered. Recipient: {Recipient}", recipient); }
    }

    private static PendingAccountDto MapPending(User user) => new() {
        Id = user.Id, FullName = user.FullName, Email = user.Email, UniversityName = user.University?.Name,
        RequestedRole = user.RequestedRole ?? "", ApprovalStatus = user.ApprovalStatus, SubmittedAt = user.CreatedAt
    };
    private static MyAccountDto MapMe(User user) => new() {
        Id = user.Id, FullName = user.FullName, Email = user.Email, Department = user.Department,
        UniversityName = user.University?.Name, RequestedRole = user.RequestedRole,
        Role = user.UserRoles.Select(x => x.Role.Name).FirstOrDefault(),
        ApprovalStatus = user.ApprovalStatus, AccountStatus = user.AccountStatus,
        RejectionReason = user.RejectionReason, CreatedAt = user.CreatedAt
    };
}