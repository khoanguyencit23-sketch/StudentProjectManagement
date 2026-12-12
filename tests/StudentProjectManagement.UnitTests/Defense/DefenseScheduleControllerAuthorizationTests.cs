using System.Reflection;
using Microsoft.AspNetCore.Authorization;
using StudentProjectManagement.Controller;

namespace StudentProjectManagement.UnitTests.Defense;

public sealed class DefenseScheduleControllerAuthorizationTests
{
    [Fact]
    public void Controller_ShouldRequireApprovedAccount_ForAllActions()
    {
        var authorization = typeof(DefenseScheduleController).GetCustomAttribute<AuthorizeAttribute>();

        Assert.NotNull(authorization);
        Assert.Equal("ApprovedAccount", authorization.Policy);
    }

    [Theory]
    [InlineData(nameof(DefenseScheduleController.CreateCommittee))]
    [InlineData(nameof(DefenseScheduleController.DeleteCommittee))]
    [InlineData(nameof(DefenseScheduleController.AddMember))]
    [InlineData(nameof(DefenseScheduleController.RemoveMember))]
    [InlineData(nameof(DefenseScheduleController.AssignSlot))]
    [InlineData(nameof(DefenseScheduleController.UpdateSlotStatus))]
    [InlineData(nameof(DefenseScheduleController.UpdateAttendance))]
    [InlineData(nameof(DefenseScheduleController.GetEligibleLecturers))]
    public void ScheduleManagementActions_ShouldRequireAdmin(string actionName)
    {
        var authorization = GetAction(actionName).GetCustomAttribute<AuthorizeAttribute>();

        Assert.NotNull(authorization);
        Assert.Equal("Admin", authorization.Roles);
    }

    [Theory]
    [InlineData(nameof(DefenseScheduleController.GetCommittees))]
    [InlineData(nameof(DefenseScheduleController.GetCommitteeById))]
    public void ReadActions_ShouldBeLimitedToAdminLecturerAndStudent(string actionName)
    {
        var method = GetAction(actionName);

        Assert.Null(method.GetCustomAttribute<AllowAnonymousAttribute>());
        var authorization = method.GetCustomAttribute<AuthorizeAttribute>();
        Assert.NotNull(authorization);
        Assert.Equal("Admin,Lecturer,Student", authorization.Roles);
    }

    private static MethodInfo GetAction(string name)
    {
        return typeof(DefenseScheduleController).GetMethod(name)
            ?? throw new InvalidOperationException($"DefenseScheduleController action '{name}' was not found.");
    }
}
