using StudentProjectManagement.DTOs.Admin;
using StudentProjectManagement.DTOs.Common;

namespace StudentProjectManagement.Services.Interfaces;

public interface IAdminService
{
    Task<IReadOnlyCollection<UserDto>> GetUsersAsync(string? role = null, string? search = null, CancellationToken cancellationToken = default);
    Task<UserDto> GetUserByIdAsync(Guid id, CancellationToken cancellationToken = default);
    Task<UserDto> CreateUserAsync(CreateUserRequest request, CancellationToken cancellationToken = default);
    Task<UserDto> UpdateUserAsync(Guid id, UpdateUserRequest request, CancellationToken cancellationToken = default);
    Task<UserDto> ToggleUserStatusAsync(Guid id, CancellationToken cancellationToken = default);
    Task DeleteUserAsync(Guid id, CancellationToken cancellationToken = default);
}
