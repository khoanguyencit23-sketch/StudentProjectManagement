using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;
using Moq;
using StudentProjectManagement.Services.Interfaces;
using StudentProjectManagement.DTOs.Topics;
using StudentProjectManagement.Models;
using StudentProjectManagement.Data;
using StudentProjectManagement.Services;

namespace StudentProjectManagement.UnitTests.Topics;

public sealed class TopicServiceTests
{
    private static ApplicationDbContext CreateDbContext(ICurrentUserService currentUserService)
    {
        var options = new DbContextOptionsBuilder<ApplicationDbContext>()
            .UseInMemoryDatabase(databaseName: Guid.NewGuid().ToString())
            .ConfigureWarnings(w => w.Ignore(InMemoryEventId.TransactionIgnoredWarning))
            .Options;

        return new ApplicationDbContext(options, currentUserService);
    }

    [Fact]
    public async Task CreateTopicAsync_ShouldSucceed_WhenValidRequest()
    {
        // Arrange
        var supervisorId = Guid.NewGuid();
        var mockUserService = new Mock<ICurrentUserService>();
        mockUserService.Setup(s => s.UserId).Returns(supervisorId);
        mockUserService.Setup(s => s.Role).Returns("Lecturer");

        await using var context = CreateDbContext(mockUserService.Object);

        var lecturerRole = new Role { Name = nameof(UserRole.Lecturer) };
        var supervisorUser = new User
        {
            Id = supervisorId,
            FullName = "Dr. Lecturer",
            Email = "lecturer@spm.local"
        };
        supervisorUser.UserRoles.Add(new UserRoleAssignment
        {
            UserId = supervisorId,
            RoleId = lecturerRole.Id,
            User = supervisorUser,
            Role = lecturerRole
        });
        context.Roles.Add(lecturerRole);
        context.Users.Add(supervisorUser);
        await context.SaveChangesAsync();

        var category = new Category { Name = "Artificial Intelligence" };
        context.Categories.Add(category);
        await context.SaveChangesAsync();

        var service = new TopicService(context, mockUserService.Object);
        var request = new CreateTopicRequest
        {
            Title = "AI-Driven Smart City Platform",
            Description = "A comprehensive smart city traffic optimization system using AI.",
            Major = "Computer Science",
            Domain = "Artificial Intelligence",
            MaxSlots = 3,
            SupervisorId = supervisorId,
            CategoryIds = new List<Guid> { category.Id }
        };

        // Act
        var result = await service.CreateTopicAsync(request);

        // Assert
        Assert.NotNull(result);
        Assert.Equal("AI-Driven Smart City Platform", result.Title);
        Assert.Equal(supervisorId, result.SupervisorId);
        Assert.Equal(0, result.CurrentSlots);
        Assert.Equal(3, result.MaxSlots);
        Assert.Equal(3, result.RemainingSlots);
        Assert.Equal(TopicStatus.OpenForRegistration, result.Status);

        var savedTopic = await context.Topics.FirstOrDefaultAsync(t => t.Id == result.Id);
        Assert.NotNull(savedTopic);
        Assert.Equal(TopicStatus.OpenForRegistration, savedTopic.Status);
        Assert.Equal(0, savedTopic.CurrentSlots);
    }

    [Fact]
    public async Task UpdateTopicAsync_ShouldThrowUnauthorizedAccessException_WhenUserIsNotOwnerNorAdmin()
    {
        // Arrange
        var ownerId = Guid.NewGuid();
        var nonOwnerId = Guid.NewGuid();

        var mockUserService = new Mock<ICurrentUserService>();
        mockUserService.Setup(s => s.UserId).Returns(nonOwnerId);
        mockUserService.Setup(s => s.Role).Returns("Lecturer");

        await using var context = CreateDbContext(mockUserService.Object);

        var ownerUser = new User
        {
            Id = ownerId,
            FullName = "Owner Lecturer",
            Email = "owner@spm.local"
        };
        context.Users.Add(ownerUser);

        var topic = new Topic
        {
            Id = Guid.NewGuid(),
            Title = "Original Topic Title",
            Description = "Original Description",
            Major = "Software Engineering",
            Domain = "Web Development",
            MaxSlots = 2,
            CurrentSlots = 0,
            Status = TopicStatus.OpenForRegistration,
            SupervisorId = ownerId
        };
        context.Topics.Add(topic);
        await context.SaveChangesAsync();

        var service = new TopicService(context, mockUserService.Object);
        var updateRequest = new UpdateTopicRequest
        {
            Title = "Updated Topic Title",
            Description = "Updated Description",
            Major = "Software Engineering",
            Domain = "Cloud Computing",
            MaxSlots = 3
        };

        // Act & Assert
        await Assert.ThrowsAsync<UnauthorizedAccessException>(() =>
            service.UpdateTopicAsync(topic.Id, updateRequest));
    }

    [Fact]
    public async Task DeleteTopicAsync_ShouldThrowInvalidOperationException_WhenCurrentSlotsGreaterThanZero()
    {
        // Arrange
        var ownerId = Guid.NewGuid();
        var mockUserService = new Mock<ICurrentUserService>();
        mockUserService.Setup(s => s.UserId).Returns(ownerId);
        mockUserService.Setup(s => s.Role).Returns("Lecturer");

        await using var context = CreateDbContext(mockUserService.Object);

        var ownerUser = new User
        {
            Id = ownerId,
            FullName = "Owner Lecturer",
            Email = "owner@spm.local"
        };
        context.Users.Add(ownerUser);

        var topic = new Topic
        {
            Id = Guid.NewGuid(),
            Title = "Blockchain Voting System",
            Description = "Secure e-voting platform",
            Major = "Information Assurance",
            Domain = "Blockchain",
            MaxSlots = 2,
            CurrentSlots = 1, // Has student assigned
            Status = TopicStatus.OpenForRegistration,
            SupervisorId = ownerId
        };
        context.Topics.Add(topic);
        await context.SaveChangesAsync();

        var service = new TopicService(context, mockUserService.Object);

        // Act & Assert
        await Assert.ThrowsAsync<InvalidOperationException>(() =>
            service.DeleteTopicAsync(topic.Id));
    }

    [Fact]
    public async Task ApplyTopicAsync_ShouldThrowInvalidOperationException_WhenTopicSlotsAreFull()
    {
        // Arrange
        var supervisorId = Guid.NewGuid();
        var studentId = Guid.NewGuid();

        var mockUserService = new Mock<ICurrentUserService>();
        mockUserService.Setup(s => s.UserId).Returns(studentId);
        mockUserService.Setup(s => s.Role).Returns("Student");

        await using var context = CreateDbContext(mockUserService.Object);

        var supervisorUser = new User
        {
            Id = supervisorId,
            FullName = "Supervisor Lecturer",
            Email = "supervisor@spm.local"
        };
        var studentUser = new User
        {
            Id = studentId,
            FullName = "Student One",
            Email = "student1@spm.local"
        };
        context.Users.AddRange(supervisorUser, studentUser);

        var topic = new Topic
        {
            Id = Guid.NewGuid(),
            Title = "Full Topic",
            Description = "Description",
            Major = "CS",
            Domain = "Cloud",
            MaxSlots = 2,
            CurrentSlots = 2, // Full slots
            Status = TopicStatus.OpenForRegistration,
            SupervisorId = supervisorId
        };
        context.Topics.Add(topic);
        await context.SaveChangesAsync();

        var service = new TopicService(context, mockUserService.Object);
        var request = new ApplyTopicRequest
        {
            ProposalUrl = "https://example.com/proposals/student1.pdf"
        };

        // Act & Assert
        await Assert.ThrowsAsync<InvalidOperationException>(() =>
            service.ApplyTopicAsync(topic.Id, request));
    }

    [Fact]
    public async Task ReviewRegistrationAsync_ShouldIncrementSlotsAndAssignTopic_WhenApprovedAndReachingMaxSlots()
    {
        // Arrange
        var supervisorId = Guid.NewGuid();
        var studentId = Guid.NewGuid();
        var otherTopicId = Guid.NewGuid();

        var mockUserService = new Mock<ICurrentUserService>();
        mockUserService.Setup(s => s.UserId).Returns(supervisorId);
        mockUserService.Setup(s => s.Role).Returns("Admin");

        await using var context = CreateDbContext(mockUserService.Object);

        var supervisorUser = new User
        {
            Id = supervisorId,
            FullName = "Supervisor Lecturer",
            Email = "supervisor@spm.local"
        };
        var studentUser = new User
        {
            Id = studentId,
            FullName = "Student One",
            Email = "student1@spm.local"
        };
        context.Users.AddRange(supervisorUser, studentUser);

        var topic = new Topic
        {
            Id = Guid.NewGuid(),
            Title = "High Performance Computing",
            Description = "HPC workflows",
            Major = "Computer Science",
            Domain = "Systems",
            MaxSlots = 1,
            CurrentSlots = 0,
            Status = TopicStatus.OpenForRegistration,
            SupervisorId = supervisorId
        };
        context.Topics.Add(topic);

        var registration = new TopicRegistration
        {
            Id = Guid.NewGuid(),
            TopicId = topic.Id,
            StudentId = studentId,
            ProposalUrl = "https://example.com/proposals/prop1.pdf",
            Status = RegistrationStatus.Pending
        };
        context.TopicRegistrations.Add(registration);

        // Also add another pending registration for the same student on another topic
        var otherTopic = new Topic
        {
            Id = otherTopicId,
            Title = "Other Topic",
            Description = "Other Description",
            Major = "Computer Science",
            Domain = "Systems",
            MaxSlots = 2,
            CurrentSlots = 0,
            Status = TopicStatus.OpenForRegistration,
            SupervisorId = supervisorId
        };
        context.Topics.Add(otherTopic);

        var otherPendingRegistration = new TopicRegistration
        {
            Id = Guid.NewGuid(),
            TopicId = otherTopicId,
            StudentId = studentId,
            ProposalUrl = "https://example.com/proposals/prop2.pdf",
            Status = RegistrationStatus.Pending
        };
        context.TopicRegistrations.Add(otherPendingRegistration);

        await context.SaveChangesAsync();

        var service = new TopicService(context, mockUserService.Object);
        var reviewRequest = new ReviewRegistrationRequest
        {
            Status = RegistrationStatus.Approved,
            ReviewNotes = "Proposal accepted."
        };

        // Act
        var result = await service.ReviewRegistrationAsync(topic.Id, registration.Id, reviewRequest);

        // Assert
        Assert.NotNull(result);
        Assert.Equal(RegistrationStatus.Approved, result.Status);
        Assert.Equal("Proposal accepted.", result.ReviewNotes);

        var updatedTopic = await context.Topics.FindAsync(topic.Id);
        Assert.NotNull(updatedTopic);
        Assert.Equal(1, updatedTopic.CurrentSlots);
        Assert.Equal(TopicStatus.Assigned, updatedTopic.Status);

        var updatedOtherRegistration = await context.TopicRegistrations.FindAsync(otherPendingRegistration.Id);
        Assert.NotNull(updatedOtherRegistration);
        Assert.Equal(RegistrationStatus.Rejected, updatedOtherRegistration.Status);
        Assert.Contains("System: Automatically rejected", updatedOtherRegistration.ReviewNotes);
    }
}
