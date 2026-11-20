using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;
using Moq;
using StudentProjectManagement.Data;
using StudentProjectManagement.DTOs.Groups;
using StudentProjectManagement.Models;
using StudentProjectManagement.Services;
using StudentProjectManagement.Services.Interfaces;

namespace StudentProjectManagement.UnitTests.Groups;

public sealed class GroupManagementServiceTests
{
    private static ApplicationDbContext CreateDb(ICurrentUserService user)
    {
        var options = new DbContextOptionsBuilder<ApplicationDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .ConfigureWarnings(x => x.Ignore(InMemoryEventId.TransactionIgnoredWarning)).Options;
        return new ApplicationDbContext(options, user);
    }

    private static ICurrentUserService User(Guid id)
    {
        var mock = new Mock<ICurrentUserService>();
        mock.Setup(x => x.UserId).Returns(id);
        mock.Setup(x => x.Role).Returns("Student");
        mock.Setup(x => x.IsAuthenticated).Returns(true);
        return mock.Object;
    }

    private static async Task AddStudents(ApplicationDbContext db, params Guid[] ids)
    {
        var role = new Role { Name = nameof(UserRole.Student) };
        db.Roles.Add(role);
        foreach (var id in ids)
        {
            var user = new User
            {
                Id = id, FullName = $"Student {id.ToString()[..8]}", Email = $"{id:N}@example.test",
                NormalizedEmail = id.ToString("N").ToUpperInvariant()
            };
            user.UserRoles.Add(new UserRoleAssignment { UserId = id, RoleId = role.Id, User = user, Role = role });
            db.Users.Add(user);
        }
        await db.SaveChangesAsync();
    }

    private static GroupManagementService Service(ApplicationDbContext db, Guid id) =>
        new(db, User(id), TimeProvider.System);

    [Fact]
    public async Task CreateGroupAsync_ShouldCreateLeaderAsJoinedMember()
    {
        var leaderId = Guid.NewGuid();
        await using var db = CreateDb(User(leaderId));
        await AddStudents(db, leaderId);

        var group = await Service(db, leaderId).CreateGroupAsync(new CreateStudentGroupRequest { Name = "AI Team" });

        Assert.Equal(leaderId, group.LeaderId);
        var leader = Assert.Single(group.Members);
        Assert.Equal(GroupMemberRole.Leader, leader.MemberRole);
        Assert.Equal(GroupInvitationStatus.Joined, leader.InvitationStatus);
    }

    [Fact]
    public async Task InviteAndAccept_ShouldJoinTheInvitedStudent()
    {
        var leaderId = Guid.NewGuid();
        var inviteeId = Guid.NewGuid();
        await using var db = CreateDb(User(leaderId));
        await AddStudents(db, leaderId, inviteeId);
        var leader = Service(db, leaderId);
        var group = await leader.CreateGroupAsync(new CreateStudentGroupRequest { Name = "Team" });

        var invite = await leader.InviteMemberAsync(group.Id, new InviteGroupMemberRequest { StudentId = inviteeId });
        Assert.Equal(GroupInvitationStatus.Invited, invite.InvitationStatus);

        var accepted = await Service(db, inviteeId).RespondToInvitationAsync(
            invite.Id, new RespondToGroupInvitationRequest { Accept = true });
        Assert.Equal(GroupInvitationStatus.Joined, accepted.InvitationStatus);
    }

    [Fact]
    public async Task InviteMemberAsync_ShouldRejectNonLeader()
    {
        var leaderId = Guid.NewGuid();
        var otherId = Guid.NewGuid();
        var inviteeId = Guid.NewGuid();
        await using var db = CreateDb(User(leaderId));
        await AddStudents(db, leaderId, otherId, inviteeId);
        var group = await Service(db, leaderId).CreateGroupAsync(new CreateStudentGroupRequest { Name = "Team" });

        await Assert.ThrowsAsync<UnauthorizedAccessException>(() =>
            Service(db, otherId).InviteMemberAsync(group.Id, new InviteGroupMemberRequest { StudentId = inviteeId }));
    }

    [Fact]
    public async Task RespondToInvitationAsync_ShouldRejectSomeoneOtherThanInvitee()
    {
        var leaderId = Guid.NewGuid();
        var inviteeId = Guid.NewGuid();
        var otherId = Guid.NewGuid();
        await using var db = CreateDb(User(leaderId));
        await AddStudents(db, leaderId, inviteeId, otherId);
        var group = await Service(db, leaderId).CreateGroupAsync(new CreateStudentGroupRequest { Name = "Team" });
        var invite = await Service(db, leaderId).InviteMemberAsync(group.Id, new InviteGroupMemberRequest { StudentId = inviteeId });

        await Assert.ThrowsAsync<UnauthorizedAccessException>(() =>
            Service(db, otherId).RespondToInvitationAsync(invite.Id, new RespondToGroupInvitationRequest { Accept = true }));
    }

    [Fact]
    public async Task RespondToInvitationAsync_ShouldPreventJoiningTwoGroups()
    {
        var leaderOne = Guid.NewGuid();
        var leaderTwo = Guid.NewGuid();
        var invitee = Guid.NewGuid();
        await using var db = CreateDb(User(leaderOne));
        await AddStudents(db, leaderOne, leaderTwo, invitee);
        var groupOne = await Service(db, leaderOne).CreateGroupAsync(new CreateStudentGroupRequest { Name = "One" });
        var groupTwo = await Service(db, leaderTwo).CreateGroupAsync(new CreateStudentGroupRequest { Name = "Two" });
        var invitationOne = await Service(db, leaderOne).InviteMemberAsync(groupOne.Id, new InviteGroupMemberRequest { StudentId = invitee });
        var invitationTwo = await Service(db, leaderTwo).InviteMemberAsync(groupTwo.Id, new InviteGroupMemberRequest { StudentId = invitee });

        await Service(db, invitee).RespondToInvitationAsync(invitationOne.Id, new RespondToGroupInvitationRequest { Accept = true });
        await Assert.ThrowsAsync<InvalidOperationException>(() =>
            Service(db, invitee).RespondToInvitationAsync(invitationTwo.Id, new RespondToGroupInvitationRequest { Accept = true }));
    }

    [Fact]
    public async Task CreateGroupAsync_ShouldRequireAnApprovedVerifiedStudent()
    {
        var id = Guid.NewGuid();
        await using var db = CreateDb(User(id));
        await AddStudents(db, id);
        var user = await db.Users.SingleAsync();
        user.ApprovalStatus = ApprovalStatus.Pending;
        await db.SaveChangesAsync();

        await Assert.ThrowsAsync<UnauthorizedAccessException>(() =>
            Service(db, id).CreateGroupAsync(new CreateStudentGroupRequest { Name = "Team" }));
    }
}
