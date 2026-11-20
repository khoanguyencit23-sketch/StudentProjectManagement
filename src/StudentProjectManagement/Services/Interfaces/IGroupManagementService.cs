using StudentProjectManagement.DTOs.Groups;

namespace StudentProjectManagement.Services.Interfaces;

public interface IGroupManagementService
{
    Task<StudentGroupDto> CreateGroupAsync(CreateStudentGroupRequest request, CancellationToken cancellationToken = default);
    Task<GroupMemberDto> InviteMemberAsync(Guid groupId, InviteGroupMemberRequest request, CancellationToken cancellationToken = default);
    Task<GroupMemberDto> RespondToInvitationAsync(Guid groupMemberId, RespondToGroupInvitationRequest request, CancellationToken cancellationToken = default);
    Task RemoveMemberAsync(Guid groupId, Guid studentId, CancellationToken cancellationToken = default);
    Task<StudentGroupDto> GetGroupByIdAsync(Guid groupId, CancellationToken cancellationToken = default);
    Task<IReadOnlyCollection<StudentGroupDto>> GetMyGroupsAsync(CancellationToken cancellationToken = default);
    Task<IReadOnlyCollection<GroupInvitationDto>> GetMyInvitationsAsync(CancellationToken cancellationToken = default);
}
