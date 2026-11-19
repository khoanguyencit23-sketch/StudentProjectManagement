using System.Text;
using DefenseScheduleManagement.Controllers;
using DefenseScheduleManagement.Data;
using DefenseScheduleManagement.DTOs;
using DefenseScheduleManagement.Tests.TestSupport;
using Microsoft.AspNetCore.Mvc;

namespace DefenseScheduleManagement.Tests.Controllers
{
    public class DefenseEvaluationControllerTests
    {
        private static DefenseEvaluationController AsUser(DefenseDBContext db, int userId, string role)
        {
            var controller = new DefenseEvaluationController(db);
            TestHelper.SetUser(controller, userId, role);
            return controller;
        }

        // Cả 3 giảng viên chấm cho cả 2 sinh viên
        private static async Task ScoreEveryoneAsync(DefenseDBContext db)
        {
            var students = new[] { TestData.Student1Id, TestData.Student2Id };

            foreach (var studentId in students)
            {
                await AsUser(db, TestData.ChairmanId, "Lecturer")
                    .CreateScore(TestData.ScheduleId, studentId, TestData.Score(85m));    // Chairman
                await AsUser(db, TestData.ReviewerId, "Lecturer")
                    .CreateScore(TestData.ScheduleId, studentId, TestData.Score(70m));      // Reviewer
                await AsUser(db, TestData.SupervisorId, "Lecturer")
                    .CreateScore(TestData.ScheduleId, studentId, TestData.Score(95m));    // Supervisor
            }
        }

        [Fact]
        public async Task CreateScore_ValidCommitteeMember_SavesScore()
        {
            using var db = TestHelper.CreateContext();
            TestData.SeedBasic(db);
            TestData.SeedSchedule(db);
            var controller = AsUser(db, TestData.ChairmanId, "Lecturer");

            var result = await controller.CreateScore(
                TestData.ScheduleId, TestData.Student1Id, TestData.Score(85m));

            Assert.IsType<OkObjectResult>(result);
            var score = db.DefenseScores.Single();
            Assert.Equal(85m, score.Score);
            Assert.Equal("Chairman", score.CommitteeRole);
        }

        [Fact]
        public async Task CreateScore_LecturerNotInCommittee_ReturnsForbid()
        {
            using var db = TestHelper.CreateContext();
            TestData.SeedBasic(db);
            TestData.SeedSchedule(db);
            var controller = AsUser(db, TestData.OtherLecturerId, "Lecturer");

            var result = await controller.CreateScore(
                TestData.ScheduleId, TestData.Student1Id, TestData.Score(85m));

            Assert.IsType<ForbidResult>(result);
        }

        [Fact]
        public async Task CreateScore_MissingScore_ReturnsBadRequest()
        {
            using var db = TestHelper.CreateContext();
            TestData.SeedBasic(db);
            TestData.SeedSchedule(db);
            var controller = AsUser(db, TestData.ChairmanId, "Lecturer");

            var request = new ScoreRequest { Comment = "No score" };

            var result = await controller.CreateScore(TestData.ScheduleId, TestData.Student1Id, request);

            Assert.IsType<BadRequestObjectResult>(result);
        }

        [Fact]
        public async Task CreateScore_ScoreOutOfRange_ReturnsBadRequest()
        {
            using var db = TestHelper.CreateContext();
            TestData.SeedBasic(db);
            TestData.SeedSchedule(db);
            var controller = AsUser(db, TestData.ChairmanId, "Lecturer");

            var result = await controller.CreateScore(
                TestData.ScheduleId, TestData.Student1Id, TestData.Score(101m));

            Assert.IsType<BadRequestObjectResult>(result);
        }

        [Fact]
        public async Task CreateScore_ScoredTwice_ReturnsBadRequest()
        {
            using var db = TestHelper.CreateContext();
            TestData.SeedBasic(db);
            TestData.SeedSchedule(db);
            var controller = AsUser(db, TestData.ChairmanId, "Lecturer");
            await controller.CreateScore(TestData.ScheduleId, TestData.Student1Id, TestData.Score(85m));

            var result = await controller.CreateScore(
                TestData.ScheduleId, TestData.Student1Id, TestData.Score(50m));

            Assert.IsType<BadRequestObjectResult>(result);
        }

        [Fact]
        public async Task CreateScore_ScheduleNotPublished_ReturnsBadRequest()
        {
            using var db = TestHelper.CreateContext();
            TestData.SeedBasic(db);
            TestData.SeedSchedule(db, publish: false);
            var controller = AsUser(db, TestData.ChairmanId, "Lecturer");

            var result = await controller.CreateScore(
                TestData.ScheduleId, TestData.Student1Id, TestData.Score(85m));

            Assert.IsType<BadRequestObjectResult>(result);
        }

        [Fact]
        public async Task CreateScore_ThirdScore_ReturnsFinalAverageImmediately()
        {
            // BR-EVA-04, 05, 06: đủ 3 điểm -> tự tính trung bình và trả kết quả ngay
            using var db = TestHelper.CreateContext();
            TestData.SeedBasic(db);
            TestData.SeedSchedule(db);

            await AsUser(db, TestData.ChairmanId, "Lecturer")
                .CreateScore(TestData.ScheduleId, TestData.Student1Id, TestData.Score(85m));
            await AsUser(db, TestData.ReviewerId, "Lecturer")
                .CreateScore(TestData.ScheduleId, TestData.Student1Id, TestData.Score(70m));

            var result = await AsUser(db, TestData.SupervisorId, "Lecturer")
                .CreateScore(TestData.ScheduleId, TestData.Student1Id, TestData.Score(95m));

            var created = Assert.IsType<OkObjectResult>(result);
            var studentResult = TestHelper.GetValue<StudentResultResponse>(created.Value, "Result");
            Assert.NotNull(studentResult);
            Assert.Equal(3, studentResult!.ScoredCount);
            Assert.Equal(83.33m, studentResult.FinalScore); // (85 + 70 + 95) / 3 = 83.333
            Assert.True(studentResult.IsComplete);
        }

        [Fact]
        public async Task CreateScore_TwoScores_FinalScoreIsNull()
        {
            using var db = TestHelper.CreateContext();
            TestData.SeedBasic(db);
            TestData.SeedSchedule(db);

            await AsUser(db, TestData.ChairmanId, "Lecturer")
                .CreateScore(TestData.ScheduleId, TestData.Student1Id, TestData.Score(85m));

            var result = await AsUser(db, TestData.ReviewerId, "Lecturer")
                .CreateScore(TestData.ScheduleId, TestData.Student1Id, TestData.Score(70m));

            var created = Assert.IsType<OkObjectResult>(result);
            var studentResult = TestHelper.GetValue<StudentResultResponse>(created.Value, "Result");
            Assert.Null(studentResult!.FinalScore);
            Assert.False(studentResult.IsComplete);
        }

        [Fact]
        public async Task UpdateScore_OwnScoreBeforeLock_UpdatesTotal()
        {
            // BR-EVA-08
            using var db = TestHelper.CreateContext();
            TestData.SeedBasic(db);
            TestData.SeedSchedule(db);
            var controller = AsUser(db, TestData.ChairmanId, "Lecturer");
            await controller.CreateScore(TestData.ScheduleId, TestData.Student1Id, TestData.Score(85m));

            var result = await controller.UpdateScore(
                TestData.ScheduleId, TestData.Student1Id, TestData.Score(100m));

            Assert.IsType<OkObjectResult>(result);
            Assert.Equal(100m, db.DefenseScores.Single().Score);
        }

        [Fact]
        public async Task UpdateScore_LecturerHasNoOwnScore_ReturnsNotFound()
        {
            // BR-DEF-04: không ai sửa được điểm của người khác
            using var db = TestHelper.CreateContext();
            TestData.SeedBasic(db);
            TestData.SeedSchedule(db);
            await AsUser(db, TestData.ChairmanId, "Lecturer")
                .CreateScore(TestData.ScheduleId, TestData.Student1Id, TestData.Score(85m));

            var result = await AsUser(db, TestData.ReviewerId, "Lecturer")
                .UpdateScore(TestData.ScheduleId, TestData.Student1Id, TestData.Score(10m));

            Assert.IsType<NotFoundObjectResult>(result);
            Assert.Equal(85m, db.DefenseScores.Single().Score);
        }

        [Fact]
        public async Task UpdateScore_AfterLock_ReturnsBadRequest()
        {
            using var db = TestHelper.CreateContext();
            TestData.SeedBasic(db);
            TestData.SeedSchedule(db);
            await ScoreEveryoneAsync(db);
            await AsUser(db, TestData.AdminId, "Admin").LockResults(TestData.ScheduleId);

            var result = await AsUser(db, TestData.ChairmanId, "Lecturer")
                .UpdateScore(TestData.ScheduleId, TestData.Student1Id, TestData.Score(100m));

            Assert.IsType<BadRequestObjectResult>(result);
        }

        [Fact]
        public async Task LockResults_MissingScores_ReturnsBadRequest()
        {
            using var db = TestHelper.CreateContext();
            TestData.SeedBasic(db);
            TestData.SeedSchedule(db);
            await AsUser(db, TestData.ChairmanId, "Lecturer")
                .CreateScore(TestData.ScheduleId, TestData.Student1Id, TestData.Score(85m));

            var result = await AsUser(db, TestData.AdminId, "Admin").LockResults(TestData.ScheduleId);

            Assert.IsType<BadRequestObjectResult>(result);
            Assert.False(db.DefenseSchedules.Single().IsResultLocked);
        }

        [Fact]
        public async Task LockResults_AllStudentsHaveThreeScores_LocksSchedule()
        {
            using var db = TestHelper.CreateContext();
            TestData.SeedBasic(db);
            TestData.SeedSchedule(db);
            await ScoreEveryoneAsync(db);

            var result = await AsUser(db, TestData.AdminId, "Admin").LockResults(TestData.ScheduleId);

            Assert.IsType<OkObjectResult>(result);
            var schedule = db.DefenseSchedules.Single();
            Assert.True(schedule.IsResultLocked);
            Assert.Equal(1, schedule.Status); // Completed
        }

        [Fact]
        public async Task GetEvaluation_LecturerNotInCommittee_ReturnsForbid()
        {
            using var db = TestHelper.CreateContext();
            TestData.SeedBasic(db);
            TestData.SeedSchedule(db);

            var result = await AsUser(db, TestData.OtherLecturerId, "Lecturer")
                .GetEvaluation(TestData.ScheduleId, TestData.Student1Id);

            Assert.IsType<ForbidResult>(result);
        }

        [Fact]
        public async Task GetEvaluation_Supervisor_CannotAskQuestion()
        {
            // BR-DEF-05
            using var db = TestHelper.CreateContext();
            TestData.SeedBasic(db);
            TestData.SeedSchedule(db);

            var result = await AsUser(db, TestData.SupervisorId, "Lecturer")
                .GetEvaluation(TestData.ScheduleId, TestData.Student1Id);

            var ok = Assert.IsType<OkObjectResult>(result);
            Assert.Equal("Supervisor", TestHelper.GetValue<string>(ok.Value, "MyRole"));
            Assert.False(TestHelper.GetValue<bool>(ok.Value, "CanAskQuestion"));
        }

        [Fact]
        public async Task GetResults_Student_SeesOnlyOwnResult()
        {
            using var db = TestHelper.CreateContext();
            TestData.SeedBasic(db);
            TestData.SeedSchedule(db);
            await ScoreEveryoneAsync(db);

            var result = await AsUser(db, TestData.Student1Id, "Student").GetResults(TestData.ScheduleId);

            var ok = Assert.IsType<OkObjectResult>(result);
            var students = TestHelper.GetValue<List<StudentResultResponse>>(ok.Value, "Students");
            var only = Assert.Single(students!);
            Assert.Equal(TestData.Student1Id, only.StudentId);
            Assert.Equal(83.33m, only.FinalScore);
        }

        [Fact]
        public async Task ExportResults_Admin_ReturnsCsvFile()
        {
            using var db = TestHelper.CreateContext();
            TestData.SeedBasic(db);
            TestData.SeedSchedule(db);
            await ScoreEveryoneAsync(db);

            var result = await AsUser(db, TestData.AdminId, "Admin").ExportResults(TestData.ScheduleId);

            var file = Assert.IsType<FileContentResult>(result);
            Assert.Equal("text/csv", file.ContentType);
            var content = Encoding.UTF8.GetString(file.FileContents);
            Assert.Contains("Nguyen Van A", content);
            Assert.Contains("83.33", content);
        }

        [Fact]
        public async Task LockResults_ScheduleNotPublished_ReturnsBadRequest()
        {
            using var db = TestHelper.CreateContext();
            TestData.SeedBasic(db);
            TestData.SeedSchedule(db, publish: false);

            var result = await AsUser(db, TestData.AdminId, "Admin").LockResults(TestData.ScheduleId);

            Assert.IsType<BadRequestObjectResult>(result);
        }

        [Fact]
        public async Task LockResults_AlreadyLocked_ReturnsBadRequest()
        {
            using var db = TestHelper.CreateContext();
            TestData.SeedBasic(db);
            TestData.SeedSchedule(db);
            await ScoreEveryoneAsync(db);
            await AsUser(db, TestData.AdminId, "Admin").LockResults(TestData.ScheduleId);

            var result = await AsUser(db, TestData.AdminId, "Admin").LockResults(TestData.ScheduleId);

            Assert.IsType<BadRequestObjectResult>(result);
        }

        [Fact]
        public async Task GetEvaluation_Admin_SeesEveryLecturerScore()
        {
            using var db = TestHelper.CreateContext();
            TestData.SeedBasic(db);
            TestData.SeedSchedule(db);
            await ScoreEveryoneAsync(db);

            var result = await AsUser(db, TestData.AdminId, "Admin")
                .GetEvaluation(TestData.ScheduleId, TestData.Student1Id);

            var ok = Assert.IsType<OkObjectResult>(result);
            var committee = Assert.IsAssignableFrom<IEnumerable<object>>(
                TestHelper.GetValue<object>(ok.Value, "Committee")).ToList();
            Assert.Equal(3, committee.Count);
            Assert.All(committee, m => Assert.NotNull(TestHelper.GetValue<decimal?>(m, "Score")));
            Assert.Equal(83.33m, TestHelper.GetValue<decimal?>(ok.Value, "FinalScore"));
        }

        [Fact]
        public async Task GetEvaluation_Lecturer_CannotSeeOtherLecturersScores()
        {
            // BR-DEF-04: chấm độc lập
            using var db = TestHelper.CreateContext();
            TestData.SeedBasic(db);
            TestData.SeedSchedule(db);
            await ScoreEveryoneAsync(db);

            var result = await AsUser(db, TestData.ChairmanId, "Lecturer")
                .GetEvaluation(TestData.ScheduleId, TestData.Student1Id);

            var ok = Assert.IsType<OkObjectResult>(result);
            var committee = Assert.IsAssignableFrom<IEnumerable<object>>(
                TestHelper.GetValue<object>(ok.Value, "Committee")).ToList();
            var visibleScores = committee.Count(m => TestHelper.GetValue<decimal?>(m, "Score") != null);
            Assert.Equal(1, visibleScores);   // chỉ thấy điểm của chính mình
        }

        [Fact]
        public async Task ExportResults_LecturerNotInCommittee_ReturnsForbid()
        {
            using var db = TestHelper.CreateContext();
            TestData.SeedBasic(db);
            TestData.SeedSchedule(db);

            var result = await AsUser(db, TestData.OtherLecturerId, "Lecturer").ExportResults(TestData.ScheduleId);

            Assert.IsType<ForbidResult>(result);
        }
    }
}
