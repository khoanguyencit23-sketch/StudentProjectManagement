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
    [InlineData(nameof(TasksController.AddFeedback))]
    public void SupervisorOnlyActions_ShouldRequireLecturer(string actionName)
    {
        var authorization = GetAction(actionName).GetCustomAttribute<AuthorizeAttribute>();
        Assert.NotNull(authorization);
        Assert.Equal("Lecturer", authorization.Roles);
    }

    [Theory]
    [InlineData(nameof(TasksController.Update))]
    [InlineData(nameof(TasksController.Reassign))]
    [InlineData(nameof(TasksController.MarkUncomplete))]
    [InlineData(nameof(TasksController.Unblock))]
    [InlineData(nameof(TasksController.GetMembersProgress))]
    [InlineData(nameof(TasksController.GetContributions))]
    public void GroupLeaderOrSupervisorActions_ShouldAllowStudentAndLecturer(string actionName)
    {
        var authorization = GetAction(actionName).GetCustomAttribute<AuthorizeAttribute>();
        Assert.NotNull(authorization);
        Assert.Equal("Lecturer,Student", authorization.Roles);
    }

    [Theory]
    [InlineData(nameof(TasksController.Create))]
    [InlineData(nameof(TasksController.Select))]
    [InlineData(nameof(TasksController.UpdateProgress))]
    [InlineData(nameof(TasksController.CompleteTask))]
    [InlineData(nameof(TasksController.ReplyFeedback))]
    [InlineData(nameof(TasksController.GetMyContribution))]
    public void StudentActions_ShouldRequireStudentRole(string actionName)
    {
        var authorization = GetAction(actionName).GetCustomAttribute<AuthorizeAttribute>();
        Assert.NotNull(authorization);
        Assert.Equal("Student", authorization.Roles);
    }

    [Theory]
    [InlineData(nameof(TasksController.GetFeedback))]
    [InlineData(nameof(TasksController.GetTasks))]
    [InlineData(nameof(TasksController.GetProgress))]
    [InlineData(nameof(TasksController.GetHistory))]
    [InlineData(nameof(TasksController.GetOverdueTasks))]
    public void ReadActions_ShouldInheritApprovedAccountPolicy(string actionName)
    {
        var method = GetAction(actionName);
        Assert.Null(method.GetCustomAttribute<AllowAnonymousAttribute>());
        Assert.Null(method.GetCustomAttribute<AuthorizeAttribute>());
    }

    private static MethodInfo GetAction(string name) => typeof(TasksController).GetMethod(name)
        ?? throw new InvalidOperationException($"TasksController action '{name}' was not found.");
}
