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
/// Bộ Unit Test cho chức năng đăng nhập (AuthService.LoginAsync).
/// </summary>
public sealed class AuthServiceLoginTests
{
    private static ApplicationDbContext CreateDbContext(ICurrentUserService currentUserService)
    {
        var options = new DbContextOptionsBuilder<ApplicationDbContext>()
            .UseInMemoryDatabase(databaseName: Guid.NewGuid().ToString())
            .ConfigureWarnings(w => w.Ignore(InMemoryEventId.TransactionIgnoredWarning))
            .Options;

        return new ApplicationDbContext(options, currentUserService);
    }

    private static async Task<(User user, Role role)> SeedUserWithRoleAsync(
        ApplicationDbContext context,
        string email,
        string plainPassword,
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
            FullName = "Nguyen Van Test",
            Email = email,
            NormalizedEmail = email.Trim().ToUpperInvariant(),
            PasswordHash = BCrypt.Net.BCrypt.HashPassword(plainPassword, workFactor: 4),
            IsActive = isActive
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

        return (user, role);
    }

    /// <summary>
    /// Trường hợp 1 (Hợp lệ): Email đúng (kể cả khác chữ hoa/thường hoặc có khoảng trắng),
    /// mật khẩu khớp BCrypt, tài khoản đang hoạt động và có role hợp lệ.
    /// Kỳ vọng: Trả về AuthResponse đầy đủ token và cập nhật RefreshTokenHash trong DB.
    /// </summary>
    [Fact]
    public async Task LoginAsync_ShouldSucceed_WhenCredentialsAreValidAndAccountIsActive()
    {
        // Arrange
        var mockCurrentUser = new Mock<ICurrentUserService>();
        mockCurrentUser.Setup(x => x.UserId).Returns((Guid?)null);

        await using var context = CreateDbContext(mockCurrentUser.Object);
        const string plainPassword = "Password123";
        var (user, role) = await SeedUserWithRoleAsync(
            context,
            email: "  Student@EIU.Edu.VN ",
            plainPassword: plainPassword,
            roleName: "Student",
            isActive: true);

        var accessExpires = DateTimeOffset.UtcNow.AddMinutes(15);
        var refreshExpires = DateTimeOffset.UtcNow.AddDays(7);
        var generatedTokens = new TokenResult("jwt-access", accessExpires, "raw-refresh", refreshExpires);

        var mockJwt = new Mock<IJwtTokenService>();
        mockJwt.Setup(x => x.GenerateTokens(It.Is<User>(u => u.Id == user.Id), role.Name))
               .Returns(generatedTokens);
        mockJwt.Setup(x => x.HashRefreshToken("raw-refresh"))
               .Returns("hashed-refresh-token");

        var service = new AuthService(context, mockJwt.Object);
        var request = new LoginRequest
        {
            Email = "student@eiu.edu.vn",
            Password = plainPassword
        };

        // Act
        var response = await service.LoginAsync(request);

        // Assert
        Assert.NotNull(response);
        Assert.Equal(user.Id, response.UserId);
        Assert.Equal("Student", response.Role);
        Assert.Equal("jwt-access", response.AccessToken);
        Assert.Equal("raw-refresh", response.RefreshToken);

        var savedUser = await context.Users.SingleAsync(u => u.Id == user.Id);
        Assert.Equal("hashed-refresh-token", savedUser.RefreshTokenHash);
        Assert.Equal(refreshExpires, savedUser.RefreshTokenExpiresAt);
    }

    /// <summary>
    /// Trường hợp 2 (Lỗi): Email không tồn tại trong hệ thống.
    /// Kỳ vọng: Ném UnauthorizedAccessException và không tạo token.
    /// </summary>
    [Fact]
    public async Task LoginAsync_ShouldThrowUnauthorizedAccessException_WhenEmailDoesNotExist()
    {
        // Arrange
        var mockCurrentUser = new Mock<ICurrentUserService>();
        await using var context = CreateDbContext(mockCurrentUser.Object);

        var mockJwt = new Mock<IJwtTokenService>();
        var service = new AuthService(context, mockJwt.Object);

        var request = new LoginRequest
        {
            Email = "unknown@eiu.edu.vn",
            Password = "Password123"
        };

        // Act & Assert
        var ex = await Assert.ThrowsAsync<UnauthorizedAccessException>(() => service.LoginAsync(request));
        Assert.Equal("Email or password is incorrect.", ex.Message);
        mockJwt.Verify(x => x.GenerateTokens(It.IsAny<User>(), It.IsAny<string>()), Times.Never);
    }

    /// <summary>
    /// Trường hợp 3 (Lỗi): Email tồn tại nhưng mật khẩu không khớp.
    /// Kỳ vọng: Ném UnauthorizedAccessException và không tạo token.
    /// </summary>
    [Fact]
    public async Task LoginAsync_ShouldThrowUnauthorizedAccessException_WhenPasswordIsIncorrect()
    {
        // Arrange
        var mockCurrentUser = new Mock<ICurrentUserService>();
        await using var context = CreateDbContext(mockCurrentUser.Object);

        var (user, _) = await SeedUserWithRoleAsync(
            context,
            email: "lecturer@eiu.edu.vn",
            plainPassword: "CorrectPassword123",
            roleName: "Lecturer",
            isActive: true);

        var mockJwt = new Mock<IJwtTokenService>();
        var service = new AuthService(context, mockJwt.Object);

        var request = new LoginRequest
        {
            Email = user.Email,
            Password = "WrongPassword123"
        };

        // Act & Assert
        var ex = await Assert.ThrowsAsync<UnauthorizedAccessException>(() => service.LoginAsync(request));
        Assert.Equal("Email or password is incorrect.", ex.Message);
        mockJwt.Verify(x => x.GenerateTokens(It.IsAny<User>(), It.IsAny<string>()), Times.Never);
    }

    /// <summary>
    /// Trường hợp 4 (Lỗi): Tài khoản đã bị vô hiệu hóa (IsActive = false).
    /// Kỳ vọng: Ném UnauthorizedAccessException với thông báo tài khoản không hoạt động.
    /// </summary>
    [Fact]
    public async Task LoginAsync_ShouldThrowUnauthorizedAccessException_WhenAccountIsInactive()
    {
        // Arrange
        var mockCurrentUser = new Mock<ICurrentUserService>();
        await using var context = CreateDbContext(mockCurrentUser.Object);

        const string plainPassword = "Password123";
        var (user, _) = await SeedUserWithRoleAsync(
            context,
            email: "disabled@eiu.edu.vn",
            plainPassword: plainPassword,
            roleName: "Student",
            isActive: false);

        var mockJwt = new Mock<IJwtTokenService>();
        var service = new AuthService(context, mockJwt.Object);

        var request = new LoginRequest
        {
            Email = user.Email,
            Password = plainPassword
        };

        // Act & Assert
        var ex = await Assert.ThrowsAsync<UnauthorizedAccessException>(() => service.LoginAsync(request));
        Assert.Equal("This account is inactive.", ex.Message);
        mockJwt.Verify(x => x.GenerateTokens(It.IsAny<User>(), It.IsAny<string>()), Times.Never);
    }

    /// <summary>
    /// Trường hợp 5 (Lỗi): Tài khoản hợp lệ nhưng chưa được gán role nào.
    /// Kỳ vọng: Ném InvalidOperationException ("User has no assigned role.").
    /// </summary>
    [Fact]
    public async Task LoginAsync_ShouldThrowInvalidOperationException_WhenUserHasNoRole()
    {
        // Arrange
        var mockCurrentUser = new Mock<ICurrentUserService>();
        await using var context = CreateDbContext(mockCurrentUser.Object);

        const string plainPassword = "Password123";
        const string email = "norole@eiu.edu.vn";

        context.Users.Add(new User
        {
            Id = Guid.NewGuid(),
            FullName = "No Role User",
            Email = email,
            NormalizedEmail = email.ToUpperInvariant(),
            PasswordHash = BCrypt.Net.BCrypt.HashPassword(plainPassword, workFactor: 4),
            IsActive = true
        });
        await context.SaveChangesAsync();

        var mockJwt = new Mock<IJwtTokenService>();
        var service = new AuthService(context, mockJwt.Object);

        var request = new LoginRequest
        {
            Email = email,
            Password = plainPassword
        };

        // Act & Assert
        var ex = await Assert.ThrowsAsync<InvalidOperationException>(() => service.LoginAsync(request));
        Assert.Equal("User has no assigned role.", ex.Message);
    }
}
