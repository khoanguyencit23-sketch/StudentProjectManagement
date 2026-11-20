using System.Reflection;
using Microsoft.AspNetCore.Authorization;
using StudentProjectManagement.Controller;

namespace StudentProjectManagement.UnitTests.Grading;

public sealed class GradingControllerAuthorizationTests
{
    [Fact]
    public void Controller_ShouldRequireApprovedAccount_ForAllActions()
    {
        var authorization = typeof(GradingController).GetCustomAttribute<AuthorizeAttribute>();

        Assert.NotNull(authorization);
        Assert.Equal("ApprovedAccount", authorization.Policy);
    }

    [Theory]
    [InlineData(nameof(GradingController.CreateCriteria))]
    [InlineData(nameof(GradingController.UpdateCriteria))]
    [InlineData(nameof(GradingController.DeleteCriteria))]
    [InlineData(nameof(GradingController.GetGradesByTopic))]
    [InlineData(nameof(GradingController.GetGradeByRegistration))]
    public void ManagementAndCouncilReadActions_ShouldRequireLecturerOrAdmin(string actionName)
    {
        var authorization = GetAction(actionName).GetCustomAttribute<AuthorizeAttribute>();

        Assert.NotNull(authorization);
        Assert.Equal("Lecturer,Admin", authorization.Roles);
    }

    [Theory]
    [InlineData(nameof(GradingController.CreateGrade))]
    [InlineData(nameof(GradingController.UpdateGrade))]
    [InlineData(nameof(GradingController.DeleteGrade))]
    [InlineData(nameof(GradingController.GetMyGradesByTopic))]
    public void EvaluatorActions_ShouldRequireLecturerOnly(string actionName)
    {
        var authorization = GetAction(actionName).GetCustomAttribute<AuthorizeAttribute>();

        Assert.NotNull(authorization);
        Assert.Equal("Lecturer", authorization.Roles);
    }

    [Fact]
    public void LockGrade_ShouldRequireAdmin()
    {
        var authorization = GetAction(nameof(GradingController.LockGrade)).GetCustomAttribute<AuthorizeAttribute>();

        Assert.NotNull(authorization);
        Assert.Equal("Admin", authorization.Roles);
    }

    [Theory]
    [InlineData(nameof(GradingController.GetCriteria))]
    [InlineData(nameof(GradingController.GetFinalGradeByRegistration))]
    public void ReadActions_ShouldInheritApprovedAccountPolicy(string actionName)
    {
        var method = GetAction(actionName);

        Assert.Null(method.GetCustomAttribute<AllowAnonymousAttribute>());
        Assert.Null(method.GetCustomAttribute<AuthorizeAttribute>());
    }

    private static MethodInfo GetAction(string name)
    {
        return typeof(GradingController).GetMethod(name)
            ?? throw new InvalidOperationException($"GradingController action '{name}' was not found.");
    }
}
