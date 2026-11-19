using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using DefenseScheduleManagement.Controllers;
using DefenseScheduleManagement.DTOs;
using DefenseScheduleManagement.Models;
using DefenseScheduleManagement.Tests.TestSupport;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Configuration;
using Moq;

namespace DefenseScheduleManagement.Tests.Controllers
{
    public class AuthControllerTests
    {
        // Mock IConfiguration bằng Moq (slide ch6: Mock<...>().Setup(...).Returns(...))
        private static Mock<IConfiguration> MockConfig()
        {
            var config = new Mock<IConfiguration>();
            config.Setup(c => c["JwtSettings:SecretKey"]).Returns("Test_Secret_Key_For_Unit_Test_1234567890");
            config.Setup(c => c["JwtSettings:Issuer"]).Returns("TestIssuer");
            config.Setup(c => c["JwtSettings:Audience"]).Returns("TestAudience");
            config.Setup(c => c["JwtSettings:ExpiryMinutes"]).Returns("30");
            return config;
        }

        private static void SeedAdmin(DefenseScheduleManagement.Data.DefenseDBContext db)
        {
            var admin = new User
            {
                UserId = 1,
                Fullname = "System Admin",
                Email = "admin@eiu.edu.vn",
                Role = "Admin",
                IsActive = true,
                IsDeleted = false
            };

            admin.Password = new PasswordHasher<User>().HashPassword(admin, "Admin@123");
            db.Users.Add(admin);
            db.SaveChanges();
        }

        [Fact]
        public async Task Login_ValidCredentials_ReturnsTokenWithRoleClaim()
        {
            using var db = TestHelper.CreateContext();
            SeedAdmin(db);
            var config = MockConfig();
            var controller = new AuthController(db, config.Object);

            var result = await controller.Login(new LoginRequest { Email = "admin@eiu.edu.vn", Password = "Admin@123" });

            var ok = Assert.IsType<OkObjectResult>(result);
            var token = TestHelper.GetValue<string>(ok.Value, "Token");
            Assert.False(string.IsNullOrEmpty(token));

            var jwt = new JwtSecurityTokenHandler().ReadJwtToken(token);
            Assert.Equal("TestIssuer", jwt.Issuer);
            Assert.Contains(jwt.Claims, c =>
                (c.Type == ClaimTypes.Role || c.Type == "role") && c.Value == "Admin");
            Assert.Contains(jwt.Claims, c =>
                (c.Type == ClaimTypes.NameIdentifier || c.Type == "nameid") && c.Value == "1");
            Assert.Contains(jwt.Claims, c => c.Type == JwtRegisteredClaimNames.Sub && c.Value == "1");

            config.Verify(c => c["JwtSettings:SecretKey"], Times.Once());
        }

        [Fact]
        public async Task Login_WrongPassword_ReturnsUnauthorized()
        {
            using var db = TestHelper.CreateContext();
            SeedAdmin(db);
            var controller = new AuthController(db, MockConfig().Object);

            var result = await controller.Login(new LoginRequest { Email = "admin@eiu.edu.vn", Password = "wrong" });

            Assert.IsType<UnauthorizedObjectResult>(result);
        }

        [Fact]
        public async Task Register_NewEmail_CreatesStudentWithHashedPassword()
        {
            using var db = TestHelper.CreateContext();
            var controller = new AuthController(db, MockConfig().Object);

            var result = await controller.Register(new RegisterRequest
            {
                Fullname = "Nguyen Van A",
                Email = "a@eiu.edu.vn",
                Password = "123456"
            });

            Assert.IsType<OkObjectResult>(result);
            var user = db.Users.Single();
            Assert.Equal("Student", user.Role);
            Assert.NotEqual("123456", user.Password);
        }

        [Fact]
        public async Task Register_DuplicateEmail_ReturnsBadRequest()
        {
            using var db = TestHelper.CreateContext();
            SeedAdmin(db);
            var controller = new AuthController(db, MockConfig().Object);

            var result = await controller.Register(new RegisterRequest
            {
                Fullname = "Someone",
                Email = "admin@eiu.edu.vn",
                Password = "123456"
            });

            Assert.IsType<BadRequestObjectResult>(result);
        }
    }
}
