using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Logging;
using StudentProjectManagement.DTOs.Groups;
using StudentProjectManagement.Services.Interfaces;

namespace StudentProjectManagement.Controller;

[Authorize(Policy = "ApprovedAccount")]
[Authorize(Roles = "Student")]
public sealed class GroupsController : BaseApiController
{
    private readonly IStudentGroupService _groupService;

    public GroupsController(
        ICurrentUserService currentUserService,
        ILogger<GroupsController> logger,
        IStudentGroupService groupService) : base(currentUserService, logger)
    {
        _groupService = groupService;
    }

    [HttpPost]
    public Task<IActionResult> Create([FromBody] CreateStudentGroupRequest request, CancellationToken cancellationToken) =>
        ExecuteAsync(() => _groupService.CreateGroupAsync(request, cancellationToken), "Student group created.", created: true);

    [HttpGet("me")]
    public Task<IActionResult> GetMine(CancellationToken cancellationToken) =>
        ExecuteAsync(() => _groupService.GetMyGroupAsync(cancellationToken));

    [HttpGet("{groupId:guid}")]
    public Task<IActionResult> GetById(Guid groupId, CancellationToken cancellationToken) =>
        ExecuteAsync(() => _groupService.GetGroupAsync(groupId, cancellationToken));

    [HttpPost("{groupId:guid}/invitations")]
    public Task<IActionResult> Invite(Guid groupId, [FromBody] InviteGroupMemberRequest request, CancellationToken cancellationToken) =>
        ExecuteAsync(() => _groupService.InviteMemberAsync(groupId, request, cancellationToken), "Invitation sent.", created: true);

    [HttpGet("invitations/me")]
    public Task<IActionResult> GetMyInvitations(CancellationToken cancellationToken) =>
        ExecuteAsync(() => _groupService.GetMyInvitationsAsync(cancellationToken));

    [HttpPost("invitations/{invitationId:guid}/accept")]
    public Task<IActionResult> AcceptInvitation(Guid invitationId, CancellationToken cancellationToken) =>
        ExecuteAsync(() => _groupService.RespondToInvitationAsync(invitationId, true, cancellationToken), "Invitation accepted.");

    [HttpPost("invitations/{invitationId:guid}/decline")]
    public Task<IActionResult> DeclineInvitation(Guid invitationId, CancellationToken cancellationToken) =>
        ExecuteAsync(() => _groupService.RespondToInvitationAsync(invitationId, false, cancellationToken), "Invitation declined.");

    [HttpDelete("{groupId:guid}/members/{studentId:guid}")]
    public Task<IActionResult> RemoveMember(Guid groupId, Guid studentId, CancellationToken cancellationToken) =>
        ExecuteAsync(() => _groupService.RemoveMemberAsync(groupId, studentId, cancellationToken), "Group member removed.");

    [HttpPut("{groupId:guid}/leader")]
    public Task<IActionResult> TransferLeadership(Guid groupId, [FromBody] TransferGroupLeadershipRequest request, CancellationToken cancellationToken) =>
        ExecuteAsync(() => _groupService.TransferLeadershipAsync(groupId, request, cancellationToken), "Group leadership transferred.");
}
