using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;
using Moq;
using StudentProjectManagement.Data;
using StudentProjectManagement.DTOs.Topics;
using StudentProjectManagement.Models;
using StudentProjectManagement.Services;
using StudentProjectManagement.Services.Interfaces;

namespace StudentProjectManagement.UnitTests.Topics;

public sealed class SupervisorAssignmentServiceProposalTests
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
    public async Task AssignAsync_ShouldAllowPublishedLecturerProposalAfterRegistrationApproval()
    {
        var adminId = Guid.NewGuid();
        var proposerId = Guid.NewGuid();
        var assignedLecturerId = Guid.NewGuid();
        var studentId = Guid.NewGuid();
        var currentUser = new Mock<ICurrentUserService>();
        currentUser.Setup(x => x.UserId).Returns(adminId);
        currentUser.Setup(x => x.Role).Returns(nameof(UserRole.Admin));

        await using var db = CreateDb(currentUser.Object);
        db.Users.AddRange(
            new User { Id = adminId, FullName = "Admin", Email = "admin@spm.local" },
            new User { Id = proposerId, FullName = "Proposal Author", Email = "author@spm.local" },
            new User { Id = studentId, FullName = "Student", Email = "student@spm.local" },
            new User { Id = assignedLecturerId, FullName = "Assigned Lecturer", Email = "assigned@spm.local" });
        var lecturerRole = new Role { Name = nameof(UserRole.Lecturer) };
        db.Roles.Add(lecturerRole);
        db.UserRoles.Add(new UserRoleAssignment { UserId = assignedLecturerId, RoleId = lecturerRole.Id });

        var topic = new Topic
        {
            Title = "Published Lecturer Proposal",
            Description = "Approved proposal available for student registration.",
            Major = "Computer Science",
            Domain = "Artificial Intelligence",
            MaxSlots = 2,
            CurrentSlots = 1,
            Status = TopicStatus.Published,
            IsLecturerProposal = true,
            ProposedByLecturerId = proposerId,
            SupervisorId = null
        };
        db.Topics.Add(topic);
        var registration = new TopicRegistration
        {
            TopicId = topic.Id,
            StudentId = studentId,
            ProposalUrl = "https://example.test/application.pdf",
            Status = RegistrationStatus.Approved
        };
        db.TopicRegistrations.Add(registration);
        await db.SaveChangesAsync();

        var notifications = new Mock<INotificationService>();
        var service = new SupervisorAssignmentService(db, currentUser.Object, notifications.Object);
        var result = await service.AssignAsync(registration.Id,
            new AssignSupervisorRequest { LecturerId = assignedLecturerId });

        Assert.Equal(registration.Id, result.RegistrationId);
        Assert.Equal(assignedLecturerId, result.LecturerId);
        Assert.Equal(SupervisorAssignmentStatus.PendingAcceptance, result.Status);
        Assert.Equal(TopicStatus.Published, (await db.Topics.SingleAsync(x => x.Id == topic.Id)).Status);
        Assert.Null((await db.Topics.SingleAsync(x => x.Id == topic.Id)).SupervisorId);
        notifications.Verify(x => x.QueueForUsers(
            It.Is<IEnumerable<Guid>>(ids => ids.Contains(assignedLecturerId)),
            It.IsAny<string>(), It.IsAny<string>(), It.IsAny<string>(),
            It.IsAny<string?>(), It.IsAny<string?>(), It.IsAny<Guid?>()), Times.Once);
    }

    [Fact]
    public async Task AssignAsync_ShouldKeepStudentProposalsOutOfSupervisorAssignmentWorkflow()
    {
        var adminId = Guid.NewGuid();
        var lecturerId = Guid.NewGuid();
        var studentId = Guid.NewGuid();
        var currentUser = new Mock<ICurrentUserService>();
        currentUser.Setup(x => x.UserId).Returns(adminId);
        currentUser.Setup(x => x.Role).Returns(nameof(UserRole.Admin));

        await using var db = CreateDb(currentUser.Object);
        db.Users.AddRange(
            new User { Id = adminId, FullName = "Admin", Email = "admin@spm.local" },
            new User { Id = studentId, FullName = "Student", Email = "student@spm.local" },
            new User { Id = lecturerId, FullName = "Lecturer", Email = "lecturer@spm.local" });
        var lecturerRole = new Role { Name = nameof(UserRole.Lecturer) };
        db.Roles.Add(lecturerRole);
        db.UserRoles.Add(new UserRoleAssignment { UserId = lecturerId, RoleId = lecturerRole.Id });
        var topic = new Topic
        {
            Title = "Student Proposal",
            Description = "Private group proposal.",
            Major = "Computer Science",
            Domain = "AI",
            MaxSlots = 1,
            Status = TopicStatus.Assigned,
            IsStudentProposal = true
        };
        db.Topics.Add(topic);
        var registration = new TopicRegistration
        {
            TopicId = topic.Id,
            StudentId = studentId,
            Status = RegistrationStatus.Approved
        };
        db.TopicRegistrations.Add(registration);
        await db.SaveChangesAsync();

        var service = new SupervisorAssignmentService(db, currentUser.Object, new Mock<INotificationService>().Object);
        var exception = await Assert.ThrowsAsync<InvalidOperationException>(() =>
            service.AssignAsync(registration.Id, new AssignSupervisorRequest { LecturerId = lecturerId }));

        Assert.Contains("proposal review workflow", exception.Message, StringComparison.OrdinalIgnoreCase);
        Assert.Empty(await db.SupervisorAssignments.ToListAsync());
    }
}
