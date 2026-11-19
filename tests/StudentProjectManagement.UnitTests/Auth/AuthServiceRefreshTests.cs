using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;
using Moq;
using StudentProjectManagement.Data;
using StudentProjectManagement.DTOs.Auth;
using StudentProjectManagement.Models;
using StudentProjectManagement.Services;
using StudentProjectManagement.Services.Interfaces;
using Xunit;

namespace StudentProjectManagement.UnitTests.Auth;

/// <summary>
/// Bộ Unit Test cho chức năng làm mới token (AuthService.RefreshAsync).
/// </summary>
public sealed class AuthServiceRefreshTests
{
    private static ApplicationDbContext CreateDbContext(ICurrentUserService currentUserService)
    {
        var options = new DbContextOptionsBuilder<ApplicationDbContext>()
            .UseInMemoryDatabase(databaseName: Guid.NewGuid().ToString())
            .ConfigureWarnings(w => w.Ignore(InMemoryEventId.TransactionIgnoredWarning))
            .Options;

        return new ApplicationDbContext(options, currentUserService);
    }

    private static async Task<User> SeedUserWithRefreshTokenAsync(
        ApplicationDbContext context,
        string tokenHash,
        DateTimeOffset? expiresAt,
        string roleName = nameof(UserRole.Student),
        bool isActive = true)
    {
        var role = new Role
        {
            Id = Guid.NewGuid(),
            Name = roleName,
            Description = $"{roleName} role"
        };

        var user = new User
        {
            Id = Guid.NewGuid(),
            FullName = "Nguyen Van Refresh",
            Email = $"{Guid.NewGuid():N}@eiu.edu.vn",
            NormalizedEmail = "REFRESH@EIU.EDU.VN",
            PasswordHash = "hashed-password",
            IsActive = isActive,
            RefreshTokenHash = tokenHash,
            RefreshTokenExpiresAt = expiresAt
        };

        user.UserRoles.Add(new UserRoleAssignment
        {
            UserId = user.Id,
            RoleId = role.Id,
            User = user,
            Role = role
        });

        context.Roles.Add(role);
        context.Users.Add(user);
        await context.SaveChangesAsync();

        return user;
    }

    /// <summary>
    /// Trường hợp 1 (Hợp lệ - Token Rotation): Refresh token hợp lệ, chưa hết hạn và tài khoản đang hoạt động.
    /// Kỳ vọng: Trả về bộ token mới và cập nhật RefreshTokenHash + RefreshTokenExpiresAt mới trong DB (thay thế token cũ).
    /// </summary>
    [Fact]
    public async Task RefreshAsync_ShouldRotateTokenAndReturnNewAuthResponse_WhenTokenIsValidAndNotExpired()
    {
        // Arrange
        var mockCurrentUser = new Mock<ICurrentUserService>();
        await using var context = CreateDbContext(mockCurrentUser.Object);

        const string oldRawToken = "old-raw-refresh-token";
        const string oldTokenHash = "old-hashed-refresh-token";
        var user = await SeedUserWithRefreshTokenAsync(
            context,
            tokenHash: oldTokenHash,
            expiresAt: DateTimeOffset.UtcNow.AddDays(5),
            roleName: "Student",
            isActive: true);

        var newAccessExpires = DateTimeOffset.UtcNow.AddMinutes(15);
        var newRefreshExpires = DateTimeOffset.UtcNow.AddDays(7);
        var newTokens = new TokenResult("new-jwt-access", newAccessExpires, "new-raw-refresh", newRefreshExpires);

        var mockJwt = new Mock<IJwtTokenService>();
        mockJwt.Setup(x => x.HashRefreshToken(oldRawToken)).Returns(oldTokenHash);
        mockJwt.Setup(x => x.GenerateTokens(It.Is<User>(u => u.Id == user.Id), "Student")).Returns(newTokens);
        mockJwt.Setup(x => x.HashRefreshToken("new-raw-refresh")).Returns("new-hashed-refresh-token");

        var service = new AuthService(context, mockJwt.Object);

        // Act
        var response = await service.RefreshAsync(oldRawToken);

        // Assert
        Assert.NotNull(response);
        Assert.Equal(user.Id, response.UserId);
        Assert.Equal("Student", response.Role);
        Assert.Equal("new-jwt-access", response.AccessToken);
        Assert.Equal("new-raw-refresh", response.RefreshToken);

        var updatedUser = await context.Users.SingleAsync(u => u.Id == user.Id);
        Assert.Equal("new-hashed-refresh-token", updatedUser.RefreshTokenHash);
        Assert.Equal(newRefreshExpires, updatedUser.RefreshTokenExpiresAt);
    }

    /// <summary>
    /// Trường hợp 2 (Lỗi đầu vào): Refresh token rỗng, null hoặc chỉ chứa khoảng trắng.
    /// Kỳ vọng: Ném ArgumentException ("Refresh token is required...").
    /// </summary>
    [Fact]
    public async Task RefreshAsync_ShouldThrowArgumentException_WhenRefreshTokenIsNullOrWhiteSpace()
    {
        // Arrange
        var mockCurrentUser = new Mock<ICurrentUserService>();
        await using var context = CreateDbContext(mockCurrentUser.Object);
        var mockJwt = new Mock<IJwtTokenService>();
        var service = new AuthService(context, mockJwt.Object);

        // Act & Assert
        await Assert.ThrowsAsync<ArgumentException>(() => service.RefreshAsync("   "));
        mockJwt.Verify(x => x.GenerateTokens(It.IsAny<User>(), It.IsAny<string>()), Times.Never);
    }

    /// <summary>
    /// Trường hợp 3 (Lỗi hết hạn / không hợp lệ): Refresh token khớp hash nhưng đã hết hạn (RefreshTokenExpiresAt <= UtcNow).
    /// Kỳ vọng: Ném UnauthorizedAccessException ("Refresh token is invalid or expired.").
    /// </summary>
    [Fact]
    public async Task RefreshAsync_ShouldThrowUnauthorizedAccessException_WhenRefreshTokenIsExpired()
    {
        // Arrange
        var mockCurrentUser = new Mock<ICurrentUserService>();
        await using var context = CreateDbContext(mockCurrentUser.Object);

        const string expiredRawToken = "expired-refresh-token";
        const string expiredTokenHash = "expired-token-hash";
        await SeedUserWithRefreshTokenAsync(
            context,
            tokenHash: expiredTokenHash,
            expiresAt: DateTimeOffset.UtcNow.AddMinutes(-5),
            roleName: "Student",
            isActive: true);

        var mockJwt = new Mock<IJwtTokenService>();
        mockJwt.Setup(x => x.HashRefreshToken(expiredRawToken)).Returns(expiredTokenHash);

        var service = new AuthService(context, mockJwt.Object);

        // Act & Assert
        var ex = await Assert.ThrowsAsync<UnauthorizedAccessException>(() => service.RefreshAsync(expiredRawToken));
        Assert.Equal("Refresh token is invalid or expired.", ex.Message);
        mockJwt.Verify(x => x.GenerateTokens(It.IsAny<User>(), It.IsAny<string>()), Times.Never);
    }

    /// <summary>
    /// Trường hợp 4 (Lỗi trạng thái tài khoản): Refresh token còn hạn nhưng tài khoản đã bị vô hiệu hóa (IsActive = false).
    /// Kỳ vọng: Ném UnauthorizedAccessException ("Refresh token is invalid or expired.").
    /// </summary>
    [Fact]
    public async Task RefreshAsync_ShouldThrowUnauthorizedAccessException_WhenUserIsInactive()
    {
        // Arrange
        var mockCurrentUser = new Mock<ICurrentUserService>();
        await using var context = CreateDbContext(mockCurrentUser.Object);

        const string rawToken = "valid-format-token";
        const string tokenHash = "valid-token-hash";
        await SeedUserWithRefreshTokenAsync(
            context,
            tokenHash: tokenHash,
            expiresAt: DateTimeOffset.UtcNow.AddDays(3),
            roleName: "Student",
            isActive: false);

        var mockJwt = new Mock<IJwtTokenService>();
        mockJwt.Setup(x => x.HashRefreshToken(rawToken)).Returns(tokenHash);

        var service = new AuthService(context, mockJwt.Object);

        // Act & Assert
        var ex = await Assert.ThrowsAsync<UnauthorizedAccessException>(() => service.RefreshAsync(rawToken));
        Assert.Equal("Refresh token is invalid or expired.", ex.Message);
        mockJwt.Verify(x => x.GenerateTokens(It.IsAny<User>(), It.IsAny<string>()), Times.Never);
    }
}
