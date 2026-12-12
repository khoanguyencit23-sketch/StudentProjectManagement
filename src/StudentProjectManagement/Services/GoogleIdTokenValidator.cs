using Google.Apis.Auth;
using Microsoft.Extensions.Options;
using StudentProjectManagement.Models;
using StudentProjectManagement.Services.Interfaces;

namespace StudentProjectManagement.Services;

/// <summary>
/// Verifies Google ID tokens using Google's signing certificates and validates
/// signature, issuer, lifetime and the configured OAuth audience.
/// </summary>
public sealed class GoogleIdTokenValidator : IGoogleIdTokenValidator
{
    private readonly GoogleAuthOptions _options;

    public GoogleIdTokenValidator(IOptions<GoogleAuthOptions> options)
    {
        _options = options.Value;
    }

    public async Task<GoogleIdentity> ValidateAsync(
        string idToken,
        CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();

        if (string.IsNullOrWhiteSpace(idToken) || idToken.Length > 10_000)
            throw new UnauthorizedAccessException("Google ID token is missing or invalid.");

        if (string.IsNullOrWhiteSpace(_options.ClientId))
        {
            throw new InvalidOperationException(
                "Google authentication is not configured. Set Google:ClientId before using Google Login.");
        }

        GoogleJsonWebSignature.Payload payload;
        try
        {
            payload = await GoogleJsonWebSignature.ValidateAsync(
                idToken,
                new GoogleJsonWebSignature.ValidationSettings
                {
                    Audience = new[] { _options.ClientId.Trim() }
                });
        }
        catch (InvalidJwtException)
        {
            throw new UnauthorizedAccessException("Google ID token is invalid, expired, or was issued for another application.");
        }

        return new GoogleIdentity(
            payload.Subject ?? string.Empty,
            payload.Email?.Trim() ?? string.Empty,
            payload.Name?.Trim() ?? string.Empty,
            payload.EmailVerified);
    }
}
