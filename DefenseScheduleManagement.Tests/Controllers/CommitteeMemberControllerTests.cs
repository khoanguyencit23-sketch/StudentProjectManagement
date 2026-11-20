using DefenseScheduleManagement.Controllers;
using DefenseScheduleManagement.Data;
using DefenseScheduleManagement.DTOs;
using DefenseScheduleManagement.Helpers;
using DefenseScheduleManagement.Models;
using DefenseScheduleManagement.Tests.TestSupport;
using Microsoft.AspNetCore.Mvc;

namespace DefenseScheduleManagement.Tests.Controllers
{
    public class CommitteeMemberControllerTests
    {
        private static CommitteeMemberController CreateController(DefenseDBContext db)
        {
            var controller = new CommitteeMemberController(db);
            TestHelper.SetUser(controller, TestData.AdminId, "Admin");
            return controller;
        }

        private static CommitteeMember Member(int lecturerId, string role)
        {
            return new CommitteeMember
            {
                CommitteeId = TestData.CommitteeId,
                LecturerId = lecturerId,
                Role = role
            };
        }

        [Fact]
        public async Task Create_TopicSupervisorAsSupervisor_ReturnsOk()
        {
            using var db = TestHelper.CreateContext();
            TestData.SeedBasic(db);
            TestData.SeedSchedule(db, memberCount: 0, publish: false);
            var controller = CreateController(db);

            var result = await controller.Create(Member(TestData.SupervisorId, DefenseRules.Supervisor));

            Assert.IsType<OkObjectResult>(result);
        }

        [Fact]
        public async Task Create_InvalidRole_ReturnsBadRequest()
        {
            using var db = TestHelper.CreateContext();
            TestData.SeedBasic(db);
            TestData.SeedSchedule(db, memberCount: 0, publish: false);
            var controller = CreateController(db);

            var result = await controller.Create(Member(TestData.ChairmanId, "Secretary"));

            Assert.IsType<BadRequestObjectResult>(result);
        }

        [Fact]
        public async Task Create_SupervisorIsNotTopicSupervisor_ReturnsBadRequest()
        {
            // BR-DEF-03
            using var db = TestHelper.CreateContext();
            TestData.SeedBasic(db);
            TestData.SeedSchedule(db, memberCount: 0, publish: false);
            var controller = CreateController(db);

            var result = await controller.Create(Member(TestData.OtherLecturerId, DefenseRules.Supervisor));

            Assert.IsType<BadRequestObjectResult>(result);
        }

        [Fact]
        public async Task Create_TopicSupervisorAsChairman_ReturnsBadRequest()
        {
            // GVHD của nhóm phải giữ vai trò Supervisor, không làm Chairman nhóm mình
            using var db = TestHelper.CreateContext();
            TestData.SeedBasic(db);
            TestData.SeedSchedule(db, memberCount: 0, publish: false);
            var controller = CreateController(db);

            var result = await controller.Create(Member(TestData.SupervisorId, DefenseRules.Chairman));

            Assert.IsType<BadRequestObjectResult>(result);
        }

        [Fact]
        public async Task Create_SameLecturerSecondPosition_ReturnsBadRequest()
        {
            // BR-DEF-06: 1 giảng viên không giữ 2 vị trí trong cùng hội đồng
            using var db = TestHelper.CreateContext();
            TestData.SeedBasic(db);
            TestData.SeedSchedule(db, memberCount: 1, publish: false); // đã có Chairman = ChairmanId
            var controller = CreateController(db);

            var result = await controller.Create(Member(TestData.ChairmanId, DefenseRules.Reviewer));

            Assert.IsType<BadRequestObjectResult>(result);
        }

        [Fact]
        public async Task Create_RoleAlreadyTaken_ReturnsBadRequest()
        {
            using var db = TestHelper.CreateContext();
            TestData.SeedBasic(db);
            TestData.SeedSchedule(db, memberCount: 1, publish: false); // đã có Chairman
            var controller = CreateController(db);

            var result = await controller.Create(Member(TestData.OtherLecturerId, DefenseRules.Chairman));

            Assert.IsType<BadRequestObjectResult>(result);
        }

        [Fact]
        public async Task Create_FourthMember_ReturnsBadRequest()
        {
            // BR-DEF-01: đúng 3 giảng viên
            using var db = TestHelper.CreateContext();
            TestData.SeedBasic(db);
            TestData.SeedSchedule(db, memberCount: 3, publish: false);
            var controller = CreateController(db);

            var result = await controller.Create(Member(TestData.OtherLecturerId, DefenseRules.Reviewer));

            Assert.IsType<BadRequestObjectResult>(result);
            Assert.Equal(3, db.CommitteeMembers.Count());
        }

        [Fact]
        public async Task Create_SupervisorOfOneGroupAsChairmanOfAnotherGroup_ReturnsOk()
        {
            // BR-DEF-06: GV là Supervisor nhóm này vẫn được làm Chairman nhóm khác (khác hội đồng, khác giờ)
            using var db = TestHelper.CreateContext();
            TestData.SeedBasic(db);
            TestData.SeedSchedule(db, memberCount: 3, publish: false); // GV SupervisorId là Supervisor hội đồng 1

            db.DefenseCommittees.Add(new DefenseCommittee { CommitteeId = 2, Name = "Hoi dong 2" });
            db.DefenseSchedules.Add(new DefenseSchedule
            {
                ScheduleId = 2,
                TopicId = TestData.TopicOtherSupervisorId,
                DefenseDayId = TestData.DefenseDayId,
                CommitteeId = 2,
                StartTime = TestData.DefenseDate.AddHours(13),
                EndTime = TestData.DefenseDate.AddHours(13).AddMinutes(20),
                Status = 0
            });
            db.SaveChanges();

            var controller = CreateController(db);

            var result = await controller.Create(new CommitteeMember
            {
                CommitteeId = 2,
                LecturerId = TestData.SupervisorId,
                Role = DefenseRules.Chairman
            });

            Assert.IsType<OkObjectResult>(result);
        }

        [Fact]
        public async Task Replace_AbsentReviewerOnPublishedSchedule_ReturnsOk()
        {
            // BR-DEF-14: GV vắng mặt -> Admin thay GV khác, giữ nguyên vai trò
            using var db = TestHelper.CreateContext();
            TestData.SeedBasic(db);
            TestData.SeedSchedule(db, memberCount: 3, publish: true);
            var controller = CreateController(db);

            var result = await controller.Replace(2, new ReplaceLecturerRequest { LecturerId = TestData.OtherLecturerId });

            Assert.IsType<OkObjectResult>(result);
            var member = db.CommitteeMembers.Single(m => m.CommitteeMemberId == 2);
            Assert.Equal(TestData.OtherLecturerId, member.LecturerId);
            Assert.Equal(DefenseRules.Reviewer, member.Role);
        }

        [Fact]
        public async Task Replace_AbsentSupervisor_AllowsReplacementAsSupervisor()
        {
            // BR-DEF-14: GVHD vắng -> người thay giữ vị trí Supervisor (ngoại lệ BR-DEF-03)
            using var db = TestHelper.CreateContext();
            TestData.SeedBasic(db);
            TestData.SeedSchedule(db, memberCount: 3, publish: true);
            var controller = CreateController(db);

            var result = await controller.Replace(3, new ReplaceLecturerRequest { LecturerId = TestData.OtherLecturerId });

            Assert.IsType<OkObjectResult>(result);
        }

        [Fact]
        public async Task Replace_LecturerAlreadyScored_ReturnsBadRequest()
        {
            using var db = TestHelper.CreateContext();
            TestData.SeedBasic(db);
            TestData.SeedSchedule(db, memberCount: 3, publish: true);
            db.DefenseScores.Add(new DefenseScore
            {
                ScheduleId = TestData.ScheduleId,
                StudentId = TestData.Student1Id,
                LecturerId = TestData.ReviewerId,
                CommitteeRole = DefenseRules.Reviewer,
                Score = 80
            });
            db.SaveChanges();
            var controller = CreateController(db);

            var result = await controller.Replace(2, new ReplaceLecturerRequest { LecturerId = TestData.OtherLecturerId });

            Assert.IsType<BadRequestObjectResult>(result);
        }

        [Fact]
        public async Task Replace_WithMemberOfSameCommittee_ReturnsBadRequest()
        {
            using var db = TestHelper.CreateContext();
            TestData.SeedBasic(db);
            TestData.SeedSchedule(db, memberCount: 3, publish: true);
            var controller = CreateController(db);

            // Chairman đã ở trong hội đồng -> không thể thay vào vị trí Reviewer
            var result = await controller.Replace(2, new ReplaceLecturerRequest { LecturerId = TestData.ChairmanId });

            Assert.IsType<BadRequestObjectResult>(result);
        }

        [Fact]
        public async Task Delete_SchedulePublished_ReturnsBadRequest()
        {
            using var db = TestHelper.CreateContext();
            TestData.SeedBasic(db);
            TestData.SeedSchedule(db, memberCount: 3, publish: true);
            var controller = CreateController(db);

            var result = await controller.Delete(1);

            Assert.IsType<BadRequestObjectResult>(result);
        }
    }
}
