using StudentProjectManagement.DTOs.Admin;

namespace StudentProjectManagement.Services.Interfaces;

public interface IAccountApprovalService
{
    Task<IReadOnlyList<PendingAccountDto>> GetPendingAsync(CancellationToken ct = default);
    Task<PendingAccountDto> ReviewAsync(Guid userId, ReviewAccountRequest request, Guid actorId, string? ip, string? agent, CancellationToken ct = default);
    Task<MyAccountDto> GetMyAccountAsync(Guid userId, CancellationToken ct = default);
    Task<MyAccountDto> UpdateMyAccountAsync(Guid userId, UpdateMyProfileRequest request, string? ip, string? agent, CancellationToken ct = default);
}
