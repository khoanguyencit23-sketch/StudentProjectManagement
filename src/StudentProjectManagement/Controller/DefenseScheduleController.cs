using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Logging;
using StudentProjectManagement.DTOs.Defense;
using StudentProjectManagement.Services.Interfaces;

namespace StudentProjectManagement.Controller;

[Authorize(Policy = "ApprovedAccount")]
public sealed class DefenseScheduleController : BaseApiController
{
    private readonly IDefenseScheduleService _defenseScheduleService;

    public DefenseScheduleController(
        ICurrentUserService currentUserService,
        ILogger<DefenseScheduleController> logger,
        IDefenseScheduleService defenseScheduleService) : base(currentUserService, logger)
    {
        _defenseScheduleService = defenseScheduleService;
    }

    [HttpGet("my")]
    [Authorize(Roles = "Admin,Lecturer,Student")]
    public async Task<IActionResult> GetMySchedule(CancellationToken cancellationToken)
    {
        return await ExecuteAsync(() => _defenseScheduleService.GetMyScheduleAsync(cancellationToken));
    }

    [HttpGet("committees")]
    public async Task<IActionResult> GetCommittees(CancellationToken cancellationToken)
    {
        return await ExecuteAsync(() => _defenseScheduleService.GetCommitteesAsync(cancellationToken));
    }

    [HttpGet("committees/{id:guid}")]
    public async Task<IActionResult> GetCommitteeById(Guid id, CancellationToken cancellationToken)
    {
        return await ExecuteAsync(() => _defenseScheduleService.GetCommitteeByIdAsync(id, cancellationToken));
    }

    [HttpPost("committees")]
    [Authorize(Roles = "Lecturer,Admin")]
    public async Task<IActionResult> CreateCommittee(
        [FromBody] CreateDefenseCommitteeRequest request,
        CancellationToken cancellationToken)
    {
        return await ExecuteAsync(
            () => _defenseScheduleService.CreateCommitteeAsync(request, cancellationToken),
            "Defense committee created successfully.",
            created: true);
    }

    [HttpDelete("committees/{id:guid}")]
    [Authorize(Roles = "Lecturer,Admin")]
    public async Task<IActionResult> DeleteCommittee(Guid id, CancellationToken cancellationToken)
    {
        return await ExecuteAsync(
            () => _defenseScheduleService.DeleteCommitteeAsync(id, cancellationToken),
            "Defense committee deleted successfully.");
    }

    [HttpPost("committees/{id:guid}/members")]
    [Authorize(Roles = "Lecturer,Admin")]
    public async Task<IActionResult> AddMember(
        Guid id,
        [FromBody] AddCommitteeMemberRequest request,
        CancellationToken cancellationToken)
    {
        return await ExecuteAsync(
            () => _defenseScheduleService.AddMemberAsync(id, request, cancellationToken),
            "Committee member added successfully.",
            created: true);
    }

    [HttpDelete("committees/{committeeId:guid}/members/{memberId:guid}")]
    [Authorize(Roles = "Lecturer,Admin")]
    public async Task<IActionResult> RemoveMember(
        Guid committeeId,
        Guid memberId,
        CancellationToken cancellationToken)
    {
        return await ExecuteAsync(
            () => _defenseScheduleService.RemoveMemberAsync(committeeId, memberId, cancellationToken),
            "Committee member removed successfully.");
    }

    [HttpPost("committees/{id:guid}/slots")]
    [Authorize(Roles = "Lecturer,Admin")]
    public async Task<IActionResult> AssignSlot(
        Guid id,
        [FromBody] AssignDefenseSlotRequest request,
        CancellationToken cancellationToken)
    {
        return await ExecuteAsync(
            () => _defenseScheduleService.AssignSlotAsync(id, request, cancellationToken),
            "Defense slot assigned successfully.",
            created: true);
    }

    [HttpPut("slots/{slotId:guid}/status")]
    [Authorize(Roles = "Lecturer,Admin")]
    public async Task<IActionResult> UpdateSlotStatus(
        Guid slotId,
        [FromBody] UpdateDefenseSlotStatusRequest request,
        CancellationToken cancellationToken)
    {
        return await ExecuteAsync(
            () => _defenseScheduleService.UpdateSlotStatusAsync(slotId, request, cancellationToken),
            "Defense slot status updated successfully.");
    }
}
