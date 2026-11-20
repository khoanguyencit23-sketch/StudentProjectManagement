using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;
using Moq;
using StudentProjectManagement.Data;
using StudentProjectManagement.DTOs.Defense;
using StudentProjectManagement.Models;
using StudentProjectManagement.Services;
using StudentProjectManagement.Services.Interfaces;

namespace StudentProjectManagement.UnitTests.Defense;

public sealed class DefenseScheduleBusinessRuleTests
{
    private sealed record Seed(
        Guid LecturerId,
        Guid ChairmanId,
        Guid ReviewerId,
        Guid StudentId,
        Guid OtherStudentId,
        Guid CommitteeId,
        Guid OtherCommitteeId,
        Guid RegistrationId,
        Guid OtherRegistrationId,
        DateTimeOffset DefenseDate,
        DateTimeOffset ScheduledTime);

    private static ICurrentUserService MockUser(Guid id, string role)
    {
        var mock = new Mock<ICurrentUserService>();
        mock.Setup(x => x.UserId).Returns(id);
        mock.Setup(x => x.Role).Returns(role);
        mock.Setup(x => x.IsAuthenticated).Returns(true);
        return mock.Object;
    }

    private static ApplicationDbContext CreateDbContext(ICurrentUserService currentUser)
    {
        var options = new DbContextOptionsBuilder<ApplicationDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .ConfigureWarnings(w => w.Ignore(InMemoryEventId.TransactionIgnoredWarning))
            .Options;

        return new ApplicationDbContext(options, currentUser);
    }

    private static User CreateUser(Guid id, string name, string email, Role role)
    {
        var user = new User
        {
            Id = id,
            FullName = name,
            Email = email,
            NormalizedEmail = email.ToUpperInvariant(),
            PasswordHash = "test-hash",
            AccountStatus = AccountStatus.Active,
            ApprovalStatus = ApprovalStatus.Approved,
            EmailVerificationStatus = EmailVerificationStatus.Verified
        };
        user.UserRoles.Add(new UserRoleAssignment
        {
            UserId = id,
            RoleId = role.Id,
            Role = role,
            User = user
        });
        return user;
    }

    private static async Task<Seed> SeedAsync(ApplicationDbContext db)
    {
        var lecturerRole = new Role { Name = nameof(UserRole.Lecturer), Description = "Lecturer" };
        var studentRole = new Role { Name = nameof(UserRole.Student), Description = "Student" };
        db.Roles.AddRange(lecturerRole, studentRole);

        var lecturerId = Guid.NewGuid();
        var chairmanId = Guid.NewGuid();
        var reviewerId = Guid.NewGuid();
        var studentId = Guid.NewGuid();
        var otherStudentId = Guid.NewGuid();
        db.Users.AddRange(
            CreateUser(lecturerId, "Supervisor One", "lecturer@example.test", lecturerRole),
            CreateUser(chairmanId, "Chairman One", "chairman@example.test", lecturerRole),
            CreateUser(reviewerId, "Reviewer One", "reviewer@example.test", lecturerRole),
            CreateUser(studentId, "Student One", "student@example.test", studentRole),
            CreateUser(otherStudentId, "Student Two", "student2@example.test", studentRole));

        var defenseDate = new DateTimeOffset(DateTime.UtcNow.Date.AddDays(5), TimeSpan.Zero);
        var scheduledTime = defenseDate.AddHours(10);
        var committee = new DefenseCommittee
        {
            Id = Guid.NewGuid(),
            Name = "Committee One",
            DefenseDate = defenseDate,
            Location = "Hall A"
        };
        var otherCommittee = new DefenseCommittee
        {
            Id = Guid.NewGuid(),
            Name = "Committee Two",
            DefenseDate = defenseDate,
            Location = "Hall B"
        };
        committee.Members.Add(new CommitteeMember { Committee = committee, LecturerId = lecturerId, MemberRole = "Supervisor" });
        committee.Members.Add(new CommitteeMember { Committee = committee, LecturerId = chairmanId, MemberRole = "Chairman" });
        committee.Members.Add(new CommitteeMember { Committee = committee, LecturerId = reviewerId, MemberRole = "Reviewer" });
        otherCommittee.Members.Add(new CommitteeMember { Committee = otherCommittee, LecturerId = lecturerId, MemberRole = "Supervisor" });
        otherCommittee.Members.Add(new CommitteeMember { Committee = otherCommittee, LecturerId = chairmanId, MemberRole = "Chairman" });
        otherCommittee.Members.Add(new CommitteeMember { Committee = otherCommittee, LecturerId = reviewerId, MemberRole = "Reviewer" });
        db.DefenseCommittees.AddRange(committee, otherCommittee);

        var topic = new Topic
        {
            Id = Guid.NewGuid(),
            Title = "Student One Topic",
            Description = "Topic one",
            Major = "Computer Science",
            Domain = "Software Engineering",
            MaxSlots = 1,
            CurrentSlots = 1,
            Status = TopicStatus.Assigned,
            SupervisorId = lecturerId
        };
        var otherTopic = new Topic
        {
            Id = Guid.NewGuid(),
            Title = "Student Two Topic",
            Description = "Topic two",
            Major = "Computer Science",
            Domain = "Software Engineering",
            MaxSlots = 1,
            CurrentSlots = 1,
            Status = TopicStatus.Assigned,
            SupervisorId = lecturerId
        };
        db.Topics.AddRange(topic, otherTopic);

        var registration = new TopicRegistration
        {
            Id = Guid.NewGuid(),
            TopicId = topic.Id,
            StudentId = studentId,
            Status = RegistrationStatus.Approved,
            ProposalUrl = "https://example.test/one"
        };
        var otherRegistration = new TopicRegistration
        {
            Id = Guid.NewGuid(),
            TopicId = otherTopic.Id,
            StudentId = otherStudentId,
            Status = RegistrationStatus.Approved,
            ProposalUrl = "https://example.test/two"
        };
        db.TopicRegistrations.AddRange(registration, otherRegistration);
        await db.SaveChangesAsync();

        return new Seed(
            lecturerId,
            chairmanId,
            reviewerId,
            studentId,
            otherStudentId,
            committee.Id,
            otherCommittee.Id,
            registration.Id,
            otherRegistration.Id,
            defenseDate,
            scheduledTime);
    }

    private static AssignDefenseSlotRequest SlotRequest(
        Guid registrationId,
        DateTimeOffset scheduledTime,
        string? room = "Room A") => new()
    {
        TopicRegistrationId = registrationId,
        ScheduledTime = scheduledTime,
        Room = room
    };

    [Fact]
    public async Task CreateCommitteeAsync_ShouldRejectStudentCaller()
    {
        await using var db = CreateDbContext(MockUser(Guid.NewGuid(), "Admin"));
        var seed = await SeedAsync(db);
        var service = new DefenseScheduleService(db, MockUser(seed.StudentId, "Student"));

        await Assert.ThrowsAsync<UnauthorizedAccessException>(() =>
            service.CreateCommitteeAsync(new CreateDefenseCommitteeRequest
            {
                Name = "Unauthorized committee",
                DefenseDate = seed.DefenseDate
            }));
    }

    [Fact]
    public async Task CreateCommitteeAsync_ShouldRejectDefenseDateInThePast()
    {
        await using var db = CreateDbContext(MockUser(Guid.NewGuid(), "Admin"));
        var seed = await SeedAsync(db);
        var service = new DefenseScheduleService(db, MockUser(seed.LecturerId, "Admin"));

        await Assert.ThrowsAsync<ArgumentException>(() =>
            service.CreateCommitteeAsync(new CreateDefenseCommitteeRequest
            {
                Name = "Past committee",
                DefenseDate = DateTimeOffset.UtcNow.AddDays(-1)
            }));
    }

    [Fact]
    public async Task CreateCommitteeAsync_ShouldRejectDuplicateMembers()
    {
        await using var db = CreateDbContext(MockUser(Guid.NewGuid(), "Admin"));
        var seed = await SeedAsync(db);
        var service = new DefenseScheduleService(db, MockUser(seed.LecturerId, "Admin"));

        await Assert.ThrowsAsync<ArgumentException>(() =>
            service.CreateCommitteeAsync(new CreateDefenseCommitteeRequest
            {
                Name = "Duplicate members",
                DefenseDate = seed.DefenseDate,
                Members = new List<AddCommitteeMemberRequest>
                {
                    new() { LecturerId = seed.LecturerId, MemberRole = "Chairman" },
                    new() { LecturerId = seed.LecturerId, MemberRole = "Reviewer" }
                }
            }));
    }

    [Fact]
    public async Task CreateCommitteeAsync_ShouldRejectStudentAsCommitteeMember()
    {
        await using var db = CreateDbContext(MockUser(Guid.NewGuid(), "Admin"));
        var seed = await SeedAsync(db);
        var service = new DefenseScheduleService(db, MockUser(seed.LecturerId, "Admin"));

        await Assert.ThrowsAsync<InvalidOperationException>(() =>
            service.CreateCommitteeAsync(new CreateDefenseCommitteeRequest
            {
                Name = "Invalid member",
                DefenseDate = seed.DefenseDate,
                Members = new List<AddCommitteeMemberRequest>
                {
                    new() { LecturerId = seed.StudentId, MemberRole = "Member" }
                }
            }));

        Assert.Equal(2, await db.DefenseCommittees.CountAsync());
    }

    [Fact]
    public async Task AddMemberAsync_ShouldRejectDuplicateLecturerInCommittee()
    {
        await using var db = CreateDbContext(MockUser(Guid.NewGuid(), "Admin"));
        var seed = await SeedAsync(db);
        var service = new DefenseScheduleService(db, MockUser(seed.LecturerId, "Admin"));

        await Assert.ThrowsAsync<InvalidOperationException>(() =>
            service.AddMemberAsync(seed.CommitteeId, new AddCommitteeMemberRequest
            {
                LecturerId = seed.LecturerId,
                MemberRole = "Reviewer"
            }));
    }

    [Fact]
    public async Task AssignSlotAsync_ShouldRejectRegistrationThatIsNotApproved()
    {
        await using var db = CreateDbContext(MockUser(Guid.NewGuid(), "Admin"));
        var seed = await SeedAsync(db);
        var pendingRegistration = new TopicRegistration
        {
            Id = Guid.NewGuid(),
            TopicId = (await db.Topics.FirstAsync()).Id,
            StudentId = seed.OtherStudentId,
            Status = RegistrationStatus.Pending,
            ProposalUrl = "https://example.test/pending"
        };
        db.TopicRegistrations.Add(pendingRegistration);
        await db.SaveChangesAsync();

        var service = new DefenseScheduleService(db, MockUser(seed.LecturerId, "Admin"));

        await Assert.ThrowsAsync<InvalidOperationException>(() =>
            service.AssignSlotAsync(seed.CommitteeId,
                SlotRequest(pendingRegistration.Id, seed.ScheduledTime)));
    }

    [Fact]
    public async Task AssignSlotAsync_ShouldRejectSlotOnADifferentDateFromCommittee()
    {
        await using var db = CreateDbContext(MockUser(Guid.NewGuid(), "Admin"));
        var seed = await SeedAsync(db);
        var service = new DefenseScheduleService(db, MockUser(seed.LecturerId, "Admin"));

        await Assert.ThrowsAsync<ArgumentException>(() =>
            service.AssignSlotAsync(seed.CommitteeId,
                SlotRequest(seed.RegistrationId, seed.ScheduledTime.AddDays(1))));
    }

    [Fact]
    public async Task AssignSlotAsync_ShouldRejectActiveRoomConflict()
    {
        await using var db = CreateDbContext(MockUser(Guid.NewGuid(), "Admin"));
        var seed = await SeedAsync(db);
        db.DefenseSlots.Add(new DefenseSlot
        {
            CommitteeId = seed.OtherCommitteeId,
            TopicRegistrationId = seed.OtherRegistrationId,
            ScheduledTime = seed.ScheduledTime,
            Room = "Room A",
            Status = "Scheduled"
        });
        await db.SaveChangesAsync();

        var service = new DefenseScheduleService(db, MockUser(seed.LecturerId, "Admin"));

        await Assert.ThrowsAsync<InvalidOperationException>(() =>
            service.AssignSlotAsync(seed.CommitteeId,
                SlotRequest(seed.RegistrationId, seed.ScheduledTime, "room a")));
    }

    [Fact]
    public async Task AssignSlotAsync_ShouldRejectActiveCommitteeConflict()
    {
        await using var db = CreateDbContext(MockUser(Guid.NewGuid(), "Admin"));
        var seed = await SeedAsync(db);
        db.DefenseSlots.Add(new DefenseSlot
        {
            CommitteeId = seed.CommitteeId,
            TopicRegistrationId = seed.OtherRegistrationId,
            ScheduledTime = seed.ScheduledTime,
            Room = "Room Existing",
            Status = "Scheduled"
        });
        await db.SaveChangesAsync();

        var service = new DefenseScheduleService(db, MockUser(seed.LecturerId, "Admin"));

        await Assert.ThrowsAsync<InvalidOperationException>(() =>
            service.AssignSlotAsync(seed.CommitteeId,
                SlotRequest(seed.RegistrationId, seed.ScheduledTime, "Room New")));
    }

    [Fact]
    public async Task AssignSlotAsync_ShouldRejectActiveStudentConflict()
    {
        await using var db = CreateDbContext(MockUser(Guid.NewGuid(), "Admin"));
        var seed = await SeedAsync(db);

        var sameStudentTopic = new Topic
        {
            Id = Guid.NewGuid(),
            Title = "Second topic for same student",
            Description = "Another approved registration",
            Major = "Computer Science",
            Domain = "Software Engineering",
            MaxSlots = 1,
            CurrentSlots = 1,
            Status = TopicStatus.Assigned,
            SupervisorId = seed.LecturerId
        };
        var sameStudentRegistration = new TopicRegistration
        {
            Id = Guid.NewGuid(),
            TopicId = sameStudentTopic.Id,
            StudentId = seed.StudentId,
            Status = RegistrationStatus.Approved,
            ProposalUrl = "https://example.test/second"
        };
        db.Topics.Add(sameStudentTopic);
        db.TopicRegistrations.Add(sameStudentRegistration);
        db.DefenseSlots.Add(new DefenseSlot
        {
            CommitteeId = seed.OtherCommitteeId,
            TopicRegistrationId = sameStudentRegistration.Id,
            ScheduledTime = seed.ScheduledTime,
            Room = "Room B",
            Status = "Scheduled"
        });
        await db.SaveChangesAsync();

        var service = new DefenseScheduleService(db, MockUser(seed.LecturerId, "Admin"));

        await Assert.ThrowsAsync<InvalidOperationException>(() =>
            service.AssignSlotAsync(seed.CommitteeId,
                SlotRequest(seed.RegistrationId, seed.ScheduledTime, "Room C")));
    }

    [Fact]
    public async Task AssignSlotAsync_ShouldAllowReplacementWhenPreviousSlotWasCancelledRegardlessOfStoredCasing()
    {
        await using var db = CreateDbContext(MockUser(Guid.NewGuid(), "Admin"));
        var seed = await SeedAsync(db);
        db.DefenseSlots.Add(new DefenseSlot
        {
            CommitteeId = seed.CommitteeId,
            TopicRegistrationId = seed.RegistrationId,
            ScheduledTime = seed.ScheduledTime,
            Room = "Room A",
            Status = "cancelled"
        });
        await db.SaveChangesAsync();

        var service = new DefenseScheduleService(db, MockUser(seed.LecturerId, "Admin"));
        var result = await service.AssignSlotAsync(seed.CommitteeId,
            SlotRequest(seed.RegistrationId, seed.ScheduledTime, "Room A"));

        Assert.Equal("Scheduled", result.Status);
        Assert.Equal(2, await db.DefenseSlots.CountAsync());
    }

    [Fact]
    public async Task AssignSlotAsync_ShouldDefaultEndTimeToTwentyMinutes()
    {
        await using var db = CreateDbContext(MockUser(Guid.NewGuid(), "Admin"));
        var seed = await SeedAsync(db);
        var service = new DefenseScheduleService(db, MockUser(seed.LecturerId, "Admin"));

        var result = await service.AssignSlotAsync(seed.CommitteeId, SlotRequest(seed.RegistrationId, seed.ScheduledTime, "Room A"));

        Assert.Equal(seed.ScheduledTime, result.ScheduledTime);
        Assert.Equal(seed.ScheduledTime.AddMinutes(20), result.EndTime);
        var stored = await db.DefenseSlots.SingleAsync(x => x.Id == result.Id);
        Assert.Equal(seed.ScheduledTime.AddMinutes(20), stored.EndTime);
    }

    [Fact]
    public async Task AssignSlotAsync_ShouldRejectOverlappingIntervalsWhenStartsDiffer()
    {
        await using var db = CreateDbContext(MockUser(Guid.NewGuid(), "Admin"));
        var seed = await SeedAsync(db);
        db.DefenseSlots.Add(new DefenseSlot
        {
            CommitteeId = seed.OtherCommitteeId,
            TopicRegistrationId = seed.OtherRegistrationId,
            ScheduledTime = seed.ScheduledTime,
            EndTime = seed.ScheduledTime.AddMinutes(20),
            Room = "Room A",
            Status = "Scheduled"
        });
        await db.SaveChangesAsync();
        var service = new DefenseScheduleService(db, MockUser(seed.LecturerId, "Admin"));

        await Assert.ThrowsAsync<InvalidOperationException>(() =>
            service.AssignSlotAsync(seed.CommitteeId, SlotRequest(seed.RegistrationId, seed.ScheduledTime.AddMinutes(10), "Room A")));
    }

    [Fact]
    public async Task AssignSlotAsync_ShouldRejectCommitteeMissingRequiredRole()
    {
        await using var db = CreateDbContext(MockUser(Guid.NewGuid(), "Admin"));
        var seed = await SeedAsync(db);
        var committee = await db.DefenseCommittees.Include(x => x.Members).SingleAsync(x => x.Id == seed.CommitteeId);
        var chairman = committee.Members.Single(x => x.MemberRole == "Chairman");
        committee.Members.Remove(chairman);
        db.CommitteeMembers.Remove(chairman);
        await db.SaveChangesAsync();
        var service = new DefenseScheduleService(db, MockUser(seed.LecturerId, "Admin"));

        await Assert.ThrowsAsync<InvalidOperationException>(() =>
            service.AssignSlotAsync(seed.CommitteeId, SlotRequest(seed.RegistrationId, seed.ScheduledTime, "Room A")));
    }

    [Fact]
    public async Task UpdateSlotStatusAsync_ShouldNormalizeStatusAndKeepTerminalState()
    {
        await using var db = CreateDbContext(MockUser(Guid.NewGuid(), "Admin"));
        var seed = await SeedAsync(db);
        var slot = new DefenseSlot
        {
            CommitteeId = seed.CommitteeId,
            TopicRegistrationId = seed.RegistrationId,
            ScheduledTime = seed.ScheduledTime,
            Room = "Room A",
            Status = "Scheduled"
        };
        db.DefenseSlots.Add(slot);
        await db.SaveChangesAsync();

        var service = new DefenseScheduleService(db, MockUser(seed.LecturerId, "Admin"));
        var cancelled = await service.UpdateSlotStatusAsync(slot.Id,
            new UpdateDefenseSlotStatusRequest { Status = "cancelled" });

        Assert.Equal("Cancelled", cancelled.Status);
        var stored = await db.DefenseSlots.SingleAsync(x => x.Id == slot.Id);
        Assert.Equal("Cancelled", stored.Status);

        await Assert.ThrowsAsync<InvalidOperationException>(() =>
            service.UpdateSlotStatusAsync(slot.Id,
                new UpdateDefenseSlotStatusRequest { Status = "Scheduled" }));
    }
}
