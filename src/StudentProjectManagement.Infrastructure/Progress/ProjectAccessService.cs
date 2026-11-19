using Microsoft.EntityFrameworkCore;
using StudentProjectManagement.Application.Common.Interfaces;
using StudentProjectManagement.Application.Progress.Interfaces;
using StudentProjectManagement.Domain.Enums;
using StudentProjectManagement.Infrastructure.Persistence;

namespace StudentProjectManagement.Infrastructure.Progress;

/// <summary>
/// Quy ước hiện tại của repo: Topic đóng vai trò Project; nhóm = các TopicRegistration đã Approved.
/// Group Leader = thành viên có đăng ký được tạo sớm nhất (chưa có cột IsLeader trong module Topic).
/// Khi nhóm thống nhất cách chỉ định nhóm trưởng, chỉ cần sửa đúng một chỗ: biến leaderId bên dưới.
/// </summary>
public sealed class ProjectAccessService : IProjectAccessService
{
    private readonly ApplicationDbContext _context;
    private readonly ICurrentUserService _currentUserService;

    public ProjectAccessService(ApplicationDbContext context, ICurrentUserService currentUserService)
    {
        _context = context;
        _currentUserService = currentUserService;
    }

    public async Task<ProjectAccess> GetAccessAsync(Guid projectId, CancellationToken cancellationToken = default)
    {
        var topic = await _context.Topics
            .AsNoTracking()
            .FirstOrDefaultAsync(t => t.Id == projectId, cancellationToken);

        if (topic is null)
        {
            throw new KeyNotFoundException($"Project with ID '{projectId}' was not found.");
        }

        var memberIds = await _context.TopicRegistrations
            .AsNoTracking()
            .Where(r => r.TopicId == projectId && r.Status == RegistrationStatus.Approved)
            .OrderBy(r => r.CreatedAt)
            .ThenBy(r => r.Id)
            .Select(r => r.StudentId)
            .ToListAsync(cancellationToken);

        Guid? leaderId = memberIds.Count > 0 ? memberIds[0] : null;

        var userId = _currentUserService.UserId;
        var roleName = _currentUserService.Role;
        var role = ProjectRole.None;

        if (userId.HasValue)
        {
            if (IsRole(roleName, "Admin"))
            {
                role = ProjectRole.Admin;
            }
            else if (IsRole(roleName, "Lecturer") && topic.SupervisorId == userId.Value)
            {
                role = ProjectRole.Supervisor;
            }
            else if (IsRole(roleName, "Student") && memberIds.Contains(userId.Value))
            {
                role = leaderId == userId ? ProjectRole.Leader : ProjectRole.Member;
            }
        }

        return new ProjectAccess(
            topic.Id,
            topic.Title,
            topic.Status,
            topic.SupervisorId,
            userId,
            role,
            leaderId,
            memberIds);
    }

    public async Task<ProjectAccess> EnsureCanViewAsync(Guid projectId, CancellationToken cancellationToken = default)
    {
        var access = await GetAccessAsync(projectId, cancellationToken);
        if (!access.CanView)
        {
            throw new UnauthorizedAccessException("You are not a member or supervisor of this project.");
        }

        return access;
    }

    public async Task<ProjectAccess> EnsureCanManageAsync(Guid projectId, CancellationToken cancellationToken = default)
    {
        var access = await GetAccessAsync(projectId, cancellationToken);
        if (!access.CanManage)
        {
            throw new UnauthorizedAccessException("Only the supervisor of this project (or an administrator) can perform this action.");
        }

        return access;
    }

    private static bool IsRole(string? actual, string expected) =>
        string.Equals(actual, expected, StringComparison.OrdinalIgnoreCase);
}
