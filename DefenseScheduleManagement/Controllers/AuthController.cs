using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;
using DefenseScheduleManagement.Data;
using DefenseScheduleManagement.DTOs;
using DefenseScheduleManagement.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;

namespace DefenseScheduleManagement.Controllers
{
    // TẠM: AuthController đầy đủ (refresh token, logout) do bạn cùng nhóm làm.
    // Bản này chỉ đủ để lấy JWT test module Defense. Khi merge thì dùng bản của nhóm.
    [ApiController]
    [Route("api/[controller]")]
    public class AuthController : ControllerBase
    {
        private readonly DefenseDBContext _context;
        private readonly IConfiguration _configuration;
        private readonly PasswordHasher<User> _passwordHasher = new PasswordHasher<User>();

        public AuthController(DefenseDBContext context, IConfiguration configuration)
        {
            _context = context;
            _configuration = configuration;
        }

        // POST: api/Auth/register  -> luôn tạo tài khoản Student (FR-01)
        [AllowAnonymous]
        [HttpPost("register")]
        public async Task<IActionResult> Register(RegisterRequest request)
        {
            var emailExists = await _context.Users
                .AnyAsync(u => u.Email == request.Email && u.IsDeleted != true);

            if (emailExists)
            {
                return BadRequest("Email already exists.");
            }

            var user = new User
            {
                Fullname = request.Fullname,
                Email = request.Email,
                Role = "Student",
                IsActive = true,
                IsDeleted = false
            };

            user.Password = _passwordHasher.HashPassword(user, request.Password!);

            _context.Users.Add(user);
            await _context.SaveChangesAsync();

            return Ok(new { user.UserId, user.Fullname, user.Email, user.Role });
        }

        // POST: api/Auth/login
        [AllowAnonymous]
        [HttpPost("login")]
        public async Task<IActionResult> Login(LoginRequest request)
        {
            var user = await _context.Users
                .FirstOrDefaultAsync(u =>
                    u.Email == request.Email &&
                    u.IsActive == true &&
                    u.IsDeleted != true);

            if (user == null)
            {
                return Unauthorized("Invalid email or password.");
            }

            var result = _passwordHasher.VerifyHashedPassword(
                user, user.Password ?? string.Empty, request.Password!);

            if (result == PasswordVerificationResult.Failed)
            {
                return Unauthorized("Invalid email or password.");
            }

            var token = GenerateJwtToken(user);

            return Ok(new
            {
                Token = token,
                User = new { user.UserId, user.Fullname, user.Email, user.Role }
            });
        }

        // POST: api/Auth/users  -> Admin tạo tài khoản Lecturer / Admin / Student
        [Authorize(Roles = "Admin")]
        [HttpPost("users")]
        public async Task<IActionResult> CreateUser(CreateUserRequest request)
        {
            var emailExists = await _context.Users
                .AnyAsync(u => u.Email == request.Email && u.IsDeleted != true);

            if (emailExists)
            {
                return BadRequest("Email already exists.");
            }

            var user = new User
            {
                Fullname = request.Fullname,
                Email = request.Email,
                Role = request.Role,
                IsActive = true,
                IsDeleted = false
            };

            user.Password = _passwordHasher.HashPassword(user, request.Password!);

            _context.Users.Add(user);
            await _context.SaveChangesAsync();

            return Ok(new { user.UserId, user.Fullname, user.Email, user.Role });
        }

        // Tạo JWT theo slide ch4 (đọc cấu hình từ JwtSettings)
        private string GenerateJwtToken(User user)
        {
            var claims = new[]
            {
                // "sub" được ASP.NET map sang NameIdentifier nên cũng phải là UserId
                new Claim(JwtRegisteredClaimNames.Sub, user.UserId.ToString()),
                new Claim(JwtRegisteredClaimNames.Jti, Guid.NewGuid().ToString()),
                new Claim(JwtRegisteredClaimNames.Email, user.Email ?? string.Empty),
                new Claim(ClaimTypes.NameIdentifier, user.UserId.ToString()),
                new Claim(ClaimTypes.Name, user.Fullname ?? string.Empty),
                new Claim(ClaimTypes.Role, user.Role ?? string.Empty)
            };

            var key = new SymmetricSecurityKey(
                Encoding.UTF8.GetBytes(_configuration["JwtSettings:SecretKey"]!));
            var creds = new SigningCredentials(key, SecurityAlgorithms.HmacSha256);

            var expiryMinutes = int.TryParse(_configuration["JwtSettings:ExpiryMinutes"], out var minutes)
                ? minutes
                : 60;

            var token = new JwtSecurityToken(
                issuer: _configuration["JwtSettings:Issuer"],
                audience: _configuration["JwtSettings:Audience"],
                claims: claims,
                expires: DateTime.Now.AddMinutes(expiryMinutes),
                signingCredentials: creds);

            return new JwtSecurityTokenHandler().WriteToken(token);
        }
    }
}
