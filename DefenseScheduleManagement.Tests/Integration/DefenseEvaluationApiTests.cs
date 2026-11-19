using System.Net;
using System.Net.Http.Json;

namespace DefenseScheduleManagement.Tests.Integration
{
    // Integration test cho chấm điểm (BR-EVA) và xử lý vắng mặt (BR-DEF-13, 14)
    public class DefenseEvaluationApiTests
    {
        // 3 giảng viên chấm 1 sinh viên
        private static async Task ScoreByCommitteeAsync(TestApp app, Scenario s, int studentId,
            decimal chairman, decimal reviewer, decimal supervisor)
        {
            var scores = new[]
            {
                (TestApp.ChairmanEmail, chairman),
                (TestApp.ReviewerEmail, reviewer),
                (TestApp.SupervisorEmail, supervisor)
            };

            foreach (var (email, score) in scores)
            {
                var lecturer = await app.LoginAsync(email);
                var response = await lecturer.PostAsJsonAsync(
                    TestApp.ScoreUrl(s.ScheduleId, studentId), new { score, comment = "Ok" });
                await TestApp.AssertSuccess(response, "score by " + email);
            }
        }

        [Fact]
        public async Task FullFlow_ScoreAllStudents_LockAndExport()
        {
            // Luồng đầy đủ: công bố -> 3 GV chấm -> tự tính TB -> khóa -> xuất phiếu -> không sửa được nữa
            await using var app = await TestApp.CreateAsync();
            var s = await app.CreateScenarioAsync(publish: true);

            await ScoreByCommitteeAsync(app, s, s.Student1Id, 85, 70, 95);   // TB 83.33
            await ScoreByCommitteeAsync(app, s, s.Student2Id, 80, 80, 80);   // TB 80

            var results = await app.Admin.GetAsync($"/api/defense-schedules/{s.ScheduleId}/results");
            Assert.Equal(HttpStatusCode.OK, results.StatusCode);
            var students = (await TestApp.ReadJson(results)).GetProperty("students");
            var finals = Enumerable.Range(0, students.GetArrayLength())
                .Select(i => students[i].GetProperty("finalScore").GetDecimal())
                .OrderBy(x => x)
                .ToList();
            Assert.Equal(new[] { 80m, 83.33m }, finals);

            var lockResponse = await app.Admin.PatchAsync(
                $"/api/admin/defense-schedules/{s.ScheduleId}/results/lock", null);
            Assert.Equal(HttpStatusCode.OK, lockResponse.StatusCode);

            var export = await app.Admin.GetAsync($"/api/defense-schedules/{s.ScheduleId}/results/export");
            Assert.Equal(HttpStatusCode.OK, export.StatusCode);
            Assert.Equal("text/csv", export.Content.Headers.ContentType!.MediaType);
            Assert.Contains("83.33", await export.Content.ReadAsStringAsync());

            // BR-EVA-09: đã khóa thì không sửa điểm
            var chairman = await app.LoginAsync(TestApp.ChairmanEmail);
            var update = await chairman.PutAsJsonAsync(
                TestApp.ScoreUrl(s.ScheduleId, s.Student1Id), new { score = 100, comment = "late" });
            Assert.Equal(HttpStatusCode.BadRequest, update.StatusCode);
        }

        [Fact]
        public async Task Score_OutOfRange_Returns400()
        {
            // BR-EVA-03: thang 100 (Data Annotations trên ScoreRequest)
            await using var app = await TestApp.CreateAsync();
            var s = await app.CreateScenarioAsync(publish: true);
            var chairman = await app.LoginAsync(TestApp.ChairmanEmail);

            var response = await chairman.PostAsJsonAsync(
                TestApp.ScoreUrl(s.ScheduleId, s.Student1Id), new { score = 150 });

            Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        }

        [Fact]
        public async Task Score_LecturerNotInCommittee_Returns403()
        {
            // BR-DEF-04: chỉ thành viên hội đồng được chấm
            await using var app = await TestApp.CreateAsync();
            var s = await app.CreateScenarioAsync(publish: true);
            var other = await app.LoginAsync(TestApp.OtherLecturerEmail);

            var response = await other.PostAsJsonAsync(
                TestApp.ScoreUrl(s.ScheduleId, s.Student1Id), new { score = 90 });

            Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
        }

        [Fact]
        public async Task Score_ByStudent_Returns403()
        {
            await using var app = await TestApp.CreateAsync();
            var s = await app.CreateScenarioAsync(publish: true);
            var student = await app.LoginAsync(TestApp.Student1Email);

            var response = await student.PostAsJsonAsync(
                TestApp.ScoreUrl(s.ScheduleId, s.Student1Id), new { score = 100 });

            Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
        }

        [Fact]
        public async Task Score_BeforePublish_Returns400()
        {
            await using var app = await TestApp.CreateAsync();
            var s = await app.CreateScenarioAsync(publish: false);
            var chairman = await app.LoginAsync(TestApp.ChairmanEmail);

            var response = await chairman.PostAsJsonAsync(
                TestApp.ScoreUrl(s.ScheduleId, s.Student1Id), new { score = 90 });

            Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        }

        [Fact]
        public async Task UpdateScore_OwnScoreBeforeLock_ReturnsNewValue()
        {
            // BR-EVA-08
            await using var app = await TestApp.CreateAsync();
            var s = await app.CreateScenarioAsync(publish: true);
            var chairman = await app.LoginAsync(TestApp.ChairmanEmail);
            await chairman.PostAsJsonAsync(TestApp.ScoreUrl(s.ScheduleId, s.Student1Id), new { score = 70 });

            var response = await chairman.PutAsJsonAsync(
                TestApp.ScoreUrl(s.ScheduleId, s.Student1Id), new { score = 75, comment = "Sửa" });

            Assert.Equal(HttpStatusCode.OK, response.StatusCode);
            Assert.Equal(75m, (await TestApp.ReadJson(response)).GetProperty("score").GetDecimal());
        }

        [Fact]
        public async Task Evaluation_Reviewer_CanAskQuestion_SupervisorCannot()
        {
            // BR-DEF-05
            await using var app = await TestApp.CreateAsync();
            var s = await app.CreateScenarioAsync(publish: true);
            var url = $"/api/defense-schedules/{s.ScheduleId}/students/{s.Student1Id}/evaluation";

            var reviewer = await app.LoginAsync(TestApp.ReviewerEmail);
            var supervisor = await app.LoginAsync(TestApp.SupervisorEmail);

            var reviewerJson = await TestApp.ReadJson(await reviewer.GetAsync(url));
            var supervisorJson = await TestApp.ReadJson(await supervisor.GetAsync(url));

            Assert.True(reviewerJson.GetProperty("canAskQuestion").GetBoolean());
            Assert.False(supervisorJson.GetProperty("canAskQuestion").GetBoolean());
        }

        [Fact]
        public async Task Results_Student_SeesOnlyOwnResult()
        {
            await using var app = await TestApp.CreateAsync();
            var s = await app.CreateScenarioAsync(publish: true);
            await ScoreByCommitteeAsync(app, s, s.Student1Id, 85, 70, 95);
            var student = await app.LoginAsync(TestApp.Student1Email);

            var response = await student.GetAsync($"/api/defense-schedules/{s.ScheduleId}/results");

            Assert.Equal(HttpStatusCode.OK, response.StatusCode);
            var students = (await TestApp.ReadJson(response)).GetProperty("students");
            Assert.Equal(1, students.GetArrayLength());
            Assert.Equal(83.33m, students[0].GetProperty("finalScore").GetDecimal());
        }

        [Fact]
        public async Task Lock_MissingScores_Returns400()
        {
            // BR-EVA-04: phải đủ 3 điểm
            await using var app = await TestApp.CreateAsync();
            var s = await app.CreateScenarioAsync(publish: true);
            await ScoreByCommitteeAsync(app, s, s.Student1Id, 85, 70, 95);   // Student2 chưa có điểm

            var response = await app.Admin.PatchAsync(
                $"/api/admin/defense-schedules/{s.ScheduleId}/results/lock", null);

            Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        }

        [Fact]
        public async Task AbsentStudent_MovedToMakeUpSchedule_ThenLockSucceeds()
        {
            // BR-DEF-13: Student2 vắng -> dời sang lịch bù 09:00, phiên đầu khóa được
            await using var app = await TestApp.CreateAsync();
            var s = await app.CreateScenarioAsync(publish: true);
            await ScoreByCommitteeAsync(app, s, s.Student1Id, 85, 70, 95);

            var makeUpId = await app.PostForIdAsync("/api/DefenseSchedule",
                new { topicId = s.TopicId, defenseDayId = s.DefenseDayId, committeeId = s.CommitteeId, startTime = TestApp.Time(9) },
                "scheduleId");

            var move = await app.Admin.PutAsJsonAsync($"/api/DefenseScheduleStudent/{s.Student2AssignmentId}",
                new { defenseScheduleStudentId = s.Student2AssignmentId, scheduleId = makeUpId, studentId = s.Student2Id });
            Assert.Equal(HttpStatusCode.OK, move.StatusCode);

            var lockFirst = await app.Admin.PatchAsync(
                $"/api/admin/defense-schedules/{s.ScheduleId}/results/lock", null);
            Assert.Equal(HttpStatusCode.OK, lockFirst.StatusCode);

            // Lịch bù công bố được và sinh viên thấy lịch mới của mình
            var publishMakeUp = await app.Admin.PatchAsync($"/api/DefenseSchedule/{makeUpId}/publish", null);
            Assert.Equal(HttpStatusCode.OK, publishMakeUp.StatusCode);

            var student2 = await app.LoginAsync(TestApp.Student2Email);
            var my = (await TestApp.ReadJson(await student2.GetAsync("/api/DefenseSchedule/my")))[0];
            Assert.Equal(TestApp.DefenseDate.AddHours(9),
                my.GetProperty("schedule").GetProperty("startTime").GetDateTime());
        }

        [Fact]
        public async Task AbsentStudentWithScore_CannotBeMoved()
        {
            await using var app = await TestApp.CreateAsync();
            var s = await app.CreateScenarioAsync(publish: true);
            var chairman = await app.LoginAsync(TestApp.ChairmanEmail);
            await chairman.PostAsJsonAsync(TestApp.ScoreUrl(s.ScheduleId, s.Student2Id), new { score = 80 });

            var makeUpId = await app.PostForIdAsync("/api/DefenseSchedule",
                new { topicId = s.TopicId, defenseDayId = s.DefenseDayId, committeeId = s.CommitteeId, startTime = TestApp.Time(9) },
                "scheduleId");

            var move = await app.Admin.PutAsJsonAsync($"/api/DefenseScheduleStudent/{s.Student2AssignmentId}",
                new { defenseScheduleStudentId = s.Student2AssignmentId, scheduleId = makeUpId, studentId = s.Student2Id });

            Assert.Equal(HttpStatusCode.BadRequest, move.StatusCode);
        }

        [Fact]
        public async Task AbsentLecturer_Replaced_NewLecturerCanScore_OldCannot()
        {
            // BR-DEF-14
            await using var app = await TestApp.CreateAsync();
            var s = await app.CreateScenarioAsync(publish: true);

            var replace = await app.Admin.PatchAsJsonAsync(
                $"/api/CommitteeMember/{s.ReviewerMemberId}/replace", new { lecturerId = s.OtherLecturerId });
            Assert.Equal(HttpStatusCode.OK, replace.StatusCode);

            var newReviewer = await app.LoginAsync(TestApp.OtherLecturerEmail);
            var scoreByNew = await newReviewer.PostAsJsonAsync(
                TestApp.ScoreUrl(s.ScheduleId, s.Student1Id), new { score = 88 });
            Assert.Equal(HttpStatusCode.OK, scoreByNew.StatusCode);

            var oldReviewer = await app.LoginAsync(TestApp.ReviewerEmail);
            var scoreByOld = await oldReviewer.PostAsJsonAsync(
                TestApp.ScoreUrl(s.ScheduleId, s.Student1Id), new { score = 50 });
            Assert.Equal(HttpStatusCode.Forbidden, scoreByOld.StatusCode);
        }

        [Fact]
        public async Task ReplaceLecturer_WhoAlreadyScored_Returns400()
        {
            await using var app = await TestApp.CreateAsync();
            var s = await app.CreateScenarioAsync(publish: true);
            var reviewer = await app.LoginAsync(TestApp.ReviewerEmail);
            await reviewer.PostAsJsonAsync(TestApp.ScoreUrl(s.ScheduleId, s.Student1Id), new { score = 70 });

            var replace = await app.Admin.PatchAsJsonAsync(
                $"/api/CommitteeMember/{s.ReviewerMemberId}/replace", new { lecturerId = s.OtherLecturerId });

            Assert.Equal(HttpStatusCode.BadRequest, replace.StatusCode);
        }
    }
}
