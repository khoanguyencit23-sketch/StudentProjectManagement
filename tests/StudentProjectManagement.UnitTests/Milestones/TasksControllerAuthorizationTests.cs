using System.Reflection;
using Microsoft.AspNetCore.Authorization;
using StudentProjectManagement.Controller;

namespace StudentProjectManagement.UnitTests.Milestones;

public sealed class TasksControllerAuthorizationTests
{
    [Fact]
    public void Controller_ShouldRequireApprovedAccount_ForAllActions()
    {
        var authorization = typeof(TasksController).GetCustomAttribute<AuthorizeAttribute>();

        Assert.NotNull(authorization);
        Assert.Equal("ApprovedAccount", authorization.Policy);
    }

    [Theory]
    [InlineData(nameof(TasksController.CompleteMilestone))]
    [InlineData(nameof(TasksController.Create))]
    [InlineData(nameof(TasksController.Update))]
    [InlineData(nameof(TasksController.Review))]
    [InlineData(nameof(TasksController.AddFeedback))]
    public void SupervisorActions_ShouldRequireLecturerOrAdmin(string actionName)
    {
        var authorization = GetAction(actionName).GetCustomAttribute<AuthorizeAttribute>();

        Assert.NotNull(authorization);
        Assert.Equal("Lecturer,Admin", authorization.Roles);
    }

    [Theory]
    [InlineData(nameof(TasksController.UpdateProgress))]
    [InlineData(nameof(TasksController.SubmitForReview))]
    [InlineData(nameof(TasksController.ReplyFeedback))]
    public void StudentActions_ShouldRequireStudentRole(string actionName)
    {
        var authorization = GetAction(actionName).GetCustomAttribute<AuthorizeAttribute>();

        Assert.NotNull(authorization);
        Assert.Equal("Student", authorization.Roles);
    }

    [Theory]
    [InlineData(nameof(TasksController.GetFeedback))]
    [InlineData(nameof(TasksController.GetProgress))]
    [InlineData(nameof(TasksController.GetHistory))]
    public void ReadActions_ShouldInheritApprovedAccountPolicy(string actionName)
    {
        var method = GetAction(actionName);

        Assert.Null(method.GetCustomAttribute<AllowAnonymousAttribute>());
        Assert.Null(method.GetCustomAttribute<AuthorizeAttribute>());
    }

    private static MethodInfo GetAction(string name)
    {
        return typeof(TasksController).GetMethod(name)
            ?? throw new InvalidOperationException($"TasksController action '{name}' was not found.");
    }
}
