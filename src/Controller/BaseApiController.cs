using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Logging;
using StudentProjectManagement.DTOs.Common;
using StudentProjectManagement.Services.Interfaces;

namespace StudentProjectManagement.Controller;

[ApiController]
[Route("api/v1/[controller]")]
public abstract class BaseApiController : ControllerBase
{
    private readonly ILogger _logger;

    protected BaseApiController(
        ICurrentUserService currentUserService,
        ILogger logger)
    {
        CurrentUser = currentUserService;
        _logger = logger;
    }

    protected ICurrentUserService CurrentUser { get; }

    protected IActionResult OkResponse<T>(
        T? data,
        string message = "Request completed successfully.",
        string code = "SUCCESS")
    {
        return Ok(ApiResponse<T>.SuccessResponse(data, message, code));
    }

    protected IActionResult CreatedResponse<T>(
        T data,
        string message = "Resource created successfully.",
        string code = "CREATED")
    {
        return StatusCode(StatusCodes.Status201Created,
            ApiResponse<T>.SuccessResponse(data, message, code));
    }

    protected IActionResult BadRequestResponse(
        string message = "The request is invalid.",
        object? error = null,
        string code = "BAD_REQUEST")
    {
        return BadRequest(ApiResponse<object?>.FailureResponse(
            code,
            message,
            new ApiError(HttpContext.TraceIdentifier, error)));
    }

    protected IActionResult UnauthorizedResponse(
        string message = "Authentication is required.")
    {
        return Unauthorized(ApiResponse<object?>.FailureResponse(
            "UNAUTHORIZED",
            message,
            new ApiError(HttpContext.TraceIdentifier)));
    }

    /// <summary>
    /// Chạy một thao tác nghiệp vụ và chuyển các lỗi thường gặp thành HTTP response.
    /// Các lỗi xác thực ở Login/Refresh có thể yêu cầu trả về 401; lỗi không đủ quyền trả về 403.
    /// </summary>
    protected async Task<IActionResult> ExecuteAsync<T>(
        Func<Task<T>> action,
        string successMessage = "Request completed successfully.",
        bool created = false,
        int unauthorizedStatusCode = StatusCodes.Status403Forbidden)
    {
        try
        {
            var result = await action();
            return created
                ? CreatedResponse(result, successMessage)
                : OkResponse(result, successMessage);
        }
        catch (ArgumentException exception)
        {
            return BadRequestResponse(exception.Message, code: "BAD_REQUEST");
        }
        catch (UnauthorizedAccessException exception)
        {
            return unauthorizedStatusCode == StatusCodes.Status401Unauthorized
                ? UnauthorizedResponse(exception.Message)
                : ForbiddenResponse(exception.Message);
        }
        catch (KeyNotFoundException exception)
        {
            return FailureResponse(StatusCodes.Status404NotFound, "NOT_FOUND", exception.Message);
        }
        catch (InvalidOperationException exception)
        {
            return FailureResponse(StatusCodes.Status409Conflict, "CONFLICT", exception.Message);
        }
        catch (OperationCanceledException) when (HttpContext.RequestAborted.IsCancellationRequested)
        {
            throw;
        }
        catch (Exception exception)
        {
            _logger.LogError(exception, "An unexpected error occurred while processing an API request.");
            return FailureResponse(
                StatusCodes.Status500InternalServerError,
                "INTERNAL_SERVER_ERROR",
                "An unexpected error occurred. Please contact the administrator.");
        }
    }

    /// <summary>Phiên bản dùng cho thao tác không trả dữ liệu, ví dụ Logout hoặc Delete.</summary>
    protected Task<IActionResult> ExecuteAsync(
        Func<Task> action,
        string successMessage = "Request completed successfully.",
        int unauthorizedStatusCode = StatusCodes.Status403Forbidden)
    {
        return ExecuteAsync<object?>(async () =>
        {
            await action();
            return null;
        }, successMessage, created: false, unauthorizedStatusCode: unauthorizedStatusCode);
    }

    private IActionResult ForbiddenResponse(string message)
    {
        return FailureResponse(StatusCodes.Status403Forbidden, "FORBIDDEN", message);
    }

    private IActionResult FailureResponse(int statusCode, string code, string message)
    {
        var error = new ApiError(HttpContext.TraceIdentifier);
        return StatusCode(statusCode, ApiResponse<object?>.FailureResponse(code, message, error));
    }
}
