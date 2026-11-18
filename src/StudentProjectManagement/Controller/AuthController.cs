using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Logging;
using StudentProjectManagement.DTOs.Auth;
using StudentProjectManagement.Services.Interfaces;

namespace StudentProjectManagement.Controller;

public sealed class AuthController : BaseApiController
{
    private readonly IAuthService _authService;

    public AuthController(
        ICurrentUserService currentUserService,
        ILogger<AuthController> logger,
        IAuthService authService) : base(currentUserService, logger)
    {
        _authService = authService;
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
    [HttpPost("register")]
    [ProducesResponseType(StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<IActionResult> Register(
        [FromBody] RegisterRequest request,
        CancellationToken cancellationToken)
    {
        return await ExecuteAsync(
            () => _authService.RegisterAsync(request, cancellationToken),
            "Student account registered successfully.",
            created: true);
    }

    [AllowAnonymous]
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
        {
            return UnauthorizedResponse("The access token does not contain a valid user ID.");
        }

        return await ExecuteAsync(
            () => _authService.RevokeRefreshTokenAsync(userId, cancellationToken),
            "Refresh token revoked successfully.");
    }
}
