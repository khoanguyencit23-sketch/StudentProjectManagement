using System.Net;
using System.Net.Http.Json;

namespace DefenseScheduleManagement.Tests.Integration
{
    // Integration test: gọi HTTP thật qua pipeline (JWT, [Authorize], routing)
    public class AuthApiTests
    {
        [Fact]
        public async Task Login_SeedAdmin_ReturnsToken()
        {
            await using var app = await TestApp.CreateAsync();

            var response = await app.Anonymous().PostAsJsonAsync("/api/Auth/login",
                new { email = TestApp.AdminEmail, password = TestApp.AdminPassword });

            Assert.Equal(HttpStatusCode.OK, response.StatusCode);
            var json = await TestApp.ReadJson(response);
            Assert.False(string.IsNullOrEmpty(json.GetProperty("token").GetString()));
            Assert.Equal("Admin", json.GetProperty("user").GetProperty("role").GetString());
        }

        [Fact]
        public async Task Login_WrongPassword_Returns401()
        {
            await using var app = await TestApp.CreateAsync();

            var response = await app.Anonymous().PostAsJsonAsync("/api/Auth/login",
                new { email = TestApp.AdminEmail, password = "wrong-password" });

            Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
        }

        [Fact]
        public async Task Register_NewStudent_CanLoginWithStudentRole()
        {
            await using var app = await TestApp.CreateAsync();

            await app.RegisterStudentAsync("Nguyen Van A", "new.student@eiu.edu.vn");
            var response = await app.Anonymous().PostAsJsonAsync("/api/Auth/login",
                new { email = "new.student@eiu.edu.vn", password = TestApp.Password });

            Assert.Equal(HttpStatusCode.OK, response.StatusCode);
            var json = await TestApp.ReadJson(response);
            Assert.Equal("Student", json.GetProperty("user").GetProperty("role").GetString());
        }

        [Fact]
        public async Task Register_InvalidEmail_Returns400()
        {
            // [ApiController] tự kiểm tra Data Annotations ([EmailAddress]) -> 400
            await using var app = await TestApp.CreateAsync();

            var response = await app.Anonymous().PostAsJsonAsync("/api/Auth/register",
                new { fullname = "Bad Email", email = "not-an-email", password = TestApp.Password });

            Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        }

        [Fact]
        public async Task ProtectedEndpoint_WithoutToken_Returns401()
        {
            await using var app = await TestApp.CreateAsync();

            var response = await app.Anonymous().GetAsync("/api/DefenseDay");

            Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
        }

        [Fact]
        public async Task AdminEndpoint_WithStudentToken_Returns403()
        {
            await using var app = await TestApp.CreateAsync();
            await app.RegisterStudentAsync("Nguyen Van A", TestApp.Student1Email);
            var student = await app.LoginAsync(TestApp.Student1Email);

            var response = await student.PostAsJsonAsync("/api/DefenseDay",
                new { defenseDate = TestApp.Time(0), room = "A.101" });

            Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
        }

        [Fact]
        public async Task CreateUser_ByLecturer_Returns403()
        {
            await using var app = await TestApp.CreateAsync();
            await app.CreateUserAsync("GV Chu Tich", TestApp.ChairmanEmail, "Lecturer");
            var lecturer = await app.LoginAsync(TestApp.ChairmanEmail);

            var response = await lecturer.PostAsJsonAsync("/api/Auth/users",
                new { fullname = "Hacker", email = "x@eiu.edu.vn", password = TestApp.Password, role = "Admin" });

            Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
        }

        [Fact]
        public async Task GetCommitteeMembers_ResponseNeverContainsPassword()
        {
            await using var app = await TestApp.CreateAsync();
            await app.CreateScenarioAsync(publish: false);

            var response = await app.Admin.GetAsync("/api/CommitteeMember");
            var body = await response.Content.ReadAsStringAsync();

            Assert.Equal(HttpStatusCode.OK, response.StatusCode);
            Assert.Contains("GV Chu Tich", body);
            Assert.DoesNotContain("\"password\"", body, StringComparison.OrdinalIgnoreCase);
        }
    }
}
