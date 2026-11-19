using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Logging;
using StudentProjectManagement.DTOs.Auth;
using StudentProjectManagement.Services.Interfaces;

namespace StudentProjectManagement.Controller;

public sealed class AuthController : BaseApiController
{
    private readonly IAuthService _authService;
    private readonly IRegistrationService _registrationService;

    public AuthController(
        ICurrentUserService currentUserService,
        ILogger<AuthController> logger,
        IAuthService authService,
        IRegistrationService registrationService) : base(currentUserService, logger)
    {
        _authService = authService;
        _registrationService = registrationService;
    }

    [AllowAnonymous]
    [HttpPost("register/send-otp")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<IActionResult> SendRegistrationOtp(
        [FromBody] SendRegistrationOtpRequest request,
        CancellationToken cancellationToken)
    {
        return await ExecuteAsync(
            () => _registrationService.SendRegistrationOtpAsync(request, cancellationToken),
            "Verification code sent. Please check your university email.");
    }

    [AllowAnonymous]
    [HttpPost("register/verify")]
    [ProducesResponseType(StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<IActionResult> VerifyRegistrationOtp(
        [FromBody] VerifyRegistrationOtpRequest request,
        CancellationToken cancellationToken)
    {
        return await ExecuteAsync(
            () => _registrationService.VerifyRegistrationOtpAsync(request, cancellationToken),
            "Email verified and registration completed. Your account is pending administrator approval.",
            created: true);
    }

    [AllowAnonymous]
    [HttpPost("login")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    public async Task<IActionResult> Login(
        [FromBody] LoginRequest request,
        CancellationToken cancellationToken)
    {
        return await ExecuteAsync(
            () => _authService.LoginAsync(request, cancellationToken),
            "Login successful.",
            unauthorizedStatusCode: StatusCodes.Status401Unauthorized);
    }

    [AllowAnonymous]
    [AllowAnonymous]
    [HttpPost("google")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<IActionResult> GoogleLogin(
        [FromBody] GoogleLoginRequest request,
        CancellationToken cancellationToken)
    {
        return await ExecuteAsync(
            () => _authService.GoogleLoginAsync(request, cancellationToken),
            "Google authentication completed successfully.",
            unauthorizedStatusCode: StatusCodes.Status401Unauthorized);
    }

    [HttpPost("refresh")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    public async Task<IActionResult> Refresh(
        [FromBody] RefreshTokenRequest request,
        CancellationToken cancellationToken)
    {
        return await ExecuteAsync(
            () => _authService.RefreshAsync(request.RefreshToken, cancellationToken),
            "Tokens refreshed successfully.",
            unauthorizedStatusCode: StatusCodes.Status401Unauthorized);
    }

    [Authorize]
    [HttpPost("logout")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    public async Task<IActionResult> Logout(CancellationToken cancellationToken)
    {
        if (CurrentUser.UserId is not Guid userId)
            return UnauthorizedResponse("The access token does not contain a valid user ID.");

        return await ExecuteAsync(
            () => _authService.RevokeRefreshTokenAsync(userId, cancellationToken),
            "Refresh token revoked successfully.");
    }
}
