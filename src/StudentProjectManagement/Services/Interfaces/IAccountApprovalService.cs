using StudentProjectManagement.DTOs.Admin;

namespace StudentProjectManagement.Services.Interfaces;

public interface IAccountApprovalService
{
    Task<IReadOnlyList<PendingAccountDto>> GetPendingAsync(CancellationToken ct = default);
    Task<PendingAccountDto> ReviewAsync(Guid userId, ReviewAccountRequest request, Guid actorId, string? ip, string? agent, CancellationToken ct = default);
    Task<MyAccountDto> SetAccountStatusAsync(Guid userId, UpdateAccountStatusRequest request, Guid actorId, string? ip, string? agent, CancellationToken ct = default);
    Task<MyAccountDto> GetMyAccountAsync(Guid userId, CancellationToken ct = default);
    Task<MyAccountDto> UpdateMyProfileAsync(Guid userId, UpdateMyProfileRequest request, string? ip, string? agent, CancellationToken ct = default);
    Task<MyAccountDto> ResubmitAsync(Guid userId, ResubmitAccountRequest request, CancellationToken ct = default);
    Task<IReadOnlyList<AccountHistoryDto>> GetHistoryAsync(Guid userId, CancellationToken ct = default);
}