using System.Data;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using StudentProjectManagement.Data;
using StudentProjectManagement.DTOs.Groups;
using StudentProjectManagement.Models;
using StudentProjectManagement.Services.Interfaces;

namespace StudentProjectManagement.Services;

public sealed class GroupManagementService : IGroupManagementService
{
    private readonly ApplicationDbContext _context;
    private readonly ICurrentUserService _currentUserService;
    private readonly TimeProvider _timeProvider;

    public GroupManagementService(ApplicationDbContext context, ICurrentUserService currentUserService, TimeProvider timeProvider)
    {
        _context = context;
        _currentUserService = currentUserService;
        _timeProvider = timeProvider;
    }

    public Task<StudentGroupDto> CreateGroupAsync(CreateStudentGroupRequest request, CancellationToken cancellationToken = default)
    {
        var name = request.Name?.Trim();
        if (string.IsNullOrWhiteSpace(name) || name.Length > 120)
            throw new ArgumentException("Group name is required and must not exceed 120 characters.");

        return ExecuteSerializableAsync(async () =>
        {
            var leader = await GetCurrentStudentAsync(cancellationToken);
            if (await _context.GroupMembers.AnyAsync(x =>
                    x.StudentId == leader.Id && x.InvitationStatus == GroupInvitationStatus.Joined, cancellationToken))
                throw new InvalidOperationException("A student can belong to only one active group.");

            var now = _timeProvider.GetUtcNow();
            var group = new StudentGroup { Name = name, LeaderId = leader.Id, Leader = leader, Status = GroupStatus.Active };
            var leaderMembership = new GroupMember
            {
                Group = group, GroupId = group.Id, Student = leader, StudentId = leader.Id,
                InvitedByStudent = leader, InvitedByStudentId = leader.Id,
                MemberRole = GroupMemberRole.Leader, InvitationStatus = GroupInvitationStatus.Joined,
                InvitedAt = now, RespondedAt = now
            };
            group.Members.Add(leaderMembership);
            _context.StudentGroups.Add(group);
            _context.GroupMembers.Add(leaderMembership);
            AddAudit(leader.Id, "GROUP_CREATED", "StudentGroup", group.Id, null,
                new { group.Name, group.LeaderId, Status = group.Status.ToString() });
            return MapGroup(group);
        }, cancellationToken);
    }

    public Task<GroupMemberDto> InviteMemberAsync(Guid groupId, InviteGroupMemberRequest request, CancellationToken cancellationToken = default)
    {
        if (request.StudentId == Guid.Empty) throw new ArgumentException("A valid StudentId is required.");

        return ExecuteSerializableAsync(async () =>
        {
            var leader = await GetCurrentStudentAsync(cancellationToken);
            var group = await _context.StudentGroups.Include(x => x.Members)
                .FirstOrDefaultAsync(x => x.Id == groupId, cancellationToken)
                ?? throw new KeyNotFoundException($"Group '{groupId}' was not found.");
            EnsureLeader(group, leader.Id);
            if (group.Status != GroupStatus.Active) throw new InvalidOperationException("Archived groups cannot invite new members.");
            if (request.StudentId == leader.Id) throw new InvalidOperationException("A group leader cannot invite themselves.");

            var invitee = await GetEligibleStudentAsync(request.StudentId, cancellationToken);
            if (await _context.GroupMembers.AnyAsync(x =>
                    x.StudentId == invitee.Id && x.InvitationStatus == GroupInvitationStatus.Joined, cancellationToken))
                throw new InvalidOperationException("The invited student already belongs to an active group.");

            var member = await _context.GroupMembers.FirstOrDefaultAsync(
                x => x.GroupId == groupId && x.StudentId == invitee.Id, cancellationToken);
            if (member is not null)
            {
                if (member.InvitationStatus is GroupInvitationStatus.Invited or GroupInvitationStatus.Joined)
                    throw new InvalidOperationException("This student already has an active membership or invitation for the group.");
                member.InvitationStatus = GroupInvitationStatus.Invited;
                member.MemberRole = GroupMemberRole.Member;
                member.InvitedByStudentId = leader.Id;
                member.InvitedByStudent = leader;
                member.InvitedAt = _timeProvider.GetUtcNow();
                member.RespondedAt = null;
                member.Student = invitee;
            }
            else
            {
                member = new GroupMember
                {
                    Group = group, GroupId = group.Id, Student = invitee, StudentId = invitee.Id,
                    InvitedByStudent = leader, InvitedByStudentId = leader.Id,
                    MemberRole = GroupMemberRole.Member, InvitationStatus = GroupInvitationStatus.Invited,
                    InvitedAt = _timeProvider.GetUtcNow()
                };
                _context.GroupMembers.Add(member);
            }

            AddAudit(leader.Id, "GROUP_MEMBER_INVITED", "GroupMember", member.Id, null,
                new { member.GroupId, member.StudentId, Status = GroupInvitationStatus.Invited.ToString() });
            return MapMember(member);
        }, cancellationToken);
    }

    public Task<GroupMemberDto> RespondToInvitationAsync(Guid groupMemberId, RespondToGroupInvitationRequest request, CancellationToken cancellationToken = default)
    {
        return ExecuteSerializableAsync(async () =>
        {
            var student = await GetCurrentStudentAsync(cancellationToken);
            var member = await _context.GroupMembers.Include(x => x.Group).Include(x => x.Student)
                .FirstOrDefaultAsync(x => x.Id == groupMemberId, cancellationToken)
                ?? throw new KeyNotFoundException($"Group invitation '{groupMemberId}' was not found.");

            if (member.StudentId != student.Id)
                throw new UnauthorizedAccessException("Only the invited student can respond to this invitation.");
            if (member.InvitationStatus != GroupInvitationStatus.Invited)
                throw new InvalidOperationException("Only pending invitations can be accepted or declined.");
            if (member.Group?.Status != GroupStatus.Active)
                throw new InvalidOperationException("The group is no longer active.");

            var previousStatus = member.InvitationStatus;
            if (request.Accept)
            {
                var alreadyJoined = await _context.GroupMembers.AnyAsync(x =>
                    x.StudentId == student.Id && x.InvitationStatus == GroupInvitationStatus.Joined &&
                    x.GroupId != member.GroupId, cancellationToken);
                if (alreadyJoined) throw new InvalidOperationException("A student can belong to only one active group.");
                member.InvitationStatus = GroupInvitationStatus.Joined;
                member.MemberRole = GroupMemberRole.Member;
            }
            else
            {
                member.InvitationStatus = GroupInvitationStatus.Declined;
            }

            member.RespondedAt = _timeProvider.GetUtcNow();
            AddAudit(student.Id, request.Accept ? "GROUP_INVITATION_ACCEPTED" : "GROUP_INVITATION_DECLINED",
                "GroupMember", member.Id, new { Status = previousStatus.ToString() },
                new { Status = member.InvitationStatus.ToString(), member.RespondedAt });
            return MapMember(member);
        }, cancellationToken);
    }

    public async Task RemoveMemberAsync(Guid groupId, Guid studentId, CancellationToken cancellationToken = default)
    {
        await ExecuteSerializableAsync(async () =>
        {
            var leader = await GetCurrentStudentAsync(cancellationToken);
            var group = await _context.StudentGroups.FirstOrDefaultAsync(x => x.Id == groupId, cancellationToken)
                ?? throw new KeyNotFoundException($"Group '{groupId}' was not found.");
            EnsureLeader(group, leader.Id);
            if (studentId == group.LeaderId) throw new InvalidOperationException("The group leader cannot remove themselves.");

            var member = await _context.GroupMembers.FirstOrDefaultAsync(
                x => x.GroupId == groupId && x.StudentId == studentId, cancellationToken);
            if (member is null || member.InvitationStatus is not (GroupInvitationStatus.Invited or GroupInvitationStatus.Joined))
                throw new KeyNotFoundException("The active member or invitation was not found.");

            var previousStatus = member.InvitationStatus;
            member.InvitationStatus = GroupInvitationStatus.Removed;
            member.RespondedAt = _timeProvider.GetUtcNow();
            AddAudit(leader.Id, "GROUP_MEMBER_REMOVED", "GroupMember", member.Id,
                new { Status = previousStatus.ToString() },
                new { Status = member.InvitationStatus.ToString(), member.RespondedAt });
            return true;
        }, cancellationToken);
    }

    public async Task<StudentGroupDto> GetGroupByIdAsync(Guid groupId, CancellationToken cancellationToken = default)
    {
        var student = await GetCurrentStudentAsync(cancellationToken);
        var group = await _context.StudentGroups.AsNoTracking().Include(x => x.Leader)
            .Include(x => x.Members).ThenInclude(x => x.Student)
            .FirstOrDefaultAsync(x => x.Id == groupId, cancellationToken)
            ?? throw new KeyNotFoundException($"Group '{groupId}' was not found.");
        var isMember = group.LeaderId == student.Id || group.Members.Any(x =>
            x.StudentId == student.Id && x.InvitationStatus == GroupInvitationStatus.Joined);
        if (!isMember) throw new UnauthorizedAccessException("Only current group members can view group details.");
        return MapGroup(group);
    }

    public async Task<IReadOnlyCollection<StudentGroupDto>> GetMyGroupsAsync(CancellationToken cancellationToken = default)
    {
        var student = await GetCurrentStudentAsync(cancellationToken);
        var groups = await _context.StudentGroups.AsNoTracking().Include(x => x.Leader)
            .Include(x => x.Members).ThenInclude(x => x.Student)
            .Where(x => x.LeaderId == student.Id || x.Members.Any(m =>
                m.StudentId == student.Id && m.InvitationStatus == GroupInvitationStatus.Joined))
            .OrderByDescending(x => x.CreatedAt).ToListAsync(cancellationToken);
        return groups.Select(MapGroup).ToList();
    }

    public async Task<IReadOnlyCollection<GroupInvitationDto>> GetMyInvitationsAsync(CancellationToken cancellationToken = default)
    {
        var student = await GetCurrentStudentAsync(cancellationToken);
        var invitations = await _context.GroupMembers.AsNoTracking()
            .Include(x => x.Group).ThenInclude(x => x!.Leader)
            .Where(x => x.StudentId == student.Id && x.InvitationStatus == GroupInvitationStatus.Invited &&
                        x.Group != null && x.Group.Status == GroupStatus.Active)
            .OrderByDescending(x => x.InvitedAt).ToListAsync(cancellationToken);
        return invitations.Select(x => new GroupInvitationDto
        {
            GroupMemberId = x.Id, GroupId = x.GroupId, GroupName = x.Group!.Name,
            LeaderId = x.Group.LeaderId, LeaderName = x.Group.Leader!.FullName, InvitedAt = x.InvitedAt
        }).ToList();
    }

    private async Task<T> ExecuteSerializableAsync<T>(Func<Task<T>> action, CancellationToken cancellationToken)
    {
        var strategy = _context.Database.CreateExecutionStrategy();
        return await strategy.ExecuteAsync(async () =>
        {
            await using var tx = await _context.Database.BeginTransactionAsync(IsolationLevel.Serializable, cancellationToken);
            var result = await action();
            await _context.SaveChangesAsync(cancellationToken);
            await tx.CommitAsync(cancellationToken);
            return result;
        });
    }

    private async Task<User> GetCurrentStudentAsync(CancellationToken cancellationToken)
    {
        if (!_currentUserService.IsAuthenticated || _currentUserService.UserId is not Guid id)
            throw new UnauthorizedAccessException("An authenticated Student account is required.");
        return await GetEligibleStudentAsync(id, cancellationToken);
    }

    private async Task<User> GetEligibleStudentAsync(Guid id, CancellationToken cancellationToken)
    {
        var user = await _context.Users.Include(x => x.UserRoles).ThenInclude(x => x.Role)
            .FirstOrDefaultAsync(x => x.Id == id, cancellationToken)
            ?? throw new UnauthorizedAccessException("The Student account is unavailable.");
        var hasStudentRole = user.UserRoles.Any(x =>
            string.Equals(x.Role.Name, nameof(UserRole.Student), StringComparison.OrdinalIgnoreCase));
        if (!hasStudentRole || user.AccountStatus != AccountStatus.Active ||
            user.ApprovalStatus != ApprovalStatus.Approved ||
            user.EmailVerificationStatus != EmailVerificationStatus.Verified)
            throw new UnauthorizedAccessException("Only active, approved and email-verified Student accounts may use Group Management.");
        return user;
    }

    private static void EnsureLeader(StudentGroup group, Guid studentId)
    {
        if (group.LeaderId != studentId)
            throw new UnauthorizedAccessException("Only the group leader can manage invitations and members.");
    }

    private void AddAudit(Guid actorId, string action, string entity, Guid id, object? before, object? after)
    {
        _context.AuditLogs.Add(new AuditLog
        {
            ActorUserId = actorId, Action = action, EntityName = entity, EntityId = id,
            BeforeData = before is null ? null : JsonSerializer.Serialize(before),
            AfterData = after is null ? null : JsonSerializer.Serialize(after)
        });
    }

    private static StudentGroupDto MapGroup(StudentGroup group) => new()
    {
        Id = group.Id, Name = group.Name, Status = group.Status, LeaderId = group.LeaderId,
        LeaderName = group.Leader?.FullName ?? string.Empty, CreatedAt = group.CreatedAt,
        Members = group.Members.OrderBy(x => x.MemberRole).ThenBy(x => x.Student?.FullName).Select(MapMember).ToList()
    };

    private static GroupMemberDto MapMember(GroupMember member) => new()
    {
        Id = member.Id, GroupId = member.GroupId, StudentId = member.StudentId,
        StudentName = member.Student?.FullName ?? string.Empty, StudentEmail = member.Student?.Email ?? string.Empty,
        MemberRole = member.MemberRole, InvitationStatus = member.InvitationStatus,
        InvitedAt = member.InvitedAt, RespondedAt = member.RespondedAt
    };
}
