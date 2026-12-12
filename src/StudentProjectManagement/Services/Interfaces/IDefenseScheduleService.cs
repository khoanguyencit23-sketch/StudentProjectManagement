using StudentProjectManagement.DTOs.Defense;

namespace StudentProjectManagement.Services.Interfaces;

public interface IDefenseScheduleService
{
    Task<IReadOnlyCollection<EligibleLecturerDto>> GetEligibleLecturersAsync(CancellationToken cancellationToken = default);
    Task<IReadOnlyCollection<DefenseCommitteeDto>> GetCommitteesAsync(CancellationToken cancellationToken = default);
    Task<DefenseCommitteeDto> GetCommitteeByIdAsync(Guid id, CancellationToken cancellationToken = default);
    Task<DefenseCommitteeDto> CreateCommitteeAsync(CreateDefenseCommitteeRequest request, CancellationToken cancellationToken = default);
    Task DeleteCommitteeAsync(Guid id, CancellationToken cancellationToken = default);
    Task<CommitteeMemberDto> AddMemberAsync(Guid committeeId, AddCommitteeMemberRequest request, CancellationToken cancellationToken = default);
    Task RemoveMemberAsync(Guid committeeId, Guid memberId, CancellationToken cancellationToken = default);
    Task<DefenseSlotDto> AssignSlotAsync(Guid committeeId, AssignDefenseSlotRequest request, CancellationToken cancellationToken = default);
    Task<DefenseSlotDto> UpdateSlotStatusAsync(Guid slotId, UpdateDefenseSlotStatusRequest request, CancellationToken cancellationToken = default);
    Task<StudentDefenseResultDto> UpdateAttendanceAsync(Guid slotId, Guid studentId, UpdateDefenseAttendanceRequest request, CancellationToken cancellationToken = default);
}
