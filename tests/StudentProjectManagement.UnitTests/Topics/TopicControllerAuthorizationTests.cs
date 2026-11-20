using System.Reflection;
using Microsoft.AspNetCore.Authorization;
using StudentProjectManagement.Controller;

namespace StudentProjectManagement.UnitTests.Topics;

public sealed class TopicControllerAuthorizationTests
{
    [Fact]
    public void Controller_ShouldRequireApprovedAccount_ForProtectedActions()
    {
        var authorization = typeof(TopicController).GetCustomAttribute<AuthorizeAttribute>();

        Assert.NotNull(authorization);
        Assert.Equal("ApprovedAccount", authorization.Policy);
    }

    [Fact]
    public void GetCategories_ShouldRemainPublicBecauseItReturnsOnlyReferenceData()
    {
        var method = GetAction(nameof(TopicController.GetCategories));

        Assert.NotNull(method.GetCustomAttribute<AllowAnonymousAttribute>());
    }

    [Theory]
    [InlineData(nameof(TopicController.Create))]
    [InlineData(nameof(TopicController.Update))]
    [InlineData(nameof(TopicController.Delete))]
    [InlineData(nameof(TopicController.ReviewRegistration))]
    [InlineData(nameof(TopicController.UpdateCategoryStatus))]
    public void AdministrativeTopicActions_ShouldRestrictToAdmins(string actionName)
    {
        var authorization = GetAction(actionName).GetCustomAttribute<AuthorizeAttribute>();

        Assert.NotNull(authorization);
        Assert.Equal("Admin", authorization.Roles);
        Assert.Null(authorization.Policy);
    }

    [Theory]
    [InlineData(nameof(TopicController.GetAllApplications))]
    [InlineData(nameof(TopicController.GetRegistrations))]
    public void LecturerReadActions_ShouldAllowLecturersAndAdmins(string actionName)
    {
        var authorization = GetAction(actionName).GetCustomAttribute<AuthorizeAttribute>();

        Assert.NotNull(authorization);
        Assert.Equal("Lecturer,Admin", authorization.Roles);
        Assert.Null(authorization.Policy);
    }

    [Theory]
    [InlineData(nameof(TopicController.Apply))]
    [InlineData(nameof(TopicController.Propose))]
    [InlineData(nameof(TopicController.GetMyApplications))]
    public void StudentActions_ShouldRestrictRole(string actionName)
    {
        var authorization = GetAction(actionName).GetCustomAttribute<AuthorizeAttribute>();

        Assert.NotNull(authorization);
        Assert.Equal("Student", authorization.Roles);
        Assert.Null(authorization.Policy);
    }

    [Theory]
    [InlineData(nameof(TopicController.GetTopics))]
    [InlineData(nameof(TopicController.GetTopicById))]
    [InlineData(nameof(TopicController.GetSupervisors))]
    public void SharedReadActions_ShouldInheritApprovedAccountPolicy(string actionName)
    {
        var method = GetAction(actionName);

        Assert.Null(method.GetCustomAttribute<AllowAnonymousAttribute>());
        Assert.Null(method.GetCustomAttribute<AuthorizeAttribute>());
    }

    private static MethodInfo GetAction(string name)
    {
        return typeof(TopicController).GetMethod(name)
            ?? throw new InvalidOperationException($"TopicController action '{name}' was not found.");
    }
}
