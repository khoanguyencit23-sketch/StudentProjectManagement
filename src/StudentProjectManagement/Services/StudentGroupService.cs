using Microsoft.EntityFrameworkCore;
using StudentProjectManagement.Data;
using StudentProjectManagement.DTOs.Groups;
using StudentProjectManagement.Models;
using StudentProjectManagement.Services.Interfaces;

namespace StudentProjectManagement.Services;

public sealed class StudentGroupService : IStudentGroupService
{
    private readonly ApplicationDbContext _context;
    private readonly ICurrentUserService _currentUser;
    private readonly INotificationService? _notificationService;

    public StudentGroupService(
        ApplicationDbContext context,
        ICurrentUserService currentUser,
        INotificationService? notificationService = null)
    {
        _context = context;
        _currentUser = currentUser;
        _notificationService = notificationService;
    }

    public async Task<StudentGroupDto> CreateGroupAsync(
        CreateStudentGroupRequest request,
        CancellationToken cancellationToken = default)
    {
        var studentId = RequireStudent();
        if (string.IsNullOrWhiteSpace(request.Name))
            throw new ArgumentException("Group name is required.");
        await EnsureNotInGroupAsync(studentId, cancellationToken);
        if (await _context.TopicRegistrations.AnyAsync(r => r.StudentId == studentId &&
            r.GroupId == null && r.Status == RegistrationStatus.Approved, cancellationToken))
            throw new InvalidOperationException("A student with an approved individual topic registration cannot create or join a group.");

        var group = new StudentGroup
        {
            Name = request.Name.Trim(),
            LeaderId = studentId
        };
        group.Members.Add(new GroupMember
        {
            StudentId = studentId,
            Role = GroupMemberRole.Leader
        });

        _context.StudentGroups.Add(group);
        await _context.SaveChangesAsync(cancellationToken);
        return await LoadGroupDtoAsync(group.Id, studentId, cancellationToken);
    }

    public async Task<StudentGroupDto> GetMyGroupAsync(CancellationToken cancellationToken = default)
    {
        var studentId = RequireStudent();
        var groupId = await _context.GroupMembers.AsNoTracking()
            .Where(m => m.StudentId == studentId)
            .Select(m => (Guid?)m.GroupId)
            .FirstOrDefaultAsync(cancellationToken);
        if (groupId is null)
            throw new KeyNotFoundException("You are not a member of a student group.");

        return await LoadGroupDtoAsync(groupId.Value, studentId, cancellationToken);
    }

    public async Task<StudentGroupDto> GetGroupAsync(Guid groupId, CancellationToken cancellationToken = default)
    {
        var studentId = RequireStudent();
        await EnsureGroupMemberAsync(groupId, studentId, cancellationToken);
        return await LoadGroupDtoAsync(groupId, studentId, cancellationToken);
    }

    public async Task<GroupInvitationDto> InviteMemberAsync(
        Guid groupId,
        InviteGroupMemberRequest request,
        CancellationToken cancellationToken = default)
    {
        var studentId = RequireStudent();
        await EnsureLeaderAsync(groupId, studentId, cancellationToken);

        if (!request.StudentId.HasValue && string.IsNullOrWhiteSpace(request.Email))
            throw new ArgumentException("Provide the invited student's ID or university email.");

        var normalizedEmail = request.Email?.Trim().ToUpperInvariant();
        var invitee = await _context.Users
            .Include(u => u.UserRoles).ThenInclude(ur => ur.Role)
            .FirstOrDefaultAsync(u => !u.IsDeleted &&
                (request.StudentId.HasValue ? u.Id == request.StudentId.Value : u.NormalizedEmail == normalizedEmail),
                cancellationToken);
        if (invitee is null)
            throw new KeyNotFoundException("The invited student account was not found.");
        if (invitee.AccountStatus != AccountStatus.Active || invitee.ApprovalStatus != ApprovalStatus.Approved ||
            invitee.EmailVerificationStatus != EmailVerificationStatus.Verified ||
            !InstitutionalEmailPolicy.IsEiuEmail(invitee.Email) ||
            !invitee.UserRoles.Any(ur => ur.Role.Name == nameof(UserRole.Student)))
            throw new InvalidOperationException("Only an approved, email-verified EIU Student account can be invited.");

        if (invitee.Id == studentId)
            throw new ArgumentException("A group leader cannot invite themselves.");
        await EnsureNotInGroupAsync(invitee.Id, cancellationToken);
        await EnsureGroupHasCapacityAsync(groupId, cancellationToken);

        var existingPending = await _context.GroupInvitations.AnyAsync(i =>
            i.GroupId == groupId && i.InvitedStudentId == invitee.Id &&
            i.Status == GroupInvitationStatus.Pending && i.ExpiresAt > DateTimeOffset.UtcNow,
            cancellationToken);
        if (existingPending)
            throw new InvalidOperationException("A pending invitation already exists for this student.");

        var invitation = new GroupInvitation
        {
            GroupId = groupId,
            InvitedStudentId = invitee.Id,
            InvitedByStudentId = studentId,
            Status = GroupInvitationStatus.Pending,
            ExpiresAt = DateTimeOffset.UtcNow.AddDays(7)
        };
        _context.GroupInvitations.Add(invitation);
        _notificationService?.Queue(
            invitee.Id,
            "New group invitation",
            "A student group leader invited you to join their group. Review the invitation in My Group.",
            "Group",
            "/student/group",
            "GroupInvitation",
            invitation.Id);
        await _context.SaveChangesAsync(cancellationToken);

        invitation.Group = await _context.StudentGroups.FirstAsync(g => g.Id == groupId, cancellationToken);
        invitation.InvitedByStudent = await _context.Users.FirstAsync(u => u.Id == studentId, cancellationToken);
        invitation.InvitedStudent = invitee;
        return MapInvitation(invitation);
    }

    public async Task<IReadOnlyCollection<GroupInvitationDto>> GetMyInvitationsAsync(
        CancellationToken cancellationToken = default)
    {
        var studentId = RequireStudent();
        var invitations = await _context.GroupInvitations
            .Include(i => i.Group)
            .Include(i => i.InvitedByStudent)
            .Where(i => i.InvitedStudentId == studentId && i.Status == GroupInvitationStatus.Pending)
            .OrderBy(i => i.CreatedAt)
            .ToListAsync(cancellationToken);

        var now = DateTimeOffset.UtcNow;
        foreach (var invitation in invitations.Where(i => i.ExpiresAt <= now))
        {
            invitation.Status = GroupInvitationStatus.Expired;
            invitation.RespondedAt = now;
        }
        if (invitations.Any(i => i.ExpiresAt <= now))
            await _context.SaveChangesAsync(cancellationToken);

        return invitations.Where(i => i.Status == GroupInvitationStatus.Pending)
            .Select(MapInvitation).ToList();
    }

    public async Task<StudentGroupDto> RespondToInvitationAsync(
        Guid invitationId,
        bool accept,
        CancellationToken cancellationToken = default)
    {
        var studentId = RequireStudent();
        var invitation = await _context.GroupInvitations
            .FirstOrDefaultAsync(i => i.Id == invitationId && i.InvitedStudentId == studentId,
                cancellationToken);
        if (invitation is null)
            throw new KeyNotFoundException("Invitation was not found.");
        if (invitation.Status != GroupInvitationStatus.Pending)
            throw new InvalidOperationException("This invitation has already been processed.");
        if (invitation.ExpiresAt <= DateTimeOffset.UtcNow)
        {
            invitation.Status = GroupInvitationStatus.Expired;
            invitation.RespondedAt = DateTimeOffset.UtcNow;
            await _context.SaveChangesAsync(cancellationToken);
            throw new InvalidOperationException("This invitation has expired.");
        }

        if (accept)
        {
            await EnsureNotInGroupAsync(studentId, cancellationToken);
            if (await _context.TopicRegistrations.AnyAsync(r => r.StudentId == studentId &&
                r.GroupId == null && r.Status == RegistrationStatus.Approved, cancellationToken))
                throw new InvalidOperationException("A student with an approved individual topic registration cannot join a group.");
            var targetGroup = await _context.StudentGroups.FirstOrDefaultAsync(g => g.Id == invitation.GroupId, cancellationToken);
            if (targetGroup is null)
                throw new KeyNotFoundException("The invited group no longer exists.");
            if (targetGroup.IsLocked)
                throw new InvalidOperationException("The group membership is locked because its topic registration has been approved.");
            await EnsureGroupHasCapacityAsync(targetGroup.Id, cancellationToken);
            _context.GroupMembers.Add(new GroupMember
            {
                GroupId = invitation.GroupId,
                StudentId = studentId,
                Role = GroupMemberRole.Member
            });
            invitation.Status = GroupInvitationStatus.Accepted;
            var otherInvitations = await _context.GroupInvitations.Where(i =>
                i.Id != invitation.Id && i.InvitedStudentId == studentId &&
                i.Status == GroupInvitationStatus.Pending).ToListAsync(cancellationToken);
            foreach (var otherInvitation in otherInvitations)
            {
                otherInvitation.Status = GroupInvitationStatus.Cancelled;
                otherInvitation.RespondedAt = DateTimeOffset.UtcNow;
            }
        }
        else
        {
            invitation.Status = GroupInvitationStatus.Declined;
        }

        invitation.RespondedAt = DateTimeOffset.UtcNow;
        _notificationService?.Queue(
            invitation.InvitedByStudentId,
            accept ? "Group invitation accepted" : "Group invitation declined",
            accept
                ? "The student you invited has accepted the group invitation."
                : "The student you invited has declined the group invitation.",
            "Group",
            "/student/group",
            "GroupInvitation",
            invitation.Id);
        await _context.SaveChangesAsync(cancellationToken);
        if (!accept)
        {
            var group = await _context.StudentGroups.AsNoTracking()
                .FirstOrDefaultAsync(g => g.Id == invitation.GroupId, cancellationToken);
            if (group is null)
                throw new KeyNotFoundException("The invited group no longer exists.");
            // A declined invite must not return the target group's member list or other private details.
            return new StudentGroupDto { Id = group.Id };
        }
        return await LoadGroupDtoAsync(invitation.GroupId, studentId, cancellationToken);
    }

    public async Task<StudentGroupDto> RemoveMemberAsync(
        Guid groupId,
        Guid studentId,
        CancellationToken cancellationToken = default)
    {
        var currentStudentId = RequireStudent();
        var membership = await _context.GroupMembers
            .FirstOrDefaultAsync(m => m.GroupId == groupId && m.StudentId == studentId, cancellationToken);
        if (membership is null)
            throw new KeyNotFoundException("Group member was not found.");

        await EnsureGroupUnlockedAsync(groupId, cancellationToken);
        var isLeader = await IsLeaderAsync(groupId, currentStudentId, cancellationToken);
        if (!isLeader && currentStudentId != studentId)
            throw new UnauthorizedAccessException("Only the group leader can remove another member.");
        if (studentId == currentStudentId && isLeader)
            throw new InvalidOperationException("The group leader must transfer leadership before leaving the group.");
        if (membership.Role == GroupMemberRole.Leader)
            throw new InvalidOperationException("The group leader cannot be removed.");

        membership.IsDeleted = true;
        await _context.SaveChangesAsync(cancellationToken);
        if (studentId == currentStudentId)
        {
            // Do not return the group's private member list after the caller has left it.
            return new StudentGroupDto { Id = groupId };
        }
        return await LoadGroupDtoAsync(groupId, currentStudentId, cancellationToken);
    }

    public async Task<StudentGroupDto> TransferLeadershipAsync(
        Guid groupId,
        TransferGroupLeadershipRequest request,
        CancellationToken cancellationToken = default)
    {
        var currentStudentId = RequireStudent();
        await EnsureLeaderAsync(groupId, currentStudentId, cancellationToken);
        if (request.StudentId == currentStudentId)
            throw new ArgumentException("The selected student is already the group leader.");

        var newLeaderMembership = await _context.GroupMembers.FirstOrDefaultAsync(m =>
            m.GroupId == groupId && m.StudentId == request.StudentId, cancellationToken);
        if (newLeaderMembership is null)
            throw new InvalidOperationException("The new leader must already be a member of this group.");

        var group = await _context.StudentGroups.FirstAsync(g => g.Id == groupId, cancellationToken);
        var oldLeaderMembership = await _context.GroupMembers.FirstAsync(m =>
            m.GroupId == groupId && m.StudentId == currentStudentId, cancellationToken);

        group.LeaderId = request.StudentId;
        oldLeaderMembership.Role = GroupMemberRole.Member;
        newLeaderMembership.Role = GroupMemberRole.Leader;
        await _context.SaveChangesAsync(cancellationToken);
        return await LoadGroupDtoAsync(groupId, currentStudentId, cancellationToken);
    }

    private Guid RequireStudent()
    {
        if (_currentUser.UserId is not Guid id)
            throw new UnauthorizedAccessException("User is not authenticated.");
        if (!string.Equals(_currentUser.Role, nameof(UserRole.Student), StringComparison.OrdinalIgnoreCase))
            throw new UnauthorizedAccessException("Only students can manage student groups.");
        return id;
    }

    private async Task EnsureNotInGroupAsync(Guid studentId, CancellationToken cancellationToken)
    {
        if (await _context.GroupMembers.AnyAsync(m => m.StudentId == studentId, cancellationToken))
            throw new InvalidOperationException("A student can only belong to one active group at a time.");
    }

    private async Task EnsureGroupMemberAsync(Guid groupId, Guid studentId, CancellationToken cancellationToken)
    {
        if (!await _context.GroupMembers.AnyAsync(m => m.GroupId == groupId && m.StudentId == studentId,
                cancellationToken))
            throw new UnauthorizedAccessException("You are not a member of this group.");
    }

    private async Task EnsureLeaderAsync(Guid groupId, Guid studentId, CancellationToken cancellationToken)
    {
        var group = await _context.StudentGroups.FirstOrDefaultAsync(g => g.Id == groupId, cancellationToken);
        if (group is null)
            throw new KeyNotFoundException("Student group was not found.");
        if (group.LeaderId != studentId)
            throw new UnauthorizedAccessException("Only the group leader can perform this action.");
        if (group.IsLocked)
            throw new InvalidOperationException("The group membership is locked because its topic registration has been approved.");
    }

    private async Task EnsureGroupUnlockedAsync(Guid groupId, CancellationToken cancellationToken)
    {
        var isLocked = await _context.StudentGroups.Where(g => g.Id == groupId)
            .Select(g => (bool?)g.IsLocked).FirstOrDefaultAsync(cancellationToken);
        if (!isLocked.HasValue)
            throw new KeyNotFoundException("Student group was not found.");
        if (isLocked.Value)
            throw new InvalidOperationException("The group membership is locked because its topic registration has been approved.");
    }

    private async Task EnsureGroupHasCapacityAsync(Guid groupId, CancellationToken cancellationToken)
    {
        var settings = await _context.SystemSettings.AsNoTracking()
            .FirstOrDefaultAsync(x => x.Id == SystemSetting.SingletonId, cancellationToken);
        var maxMembers = settings?.MaxMembers ?? 4;
        var memberCount = await _context.GroupMembers.CountAsync(m => m.GroupId == groupId, cancellationToken);
        if (memberCount >= maxMembers)
            throw new InvalidOperationException($"A group cannot contain more than {maxMembers} confirmed members.");
    }

    private Task<bool> IsLeaderAsync(Guid groupId, Guid studentId, CancellationToken cancellationToken) =>
        _context.StudentGroups.AnyAsync(g => g.Id == groupId && g.LeaderId == studentId, cancellationToken);

    private async Task<StudentGroupDto> LoadGroupDtoAsync(
        Guid groupId,
        Guid currentStudentId,
        CancellationToken cancellationToken)
    {
        var group = await _context.StudentGroups
            .Include(g => g.Leader)
            .Include(g => g.Members).ThenInclude(m => m.Student)
            .Include(g => g.Invitations).ThenInclude(i => i.InvitedStudent)
            .Include(g => g.Invitations).ThenInclude(i => i.InvitedByStudent)
            .Include(g => g.TopicRegistrations).ThenInclude(r => r.Topic)
            .FirstOrDefaultAsync(g => g.Id == groupId, cancellationToken);
        if (group is null)
            throw new KeyNotFoundException("Student group was not found.");
        if (!group.Members.Any(m => m.StudentId == currentStudentId))
            throw new UnauthorizedAccessException("You are not a member of this group.");

        var now = DateTimeOffset.UtcNow;
        var expiredInvitations = group.Invitations
            .Where(i => i.Status == GroupInvitationStatus.Pending && i.ExpiresAt <= now)
            .ToList();
        foreach (var expired in expiredInvitations)
        {
            expired.Status = GroupInvitationStatus.Expired;
            expired.RespondedAt = now;
        }
        if (expiredInvitations.Count > 0)
            await _context.SaveChangesAsync(cancellationToken);

        var registration = group.TopicRegistrations
            .Where(r => r.Status == RegistrationStatus.Approved || r.Status == RegistrationStatus.Pending)
            .OrderByDescending(r => r.CreatedAt)
            .FirstOrDefault();

        return new StudentGroupDto
        {
            Id = group.Id,
            Name = group.Name,
            LeaderId = group.LeaderId,
            LeaderName = group.Leader?.FullName ?? string.Empty,
            IsCurrentUserLeader = group.LeaderId == currentStudentId,
            Members = group.Members.OrderBy(m => m.Role == GroupMemberRole.Leader ? 0 : 1)
                .ThenBy(m => m.Student?.FullName)
                .Select(m => new GroupMemberDto
                {
                    StudentId = m.StudentId,
                    FullName = m.Student?.FullName ?? string.Empty,
                    Email = m.Student?.Email ?? string.Empty,
                    Role = m.Role,
                    IsCurrentUser = m.StudentId == currentStudentId,
                    JoinedAt = m.JoinedAt
                }).ToList(),
            PendingInvitations = group.LeaderId == currentStudentId
                ? group.Invitations.Where(i => i.Status == GroupInvitationStatus.Pending && i.ExpiresAt > now)
                    .Select(MapInvitation).ToList()
                : Array.Empty<GroupInvitationDto>(),
            RegisteredTopicId = registration?.TopicId,
            RegisteredTopicTitle = registration?.Topic?.Title,
            CreatedAt = group.CreatedAt
        };
    }

    private static GroupInvitationDto MapInvitation(GroupInvitation invitation) => new()
    {
        Id = invitation.Id,
        GroupId = invitation.GroupId,
        GroupName = invitation.Group?.Name ?? string.Empty,
        InvitedStudentId = invitation.InvitedStudentId,
        InvitedByStudentId = invitation.InvitedByStudentId,
        InvitedByName = invitation.InvitedByStudent?.FullName ?? string.Empty,
        InvitedStudentName = invitation.InvitedStudent?.FullName ?? string.Empty,
        InvitedStudentEmail = invitation.InvitedStudent?.Email ?? string.Empty,
        Status = invitation.Status,
        ExpiresAt = invitation.ExpiresAt,
        CreatedAt = invitation.CreatedAt
    };
}
