using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;
using Moq;
using StudentProjectManagement.Data;
using StudentProjectManagement.DTOs.Groups;
using StudentProjectManagement.Models;
using StudentProjectManagement.Services;
using StudentProjectManagement.Services.Interfaces;

namespace StudentProjectManagement.UnitTests.Groups;

public sealed class StudentGroupServiceTests
{
    private static ApplicationDbContext CreateDbContext(ICurrentUserService currentUserService)
    {
        var options = new DbContextOptionsBuilder<ApplicationDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .ConfigureWarnings(w => w.Ignore(InMemoryEventId.TransactionIgnoredWarning))
            .Options;
        return new ApplicationDbContext(options, currentUserService);
    }

    [Fact]
    public async Task CreateGroupAsync_ShouldMakeCreatorTheOnlyGroupLeader()
    {
        var studentId = Guid.NewGuid();
        var currentUser = new Mock<ICurrentUserService>();
        currentUser.Setup(x => x.UserId).Returns(studentId);
        currentUser.Setup(x => x.Role).Returns("Student");
        await using var db = CreateDbContext(currentUser.Object);
        db.Users.Add(new User { Id = studentId, FullName = "Student Leader", Email = "leader@eiu.edu.vn" });
        await db.SaveChangesAsync();

        var service = new StudentGroupService(db, currentUser.Object);
        var group = await service.CreateGroupAsync(new CreateStudentGroupRequest { Name = "Capstone Team" });

        Assert.Equal(studentId, group.LeaderId);
        Assert.True(group.IsCurrentUserLeader);
        var member = Assert.Single(group.Members);
        Assert.Equal(GroupMemberRole.Leader, member.Role);
        Assert.Equal(studentId, member.StudentId);
    }

    [Fact]
    public async Task InviteAndAccept_ShouldAddInvitedStudentToSameGroup()
    {
        var leaderId = Guid.NewGuid();
        var inviteeId = Guid.NewGuid();
        var currentUser = new Mock<ICurrentUserService>();
        currentUser.Setup(x => x.UserId).Returns(leaderId);
        currentUser.Setup(x => x.Role).Returns("Student");
        await using var db = CreateDbContext(currentUser.Object);

        var leader = new User { Id = leaderId, FullName = "Leader", Email = "leader@eiu.edu.vn", NormalizedEmail = "LEADER@EIU.EDU.VN" };
        var invitee = new User { Id = inviteeId, FullName = "Invitee", Email = "invitee@eiu.edu.vn", NormalizedEmail = "INVITEE@EIU.EDU.VN" };
        var studentRole = new Role { Name = nameof(UserRole.Student) };
        db.Users.AddRange(leader, invitee);
        db.Roles.Add(studentRole);
        db.UserRoles.Add(new UserRoleAssignment { UserId = inviteeId, RoleId = studentRole.Id });
        await db.SaveChangesAsync();

        var notificationService = new NotificationService(db, currentUser.Object);
        var service = new StudentGroupService(db, currentUser.Object, notificationService);
        var group = await service.CreateGroupAsync(new CreateStudentGroupRequest { Name = "Capstone Team" });
        var invitation = await service.InviteMemberAsync(group.Id, new InviteGroupMemberRequest { Email = invitee.Email });
        Assert.Equal(GroupInvitationStatus.Pending, invitation.Status);

        var inviteNotification = await db.Notifications.SingleAsync(x => x.RecipientUserId == inviteeId);
        Assert.Equal("New group invitation", inviteNotification.Title);
        Assert.Equal("/student/group", inviteNotification.TargetUrl);

        currentUser.Setup(x => x.UserId).Returns(inviteeId);
        var accepted = await service.RespondToInvitationAsync(invitation.Id, accept: true);
        var leaderNotification = await db.Notifications.SingleAsync(x => x.RecipientUserId == leaderId);
        Assert.Equal("Group invitation accepted", leaderNotification.Title);

        Assert.Equal(2, accepted.Members.Count);
        Assert.Contains(accepted.Members, x => x.StudentId == inviteeId && x.Role == GroupMemberRole.Member);
        Assert.Equal(group.Id, accepted.Id);

        var leftGroup = await service.RemoveMemberAsync(group.Id, inviteeId);
        Assert.Equal(group.Id, leftGroup.Id);
        Assert.Empty(leftGroup.Members); // Leaving a group must not expose the remaining private member list.
        await Assert.ThrowsAsync<UnauthorizedAccessException>(() => service.GetGroupAsync(group.Id));
    }

    [Fact]
    public async Task TransferLeadership_ShouldRequireNewLeaderToAlreadyBeMember()
    {
        var leaderId = Guid.NewGuid();
        var otherId = Guid.NewGuid();
        var currentUser = new Mock<ICurrentUserService>();
        currentUser.Setup(x => x.UserId).Returns(leaderId);
        currentUser.Setup(x => x.Role).Returns("Student");
        await using var db = CreateDbContext(currentUser.Object);
        db.Users.AddRange(
            new User { Id = leaderId, FullName = "Leader", Email = "leader@eiu.edu.vn" },
            new User { Id = otherId, FullName = "Other", Email = "other@eiu.edu.vn" });
        await db.SaveChangesAsync();

        var service = new StudentGroupService(db, currentUser.Object);
        var group = await service.CreateGroupAsync(new CreateStudentGroupRequest { Name = "Team" });

        await Assert.ThrowsAsync<InvalidOperationException>(() => service.TransferLeadershipAsync(
            group.Id, new TransferGroupLeadershipRequest { StudentId = otherId }));
    }
}
