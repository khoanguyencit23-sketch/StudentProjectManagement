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
/// Bộ Unit Test bổ sung cho chức năng đăng ký tài khoản (AuthService.RegisterAsync).
/// </summary>
public sealed class AuthServiceRegisterTests
{
    private static ApplicationDbContext CreateDbContext(ICurrentUserService currentUserService)
    {
        var options = new DbContextOptionsBuilder<ApplicationDbContext>()
            .UseInMemoryDatabase(databaseName: Guid.NewGuid().ToString())
            .ConfigureWarnings(w => w.Ignore(InMemoryEventId.TransactionIgnoredWarning))
            .Options;

        return new ApplicationDbContext(options, currentUserService);
    }

    private static async Task<Role> SeedRoleAsync(ApplicationDbContext context, string roleName)
    {
        var role = new Role
        {
            Id = Guid.NewGuid(),
            Name = roleName,
            Description = $"{roleName} role"
        };

        context.Roles.Add(role);
        await context.SaveChangesAsync();
        return role;
    }

    /// <summary>
    /// Trường hợp 1 (Hợp lệ): Đăng ký tài khoản mới với email, mật khẩu mạnh hợp lệ và đã có role Student trong DB.
    /// Kỳ vọng: Tạo User mới (IsActive = true, hash mật khẩu BCrypt, lưu RefreshTokenHash),
    /// gán role Student và trả về AuthResponse với Role = "Student".
    /// </summary>
    [Fact]
    public async Task RegisterAsync_ShouldSucceed_WhenRequestIsValidAndStudentRoleExists()
    {
        // Arrange
        var mockCurrentUser = new Mock<ICurrentUserService>();
        mockCurrentUser.Setup(x => x.UserId).Returns((Guid?)null);

        await using var context = CreateDbContext(mockCurrentUser.Object);
        await SeedRoleAsync(context, nameof(UserRole.Student));

        var accessExpires = DateTimeOffset.UtcNow.AddMinutes(15);
        var refreshExpires = DateTimeOffset.UtcNow.AddDays(7);
        var generatedTokens = new TokenResult("new-access-token", accessExpires, "new-raw-refresh", refreshExpires);

        var mockJwt = new Mock<IJwtTokenService>();
        mockJwt.Setup(x => x.GenerateTokens(It.IsAny<User>(), "Student"))
               .Returns(generatedTokens);
        mockJwt.Setup(x => x.HashRefreshToken("new-raw-refresh"))
               .Returns("new-hashed-refresh");

        var service = new AuthService(context, mockJwt.Object);
        var request = new RegisterRequest
        {
            FullName = "  Huynh Tan Phu  ",
            Email = "  Phu.Test@EIU.Edu.VN  ",
            Password = "Password123"
        };

        // Act
        var response = await service.RegisterAsync(request);

        // Assert
        Assert.NotNull(response);
        Assert.Equal("Huynh Tan Phu", response.FullName);
        Assert.Equal("Phu.Test@EIU.Edu.VN", response.Email);
        Assert.Equal("Student", response.Role);
        Assert.Equal("new-access-token", response.AccessToken);
        Assert.Equal("new-raw-refresh", response.RefreshToken);

        var savedUser = await context.Users
            .Include(u => u.UserRoles)
            .ThenInclude(ur => ur.Role)
            .SingleAsync(u => u.Id == response.UserId);

        Assert.True(savedUser.IsActive);
        Assert.Equal("PHU.TEST@EIU.EDU.VN", savedUser.NormalizedEmail);
        Assert.Equal("new-hashed-refresh", savedUser.RefreshTokenHash);
        Assert.True(BCrypt.Net.BCrypt.Verify("Password123", savedUser.PasswordHash));
        Assert.Single(savedUser.UserRoles);
        Assert.Equal("Student", savedUser.UserRoles.First().Role.Name);
    }

    /// <summary>
    /// Trường hợp 2 (Lỗi trùng dữ liệu): Đăng ký bằng địa chỉ email đã tồn tại trong DB
    /// (kể cả khi khác chữ hoa/thường hoặc có khoảng trắng).
    /// Kỳ vọng: Ném InvalidOperationException ("Email is already registered.") và không tạo thêm user mới.
    /// </summary>
    [Fact]
    public async Task RegisterAsync_ShouldThrowInvalidOperationException_WhenEmailAlreadyExists()
    {
        // Arrange
        var mockCurrentUser = new Mock<ICurrentUserService>();
        await using var context = CreateDbContext(mockCurrentUser.Object);
        await SeedRoleAsync(context, nameof(UserRole.Student));

        context.Users.Add(new User
        {
            Id = Guid.NewGuid(),
            FullName = "Existing Student",
            Email = "existing@eiu.edu.vn",
            NormalizedEmail = "EXISTING@EIU.EDU.VN",
            PasswordHash = "hashed-password",
            IsActive = true
        });
        await context.SaveChangesAsync();

        var mockJwt = new Mock<IJwtTokenService>();
        var service = new AuthService(context, mockJwt.Object);
        var request = new RegisterRequest
        {
            FullName = "Duplicate Student",
            Email = "  EXISTING@eiu.edu.vn ",
            Password = "Password123"
        };

        // Act & Assert
        var ex = await Assert.ThrowsAsync<InvalidOperationException>(() => service.RegisterAsync(request));
        Assert.Equal("Email is already registered.", ex.Message);
        Assert.Equal(1, await context.Users.CountAsync());
        mockJwt.Verify(x => x.GenerateTokens(It.IsAny<User>(), It.IsAny<string>()), Times.Never);
    }
}
