using DefenseScheduleManagement.Controllers;
using DefenseScheduleManagement.Models;
using DefenseScheduleManagement.Tests.TestSupport;
using Microsoft.AspNetCore.Mvc;

namespace DefenseScheduleManagement.Tests.Controllers
{
    public class DefenseDayControllerTests
    {
        [Fact]
        public async Task Create_ValidDay_ReturnsOk()
        {
            // Arrange
            using var db = TestHelper.CreateContext();
            TestData.SeedBasic(db);
            var controller = new DefenseDayController(db);
            TestHelper.SetUser(controller, TestData.AdminId, "Admin");

            var day = new DefenseDay { DefenseDate = TestData.DefenseDate.AddDays(7), Room = "B.202" };

            // Act
            var result = await controller.Create(day);

            // Assert
            Assert.IsType<OkObjectResult>(result);
            Assert.Equal(2, db.DefenseDays.Count());
        }

        [Fact]
        public async Task Create_MissingRoom_ReturnsBadRequest()
        {
            using var db = TestHelper.CreateContext();
            TestData.SeedBasic(db);
            var controller = new DefenseDayController(db);
            TestHelper.SetUser(controller, TestData.AdminId, "Admin");

            var result = await controller.Create(new DefenseDay { DefenseDate = TestData.DefenseDate.AddDays(7) });

            Assert.IsType<BadRequestObjectResult>(result);
        }

        [Fact]
        public async Task Create_DateAlreadyExists_ReturnsBadRequest()
        {
            // BR-DEF-07/08: 1 ngày chỉ 1 phòng -> không tạo ngày trùng
            using var db = TestHelper.CreateContext();
            TestData.SeedBasic(db);
            var controller = new DefenseDayController(db);
            TestHelper.SetUser(controller, TestData.AdminId, "Admin");

            var result = await controller.Create(new DefenseDay { DefenseDate = TestData.DefenseDate, Room = "C.303" });

            Assert.IsType<BadRequestObjectResult>(result);
        }

        [Fact]
        public async Task Update_ChangeRoom_UpdatesScheduleLocation()
        {
            using var db = TestHelper.CreateContext();
            TestData.SeedBasic(db);
            TestData.SeedSchedule(db);
            var controller = new DefenseDayController(db);
            TestHelper.SetUser(controller, TestData.AdminId, "Admin");

            var day = new DefenseDay
            {
                DefenseDayId = TestData.DefenseDayId,
                DefenseDate = TestData.DefenseDate,
                Room = "D.404"
            };

            var result = await controller.Update(TestData.DefenseDayId, day);

            Assert.IsType<OkObjectResult>(result);
            Assert.Equal("D.404", db.DefenseSchedules.Single().Location);
        }

        [Fact]
        public async Task Delete_DayHasSchedules_ReturnsBadRequest()
        {
            using var db = TestHelper.CreateContext();
            TestData.SeedBasic(db);
            TestData.SeedSchedule(db);
            var controller = new DefenseDayController(db);
            TestHelper.SetUser(controller, TestData.AdminId, "Admin");

            var result = await controller.Delete(TestData.DefenseDayId);

            Assert.IsType<BadRequestObjectResult>(result);
        }

        [Fact]
        public async Task Delete_EmptyDay_ReturnsOk()
        {
            using var db = TestHelper.CreateContext();
            TestData.SeedBasic(db);
            var controller = new DefenseDayController(db);
            TestHelper.SetUser(controller, TestData.AdminId, "Admin");

            var result = await controller.Delete(TestData.DefenseDayId);

            Assert.IsType<OkResult>(result);
            Assert.Empty(db.DefenseDays);
        }
    }
}
