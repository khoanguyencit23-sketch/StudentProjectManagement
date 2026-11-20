using System.Net;
using System.Net.Http.Json;

namespace DefenseScheduleManagement.Tests.Integration
{
    // Integration test cho ngày bảo vệ, hội đồng, lịch, xếp sinh viên và xem lịch
    public class DefenseScheduleApiTests
    {
        [Fact]
        public async Task CreateDefenseDay_DuplicateDate_Returns400()
        {
            // BR-DEF-07, 08: 1 ngày chỉ 1 phòng
            await using var app = await TestApp.CreateAsync();

            var first = await app.Admin.PostAsJsonAsync("/api/DefenseDay",
                new { defenseDate = TestApp.Time(0), room = "A.101" });
            var second = await app.Admin.PostAsJsonAsync("/api/DefenseDay",
                new { defenseDate = TestApp.Time(0), room = "B.202" });

            Assert.Equal(HttpStatusCode.OK, first.StatusCode);
            Assert.Equal(HttpStatusCode.BadRequest, second.StatusCode);
        }

        [Fact]
        public async Task CreateSchedule_WithoutEndTime_EndsAfterTwentyMinutesAndCopiesRoom()
        {
            // BR-DEF-10, BR-DEF-08
            await using var app = await TestApp.CreateAsync();
            var s = await app.CreateScenarioAsync(publish: false);

            var response = await app.Admin.GetAsync($"/api/DefenseSchedule/{s.ScheduleId}");

            Assert.Equal(HttpStatusCode.OK, response.StatusCode);
            var json = await TestApp.ReadJson(response);
            Assert.Equal(TestApp.DefenseDate.AddHours(8).AddMinutes(20), json.GetProperty("endTime").GetDateTime());
            Assert.Equal("A.101", json.GetProperty("location").GetString());
        }

        [Fact]
        public async Task CreateSchedule_OverlapsAnotherGroup_Returns400()
        {
            // BR-DEF-08: cùng 1 phòng trong ngày -> không chồng giờ
            await using var app = await TestApp.CreateAsync();
            var s = await app.CreateScenarioAsync(publish: false);   // lịch 08:00 - 08:20
            var student3 = await app.RegisterStudentAsync("Le Van C", "sv3@eiu.edu.vn");
            var topic2 = app.SeedTopic("IoT Smart Home", s.SupervisorId, student3);

            var response = await app.Admin.PostAsJsonAsync("/api/DefenseSchedule",
                new { topicId = topic2, defenseDayId = s.DefenseDayId, committeeId = s.CommitteeId, startTime = TestApp.Time(8, 10) });

            Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        }

        [Fact]
        public async Task CreateSchedule_NotTwentyMinutes_Returns400()
        {
            // BR-DEF-10
            await using var app = await TestApp.CreateAsync();
            var s = await app.CreateScenarioAsync(publish: false);
            var student3 = await app.RegisterStudentAsync("Le Van C", "sv3@eiu.edu.vn");
            var topic2 = app.SeedTopic("IoT Smart Home", s.SupervisorId, student3);

            var response = await app.Admin.PostAsJsonAsync("/api/DefenseSchedule",
                new { topicId = topic2, defenseDayId = s.DefenseDayId, startTime = TestApp.Time(10), endTime = TestApp.Time(11) });

            Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        }

        [Fact]
        public async Task CreateSchedule_CommitteeSupervisorNotTopicSupervisor_Returns400()
        {
            // BR-DEF-03
            await using var app = await TestApp.CreateAsync();
            var s = await app.CreateScenarioAsync(publish: false);
            var committee2 = await app.PostForIdAsync("/api/DefenseCommittee", new { name = "Hoi dong 2" }, "committeeId");
            await app.PostForIdAsync("/api/CommitteeMember",
                new { committeeId = committee2, lecturerId = s.OtherLecturerId, role = "Supervisor" }, "committeeMemberId");
            var student3 = await app.RegisterStudentAsync("Le Van C", "sv3@eiu.edu.vn");
            var topic2 = app.SeedTopic("IoT Smart Home", s.SupervisorId, student3);

            var response = await app.Admin.PostAsJsonAsync("/api/DefenseSchedule",
                new { topicId = topic2, defenseDayId = s.DefenseDayId, committeeId = committee2, startTime = TestApp.Time(9) });

            Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        }

        [Fact]
        public async Task AddCommitteeMember_FourthMember_Returns400()
        {
            // BR-DEF-01: đúng 3 giảng viên
            await using var app = await TestApp.CreateAsync();
            var s = await app.CreateScenarioAsync(publish: false);

            var response = await app.Admin.PostAsJsonAsync("/api/CommitteeMember",
                new { committeeId = s.CommitteeId, lecturerId = s.OtherLecturerId, role = "Reviewer" });

            Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        }

        [Fact]
        public async Task AddStudent_NotApprovedForTopic_Returns400()
        {
            // BR-DEF-09: sinh viên phải thuộc nhóm đã được duyệt đề tài
            await using var app = await TestApp.CreateAsync();
            var s = await app.CreateScenarioAsync(publish: false);
            var outsider = await app.RegisterStudentAsync("Pham Van D", "sv4@eiu.edu.vn");

            var response = await app.Admin.PostAsJsonAsync("/api/DefenseScheduleStudent",
                new { scheduleId = s.ScheduleId, studentId = outsider });

            Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        }

        [Fact]
        public async Task Publish_CommitteeMissingMember_Returns400()
        {
            await using var app = await TestApp.CreateAsync();
            var s = await app.CreateScenarioAsync(publish: false);
            await app.Admin.DeleteAsync($"/api/CommitteeMember/{s.ReviewerMemberId}");

            var response = await app.Admin.PatchAsync($"/api/DefenseSchedule/{s.ScheduleId}/publish", null);

            Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        }

        [Fact]
        public async Task ChangeCommittee_AfterPublish_Returns400()
        {
            await using var app = await TestApp.CreateAsync();
            var s = await app.CreateScenarioAsync(publish: true);

            var response = await app.Admin.DeleteAsync($"/api/CommitteeMember/{s.ReviewerMemberId}");

            Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        }

        [Fact]
        public async Task StudentMy_AfterPublish_ShowsTopicSupervisorTimeRoomAndCommittee()
        {
            // BR-DEF-11
            await using var app = await TestApp.CreateAsync();
            await app.CreateScenarioAsync(publish: true);
            var student = await app.LoginAsync(TestApp.Student1Email);

            var response = await student.GetAsync("/api/DefenseSchedule/my");

            Assert.Equal(HttpStatusCode.OK, response.StatusCode);
            var item = (await TestApp.ReadJson(response))[0];
            Assert.Equal("AI Chatbot", item.GetProperty("topicTitle").GetString());
            Assert.Equal("GV Huong Dan", item.GetProperty("supervisor").GetProperty("fullname").GetString());
            Assert.True(item.GetProperty("hasSchedule").GetBoolean());

            var schedule = item.GetProperty("schedule");
            Assert.Equal("A.101", schedule.GetProperty("room").GetString());
            Assert.Equal(TestApp.DefenseDate.AddHours(8), schedule.GetProperty("startTime").GetDateTime());
            Assert.Equal(3, schedule.GetProperty("committee").GetProperty("members").GetArrayLength());
        }

        [Fact]
        public async Task StudentMy_BeforePublish_ShowsTopicWithoutSchedule()
        {
            await using var app = await TestApp.CreateAsync();
            await app.CreateScenarioAsync(publish: false);
            var student = await app.LoginAsync(TestApp.Student1Email);

            var response = await student.GetAsync("/api/DefenseSchedule/my");

            var item = (await TestApp.ReadJson(response))[0];
            Assert.False(item.GetProperty("hasSchedule").GetBoolean());
            Assert.Equal("GV Huong Dan", item.GetProperty("supervisor").GetProperty("fullname").GetString());
        }

        [Fact]
        public async Task SupervisorMy_ShowsOwnGroupsAndRole()
        {
            // BR-DEF-12
            await using var app = await TestApp.CreateAsync();
            await app.CreateScenarioAsync(publish: true);
            var supervisor = await app.LoginAsync(TestApp.SupervisorEmail);

            var response = await supervisor.GetAsync("/api/DefenseSchedule/my");

            Assert.Equal(HttpStatusCode.OK, response.StatusCode);
            var json = await TestApp.ReadJson(response);

            var group = json.GetProperty("supervisedGroups")[0];
            Assert.Equal(2, group.GetProperty("students").GetArrayLength());
            Assert.Equal("Supervisor", group.GetProperty("schedules")[0].GetProperty("myRole").GetString());

            var session = json.GetProperty("committeeSessions")[0];
            Assert.True(session.GetProperty("isMyGroup").GetBoolean());
        }

        [Fact]
        public async Task ChairmanMy_SeesRoleInOtherGroup()
        {
            // BR-DEF-12: giảng viên thấy vai trò của mình trong hội đồng nhóm khác
            await using var app = await TestApp.CreateAsync();
            await app.CreateScenarioAsync(publish: true);
            var chairman = await app.LoginAsync(TestApp.ChairmanEmail);

            var response = await chairman.GetAsync("/api/DefenseSchedule/my");

            var json = await TestApp.ReadJson(response);
            Assert.Equal(0, json.GetProperty("supervisedGroups").GetArrayLength());
            var session = json.GetProperty("committeeSessions")[0];
            Assert.Equal("Chairman", session.GetProperty("myRole").GetString());
            Assert.False(session.GetProperty("isMyGroup").GetBoolean());
        }

        [Fact]
        public async Task GetSchedule_StudentOfAnotherGroup_Returns403()
        {
            await using var app = await TestApp.CreateAsync();
            var s = await app.CreateScenarioAsync(publish: true);
            await app.RegisterStudentAsync("Pham Van D", "sv4@eiu.edu.vn");
            var outsider = await app.LoginAsync("sv4@eiu.edu.vn");

            var response = await outsider.GetAsync($"/api/DefenseSchedule/{s.ScheduleId}");

            Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
        }
    }
}
