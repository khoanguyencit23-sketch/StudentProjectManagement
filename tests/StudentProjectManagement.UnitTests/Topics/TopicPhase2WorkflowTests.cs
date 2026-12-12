using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;
using Moq;
using StudentProjectManagement.Data;
using StudentProjectManagement.DTOs.Topics;
using StudentProjectManagement.Models;
using StudentProjectManagement.Services;
using StudentProjectManagement.Services.Interfaces;

namespace StudentProjectManagement.UnitTests.Topics;

public sealed class TopicPhase2WorkflowTests
{
    private static ApplicationDbContext CreateDb(ICurrentUserService currentUser)
    {
        var options = new DbContextOptionsBuilder<ApplicationDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .ConfigureWarnings(w => w.Ignore(InMemoryEventId.TransactionIgnoredWarning))
            .Options;
        return new ApplicationDbContext(options, currentUser);
    }

    [Fact]
    public void RequiresProposalReviewWorkflowForRegistration_ShouldDistinguishProposalTypesAndPublicationStates()
    {
        var studentProposal = new Topic
        {
            IsStudentProposal = true,
            Status = TopicStatus.Assigned
        };
        var pendingLecturerProposal = new Topic
        {
            IsLecturerProposal = true,
            Status = TopicStatus.PendingApproval
        };
        var publishedLecturerProposal = new Topic
        {
            IsLecturerProposal = true,
            Status = TopicStatus.Published
        };
        var closedLecturerProposal = new Topic
        {
            IsLecturerProposal = true,
            Status = TopicStatus.Closed
        };
        var officialTopic = new Topic
        {
            Status = TopicStatus.Published
        };

        Assert.True(studentProposal.RequiresProposalReviewWorkflowForRegistration());
        Assert.True(pendingLecturerProposal.RequiresProposalReviewWorkflowForRegistration());
        Assert.False(publishedLecturerProposal.RequiresProposalReviewWorkflowForRegistration());
        Assert.False(closedLecturerProposal.RequiresProposalReviewWorkflowForRegistration());
        Assert.False(officialTopic.RequiresProposalReviewWorkflowForRegistration());
    }

    [Fact]
    public async Task GetTopicsAsync_ShouldShowPublishedLecturerProposalsButKeepStudentProposalsPrivate()
    {
        var currentUser = new Mock<ICurrentUserService>();
        await using var db = CreateDb(currentUser.Object);
        var lecturerId = Guid.NewGuid();
        db.Users.Add(new User { Id = lecturerId, FullName = "Lecturer", Email = "lecturer@eiu.edu.vn" });
        var lecturerProposal = new Topic
        {
            Title = "Lecturer Proposal", Description = "Published lecturer proposal", Major = "CS", Domain = "AI",
            SupervisorId = lecturerId, ProposedByLecturerId = lecturerId, IsLecturerProposal = true,
            Status = TopicStatus.Published, MaxSlots = 2
        };
        var studentProposal = new Topic
        {
            Title = "Student Proposal", Description = "Approved student proposal", Major = "CS", Domain = "AI",
            SupervisorId = lecturerId, IsStudentProposal = true, Status = TopicStatus.Assigned, MaxSlots = 1,
            CurrentSlots = 1
        };
        db.Topics.AddRange(lecturerProposal, studentProposal);
        await db.SaveChangesAsync();

        var service = new TopicService(db, currentUser.Object);
        var page = await service.GetTopicsAsync(new TopicFilterRequest { PageIndex = 1, PageSize = 50 });

        Assert.Contains(page.Items, x => x.Id == lecturerProposal.Id);
        Assert.DoesNotContain(page.Items, x => x.Id == studentProposal.Id);
    }

    [Fact]
    public async Task GetTopicByIdAsync_ShouldAllowGroupMemberButDenyOutsiderForApprovedStudentProposal()
    {
        var outsiderId = Guid.NewGuid();
        var leaderId = Guid.NewGuid();
        var supervisorId = Guid.NewGuid();
        var currentUser = new Mock<ICurrentUserService>();
        currentUser.Setup(x => x.UserId).Returns(outsiderId);
        currentUser.Setup(x => x.Role).Returns("Student");
        await using var db = CreateDb(currentUser.Object);
        db.Users.AddRange(
            new User { Id = outsiderId, FullName = "Outsider", Email = "outsider@eiu.edu.vn" },
            new User { Id = leaderId, FullName = "Leader", Email = "leader@eiu.edu.vn" },
            new User { Id = supervisorId, FullName = "Supervisor", Email = "supervisor@eiu.edu.vn" });
        var group = new StudentGroup { Name = "Team A", LeaderId = leaderId };
        group.Members.Add(new GroupMember { StudentId = leaderId, Role = GroupMemberRole.Leader });
        db.StudentGroups.Add(group);
        var proposal = new Topic
        {
            Title = "Private Group Proposal", Description = "Details", Major = "CS", Domain = "AI",
            SupervisorId = supervisorId, IsStudentProposal = true, ProposedByGroupId = group.Id,
            ProposedByStudentId = leaderId, Status = TopicStatus.Assigned, MaxSlots = 1, CurrentSlots = 1
        };
        db.Topics.Add(proposal);
        await db.SaveChangesAsync();

        var service = new TopicService(db, currentUser.Object);
        await Assert.ThrowsAsync<UnauthorizedAccessException>(() => service.GetTopicByIdAsync(proposal.Id));

        currentUser.Setup(x => x.UserId).Returns(leaderId);
        var result = await service.GetTopicByIdAsync(proposal.Id);
        Assert.Equal(proposal.Id, result.Id);
    }

    [Fact]
    public async Task ProposeLecturerTopicAsync_ShouldCreatePendingProposalForAdminReview()
    {
        var lecturerId = Guid.NewGuid();
        var currentUser = new Mock<ICurrentUserService>();
        currentUser.Setup(x => x.UserId).Returns(lecturerId);
        currentUser.Setup(x => x.Role).Returns("Lecturer");
        await using var db = CreateDb(currentUser.Object);
        db.Users.Add(new User { Id = lecturerId, FullName = "Lecturer", Email = "lecturer@eiu.edu.vn" });
        var category = new Category { Name = "Artificial Intelligence" };
        db.Categories.Add(category);
        await db.SaveChangesAsync();

        var service = new TopicService(db, currentUser.Object);
        var result = await service.ProposeLecturerTopicAsync(new ProposeLecturerTopicRequest
        {
            Title = "Lecturer Proposed Topic", Description = "Topic proposal", Major = "Computer Science",
            Domain = "Artificial Intelligence", MaxSlots = 2, ProposalUrl = "https://example.test/proposal",
            CategoryIds = new List<Guid> { category.Id }
        });

        Assert.True(result.IsLecturerProposal);
        Assert.Equal(TopicStatus.PendingApproval, result.Status);
        Assert.Equal(lecturerId, result.ProposedByLecturerId);
        Assert.Equal(2, result.MaxSlots);
    }

    [Fact]
    public async Task UpdateCategoryAsync_ShouldNotDeactivateTheLastActiveCategoryOnATopic()
    {
        var adminId = Guid.NewGuid();
        var currentUser = new Mock<ICurrentUserService>();
        currentUser.Setup(x => x.UserId).Returns(adminId);
        currentUser.Setup(x => x.Role).Returns("Admin");
        await using var db = CreateDb(currentUser.Object);
        var category = new Category { Name = "Web Development" };
        var topic = new Topic
        {
            Title = "Topic", Description = "Description", Major = "CS", Domain = "Web",
            SupervisorId = Guid.NewGuid(), MaxSlots = 1, Status = TopicStatus.Published
        };
        db.Categories.Add(category);
        db.Topics.Add(topic);
        db.TopicCategories.Add(new TopicCategory { TopicId = topic.Id, CategoryId = category.Id, Topic = topic, Category = category });
        await db.SaveChangesAsync();

        var service = new TopicService(db, currentUser.Object);
        await Assert.ThrowsAsync<InvalidOperationException>(() => service.UpdateCategoryAsync(category.Id,
            new UpdateCategoryRequest { Name = category.Name, IsActive = false }));
        Assert.True((await db.Categories.SingleAsync(x => x.Id == category.Id)).IsActive);
    }
    [Fact]
    public async Task LecturerProposal_ShouldNotBeUpdatedOrDeletedThroughOfficialTopicEndpoints()
    {
        var lecturerId = Guid.NewGuid();
        var currentUser = new Mock<ICurrentUserService>();
        currentUser.Setup(x => x.UserId).Returns(lecturerId);
        currentUser.Setup(x => x.Role).Returns("Lecturer");
        await using var db = CreateDb(currentUser.Object);
        db.Users.Add(new User
        {
            Id = lecturerId,
            FullName = "Lecturer",
            Email = "lecturer@eiu.edu.vn"
        });
        var proposal = new Topic
        {
            Title = "Pending Proposal", Description = "Awaiting admin review", Major = "CS", Domain = "AI",
            SupervisorId = lecturerId, ProposedByLecturerId = lecturerId, IsLecturerProposal = true,
            Status = TopicStatus.PendingApproval, MaxSlots = 1
        };
        db.Topics.Add(proposal);
        await db.SaveChangesAsync();

        var service = new TopicService(db, currentUser.Object);
        await Assert.ThrowsAsync<InvalidOperationException>(() => service.UpdateTopicAsync(proposal.Id,
            new UpdateTopicRequest
            {
                Title = "Bypass Review", Description = "Must stay in the proposal workflow", Major = "CS",
                Domain = "AI", MaxSlots = 1
            }));
        await Assert.ThrowsAsync<InvalidOperationException>(() => service.DeleteTopicAsync(proposal.Id));

        var unchanged = await db.Topics.SingleAsync(x => x.Id == proposal.Id);
        Assert.Equal("Pending Proposal", unchanged.Title);
        Assert.Equal(TopicStatus.PendingApproval, unchanged.Status);
    }

}
