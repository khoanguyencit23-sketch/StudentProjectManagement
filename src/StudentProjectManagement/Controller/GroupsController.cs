using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Logging;
using StudentProjectManagement.DTOs.Groups;
using StudentProjectManagement.Services.Interfaces;

namespace StudentProjectManagement.Controller;

[Authorize(Policy = "ApprovedAccount")]
public sealed class GroupsController : BaseApiController
{
    private readonly IGroupManagementService _service;

    public GroupsController(ICurrentUserService currentUserService, ILogger<GroupsController> logger,
        IGroupManagementService service) : base(currentUserService, logger)
    {
        _service = service;
    }

    [HttpPost]
    [Authorize(Roles = "Student")]
    public async Task<IActionResult> CreateGroup([FromBody] CreateStudentGroupRequest request, CancellationToken cancellationToken) =>
        await ExecuteAsync(() => _service.CreateGroupAsync(request, cancellationToken), "Student group created successfully.", created: true);

    [HttpGet("my")]
    [Authorize(Roles = "Student")]
    public async Task<IActionResult> GetMyGroups(CancellationToken cancellationToken) =>
        await ExecuteAsync(() => _service.GetMyGroupsAsync(cancellationToken));

    [HttpGet("invitations")]
    [Authorize(Roles = "Student")]
    public async Task<IActionResult> GetMyInvitations(CancellationToken cancellationToken) =>
        await ExecuteAsync(() => _service.GetMyInvitationsAsync(cancellationToken));

    [HttpGet("{groupId:guid}")]
    [Authorize(Roles = "Student")]
    public async Task<IActionResult> GetGroup(Guid groupId, CancellationToken cancellationToken) =>
        await ExecuteAsync(() => _service.GetGroupByIdAsync(groupId, cancellationToken));

    [HttpPost("{groupId:guid}/invitations")]
    [Authorize(Roles = "Student")]
    public async Task<IActionResult> InviteMember(Guid groupId, [FromBody] InviteGroupMemberRequest request, CancellationToken cancellationToken) =>
        await ExecuteAsync(() => _service.InviteMemberAsync(groupId, request, cancellationToken), "Group invitation sent successfully.", created: true);

    [HttpPost("invitations/{groupMemberId:guid}/respond")]
    [Authorize(Roles = "Student")]
    public async Task<IActionResult> RespondToInvitation(Guid groupMemberId, [FromBody] RespondToGroupInvitationRequest request, CancellationToken cancellationToken) =>
        await ExecuteAsync(() => _service.RespondToInvitationAsync(groupMemberId, request, cancellationToken));

    [HttpDelete("{groupId:guid}/members/{studentId:guid}")]
    [Authorize(Roles = "Student")]
    public async Task<IActionResult> RemoveMember(Guid groupId, Guid studentId, CancellationToken cancellationToken) =>
        await ExecuteAsync(() => _service.RemoveMemberAsync(groupId, studentId, cancellationToken), "Group member removed successfully.");
}
