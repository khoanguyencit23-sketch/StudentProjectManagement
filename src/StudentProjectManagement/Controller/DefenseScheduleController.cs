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

    [HttpGet("eligible-lecturers")]
    [Authorize(Roles = "Admin")]
    public async Task<IActionResult> GetEligibleLecturers(CancellationToken cancellationToken)
    {
        return await ExecuteAsync(() => _defenseScheduleService.GetEligibleLecturersAsync(cancellationToken));
    }

    [HttpGet("committees")]
    [Authorize(Roles = "Admin,Lecturer,Student")]
    public async Task<IActionResult> GetCommittees(CancellationToken cancellationToken)
    {
        return await ExecuteAsync(() => _defenseScheduleService.GetCommitteesAsync(cancellationToken));
    }

    [HttpGet("committees/{id:guid}")]
    [Authorize(Roles = "Admin,Lecturer,Student")]
    public async Task<IActionResult> GetCommitteeById(Guid id, CancellationToken cancellationToken)
    {
        return await ExecuteAsync(() => _defenseScheduleService.GetCommitteeByIdAsync(id, cancellationToken));
    }

    [HttpPost("committees")]
    [Authorize(Roles = "Admin")]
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
    [Authorize(Roles = "Admin")]
    public async Task<IActionResult> DeleteCommittee(Guid id, CancellationToken cancellationToken)
    {
        return await ExecuteAsync(
            () => _defenseScheduleService.DeleteCommitteeAsync(id, cancellationToken),
            "Defense committee deleted successfully.");
    }

    // Deprecated member mutation routes remain for compatibility, but the service prevents
    // modifications that could violate the three-role committee invariant.
    [HttpPost("committees/{id:guid}/members")]
    [Authorize(Roles = "Admin")]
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
    [Authorize(Roles = "Admin")]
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
    [Authorize(Roles = "Admin")]
    public async Task<IActionResult> AssignSlot(
        Guid id,
        [FromBody] AssignDefenseSlotRequest request,
        CancellationToken cancellationToken)
    {
        return await ExecuteAsync(
            () => _defenseScheduleService.AssignSlotAsync(id, request, cancellationToken),
            "Defense slot assigned successfully (20 minutes).",
            created: true);
    }

    [HttpPut("slots/{slotId:guid}/status")]
    [Authorize(Roles = "Admin")]
    public async Task<IActionResult> UpdateSlotStatus(
        Guid slotId,
        [FromBody] UpdateDefenseSlotStatusRequest request,
        CancellationToken cancellationToken)
    {
        return await ExecuteAsync(
            () => _defenseScheduleService.UpdateSlotStatusAsync(slotId, request, cancellationToken),
            "Defense slot status updated successfully.");
    }

    [HttpPut("slots/{slotId:guid}/students/{studentId:guid}/attendance")]
    [Authorize(Roles = "Admin")]
    public async Task<IActionResult> UpdateAttendance(
        Guid slotId,
        Guid studentId,
        [FromBody] UpdateDefenseAttendanceRequest request,
        CancellationToken cancellationToken)
    {
        return await ExecuteAsync(
            () => _defenseScheduleService.UpdateAttendanceAsync(slotId, studentId, request, cancellationToken),
            "Student defense attendance recorded successfully.");
    }
}
