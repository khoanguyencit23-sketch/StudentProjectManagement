using Microsoft.EntityFrameworkCore;
using StudentProjectManagement.Data;
using StudentProjectManagement.DTOs.Admin;
using StudentProjectManagement.Models;
using StudentProjectManagement.Services.Interfaces;

namespace StudentProjectManagement.Services;

public sealed class AdminService : IAdminService
{
    private readonly ApplicationDbContext _context;
    private readonly ICurrentUserService _currentUser;

    public AdminService(ApplicationDbContext context, ICurrentUserService currentUser)
    {
        _context = context;
        _currentUser = currentUser;
    }

    public async Task<IReadOnlyCollection<UserDto>> GetUsersAsync(
        string? role = null,
        string? search = null,
        CancellationToken cancellationToken = default)
    {
        var query = _context.Users
            .Include(u => u.UserRoles).ThenInclude(ur => ur.Role)
            .AsNoTracking()
            .AsQueryable();

        if (!string.IsNullOrWhiteSpace(search))
        {
            var keyword = search.Trim().ToLower();
            query = query.Where(u => u.FullName.ToLower().Contains(keyword) || u.Email.ToLower().Contains(keyword));
        }

        if (!string.IsNullOrWhiteSpace(role) && !string.Equals(role, "All", StringComparison.OrdinalIgnoreCase))
        {
            query = query.Where(u => u.UserRoles.Any(ur => ur.Role.Name.ToLower() == role.Trim().ToLower()));
        }

        var users = await query.OrderByDescending(u => u.CreatedAt).ToListAsync(cancellationToken);
        return users.Select(MapToDto).ToList();
    }

    public async Task<UserDto> GetUserByIdAsync(Guid id, CancellationToken cancellationToken = default)
    {
        var user = await _context.Users
            .Include(u => u.UserRoles).ThenInclude(ur => ur.Role)
            .AsNoTracking()
            .FirstOrDefaultAsync(u => u.Id == id, cancellationToken)
            ?? throw new KeyNotFoundException($"User with ID '{id}' was not found.");

        return MapToDto(user);
    }

    public async Task<UserDto> UpdateUserAsync(Guid id, UpdateUserRequest request, CancellationToken cancellationToken = default)
    {
        var user = await _context.Users
            .Include(u => u.UserRoles).ThenInclude(ur => ur.Role)
            .FirstOrDefaultAsync(u => u.Id == id, cancellationToken)
            ?? throw new KeyNotFoundException($"User with ID '{id}' was not found.");

        if (!InstitutionalEmailPolicy.IsEiuEmail(request.Email))
            throw new ArgumentException("Only EIU email addresses ending in @eiu.edu.vn are supported.", nameof(request.Email));

        var normalizedEmail = request.Email.Trim().ToUpperInvariant();
        var emailTaken = await _context.Users.AnyAsync(u => u.NormalizedEmail == normalizedEmail && u.Id != id, cancellationToken);
        if (emailTaken)
            throw new InvalidOperationException("Email is already used by another account.");

        user.FullName = request.FullName.Trim();
        user.Email = request.Email.Trim();
        user.NormalizedEmail = normalizedEmail;
        user.Department = request.Department?.Trim();
        // AccountStatus cannot be changed from this endpoint in Version 1.
        // Admin decisions affecting access go through account approval/role review.

        // Role changes are administrator decisions and must be retained in history.
        var currentRole = user.UserRoles.FirstOrDefault()?.Role.Name;
        if (!string.Equals(currentRole, request.Role, StringComparison.OrdinalIgnoreCase))
        {
            var targetRole = await _context.Roles.FirstOrDefaultAsync(r => r.Name.ToLower() == request.Role.Trim().ToLower(), cancellationToken)
                ?? throw new KeyNotFoundException($"Role '{request.Role}' not found.");

            if (string.Equals(currentRole, nameof(UserRole.Admin), StringComparison.OrdinalIgnoreCase) &&
                !string.Equals(targetRole.Name, nameof(UserRole.Admin), StringComparison.OrdinalIgnoreCase))
            {
                if (user.Id == _currentUser.UserId)
                    throw new InvalidOperationException("Administrators cannot remove their own administrator role.");

                var activeAdmins = await _context.Users.CountAsync(x =>
                    x.AccountStatus == AccountStatus.Active &&
                    x.ApprovalStatus == ApprovalStatus.Approved &&
                    x.UserRoles.Any(role => role.Role.Name == nameof(UserRole.Admin)),
                    cancellationToken);
                if (activeAdmins <= 1)
                    throw new InvalidOperationException("The last active administrator cannot be demoted.");
            }

            user.TokenVersion = Guid.NewGuid();
            user.RefreshTokenHash = null;
            user.RefreshTokenExpiresAt = null;
            _context.UserRoles.RemoveRange(user.UserRoles);
            user.UserRoles.Clear();
            user.UserRoles.Add(new UserRoleAssignment { UserId = user.Id, RoleId = targetRole.Id });
            _context.AccountApprovalHistories.Add(new AccountApprovalHistory
            {
                UserId = user.Id,
                ActorUserId = _currentUser.UserId,
                Action = ApprovalHistoryAction.RoleChanged,
                PreviousRole = currentRole,
                NewRole = targetRole.Name,
                RequestedRole = user.RequestedRole,
                Notes = "System role changed by administrator."
            });
            _context.AuditLogs.Add(new AuditLog
            {
                ActorUserId = _currentUser.UserId,
                Action = "ACCOUNT_ROLE_CHANGED",
                EntityName = "User",
                EntityId = user.Id,
                BeforeData = System.Text.Json.JsonSerializer.Serialize(new { Role = currentRole }),
                AfterData = System.Text.Json.JsonSerializer.Serialize(new { Role = targetRole.Name })
            });
        }

        await _context.SaveChangesAsync(cancellationToken);
        await _context.Entry(user).Collection(u => u.UserRoles).Query().Include(ur => ur.Role).LoadAsync(cancellationToken);

        return MapToDto(user);
    }

    private static UserDto MapToDto(User user)
    {
        var roleName = user.UserRoles.Select(ur => ur.Role?.Name).FirstOrDefault(r => !string.IsNullOrEmpty(r)) ?? "Student";
        return new UserDto
        {
            Id = user.Id,
            FullName = user.FullName,
            Email = user.Email,
            Role = roleName,
            Department = user.Department,
            IsActive = user.IsActive,
            CreatedAt = user.CreatedAt
        };
    }
}
