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
    public async Task UpdateTopicAsync_ShouldReassignSupervisor_AndPreserveProgressHistoryAndFeedback()
    {
        var adminId = Guid.NewGuid();
        var oldSupervisorId = Guid.NewGuid();
        var newSupervisorId = Guid.NewGuid();
        var current = new Mock<ICurrentUserService>();
        current.Setup(x => x.UserId).Returns(adminId);
        current.Setup(x => x.Role).Returns("Admin");
        await using var context = CreateDbContext(current.Object);

        var adminRole = new Role { Name = "Admin" };
        var lecturerRole = new Role { Name = "Lecturer" };
        var admin = new User { Id = adminId, FullName = "Admin", Email = "admin@example.test" };
        var oldSupervisor = new User { Id = oldSupervisorId, FullName = "Old Supervisor", Email = "old@example.test" };
        var newSupervisor = new User { Id = newSupervisorId, FullName = "New Supervisor", Email = "new@example.test" };
        admin.UserRoles.Add(new UserRoleAssignment { UserId = adminId, RoleId = adminRole.Id, User = admin, Role = adminRole });
        oldSupervisor.UserRoles.Add(new UserRoleAssignment { UserId = oldSupervisorId, RoleId = lecturerRole.Id, User = oldSupervisor, Role = lecturerRole });
        newSupervisor.UserRoles.Add(new UserRoleAssignment { UserId = newSupervisorId, RoleId = lecturerRole.Id, User = newSupervisor, Role = lecturerRole });
        context.Roles.AddRange(adminRole, lecturerRole);
        context.Users.AddRange(admin, oldSupervisor, newSupervisor);

        var topic = new Topic
        {
            Title = "Existing Topic", Description = "Description", Major = "CS", Domain = "AI",
            MaxSlots = 3, SupervisorId = oldSupervisorId
        };
        var milestone = new Milestone
        {
            Topic = topic, TopicId = topic.Id, Type = MilestoneType.Proposal,
            Title = "Proposal", Deadline = DateTimeOffset.UtcNow.AddDays(10)
        };
        var task = new ProjectTask
        {
            Milestone = milestone, MilestoneId = milestone.Id, Title = "Existing task",
            Deadline = DateTimeOffset.UtcNow.AddDays(5)
        };
        var history = new ProgressHistory
        {
            Task = task, TaskId = task.Id, ActorId = oldSupervisorId, Action = "TaskCreated", NewValue = "kept"
        };
        var feedback = new TaskFeedback
        {
            Task = task, TaskId = task.Id, AuthorId = oldSupervisorId, Content = "Existing feedback"
        };
        context.Topics.Add(topic);
        context.Milestones.Add(milestone);
        context.ProjectTasks.Add(task);
        context.ProgressHistories.Add(history);
        context.TaskFeedbacks.Add(feedback);
        await context.SaveChangesAsync();

        var service = new TopicService(context, current.Object);
        await service.UpdateTopicAsync(topic.Id, new UpdateTopicRequest
        {
            Title = topic.Title, Description = topic.Description, Major = topic.Major, Domain = topic.Domain,
            MaxSlots = topic.MaxSlots, SupervisorId = newSupervisorId
        });

        var persistedTopic = await context.Topics.AsNoTracking().SingleAsync(x => x.Id == topic.Id);
        Assert.Equal(newSupervisorId, persistedTopic.SupervisorId);
        Assert.Equal(1, await context.Milestones.CountAsync(x => x.TopicId == topic.Id));
        Assert.Equal(1, await context.ProjectTasks.CountAsync(x => x.MilestoneId == milestone.Id));
        Assert.Equal("kept", await context.ProgressHistories.Where(x => x.TaskId == task.Id).Select(x => x.NewValue).SingleAsync());
        Assert.Equal("Existing feedback", await context.TaskFeedbacks.Where(x => x.TaskId == task.Id).Select(x => x.Content).SingleAsync());
        Assert.Equal(1, await context.AuditLogs.CountAsync(x => x.EntityId == topic.Id && x.Action == "TOPIC_SUPERVISOR_REASSIGNED"));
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
