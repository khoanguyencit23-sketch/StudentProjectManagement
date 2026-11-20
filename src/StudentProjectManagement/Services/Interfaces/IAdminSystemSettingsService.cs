using StudentProjectManagement.DTOs.Admin;

namespace StudentProjectManagement.Services.Interfaces;

public interface IAdminSystemSettingsService
{
    Task<SystemSettingsDto> GetAsync(CancellationToken cancellationToken = default);

    Task<SystemSettingsDto> UpdateAsync(
        UpdateSystemSettingsRequest request,
        Guid? actorUserId,
        CancellationToken cancellationToken = default);
}
