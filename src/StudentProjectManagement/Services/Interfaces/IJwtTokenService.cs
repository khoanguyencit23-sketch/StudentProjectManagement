using StudentProjectManagement.DTOs.Auth;
using StudentProjectManagement.Models;

namespace StudentProjectManagement.Services.Interfaces;

public interface IJwtTokenService
{
    TokenResult GenerateTokens(User user, string roleName);

    string HashRefreshToken(string refreshToken);
}
