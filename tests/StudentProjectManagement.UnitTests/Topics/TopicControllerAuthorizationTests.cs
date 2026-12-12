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

    [Fact]
    public void OfficialTopicCreation_ShouldBeAdminOnly()
    {
        var authorization = GetAction(nameof(TopicController.Create)).GetCustomAttribute<AuthorizeAttribute>();
        Assert.NotNull(authorization);
        Assert.Equal("Admin", authorization.Roles);
    }

    [Theory]
    [InlineData(nameof(TopicController.Update))]
    [InlineData(nameof(TopicController.Delete))]
    public void OfficialTopicModification_ShouldBeAdminOnly(string actionName)
    {
        var authorization = GetAction(actionName).GetCustomAttribute<AuthorizeAttribute>();

        Assert.NotNull(authorization);
        Assert.Equal("Admin", authorization.Roles);
        Assert.Null(authorization.Policy);
    }

    [Theory]
    [InlineData(nameof(TopicController.GetAllApplications))]
    [InlineData(nameof(TopicController.GetRegistrations))]
    public void RegistrationReadActions_ShouldAllowLecturerAndAdmin(string actionName)
    {
        var authorization = GetAction(actionName).GetCustomAttribute<AuthorizeAttribute>();

        Assert.NotNull(authorization);
        Assert.Equal("Lecturer,Admin", authorization.Roles);
        Assert.Null(authorization.Policy);
    }

    [Fact]
    public void ReviewRegistration_ShouldBeAdminOnly()
    {
        var authorization = GetAction(nameof(TopicController.ReviewRegistration)).GetCustomAttribute<AuthorizeAttribute>();

        Assert.NotNull(authorization);
        Assert.Equal("Admin", authorization.Roles);
        Assert.Null(authorization.Policy);
    }

    [Theory]
    [InlineData(nameof(TopicController.Apply))]
    [InlineData(nameof(TopicController.Propose))]
    [InlineData(nameof(TopicController.GetMyApplications))]
    [InlineData(nameof(TopicController.GetMyStudentProposals))]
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

    [Fact]
    public void LecturerProposalAndSupervisedTopicActions_ShouldBeLecturerOnly()
    {
        foreach (var actionName in new[] { nameof(TopicController.ProposeAsLecturer), nameof(TopicController.GetMyLecturerProposals), nameof(TopicController.GetMySupervisedTopics) })
        {
            var authorization = GetAction(actionName).GetCustomAttribute<AuthorizeAttribute>();
            Assert.NotNull(authorization);
            Assert.Equal("Lecturer", authorization.Roles);
        }
    }

    [Theory]
    [InlineData(nameof(TopicController.GetPendingProposals))]
    [InlineData(nameof(TopicController.GetAllCategories))]
    [InlineData(nameof(TopicController.ReviewProposal))]
    [InlineData(nameof(TopicController.CreateCategory))]
    [InlineData(nameof(TopicController.UpdateCategory))]
    public void ProposalReviewAndCategoryManagement_ShouldBeAdminOnly(string actionName)
    {
        var authorization = GetAction(actionName).GetCustomAttribute<AuthorizeAttribute>();
        Assert.NotNull(authorization);
        Assert.Equal("Admin", authorization.Roles);
    }

    private static MethodInfo GetAction(string name)
    {
        return typeof(TopicController).GetMethod(name)
            ?? throw new InvalidOperationException($"TopicController action '{name}' was not found.");
    }
}
