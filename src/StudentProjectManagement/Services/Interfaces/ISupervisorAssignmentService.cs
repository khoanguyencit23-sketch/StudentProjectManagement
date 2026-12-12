using StudentProjectManagement.DTOs.Topics;

namespace StudentProjectManagement.Services.Interfaces;

public interface ISupervisorAssignmentService
{
    Task<SupervisorAssignmentDto> AssignAsync(Guid registrationId, AssignSupervisorRequest request, CancellationToken cancellationToken = default);
    Task<IReadOnlyCollection<SupervisorAssignmentDto>> GetMineAsync(CancellationToken cancellationToken = default);
    Task<SupervisorAssignmentDto> AcceptAsync(Guid assignmentId, CancellationToken cancellationToken = default);
}
