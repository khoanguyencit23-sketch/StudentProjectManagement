using DefenseScheduleManagement.Controllers;
using DefenseScheduleManagement.Data;
using DefenseScheduleManagement.Models;
using DefenseScheduleManagement.Tests.TestSupport;
using Microsoft.AspNetCore.Mvc;

namespace DefenseScheduleManagement.Tests.Controllers
{
    public class DefenseScheduleControllerTests
    {
        private static DefenseScheduleController CreateController(DefenseDBContext db, int userId, string role)
        {
            var controller = new DefenseScheduleController(db);
            TestHelper.SetUser(controller, userId, role);
            return controller;
        }

        private static DefenseSchedule NewSchedule(int topicId, int startHour, int startMinute,
            int endHour, int endMinute, int? committeeId = null)
        {
            return new DefenseSchedule
            {
                TopicId = topicId,
                DefenseDayId = TestData.DefenseDayId,
                CommitteeId = committeeId,
                StartTime = TestData.DefenseDate.AddHours(startHour).AddMinutes(startMinute),
                EndTime = TestData.DefenseDate.AddHours(endHour).AddMinutes(endMinute)
            };
        }

        [Fact]
        public async Task Create_ValidSchedule_ReturnsOkAndCopiesRoom()
        {
            using var db = TestHelper.CreateContext();
            TestData.SeedBasic(db);
            var controller = CreateController(db, TestData.AdminId, "Admin");

            var result = await controller.Create(NewSchedule(TestData.Topic1Id, 8, 0, 8, 20));

            Assert.IsType<OkObjectResult>(result);
            var schedule = db.DefenseSchedules.Single();
            Assert.Equal("A.101", schedule.Location);
            Assert.False(schedule.IsPublished);
        }

        [Fact]
        public async Task Create_TopicWithoutApprovedStudents_ReturnsBadRequest()
        {
            using var db = TestHelper.CreateContext();
            TestData.SeedBasic(db);
            var controller = CreateController(db, TestData.AdminId, "Admin");

            var result = await controller.Create(NewSchedule(TestData.TopicNoStudentsId, 8, 0, 8, 20));

            Assert.IsType<BadRequestObjectResult>(result);
        }

        [Fact]
        public async Task Create_MakeUpScheduleForSameTopic_ReturnsOk()
        {
            // BR-DEF-13: sinh viên vắng mặt được dời sang lịch bù của cùng đề tài
            using var db = TestHelper.CreateContext();
            TestData.SeedBasic(db);
            TestData.SeedSchedule(db);
            var controller = CreateController(db, TestData.AdminId, "Admin");

            var result = await controller.Create(NewSchedule(TestData.Topic1Id, 13, 0, 13, 20, TestData.CommitteeId));

            Assert.IsType<OkObjectResult>(result);
            Assert.Equal(2, db.DefenseSchedules.Count(s => s.TopicId == TestData.Topic1Id));
        }

        [Fact]
        public async Task Create_SessionNotTwentyMinutes_ReturnsBadRequest()
        {
            // BR-DEF-10
            using var db = TestHelper.CreateContext();
            TestData.SeedBasic(db);
            var controller = CreateController(db, TestData.AdminId, "Admin");

            var result = await controller.Create(NewSchedule(TestData.Topic1Id, 8, 0, 9, 0));

            Assert.IsType<BadRequestObjectResult>(result);
        }

        [Fact]
        public async Task Create_WithoutEndTime_AddsTwentyMinutes()
        {
            using var db = TestHelper.CreateContext();
            TestData.SeedBasic(db);
            var controller = CreateController(db, TestData.AdminId, "Admin");

            var schedule = NewSchedule(TestData.Topic1Id, 8, 0, 8, 20);
            schedule.EndTime = null;

            var result = await controller.Create(schedule);

            Assert.IsType<OkObjectResult>(result);
            Assert.Equal(TestData.DefenseDate.AddHours(8).AddMinutes(20), db.DefenseSchedules.Single().EndTime);
        }

        [Fact]
        public async Task Create_OverlapsAnotherGroupSameDay_ReturnsBadRequest()
        {
            // BR-DEF-08: 1 phòng / ngày -> 2 nhóm không được chồng giờ
            using var db = TestHelper.CreateContext();
            TestData.SeedBasic(db);
            TestData.SeedSchedule(db); // Topic1: 08:00 - 08:20
            var controller = CreateController(db, TestData.AdminId, "Admin");

            var result = await controller.Create(NewSchedule(TestData.Topic2Id, 8, 10, 8, 30));

            var badRequest = Assert.IsType<BadRequestObjectResult>(result);
            Assert.Contains("overlaps", badRequest.Value as string);
        }

        [Fact]
        public async Task Create_BackToBackWithAnotherGroup_ReturnsOk()
        {
            using var db = TestHelper.CreateContext();
            TestData.SeedBasic(db);
            TestData.SeedSchedule(db); // Topic1: 08:00 - 08:20
            var controller = CreateController(db, TestData.AdminId, "Admin");

            var result = await controller.Create(NewSchedule(TestData.Topic2Id, 8, 20, 8, 40));

            Assert.IsType<OkObjectResult>(result);
        }

        [Fact]
        public async Task Create_EndBeforeStart_ReturnsBadRequest()
        {
            using var db = TestHelper.CreateContext();
            TestData.SeedBasic(db);
            var controller = CreateController(db, TestData.AdminId, "Admin");

            var result = await controller.Create(NewSchedule(TestData.Topic1Id, 10, 0, 9, 0));

            Assert.IsType<BadRequestObjectResult>(result);
        }

        [Fact]
        public async Task Create_CommitteeSupervisorIsNotTopicSupervisor_ReturnsBadRequest()
        {
            // BR-DEF-03: hội đồng 1 có Supervisor = GVHD của Topic1,
            // không dùng làm hội đồng cho nhóm của GVHD khác
            using var db = TestHelper.CreateContext();
            TestData.SeedBasic(db);
            TestData.SeedSchedule(db);
            var controller = CreateController(db, TestData.AdminId, "Admin");

            var result = await controller.Create(
                NewSchedule(TestData.TopicOtherSupervisorId, 13, 0, 13, 20, TestData.CommitteeId));

            Assert.IsType<BadRequestObjectResult>(result);
        }

        [Fact]
        public async Task Create_TwoGroupsShareCommitteeSameSupervisor_ReturnsOk()
        {
            // Nhiều nhóm có thể dùng chung 1 hội đồng (cùng GVHD), do Admin sắp xếp
            using var db = TestHelper.CreateContext();
            TestData.SeedBasic(db);
            TestData.SeedSchedule(db); // Topic1 dùng hội đồng 1, 08:00 - 08:20
            var controller = CreateController(db, TestData.AdminId, "Admin");

            var result = await controller.Create(
                NewSchedule(TestData.Topic2Id, 8, 20, 8, 40, TestData.CommitteeId));

            Assert.IsType<OkObjectResult>(result);
            Assert.Equal(2, db.DefenseSchedules.Count(s => s.CommitteeId == TestData.CommitteeId));
        }

        [Fact]
        public async Task Update_PublishedScheduleAfterSupervisorReplaced_ReturnsOk()
        {
            // BR-DEF-14: đã thay GVHD vắng mặt -> Admin vẫn dời giờ lịch được
            using var db = TestHelper.CreateContext();
            TestData.SeedBasic(db);
            TestData.SeedSchedule(db, memberCount: 3, publish: true);
            db.CommitteeMembers.Single(m => m.CommitteeMemberId == 3).LecturerId = TestData.OtherLecturerId;
            db.SaveChanges();
            var controller = CreateController(db, TestData.AdminId, "Admin");

            var schedule = NewSchedule(TestData.Topic1Id, 9, 0, 9, 20, TestData.CommitteeId);
            schedule.ScheduleId = TestData.ScheduleId;

            var result = await controller.Update(TestData.ScheduleId, schedule);

            Assert.IsType<OkObjectResult>(result);
            Assert.Equal(TestData.DefenseDate.AddHours(9), db.DefenseSchedules.Single().StartTime);
        }

        [Fact]
        public async Task Publish_CommitteeHasOnlyTwoMembers_ReturnsBadRequest()
        {
            using var db = TestHelper.CreateContext();
            TestData.SeedBasic(db);
            TestData.SeedSchedule(db, memberCount: 2, publish: false);
            var controller = CreateController(db, TestData.AdminId, "Admin");

            var result = await controller.Publish(TestData.ScheduleId);

            Assert.IsType<BadRequestObjectResult>(result);
        }

        [Fact]
        public async Task Publish_ValidCommitteeAndStudents_SetsPublished()
        {
            using var db = TestHelper.CreateContext();
            TestData.SeedBasic(db);
            TestData.SeedSchedule(db, memberCount: 3, publish: false);
            var controller = CreateController(db, TestData.AdminId, "Admin");

            var result = await controller.Publish(TestData.ScheduleId);

            Assert.IsType<OkObjectResult>(result);
            Assert.True(db.DefenseSchedules.Single().IsPublished);
        }

        [Fact]
        public async Task GetMySchedules_StudentPublishedSchedule_ShowsTopicSupervisorAndCommittee()
        {
            // BR-DEF-11
            using var db = TestHelper.CreateContext();
            TestData.SeedBasic(db);
            TestData.SeedSchedule(db);
            var controller = CreateController(db, TestData.Student1Id, "Student");

            var result = await controller.GetMySchedules();

            var ok = Assert.IsType<OkObjectResult>(result);
            var item = Assert.Single(Assert.IsAssignableFrom<IEnumerable<object>>(ok.Value));
            Assert.Equal("AI Chatbot", TestHelper.GetValue<string>(item, "TopicTitle"));
            Assert.Equal("GV Huong Dan",
                TestHelper.GetValue<string>(TestHelper.GetValue<object>(item, "Supervisor"), "Fullname"));
            Assert.True(TestHelper.GetValue<bool>(item, "HasSchedule"));

            var schedule = TestHelper.GetValue<object>(item, "Schedule");
            Assert.Equal("A.101", TestHelper.GetValue<string>(schedule, "Room"));
            var committee = TestHelper.GetValue<object>(schedule, "Committee");
            var members = Assert.IsAssignableFrom<IEnumerable<object>>(TestHelper.GetValue<object>(committee, "Members"));
            Assert.Equal(3, members.Count());
        }

        [Fact]
        public async Task GetMySchedules_ScheduleNotPublished_ShowsTopicWithoutSchedule()
        {
            using var db = TestHelper.CreateContext();
            TestData.SeedBasic(db);
            TestData.SeedSchedule(db, publish: false);
            var controller = CreateController(db, TestData.Student1Id, "Student");

            var result = await controller.GetMySchedules();

            var ok = Assert.IsType<OkObjectResult>(result);
            var item = Assert.Single(Assert.IsAssignableFrom<IEnumerable<object>>(ok.Value));
            Assert.Equal("AI Chatbot", TestHelper.GetValue<string>(item, "TopicTitle"));
            Assert.False(TestHelper.GetValue<bool>(item, "HasSchedule"));
            Assert.Null(TestHelper.GetValue<object>(item, "Schedule"));
        }

        [Fact]
        public async Task GetMySchedules_StudentRegistrationNotApproved_ReturnsEmpty()
        {
            using var db = TestHelper.CreateContext();
            TestData.SeedBasic(db);
            TestData.SeedSchedule(db);
            var controller = CreateController(db, TestData.PendingStudentId, "Student");

            var result = await controller.GetMySchedules();

            var ok = Assert.IsType<OkObjectResult>(result);
            Assert.Empty(Assert.IsAssignableFrom<IEnumerable<object>>(ok.Value));
        }

        [Fact]
        public async Task GetMySchedules_Lecturer_ReturnsSessionWithOwnRole()
        {
            // BR-DEF-12: GV chủ tịch hội đồng của nhóm khác thấy vai trò của mình
            using var db = TestHelper.CreateContext();
            TestData.SeedBasic(db);
            TestData.SeedSchedule(db);
            var controller = CreateController(db, TestData.ChairmanId, "Lecturer");

            var result = await controller.GetMySchedules();

            var ok = Assert.IsType<OkObjectResult>(result);
            var sessions = Assert.IsAssignableFrom<IEnumerable<object>>(
                TestHelper.GetValue<object>(ok.Value, "CommitteeSessions"));
            var item = Assert.Single(sessions);
            Assert.Equal("Chairman", TestHelper.GetValue<string>(item, "MyRole"));
            Assert.False(TestHelper.GetValue<bool>(item, "IsMyGroup"));

            // GV này hướng dẫn đề tài chưa có sinh viên -> chưa có nhóm nào
            Assert.Empty(Assert.IsAssignableFrom<IEnumerable<object>>(
                TestHelper.GetValue<object>(ok.Value, "SupervisedGroups")));
        }

        [Fact]
        public async Task GetMySchedules_Supervisor_SeesOwnGroupsWithDefenseTime()
        {
            // BR-DEF-12: GVHD xem danh sách nhóm mình hướng dẫn, ngày và giờ bảo vệ từng nhóm
            using var db = TestHelper.CreateContext();
            TestData.SeedBasic(db);
            TestData.SeedSchedule(db); // Topic1 đã có lịch 08:00 - 08:20; Topic2 chưa có lịch
            var controller = CreateController(db, TestData.SupervisorId, "Lecturer");

            var result = await controller.GetMySchedules();

            var ok = Assert.IsType<OkObjectResult>(result);
            var groups = Assert.IsAssignableFrom<IEnumerable<object>>(
                TestHelper.GetValue<object>(ok.Value, "SupervisedGroups")).ToList();
            Assert.Equal(2, groups.Count);

            var group1 = groups.Single(g => TestHelper.GetValue<int>(g, "TopicId") == TestData.Topic1Id);
            Assert.True(TestHelper.GetValue<bool>(group1, "HasSchedule"));
            Assert.Equal(2, Assert.IsAssignableFrom<IEnumerable<object>>(
                TestHelper.GetValue<object>(group1, "Students")).Count());
            var entry = Assert.Single(Assert.IsAssignableFrom<IEnumerable<object>>(
                TestHelper.GetValue<object>(group1, "Schedules")));
            Assert.Equal("Supervisor", TestHelper.GetValue<string>(entry, "MyRole"));
            var schedule = TestHelper.GetValue<object>(entry, "Schedule");
            Assert.Equal(TestData.DefenseDate.AddHours(8), TestHelper.GetValue<DateTime?>(schedule, "StartTime"));
            Assert.Equal(TestData.DefenseDate.AddHours(8).AddMinutes(20), TestHelper.GetValue<DateTime?>(schedule, "EndTime"));

            var group2 = groups.Single(g => TestHelper.GetValue<int>(g, "TopicId") == TestData.Topic2Id);
            Assert.False(TestHelper.GetValue<bool>(group2, "HasSchedule"));
        }

        [Fact]
        public async Task GetMySchedules_SupervisorAlsoChairmanOfOtherGroup_SeesBothRoles()
        {
            // BR-DEF-06 + BR-DEF-12: Supervisor nhóm mình, Chairman nhóm khác
            using var db = TestHelper.CreateContext();
            TestData.SeedBasic(db);
            TestData.SeedSchedule(db);

            db.DefenseCommittees.Add(new DefenseCommittee { CommitteeId = 2, Name = "Hoi dong 2" });
            db.CommitteeMembers.Add(new CommitteeMember
            {
                CommitteeMemberId = 10,
                CommitteeId = 2,
                LecturerId = TestData.SupervisorId,
                Role = "Chairman"
            });
            db.DefenseSchedules.Add(new DefenseSchedule
            {
                ScheduleId = 2,
                TopicId = TestData.TopicOtherSupervisorId,
                DefenseDayId = TestData.DefenseDayId,
                CommitteeId = 2,
                StartTime = TestData.DefenseDate.AddHours(13),
                EndTime = TestData.DefenseDate.AddHours(13).AddMinutes(20),
                Status = 0,
                IsPublished = true
            });
            db.SaveChanges();

            var controller = CreateController(db, TestData.SupervisorId, "Lecturer");

            var result = await controller.GetMySchedules();

            var ok = Assert.IsType<OkObjectResult>(result);
            var sessions = Assert.IsAssignableFrom<IEnumerable<object>>(
                TestHelper.GetValue<object>(ok.Value, "CommitteeSessions")).ToList();
            Assert.Equal(2, sessions.Count);

            var own = sessions.Single(x => TestHelper.GetValue<int>(x, "TopicId") == TestData.Topic1Id);
            Assert.Equal("Supervisor", TestHelper.GetValue<string>(own, "MyRole"));
            Assert.True(TestHelper.GetValue<bool>(own, "IsMyGroup"));

            var other = sessions.Single(x => TestHelper.GetValue<int>(x, "TopicId") == TestData.TopicOtherSupervisorId);
            Assert.Equal("Chairman", TestHelper.GetValue<string>(other, "MyRole"));
            Assert.False(TestHelper.GetValue<bool>(other, "IsMyGroup"));
        }

        [Fact]
        public async Task GetById_StudentNotInSchedule_ReturnsForbid()
        {
            using var db = TestHelper.CreateContext();
            TestData.SeedBasic(db);
            TestData.SeedSchedule(db);
            var controller = CreateController(db, TestData.Student3Id, "Student");

            var result = await controller.GetById(TestData.ScheduleId);

            Assert.IsType<ForbidResult>(result);
        }

        [Fact]
        public async Task Unpublish_ScheduleWithScores_ReturnsBadRequest()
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
            var controller = CreateController(db, TestData.AdminId, "Admin");

            var result = await controller.Unpublish(TestData.ScheduleId);

            Assert.IsType<BadRequestObjectResult>(result);
            Assert.True(db.DefenseSchedules.Single().IsPublished);
        }

        [Fact]
        public async Task Delete_ScheduleWithStudents_ReturnsBadRequest()
        {
            using var db = TestHelper.CreateContext();
            TestData.SeedBasic(db);
            TestData.SeedSchedule(db, publish: false);
            var controller = CreateController(db, TestData.AdminId, "Admin");

            var result = await controller.Delete(TestData.ScheduleId);

            Assert.IsType<BadRequestObjectResult>(result);
        }

        [Fact]
        public async Task Delete_EmptySchedule_SoftDeletes()
        {
            using var db = TestHelper.CreateContext();
            TestData.SeedBasic(db);
            TestData.SeedSchedule(db, publish: false, withStudents: false);
            var controller = CreateController(db, TestData.AdminId, "Admin");

            var result = await controller.Delete(TestData.ScheduleId);

            Assert.IsType<OkResult>(result);
            Assert.True(db.DefenseSchedules.Single().IsDeleted);
        }
    }
}
