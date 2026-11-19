using StudentProjectManagement.Services;

namespace StudentProjectManagement.Services.Interfaces;

public interface IGoogleIdTokenValidator
{
    Task<GoogleIdentity> ValidateAsync(
        string idToken,
        CancellationToken cancellationToken = default);
}
