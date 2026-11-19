using StudentProjectManagement.DTOs.Auth;
namespace StudentProjectManagement.Services.Interfaces;
public interface IPasswordService
{
    Task<PasswordOtpSentResponse> SendPasswordOtpAsync(SendPasswordOtpRequest request, Guid? authenticatedUserId, CancellationToken cancellationToken = default);
    Task ResetPasswordAsync(ResetPasswordRequest request, Guid? authenticatedUserId, CancellationToken cancellationToken = default);
}