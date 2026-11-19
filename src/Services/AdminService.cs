using Microsoft.EntityFrameworkCore;
using StudentProjectManagement.Data;
using StudentProjectManagement.DTOs.Admin;
using StudentProjectManagement.Models;
using StudentProjectManagement.Services.Interfaces;

namespace StudentProjectManagement.Services;

public sealed class AdminService : IAdminService
{
    private const int BCryptWorkFactor = 12;
    private readonly ApplicationDbContext _context;

    public AdminService(ApplicationDbContext context)
    {
        _context = context;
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

    public async Task<UserDto> CreateUserAsync(CreateUserRequest request, CancellationToken cancellationToken = default)
    {
        var normalizedEmail = request.Email.Trim().ToUpperInvariant();
        var exists = await _context.Users.AnyAsync(u => u.NormalizedEmail == normalizedEmail, cancellationToken);
        if (exists)
            throw new InvalidOperationException("Email is already registered.");

        var targetRole = await _context.Roles.FirstOrDefaultAsync(r => r.Name.ToLower() == request.Role.Trim().ToLower(), cancellationToken)
            ?? throw new KeyNotFoundException($"Role '{request.Role}' not found.");

        var user = new User
        {
            FullName = request.FullName.Trim(),
            Email = request.Email.Trim(),
            NormalizedEmail = normalizedEmail,
            PasswordHash = BCrypt.Net.BCrypt.HashPassword(request.Password, BCryptWorkFactor),
            Department = request.Department?.Trim(),
            IsActive = request.IsActive
        };

        user.UserRoles.Add(new UserRoleAssignment
        {
            UserId = user.Id,
            RoleId = targetRole.Id
        });

        _context.Users.Add(user);
        await _context.SaveChangesAsync(cancellationToken);

        await _context.Entry(user).Collection(u => u.UserRoles).Query().Include(ur => ur.Role).LoadAsync(cancellationToken);
        return MapToDto(user);
    }

    public async Task<UserDto> UpdateUserAsync(Guid id, UpdateUserRequest request, CancellationToken cancellationToken = default)
    {
        var user = await _context.Users
            .Include(u => u.UserRoles).ThenInclude(ur => ur.Role)
            .FirstOrDefaultAsync(u => u.Id == id, cancellationToken)
            ?? throw new KeyNotFoundException($"User with ID '{id}' was not found.");

        var normalizedEmail = request.Email.Trim().ToUpperInvariant();
        var emailTaken = await _context.Users.AnyAsync(u => u.NormalizedEmail == normalizedEmail && u.Id != id, cancellationToken);
        if (emailTaken)
            throw new InvalidOperationException("Email is already used by another account.");

        user.FullName = request.FullName.Trim();
        user.Email = request.Email.Trim();
        user.NormalizedEmail = normalizedEmail;
        user.Department = request.Department?.Trim();
        user.IsActive = request.IsActive;

        // Cập nhật role nếu thay đổi
        var currentRole = user.UserRoles.FirstOrDefault()?.Role.Name;
        if (!string.Equals(currentRole, request.Role, StringComparison.OrdinalIgnoreCase))
        {
            var targetRole = await _context.Roles.FirstOrDefaultAsync(r => r.Name.ToLower() == request.Role.Trim().ToLower(), cancellationToken)
                ?? throw new KeyNotFoundException($"Role '{request.Role}' not found.");

            _context.UserRoles.RemoveRange(user.UserRoles);
            user.UserRoles.Clear();
            user.UserRoles.Add(new UserRoleAssignment
            {
                UserId = user.Id,
                RoleId = targetRole.Id
            });
        }

        await _context.SaveChangesAsync(cancellationToken);
        await _context.Entry(user).Collection(u => u.UserRoles).Query().Include(ur => ur.Role).LoadAsync(cancellationToken);

        return MapToDto(user);
    }

    public async Task<UserDto> ToggleUserStatusAsync(Guid id, CancellationToken cancellationToken = default)
    {
        var user = await _context.Users
            .Include(u => u.UserRoles).ThenInclude(ur => ur.Role)
            .FirstOrDefaultAsync(u => u.Id == id, cancellationToken)
            ?? throw new KeyNotFoundException($"User with ID '{id}' was not found.");

        user.IsActive = !user.IsActive;
        await _context.SaveChangesAsync(cancellationToken);

        return MapToDto(user);
    }

    public async Task DeleteUserAsync(Guid id, CancellationToken cancellationToken = default)
    {
        var user = await _context.Users
            .FirstOrDefaultAsync(u => u.Id == id, cancellationToken)
            ?? throw new KeyNotFoundException($"User with ID '{id}' was not found.");

        _context.Users.Remove(user); // soft delete
        await _context.SaveChangesAsync(cancellationToken);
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
