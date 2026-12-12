using StudentProjectManagement.DTOs.Auth;

namespace StudentProjectManagement.Services.Interfaces;

public interface IRegistrationService
{
    Task<RegistrationOtpSentResponse> SendRegistrationOtpAsync(
        SendRegistrationOtpRequest request,
        CancellationToken cancellationToken = default);

    Task<RegistrationCompletedResponse> VerifyRegistrationOtpAsync(
        VerifyRegistrationOtpRequest request,
        CancellationToken cancellationToken = default);
}
