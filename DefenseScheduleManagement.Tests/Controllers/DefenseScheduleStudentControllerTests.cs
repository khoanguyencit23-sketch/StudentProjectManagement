using DefenseScheduleManagement.Controllers;
using DefenseScheduleManagement.Data;
using DefenseScheduleManagement.Models;
using DefenseScheduleManagement.Tests.TestSupport;
using Microsoft.AspNetCore.Mvc;

namespace DefenseScheduleManagement.Tests.Controllers
{
    public class DefenseScheduleStudentControllerTests
    {
        private static DefenseScheduleStudentController CreateController(DefenseDBContext db)
        {
            var controller = new DefenseScheduleStudentController(db);
            TestHelper.SetUser(controller, TestData.AdminId, "Admin");
            return controller;
        }

        private static DefenseScheduleStudent Item(int studentId)
        {
            return new DefenseScheduleStudent
            {
                ScheduleId = TestData.ScheduleId,
                StudentId = studentId
            };
        }

        [Fact]
        public async Task Create_ApprovedStudent_ReturnsOk()
        {
            using var db = TestHelper.CreateContext();
            TestData.SeedBasic(db);
            TestData.SeedSchedule(db, publish: false, withStudents: false);
            var controller = CreateController(db);

            var result = await controller.Create(Item(TestData.Student1Id));

            Assert.IsType<OkObjectResult>(result);
        }

        [Fact]
        public async Task Create_PendingRegistration_ReturnsBadRequest()
        {
            using var db = TestHelper.CreateContext();
            TestData.SeedBasic(db);
            TestData.SeedSchedule(db, publish: false, withStudents: false);
            var controller = CreateController(db);

            var result = await controller.Create(Item(TestData.PendingStudentId));

            Assert.IsType<BadRequestObjectResult>(result);
        }

        [Fact]
        public async Task Create_StudentOfAnotherTopic_ReturnsBadRequest()
        {
            using var db = TestHelper.CreateContext();
            TestData.SeedBasic(db);
            TestData.SeedSchedule(db, publish: false, withStudents: false);
            var controller = CreateController(db);

            var result = await controller.Create(Item(TestData.Student3Id));

            Assert.IsType<BadRequestObjectResult>(result);
        }

        [Fact]
        public async Task Create_StudentAlreadyInSchedule_ReturnsBadRequest()
        {
            using var db = TestHelper.CreateContext();
            TestData.SeedBasic(db);
            TestData.SeedSchedule(db, publish: false, withStudents: true);
            var controller = CreateController(db);

            var result = await controller.Create(Item(TestData.Student1Id));

            Assert.IsType<BadRequestObjectResult>(result);
        }
    
        [Fact]
        public async Task Update_MoveAbsentStudentToMakeUpSchedule_ReturnsOk()
        {
            // BR-DEF-13: sinh viên vắng mặt -> dời sang lịch bù của cùng đề tài
            using var db = TestHelper.CreateContext();
            TestData.SeedBasic(db);
            TestData.SeedSchedule(db); // Student1, Student2 ở lịch 1 (08:00 - 08:20)

            db.DefenseSchedules.Add(new DefenseSchedule
            {
                ScheduleId = 2,
                TopicId = TestData.Topic1Id,
                DefenseDayId = TestData.DefenseDayId,
                CommitteeId = TestData.CommitteeId,
                StartTime = TestData.DefenseDate.AddHours(15),
                EndTime = TestData.DefenseDate.AddHours(15).AddMinutes(20),
                Status = 0,
                IsPublished = true
            });
            db.SaveChanges();
            var controller = CreateController(db);

            var result = await controller.Update(2, new DefenseScheduleStudent
            {
                DefenseScheduleStudentId = 2,
                ScheduleId = 2,
                StudentId = TestData.Student2Id
            });

            Assert.IsType<OkObjectResult>(result);
            Assert.Equal(2, db.DefenseScheduleStudents.Single(x => x.DefenseScheduleStudentId == 2).ScheduleId);
        }

        [Fact]
        public async Task Delete_StudentWithScores_ReturnsBadRequest()
        {
            using var db = TestHelper.CreateContext();
            TestData.SeedBasic(db);
            TestData.SeedSchedule(db);
            db.DefenseScores.Add(new DefenseScore
            {
                ScheduleId = TestData.ScheduleId,
                StudentId = TestData.Student1Id,
                LecturerId = TestData.ChairmanId,
                CommitteeRole = "Chairman",
                Score = 80
            });
            db.SaveChanges();
            var controller = CreateController(db);

            var result = await controller.Delete(1);

            Assert.IsType<BadRequestObjectResult>(result);
        }

        [Fact]
        public async Task Delete_StudentWithoutScores_ReturnsOk()
        {
            using var db = TestHelper.CreateContext();
            TestData.SeedBasic(db);
            TestData.SeedSchedule(db, publish: false);
            var controller = CreateController(db);

            var result = await controller.Delete(1);

            Assert.IsType<OkResult>(result);
            Assert.Single(db.DefenseScheduleStudents);
        }
    }
}
