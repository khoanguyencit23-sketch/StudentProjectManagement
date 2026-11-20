using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using DefenseScheduleManagement.Data;
using DefenseScheduleManagement.Models;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace DefenseScheduleManagement.Tests.Integration
{
    // Dựng toàn bộ ứng dụng thật (Program.cs: JWT, routing, model validation, controller, EF)
    // nhưng thay SQL Server bằng database InMemory riêng cho mỗi lần chạy (slide ch6).
    public class CustomWebApplicationFactory : WebApplicationFactory<Program>
    {
        private readonly string _databaseName = "DefenseIntegrationDb_" + Guid.NewGuid();

        protected override void ConfigureWebHost(IWebHostBuilder builder)
        {
            builder.UseEnvironment("Testing");

            builder.ConfigureServices(services =>
            {
                var descriptor = services.SingleOrDefault(d =>
                    d.ServiceType == typeof(DbContextOptions<DefenseDBContext>));

                if (descriptor != null)
                {
                    services.Remove(descriptor);
                }

                services.AddDbContext<DefenseDBContext>(options =>
                    options.UseInMemoryDatabase(_databaseName));
            });
        }
    }

    // Dữ liệu của 1 kịch bản bảo vệ dựng qua API
    public class Scenario
    {
        public int SupervisorId { get; set; }
        public int ChairmanId { get; set; }
        public int ReviewerId { get; set; }
        public int OtherLecturerId { get; set; }
        public int Student1Id { get; set; }
        public int Student2Id { get; set; }
        public int TopicId { get; set; }
        public int DefenseDayId { get; set; }
        public int CommitteeId { get; set; }
        public int ChairmanMemberId { get; set; }
        public int ReviewerMemberId { get; set; }
        public int SupervisorMemberId { get; set; }
        public int ScheduleId { get; set; }
        public int Student1AssignmentId { get; set; }
        public int Student2AssignmentId { get; set; }
    }

    // Tiện ích dùng chung cho các integration test
    public sealed class TestApp : IAsyncDisposable
    {
        public const string Password = "123456";
        public const string AdminEmail = "admin@eiu.edu.vn";      // tài khoản seed trong appsettings.json
        public const string AdminPassword = "Admin@123";

        public const string SupervisorEmail = "supervisor@eiu.edu.vn";
        public const string ChairmanEmail = "chairman@eiu.edu.vn";
        public const string ReviewerEmail = "reviewer@eiu.edu.vn";
        public const string OtherLecturerEmail = "other@eiu.edu.vn";
        public const string Student1Email = "sv1@eiu.edu.vn";
        public const string Student2Email = "sv2@eiu.edu.vn";

        // Ngày bảo vệ là hôm qua -> phiên đã diễn ra, được phép chấm điểm (BR-EVA-01)
        public static readonly DateTime DefenseDate = DateTime.Today.AddDays(-1);

        public CustomWebApplicationFactory Factory { get; }

        public HttpClient Admin { get; private set; } = null!;

        private TestApp()
        {
            Factory = new CustomWebApplicationFactory();
        }

        public static async Task<TestApp> CreateAsync()
        {
            var app = new TestApp();
            app.Admin = await app.LoginAsync(AdminEmail, AdminPassword);
            return app;
        }

        public HttpClient Anonymous()
        {
            return Factory.CreateClient();
        }

        public async Task<HttpClient> LoginAsync(string email, string password = Password)
        {
            var client = Factory.CreateClient();
            var response = await client.PostAsJsonAsync("/api/Auth/login", new { email, password });

            await AssertSuccess(response, "login " + email);

            var json = await ReadJson(response);
            client.DefaultRequestHeaders.Authorization =
                new AuthenticationHeaderValue("Bearer", json.GetProperty("token").GetString());

            return client;
        }

        public async Task<int> CreateUserAsync(string fullname, string email, string role)
        {
            return await PostForIdAsync("/api/Auth/users",
                new { fullname, email, password = Password, role }, "userId");
        }

        public async Task<int> RegisterStudentAsync(string fullname, string email)
        {
            var response = await Anonymous().PostAsJsonAsync("/api/Auth/register",
                new { fullname, email, password = Password });

            await AssertSuccess(response, "register " + email);

            return (await ReadJson(response)).GetProperty("userId").GetInt32();
        }

        // Đề tài + đăng ký đã duyệt là phần TẠM của bạn cùng nhóm -> ghi thẳng vào DB
        public int SeedTopic(string title, int supervisorId, params int[] approvedStudentIds)
        {
            using var scope = Factory.Services.CreateScope();
            var db = scope.ServiceProvider.GetRequiredService<DefenseDBContext>();

            var topic = new Topic { Title = title, SupervisorId = supervisorId, Status = 1 };
            db.Topics.Add(topic);
            db.SaveChanges();

            foreach (var studentId in approvedStudentIds)
            {
                db.TopicRegistrations.Add(new TopicRegistration
                {
                    TopicId = topic.TopicId,
                    StudentId = studentId,
                    Status = 1
                });
            }

            db.SaveChanges();
            return topic.TopicId;
        }

        public async Task<int> PostForIdAsync(string url, object body, string idProperty)
        {
            var response = await Admin.PostAsJsonAsync(url, body);

            await AssertSuccess(response, "POST " + url);

            return (await ReadJson(response)).GetProperty(idProperty).GetInt32();
        }

        // Kịch bản chuẩn: 4 giảng viên, 2 sinh viên, 1 đề tài, 1 ngày bảo vệ,
        // hội đồng đủ 3 người, lịch 08:00 - 08:20 (giờ kết thúc tự tính), 2 sinh viên trong lịch.
        public async Task<Scenario> CreateScenarioAsync(bool publish = true)
        {
            var s = new Scenario
            {
                SupervisorId = await CreateUserAsync("GV Huong Dan", SupervisorEmail, "Lecturer"),
                ChairmanId = await CreateUserAsync("GV Chu Tich", ChairmanEmail, "Lecturer"),
                ReviewerId = await CreateUserAsync("GV Phan Bien", ReviewerEmail, "Lecturer"),
                OtherLecturerId = await CreateUserAsync("GV Khac", OtherLecturerEmail, "Lecturer"),
                Student1Id = await RegisterStudentAsync("Nguyen Van A", Student1Email),
                Student2Id = await RegisterStudentAsync("Tran Thi B", Student2Email)
            };

            s.TopicId = SeedTopic("AI Chatbot", s.SupervisorId, s.Student1Id, s.Student2Id);

            s.DefenseDayId = await PostForIdAsync("/api/DefenseDay",
                new { defenseDate = Time(0), room = "A.101" }, "defenseDayId");

            s.CommitteeId = await PostForIdAsync("/api/DefenseCommittee",
                new { name = "Hoi dong 1" }, "committeeId");

            s.ChairmanMemberId = await PostForIdAsync("/api/CommitteeMember",
                new { committeeId = s.CommitteeId, lecturerId = s.ChairmanId, role = "Chairman" }, "committeeMemberId");
            s.ReviewerMemberId = await PostForIdAsync("/api/CommitteeMember",
                new { committeeId = s.CommitteeId, lecturerId = s.ReviewerId, role = "Reviewer" }, "committeeMemberId");
            s.SupervisorMemberId = await PostForIdAsync("/api/CommitteeMember",
                new { committeeId = s.CommitteeId, lecturerId = s.SupervisorId, role = "Supervisor" }, "committeeMemberId");

            s.ScheduleId = await PostForIdAsync("/api/DefenseSchedule",
                new { topicId = s.TopicId, defenseDayId = s.DefenseDayId, committeeId = s.CommitteeId, startTime = Time(8) },
                "scheduleId");

            s.Student1AssignmentId = await PostForIdAsync("/api/DefenseScheduleStudent",
                new { scheduleId = s.ScheduleId, studentId = s.Student1Id }, "defenseScheduleStudentId");
            s.Student2AssignmentId = await PostForIdAsync("/api/DefenseScheduleStudent",
                new { scheduleId = s.ScheduleId, studentId = s.Student2Id }, "defenseScheduleStudentId");

            if (publish)
            {
                var response = await Admin.PatchAsync($"/api/DefenseSchedule/{s.ScheduleId}/publish", null);
                await AssertSuccess(response, "publish");
            }

            return s;
        }

        public static string ScoreUrl(int scheduleId, int studentId)
        {
            return $"/api/defense-schedules/{scheduleId}/students/{studentId}/scores";
        }

        // Giờ trong ngày bảo vệ dạng ISO, ví dụ Time(8, 20) -> "2026-11-18T08:20:00"
        public static string Time(int hour, int minute = 0)
        {
            return DefenseDate.AddHours(hour).AddMinutes(minute).ToString("yyyy-MM-ddTHH:mm:ss");
        }

        public static async Task<JsonElement> ReadJson(HttpResponseMessage response)
        {
            return await response.Content.ReadFromJsonAsync<JsonElement>();
        }

        public static async Task AssertSuccess(HttpResponseMessage response, string step)
        {
            if (!response.IsSuccessStatusCode)
            {
                var body = await response.Content.ReadAsStringAsync();
                Assert.Fail($"{step} -> {(int)response.StatusCode}: {body}");
            }
        }

        public async ValueTask DisposeAsync()
        {
            Admin?.Dispose();
            await Factory.DisposeAsync();
        }
    }
}
