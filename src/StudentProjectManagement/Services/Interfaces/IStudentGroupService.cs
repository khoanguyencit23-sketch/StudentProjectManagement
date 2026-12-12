using StudentProjectManagement.DTOs.Groups;

namespace StudentProjectManagement.Services.Interfaces;

public interface IStudentGroupService
{
    Task<StudentGroupDto> CreateGroupAsync(CreateStudentGroupRequest request, CancellationToken cancellationToken = default);
    Task<StudentGroupDto> GetMyGroupAsync(CancellationToken cancellationToken = default);
    Task<StudentGroupDto> GetGroupAsync(Guid groupId, CancellationToken cancellationToken = default);
    Task<GroupInvitationDto> InviteMemberAsync(Guid groupId, InviteGroupMemberRequest request, CancellationToken cancellationToken = default);
    Task<IReadOnlyCollection<GroupInvitationDto>> GetMyInvitationsAsync(CancellationToken cancellationToken = default);
    Task<StudentGroupDto> RespondToInvitationAsync(Guid invitationId, bool accept, CancellationToken cancellationToken = default);
    Task<StudentGroupDto> RemoveMemberAsync(Guid groupId, Guid studentId, CancellationToken cancellationToken = default);
    Task<StudentGroupDto> TransferLeadershipAsync(Guid groupId, TransferGroupLeadershipRequest request, CancellationToken cancellationToken = default);
}
