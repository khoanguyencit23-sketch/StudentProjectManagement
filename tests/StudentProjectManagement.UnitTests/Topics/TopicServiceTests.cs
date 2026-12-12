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
    public async Task GetMySupervisedTopicsAsync_ShouldReturnOnlyCurrentLecturersTopicsIncludingClosedTopics()
    {
        var lecturerId = Guid.NewGuid();
        var anotherLecturerId = Guid.NewGuid();
        var mockUserService = new Mock<ICurrentUserService>();
        mockUserService.Setup(service => service.UserId).Returns(lecturerId);
        mockUserService.Setup(service => service.Role).Returns("Lecturer");

        await using var context = CreateDbContext(mockUserService.Object);
        // Topic.Supervisor is a required relationship and User has a global soft-delete
        // query filter. Seed both lecturers so the InMemory provider can materialize the
        // included Supervisor navigation just as it does with valid production data.
        context.Users.AddRange(
            new User
            {
                Id = lecturerId,
                FullName = "Current Lecturer",
                Email = "current.lecturer@spm.local",
                NormalizedEmail = "CURRENT.LECTURER@SPM.LOCAL"
            },
            new User
            {
                Id = anotherLecturerId,
                FullName = "Another Lecturer",
                Email = "another.lecturer@spm.local",
                NormalizedEmail = "ANOTHER.LECTURER@SPM.LOCAL"
            });
        context.Topics.AddRange(
            new Topic
            {
                Id = Guid.NewGuid(),
                Title = "Closed supervised topic",
                Description = "Registration is closed but project is still active.",
                Major = "Computer Science",
                Domain = "Software Engineering",
                MaxSlots = 3,
                CurrentSlots = 3,
                Status = TopicStatus.Closed,
                SupervisorId = lecturerId
            },
            new Topic
            {
                Id = Guid.NewGuid(),
                Title = "Another lecturer topic",
                Description = "Must not be visible in this lecturer scoped list.",
                Major = "Computer Science",
                Domain = "Software Engineering",
                MaxSlots = 3,
                CurrentSlots = 0,
                Status = TopicStatus.Published,
                SupervisorId = anotherLecturerId
            },
            new Topic
            {
                Id = Guid.NewGuid(),
                Title = "Pending lecturer proposal",
                Description = "A draft proposal is not ready for project milestone management.",
                Major = "Computer Science",
                Domain = "Software Engineering",
                MaxSlots = 3,
                CurrentSlots = 0,
                Status = TopicStatus.PendingApproval,
                SupervisorId = lecturerId
            });
        await context.SaveChangesAsync();

        var service = new TopicService(context, mockUserService.Object);
        var result = await service.GetMySupervisedTopicsAsync();

        var topic = Assert.Single(result);
        Assert.Equal("Closed supervised topic", topic.Title);
        Assert.Equal(TopicStatus.Closed, topic.Status);
        Assert.Equal(lecturerId, topic.SupervisorId);
    }

    [Fact]
    public async Task GetMySupervisedTopicsAsync_ShouldRejectNonLecturerAccounts()
    {
        var mockUserService = new Mock<ICurrentUserService>();
        mockUserService.Setup(service => service.UserId).Returns(Guid.NewGuid());
        mockUserService.Setup(service => service.Role).Returns("Student");

        await using var context = CreateDbContext(mockUserService.Object);
        var service = new TopicService(context, mockUserService.Object);

        await Assert.ThrowsAsync<UnauthorizedAccessException>(() => service.GetMySupervisedTopicsAsync());
    }

    [Fact]
    public async Task CreateTopicAsync_ShouldSucceed_WhenValidRequest()
    {
        // Arrange
        var supervisorId = Guid.NewGuid();
        var adminId = Guid.NewGuid();
        var mockUserService = new Mock<ICurrentUserService>();
        mockUserService.Setup(s => s.UserId).Returns(adminId);
        mockUserService.Setup(s => s.Role).Returns("Admin");

        await using var context = CreateDbContext(mockUserService.Object);

        var supervisorUser = new User
        {
            Id = supervisorId,
            FullName = "Dr. Lecturer",
            Email = "lecturer@spm.local"
        };
        context.Users.Add(supervisorUser);
        var lecturerRole = new Role { Name = nameof(UserRole.Lecturer) };
        context.Roles.Add(lecturerRole);
        context.UserRoles.Add(new UserRoleAssignment { UserId = supervisorId, RoleId = lecturerRole.Id });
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
        Assert.Equal(TopicStatus.Published, result.Status);

        var savedTopic = await context.Topics.FirstOrDefaultAsync(t => t.Id == result.Id);
        Assert.NotNull(savedTopic);
        Assert.Equal(TopicStatus.Published, savedTopic.Status);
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
        mockUserService.Setup(s => s.Role).Returns("Admin");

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
        var studentGroup = new StudentGroup { Name = "Team Full Slot", LeaderId = studentId };
        studentGroup.Members.Add(new GroupMember { StudentId = studentId, Role = GroupMemberRole.Leader });
        context.StudentGroups.Add(studentGroup);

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
    public async Task ReviewRegistrationAsync_ShouldAllowPublishedLecturerProposalThroughNormalRegistrationWorkflow()
    {
        var adminId = Guid.NewGuid();
        var proposerId = Guid.NewGuid();
        var studentId = Guid.NewGuid();
        var secondStudentId = Guid.NewGuid();
        var currentUser = new Mock<ICurrentUserService>();
        currentUser.Setup(x => x.UserId).Returns(adminId);
        currentUser.Setup(x => x.Role).Returns(nameof(UserRole.Admin));

        await using var context = CreateDbContext(currentUser.Object);
        context.Users.AddRange(
            new User { Id = adminId, FullName = "Admin", Email = "admin@spm.local" },
            new User { Id = proposerId, FullName = "Proposal Lecturer", Email = "proposer@spm.local" },
            new User { Id = studentId, FullName = "Student One", Email = "student1@spm.local" },
            new User { Id = secondStudentId, FullName = "Student Two", Email = "student2@spm.local" });

        var group = new StudentGroup { Name = "Lecturer Proposal Applicants", LeaderId = studentId };
        group.Members.Add(new GroupMember { StudentId = studentId, Role = GroupMemberRole.Leader });
        group.Members.Add(new GroupMember { StudentId = secondStudentId, Role = GroupMemberRole.Member });
        context.StudentGroups.Add(group);

        var topic = new Topic
        {
            Title = "Published Lecturer Proposal",
            Description = "Approved lecturer proposal available for registration.",
            Major = "Computer Science",
            Domain = "Artificial Intelligence",
            MaxSlots = 2,
            CurrentSlots = 0,
            Status = TopicStatus.Published,
            IsLecturerProposal = true,
            ProposedByLecturerId = proposerId,
            SupervisorId = proposerId
        };
        context.Topics.Add(topic);

        var registration = new TopicRegistration
        {
            TopicId = topic.Id,
            StudentId = studentId,
            GroupId = group.Id,
            ProposalUrl = "https://example.test/group-proposal.pdf",
            Status = RegistrationStatus.Pending
        };
        context.TopicRegistrations.Add(registration);
        await context.SaveChangesAsync();

        var service = new TopicService(context, currentUser.Object);
        var result = await service.ReviewRegistrationAsync(topic.Id, registration.Id,
            new ReviewRegistrationRequest { Status = RegistrationStatus.Approved, ReviewNotes = "Approved." });

        Assert.Equal(RegistrationStatus.Approved, result.Status);
        var savedTopic = await context.Topics.SingleAsync(x => x.Id == topic.Id);
        Assert.Equal(TopicStatus.Published, savedTopic.Status);
        Assert.Equal(1, savedTopic.CurrentSlots);
        Assert.Null(savedTopic.SupervisorId);
        Assert.False((await context.StudentGroups.SingleAsync(x => x.Id == group.Id)).IsLocked);
    }

    [Fact]
    public async Task ReviewRegistrationAsync_ShouldKeepStudentProposalInDedicatedProposalReviewWorkflow()
    {
        var adminId = Guid.NewGuid();
        var currentUser = new Mock<ICurrentUserService>();
        currentUser.Setup(x => x.UserId).Returns(adminId);
        currentUser.Setup(x => x.Role).Returns(nameof(UserRole.Admin));

        await using var context = CreateDbContext(currentUser.Object);
        var studentProposal = new Topic
        {
            Title = "Student Proposal",
            Description = "Private student proposal.",
            Major = "Computer Science",
            Domain = "Artificial Intelligence",
            MaxSlots = 1,
            Status = TopicStatus.PendingApproval,
            IsStudentProposal = true
        };
        context.Topics.Add(studentProposal);
        await context.SaveChangesAsync();

        var service = new TopicService(context, currentUser.Object);
        var exception = await Assert.ThrowsAsync<InvalidOperationException>(() =>
            service.ReviewRegistrationAsync(studentProposal.Id, Guid.NewGuid(),
                new ReviewRegistrationRequest { Status = RegistrationStatus.Approved }));

        Assert.Contains("proposal review workflow", exception.Message, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task GetAllApplicationsAsync_ShouldExcludeStudentProposalRegistrationsButKeepPublishedLecturerProposals()
    {
        var adminId = Guid.NewGuid();
        var studentId = Guid.NewGuid();
        var currentUser = new Mock<ICurrentUserService>();
        currentUser.Setup(x => x.UserId).Returns(adminId);
        currentUser.Setup(x => x.Role).Returns(nameof(UserRole.Admin));

        await using var context = CreateDbContext(currentUser.Object);
        context.Users.AddRange(
            new User { Id = adminId, FullName = "Admin", Email = "admin@spm.local" },
            new User { Id = studentId, FullName = "Student", Email = "student@spm.local" });
        var studentProposal = new Topic
        {
            Title = "Student Proposal",
            Description = "Private proposal.",
            Major = "Computer Science",
            Domain = "AI",
            MaxSlots = 1,
            Status = TopicStatus.PendingApproval,
            IsStudentProposal = true
        };
        var lecturerProposal = new Topic
        {
            Title = "Published Lecturer Proposal",
            Description = "Published proposal.",
            Major = "Computer Science",
            Domain = "AI",
            MaxSlots = 2,
            Status = TopicStatus.Published,
            IsLecturerProposal = true
        };
        var pendingLecturerProposal = new Topic
        {
            Title = "Unpublished Lecturer Proposal",
            Description = "Still waiting for Admin review.",
            Major = "Computer Science",
            Domain = "AI",
            MaxSlots = 2,
            Status = TopicStatus.PendingApproval,
            IsLecturerProposal = true
        };
        context.Topics.AddRange(studentProposal, lecturerProposal, pendingLecturerProposal);
        var studentProposalRegistration = new TopicRegistration
        {
            TopicId = studentProposal.Id,
            StudentId = studentId,
            ProposalUrl = "https://example.test/student.pdf",
            Status = RegistrationStatus.Pending
        };
        var lecturerProposalRegistration = new TopicRegistration
        {
            TopicId = lecturerProposal.Id,
            StudentId = studentId,
            ProposalUrl = "https://example.test/lecturer-topic-application.pdf",
            Status = RegistrationStatus.Pending
        };
        var unpublishedLecturerProposalRegistration = new TopicRegistration
        {
            TopicId = pendingLecturerProposal.Id,
            StudentId = studentId,
            ProposalUrl = "https://example.test/pending-lecturer-topic-application.pdf",
            Status = RegistrationStatus.Pending
        };
        context.TopicRegistrations.AddRange(studentProposalRegistration, lecturerProposalRegistration, unpublishedLecturerProposalRegistration);
        await context.SaveChangesAsync();

        var service = new TopicService(context, currentUser.Object);
        var result = await service.GetAllApplicationsAsync();

        var registration = Assert.Single(result);
        Assert.Equal(lecturerProposalRegistration.Id, registration.Id);
        Assert.Equal("Published Lecturer Proposal", registration.TopicTitle);
    }

    [Fact]
    public async Task ReviewRegistrationAsync_ShouldKeepPublishedLecturerProposalPublishedWhenApprovedRegistrationIsRejected()
    {
        var adminId = Guid.NewGuid();
        var studentId = Guid.NewGuid();
        var lecturerId = Guid.NewGuid();
        var currentUser = new Mock<ICurrentUserService>();
        currentUser.Setup(x => x.UserId).Returns(adminId);
        currentUser.Setup(x => x.Role).Returns(nameof(UserRole.Admin));

        await using var context = CreateDbContext(currentUser.Object);
        context.Users.AddRange(
            new User { Id = adminId, FullName = "Admin", Email = "admin@spm.local" },
            new User { Id = studentId, FullName = "Student", Email = "student@spm.local" },
            new User { Id = lecturerId, FullName = "Lecturer", Email = "lecturer@spm.local" });
        var topic = new Topic
        {
            Title = "Published Lecturer Proposal",
            Description = "Published proposal.",
            Major = "Computer Science",
            Domain = "AI",
            MaxSlots = 2,
            CurrentSlots = 1,
            Status = TopicStatus.Published,
            IsLecturerProposal = true,
            ProposedByLecturerId = lecturerId
        };
        context.Topics.Add(topic);
        var registration = new TopicRegistration
        {
            TopicId = topic.Id,
            StudentId = studentId,
            Status = RegistrationStatus.Approved,
            ProposalUrl = "https://example.test/application.pdf"
        };
        registration.SupervisorAssignments.Add(new SupervisorAssignment
        {
            RegistrationId = registration.Id,
            LecturerId = lecturerId,
            Status = SupervisorAssignmentStatus.PendingAcceptance
        });
        context.TopicRegistrations.Add(registration);
        await context.SaveChangesAsync();

        var service = new TopicService(context, currentUser.Object);
        await service.ReviewRegistrationAsync(topic.Id, registration.Id,
            new ReviewRegistrationRequest { Status = RegistrationStatus.Rejected, ReviewNotes = "Please choose another topic." });

        var savedTopic = await context.Topics.SingleAsync(x => x.Id == topic.Id);
        Assert.Equal(TopicStatus.Published, savedTopic.Status);
        Assert.Equal(0, savedTopic.CurrentSlots);
        Assert.Equal(SupervisorAssignmentStatus.Cancelled,
            (await context.SupervisorAssignments.SingleAsync()).Status);
    }

    [Fact]
    public async Task ReviewRegistrationAsync_AdminApprovalShouldNotCloseTopicOrLockGroupBeforeSupervisorAccepts()
    {
        var adminId = Guid.NewGuid();
        var supervisorId = Guid.NewGuid();
        var studentId = Guid.NewGuid();
        var secondStudentId = Guid.NewGuid();

        var mockUserService = new Mock<ICurrentUserService>();
        mockUserService.Setup(s => s.UserId).Returns(adminId);
        mockUserService.Setup(s => s.Role).Returns("Admin");

        await using var context = CreateDbContext(mockUserService.Object);

        context.Users.AddRange(
            new User { Id = adminId, FullName = "Admin User", Email = "admin@spm.local" },
            new User { Id = supervisorId, FullName = "Supervisor Lecturer", Email = "supervisor@spm.local" },
            new User { Id = studentId, FullName = "Student One", Email = "student1@spm.local" },
            new User { Id = secondStudentId, FullName = "Student Two", Email = "student2@spm.local" });

        var group = new StudentGroup { Name = "Topic Registration Group", LeaderId = studentId };
        group.Members.Add(new GroupMember { StudentId = studentId, Role = GroupMemberRole.Leader });
        group.Members.Add(new GroupMember { StudentId = secondStudentId, Role = GroupMemberRole.Member });
        context.StudentGroups.Add(group);

        var topic = new Topic
        {
            Id = Guid.NewGuid(),
            Title = "High Performance Computing",
            Description = "HPC workflows",
            Major = "Computer Science",
            Domain = "Systems",
            MaxSlots = 4,
            CurrentSlots = 0,
            Status = TopicStatus.Published,
            SupervisorId = supervisorId
        };
        context.Topics.Add(topic);

        var registration = new TopicRegistration
        {
            Id = Guid.NewGuid(),
            TopicId = topic.Id,
            StudentId = studentId,
            GroupId = group.Id,
            ProposalUrl = "https://example.com/proposals/prop1.pdf",
            Status = RegistrationStatus.Pending
        };
        context.TopicRegistrations.Add(registration);
        await context.SaveChangesAsync();

        var service = new TopicService(context, mockUserService.Object);
        var request = new ReviewRegistrationRequest
        {
            Status = RegistrationStatus.Approved,
            ReviewNotes = "Registration approved; awaiting Supervisor acceptance."
        };

        var result = await service.ReviewRegistrationAsync(topic.Id, registration.Id, request);

        Assert.Equal(RegistrationStatus.Approved, result.Status);
        Assert.Equal("Registration approved; awaiting Supervisor acceptance.", result.ReviewNotes);
        Assert.Equal(1, (await context.Topics.FindAsync(topic.Id))!.CurrentSlots);
        Assert.Equal(TopicStatus.Published, (await context.Topics.FindAsync(topic.Id))!.Status);
        Assert.False((await context.StudentGroups.FindAsync(group.Id))!.IsLocked);
    }

}
