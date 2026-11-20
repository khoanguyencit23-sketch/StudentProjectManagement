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

    public AccountApprovalService(ApplicationDbContext db, IEmailSender email, ILogger<AccountApprovalService> logger)
    { _db = db; _email = email; _logger = logger; }

    public async Task<IReadOnlyList<PendingAccountDto>> GetPendingAsync(CancellationToken ct = default)
    {
        var users = await _db.Users.AsNoTracking().Include(x => x.University)
            .Where(x => x.ApprovalStatus == ApprovalStatus.Pending &&
                        x.EmailVerificationStatus == EmailVerificationStatus.Verified &&
                        x.AccountStatus == AccountStatus.Active)
            .OrderBy(x => x.CreatedAt).ToListAsync(ct);
        return users.Select(MapPending).ToList();
    }

    public async Task<PendingAccountDto> ReviewAsync(Guid userId, ReviewAccountRequest request, Guid actorId,
        string? ip, string? agent, CancellationToken ct = default)
    {
        var user = await _db.Users.Include(x => x.UserRoles).ThenInclude(x => x.Role)
            .Include(x => x.University).SingleOrDefaultAsync(x => x.Id == userId, ct)
            ?? throw new KeyNotFoundException("Account not found.");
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
        user.TokenVersion = Guid.NewGuid();
        user.RefreshTokenHash = null;
        user.RefreshTokenExpiresAt = null;
        _db.AccountApprovalHistories.Add(new AccountApprovalHistory {
            UserId = user.Id, ActorUserId = actorId, Action = action,
            PreviousApprovalStatus = oldStatus, NewApprovalStatus = user.ApprovalStatus,
            PreviousRole = oldRole, NewRole = request.Approve ? approvedRole : oldRole,
            RequestedRole = user.RequestedRole, RejectionReason = user.RejectionReason
        });
        AddAudit(actorId, request.Approve ? "ACCOUNT_APPROVED" : "ACCOUNT_REJECTED", user.Id,
            new { ApprovalStatus = oldStatus.ToString(), Role = oldRole },
            new { ApprovalStatus = user.ApprovalStatus.ToString(), Role = user.RequestedRole, Reason = user.RejectionReason }, ip, agent);
        await _db.SaveChangesAsync(ct);

        await NotifySafely(user.Email, request.Approve ? "Your account has been approved" : "Your registration was not approved",
            request.Approve
                ? $"Hello {user.FullName}, your account has been approved. You can now sign in and access your {user.RequestedRole} features."
                : $"Hello {user.FullName}, your registration was not approved. Reason: {user.RejectionReason}");
        return MapPending(user);
    }

    public async Task<MyAccountDto> SetAccountStatusAsync(Guid userId, UpdateAccountStatusRequest request,
        Guid actorId, string? ip, string? agent, CancellationToken ct = default)
    {
        var user = await _db.Users.Include(x => x.UserRoles).ThenInclude(x => x.Role)
            .Include(x => x.University).SingleOrDefaultAsync(x => x.Id == userId, ct)
            ?? throw new KeyNotFoundException("Account not found.");
        if (userId == actorId && !request.IsActive)
            throw new InvalidOperationException("Administrators cannot lock their own account.");
        if (user.AccountStatus == (request.IsActive ? AccountStatus.Active : AccountStatus.Locked))
            throw new InvalidOperationException("The account already has the requested status.");
        if (!request.IsActive && user.UserRoles.Any(x => x.Role.Name == "Admin"))
        {
            var activeAdmins = await _db.Users.CountAsync(x => x.AccountStatus == AccountStatus.Active &&
                x.ApprovalStatus == ApprovalStatus.Approved && x.UserRoles.Any(r => r.Role.Name == "Admin"), ct);
            if (activeAdmins <= 1) throw new InvalidOperationException("The last active administrator cannot be locked.");
        }
        var previous = user.AccountStatus;
        user.AccountStatus = request.IsActive ? AccountStatus.Active : AccountStatus.Locked;
        user.TokenVersion = Guid.NewGuid();
        user.RefreshTokenHash = null;
        user.RefreshTokenExpiresAt = null;
        AddAudit(actorId, request.IsActive ? "ACCOUNT_UNLOCKED" : "ACCOUNT_LOCKED", user.Id,
            new { AccountStatus = previous.ToString() },
            new { AccountStatus = user.AccountStatus.ToString(), Reason = request.Reason?.Trim() }, ip, agent);
        await _db.SaveChangesAsync(ct);
        await NotifySafely(user.Email, request.IsActive ? "Your account has been unlocked" : "Your account has been locked",
            request.IsActive ? "Your account has been unlocked by an administrator." :
                $"Your account has been locked by an administrator. Reason: {request.Reason?.Trim() ?? "Not specified"}");
        return MapMe(user);
    }

    public async Task<MyAccountDto> GetMyAccountAsync(Guid userId, CancellationToken ct = default)
    {
        var user = await _db.Users.AsNoTracking().Include(x => x.University)
            .SingleOrDefaultAsync(x => x.Id == userId, ct) ?? throw new KeyNotFoundException("Account not found.");
        return MapMe(user);
    }

    public async Task<MyAccountDto> UpdateMyProfileAsync(
        Guid userId,
        UpdateMyProfileRequest request,
        string? ip,
        string? agent,
        CancellationToken ct = default)
    {
        var user = await _db.Users.Include(x => x.University)
            .SingleOrDefaultAsync(x => x.Id == userId, ct)
            ?? throw new KeyNotFoundException("Account not found.");

        var fullName = request.FullName?.Trim() ?? string.Empty;
        if (fullName.Length is < 2 or > 150)
            throw new ArgumentException("Full name must contain 2-150 characters.");

        var department = request.Department?.Trim();
        if (department?.Length > 100)
            throw new ArgumentException("Department cannot exceed 100 characters.");

        var before = new { user.FullName, user.Department };
        user.FullName = fullName;
        user.Department = string.IsNullOrWhiteSpace(department) ? null : department;

        AddAudit(userId, "ACCOUNT_PROFILE_UPDATED", user.Id,
            before,
            new { user.FullName, user.Department },
            ip, agent);

        await _db.SaveChangesAsync(ct);
        return MapMe(user);
    }

    public async Task<MyAccountDto> ResubmitAsync(Guid userId, ResubmitAccountRequest request, CancellationToken ct = default)
    {
        var user = await _db.Users.SingleOrDefaultAsync(x => x.Id == userId, ct)
            ?? throw new KeyNotFoundException("Account not found.");
        if (user.ApprovalStatus != ApprovalStatus.Rejected)
            throw new InvalidOperationException("Only rejected accounts can be resubmitted.");
        if (user.AccountStatus != AccountStatus.Active)
            throw new InvalidOperationException("Locked accounts cannot be resubmitted.");
        var name = request.FullName.Trim();
        if (name.Length < 2) throw new ArgumentException("Full name must contain at least 2 characters.");
        var previous = user.ApprovalStatus;
        user.FullName = name;
        user.Department = request.Department?.Trim();
        user.ApprovalStatus = ApprovalStatus.Pending;
        user.RejectionReason = null;
        user.ApprovedAt = null;
        user.ApprovedByUserId = null;
        user.TokenVersion = Guid.NewGuid();
        _db.AccountApprovalHistories.Add(new AccountApprovalHistory {
            UserId = user.Id, Action = ApprovalHistoryAction.Resubmitted,
            PreviousApprovalStatus = previous, NewApprovalStatus = ApprovalStatus.Pending,
            RequestedRole = user.RequestedRole, Notes = "Applicant updated profile and resubmitted the request."
        });
        AddAudit(userId, "ACCOUNT_RESUBMITTED", user.Id,
            new { ApprovalStatus = previous.ToString() },
            new { ApprovalStatus = ApprovalStatus.Pending.ToString(), FullName = name, user.Department },
            null, null);
        await _db.SaveChangesAsync(ct);
        await NotifySafely(user.Email, "Your registration has been resubmitted",
            "Your updated registration request is pending administrator review.");
        return await GetMyAccountAsync(userId, ct);
    }

    public async Task<IReadOnlyList<AccountHistoryDto>> GetHistoryAsync(Guid userId, CancellationToken ct = default)
    {
        var exists = await _db.Users.AnyAsync(x => x.Id == userId, ct);
        if (!exists) throw new KeyNotFoundException("Account not found.");
        return await _db.AccountApprovalHistories.AsNoTracking().Where(x => x.UserId == userId)
            .OrderByDescending(x => x.CreatedAt)
            .Select(x => new AccountHistoryDto {
                Id = x.Id, Action = x.Action.ToString(), PreviousStatus = x.PreviousApprovalStatus.HasValue ? x.PreviousApprovalStatus.Value.ToString() : null,
                NewStatus = x.NewApprovalStatus.HasValue ? x.NewApprovalStatus.Value.ToString() : null,
                PreviousRole = x.PreviousRole, NewRole = x.NewRole, RejectionReason = x.RejectionReason,
                ActorEmail = x.ActorUser == null ? null : x.ActorUser.Email, CreatedAt = x.CreatedAt
            }).ToListAsync(ct);
    }

    private void AddAudit(Guid actor, string action, Guid entityId, object before, object after, string? ip, string? agent) =>
        _db.AuditLogs.Add(new AuditLog { ActorUserId = actor, Action = action, EntityName = "User", EntityId = entityId,
            BeforeData = JsonSerializer.Serialize(before), AfterData = JsonSerializer.Serialize(after),
            IpAddress = ip, UserAgent = agent });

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
        ApprovalStatus = user.ApprovalStatus, AccountStatus = user.AccountStatus,
        RejectionReason = user.RejectionReason, CreatedAt = user.CreatedAt
    };
}