using DefenseScheduleManagement.Controllers;
using DefenseScheduleManagement.Models;
using DefenseScheduleManagement.Tests.TestSupport;
using Microsoft.AspNetCore.Mvc;

namespace DefenseScheduleManagement.Tests.Controllers
{
    public class DefenseCommitteeControllerTests
    {
        [Fact]
        public async Task Create_NewCommittee_SetsCreatedDateAndNotDeleted()
        {
            using var db = TestHelper.CreateContext();
            var controller = new DefenseCommitteeController(db);
            TestHelper.SetUser(controller, TestData.AdminId, "Admin");

            var result = await controller.Create(new DefenseCommittee { Name = "Hoi dong 2", IsDeleted = true });

            Assert.IsType<OkObjectResult>(result);
            var committee = db.DefenseCommittees.Single();
            Assert.False(committee.IsDeleted);
            Assert.NotNull(committee.CreatedDate);
        }

        [Fact]
        public async Task Update_IdMismatch_ReturnsBadRequest()
        {
            using var db = TestHelper.CreateContext();
            TestData.SeedBasic(db);
            var controller = new DefenseCommitteeController(db);
            TestHelper.SetUser(controller, TestData.AdminId, "Admin");

            var result = await controller.Update(TestData.CommitteeId,
                new DefenseCommittee { CommitteeId = 99, Name = "X" });

            Assert.IsType<BadRequestResult>(result);
        }

        [Fact]
        public async Task Delete_AssignedToSchedule_ReturnsBadRequest()
        {
            using var db = TestHelper.CreateContext();
            TestData.SeedBasic(db);
            TestData.SeedSchedule(db, publish: false);
            var controller = new DefenseCommitteeController(db);
            TestHelper.SetUser(controller, TestData.AdminId, "Admin");

            var result = await controller.Delete(TestData.CommitteeId);

            Assert.IsType<BadRequestObjectResult>(result);
        }

        [Fact]
        public async Task Delete_NotAssigned_SoftDeletes()
        {
            using var db = TestHelper.CreateContext();
            TestData.SeedBasic(db);
            var controller = new DefenseCommitteeController(db);
            TestHelper.SetUser(controller, TestData.AdminId, "Admin");

            var result = await controller.Delete(TestData.CommitteeId);

            Assert.IsType<OkResult>(result);
            Assert.True(db.DefenseCommittees.Single().IsDeleted);
        }

        [Fact]
        public async Task GetById_DeletedCommittee_ReturnsNotFound()
        {
            using var db = TestHelper.CreateContext();
            TestData.SeedBasic(db);
            db.DefenseCommittees.Single().IsDeleted = true;
            db.SaveChanges();
            var controller = new DefenseCommitteeController(db);
            TestHelper.SetUser(controller, TestData.AdminId, "Admin");

            var result = await controller.GetById(TestData.CommitteeId);

            Assert.IsType<NotFoundResult>(result);
        }
    }
}
