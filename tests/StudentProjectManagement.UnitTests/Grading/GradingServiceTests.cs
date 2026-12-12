using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;
using Moq;
using StudentProjectManagement.Data;
using StudentProjectManagement.DTOs.Grading;
using StudentProjectManagement.Models;
using StudentProjectManagement.Services;
using StudentProjectManagement.Services.Interfaces;

namespace StudentProjectManagement.UnitTests.Grading;

public sealed class GradingServiceTests
{
    private sealed record Seed(
        Guid SupervisorId,
        Guid ChairmanId,
        Guid ReviewerId,
        Guid StudentId,
        Guid TopicId,
        Guid RegistrationId,
        Guid CriteriaId);

    private static ICurrentUserService MockUser(Guid id, string role)
    {
        var mock = new Mock<ICurrentUserService>();
        mock.Setup(s => s.UserId).Returns(id);
        mock.Setup(s => s.Role).Returns(role);
        mock.Setup(s => s.IsAuthenticated).Returns(true);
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

    private static async Task<Seed> SeedDataAsync(ApplicationDbContext context)
    {
        var supervisorId = Guid.NewGuid();
        var chairmanId = Guid.NewGuid();
        var reviewerId = Guid.NewGuid();
        var studentId = Guid.NewGuid();
        context.Users.AddRange(
            new User { Id = supervisorId, FullName = "Dr. Supervisor", Email = "sup@spm.local", PasswordHash = "hash" },
            new User { Id = chairmanId, FullName = "Dr. Chairman", Email = "chair@spm.local", PasswordHash = "hash" },
            new User { Id = reviewerId, FullName = "Dr. Reviewer", Email = "reviewer@spm.local", PasswordHash = "hash" },
            new User { Id = studentId, FullName = "Student One", Email = "student1@spm.local", PasswordHash = "hash" });

        var topic = new Topic
        {
            Id = Guid.NewGuid(), Title = "AI Capstone Project", Description = "A capstone project on AI",
            Major = "Computer Science", MaxSlots = 2, CurrentSlots = 1,
            Status = TopicStatus.Assigned, SupervisorId = supervisorId
        };
        var registration = new TopicRegistration
        {
            Id = Guid.NewGuid(), TopicId = topic.Id, StudentId = studentId,
            Status = RegistrationStatus.Approved, ProposalUrl = "https://example.com/proposal"
        };
        context.Topics.Add(topic);
        context.TopicRegistrations.Add(registration);

        var committee = new DefenseCommittee
        {
            Id = Guid.NewGuid(), Name = "Capstone Committee 01",
            DefenseDate = DateTimeOffset.UtcNow.AddDays(7), Location = "Hall A"
        };
        context.DefenseCommittees.Add(committee);
        context.CommitteeMembers.AddRange(
            new CommitteeMember { Id = Guid.NewGuid(), CommitteeId = committee.Id, LecturerId = chairmanId, MemberRole = "Chairman" },
            new CommitteeMember { Id = Guid.NewGuid(), CommitteeId = committee.Id, LecturerId = reviewerId, MemberRole = "Reviewer" },
            new CommitteeMember { Id = Guid.NewGuid(), CommitteeId = committee.Id, LecturerId = supervisorId, MemberRole = "Supervisor" });
        var slot = new DefenseSlot
        {
            Id = Guid.NewGuid(), CommitteeId = committee.Id, TopicRegistrationId = registration.Id,
            ScheduledTime = DateTimeOffset.UtcNow.AddDays(7), EndTime = DateTimeOffset.UtcNow.AddDays(7).AddMinutes(20),
            Room = "101", Status = "Scheduled"
        };
        context.DefenseSlots.Add(slot);
        context.StudentDefenseResults.Add(new StudentDefenseResult
        {
            Id = Guid.NewGuid(), DefenseSlotId = slot.Id, TopicRegistrationId = registration.Id,
            StudentId = studentId, AttendanceStatus = "Present"
        });

        var criteria = new EvaluationCriteria
        {
            Id = Guid.NewGuid(), Name = "Implementation", Description = "Code quality and working demo",
            MaxScore = 10, Weight = 100
        };
        context.EvaluationCriteria.Add(criteria);
        await context.SaveChangesAsync();
        return new Seed(supervisorId, chairmanId, reviewerId, studentId, topic.Id, registration.Id, criteria.Id);
    }

    private static CreateGradeRequest ManualRequest(Guid registrationId, double score) => new()
    {
        TopicRegistrationId = registrationId,
        ManualTotalScore = score,
        Comment = "Evaluation comment"
    };

    [Fact]
    public async Task CreateGradeAsync_ShouldUseOneHundredPointScaleAndAssignedSupervisorRole()
    {
        var admin = MockUser(Guid.NewGuid(), "Admin");
        await using var context = CreateDbContext(admin);
        var seed = await SeedDataAsync(context);
        var service = new GradingService(context, MockUser(seed.SupervisorId, "Lecturer"));

        var grade = await service.CreateGradeAsync(new CreateGradeRequest
        {
            TopicRegistrationId = seed.RegistrationId,
            Comment = "Excellent work",
            Details = new List<GradeDetailRequest>
            {
                new() { CriteriaId = seed.CriteriaId, Score = 9, Comment = "Very clean code" }
            }
        });

        Assert.Equal(90d, grade.TotalScore);
        Assert.Equal("Supervisor", grade.EvaluationType);
        Assert.Equal(seed.StudentId, grade.StudentId);
        Assert.False(grade.IsLocked);
        Assert.Equal("A", grade.LetterGrade);
        Assert.True(grade.IsPassed);
    }

    [Fact]
    public async Task CreateGradeAsync_ShouldAllowExactlyTheThreeAssignedEvaluationRoles()
    {
        var admin = MockUser(Guid.NewGuid(), "Admin");
        await using var context = CreateDbContext(admin);
        var seed = await SeedDataAsync(context);

        var chairman = await new GradingService(context, MockUser(seed.ChairmanId, "Lecturer"))
            .CreateGradeAsync(ManualRequest(seed.RegistrationId, 85));
        var reviewer = await new GradingService(context, MockUser(seed.ReviewerId, "Lecturer"))
            .CreateGradeAsync(ManualRequest(seed.RegistrationId, 80));
        var supervisor = await new GradingService(context, MockUser(seed.SupervisorId, "Lecturer"))
            .CreateGradeAsync(ManualRequest(seed.RegistrationId, 90));

        Assert.Equal("Chairman", chairman.EvaluationType);
        Assert.Equal("Reviewer", reviewer.EvaluationType);
        Assert.Equal("Supervisor", supervisor.EvaluationType);
        Assert.Equal(3, await context.Grades.CountAsync());
    }

    [Fact]
    public async Task CreateGradeAsync_ShouldRejectDuplicateGradeForSameStudentAndRole()
    {
        var admin = MockUser(Guid.NewGuid(), "Admin");
        await using var context = CreateDbContext(admin);
        var seed = await SeedDataAsync(context);
        var supervisor = new GradingService(context, MockUser(seed.SupervisorId, "Lecturer"));
        await supervisor.CreateGradeAsync(ManualRequest(seed.RegistrationId, 80));

        await Assert.ThrowsAsync<InvalidOperationException>(() =>
            supervisor.CreateGradeAsync(ManualRequest(seed.RegistrationId, 90)));
    }

    [Fact]
    public async Task UpdateGradeAsync_ShouldRejectChangesAfterEvaluatorLocksTheirOwnGrade()
    {
        var admin = MockUser(Guid.NewGuid(), "Admin");
        await using var context = CreateDbContext(admin);
        var seed = await SeedDataAsync(context);
        var supervisor = new GradingService(context, MockUser(seed.SupervisorId, "Lecturer"));
        var grade = await supervisor.CreateGradeAsync(ManualRequest(seed.RegistrationId, 80));
        var locked = await supervisor.LockGradeAsync(grade.Id);
        Assert.True(locked.IsLocked);

        await Assert.ThrowsAsync<InvalidOperationException>(() => supervisor.UpdateGradeAsync(grade.Id,
            new UpdateGradeRequest { ManualTotalScore = 90 }));
    }

    [Fact]
    public async Task DeleteGradeAsync_ShouldRejectDeletionAfterEvaluatorLocksTheirOwnGrade()
    {
        var admin = MockUser(Guid.NewGuid(), "Admin");
        await using var context = CreateDbContext(admin);
        var seed = await SeedDataAsync(context);
        var supervisor = new GradingService(context, MockUser(seed.SupervisorId, "Lecturer"));
        var grade = await supervisor.CreateGradeAsync(ManualRequest(seed.RegistrationId, 75));
        await supervisor.LockGradeAsync(grade.Id);

        await Assert.ThrowsAsync<InvalidOperationException>(() => supervisor.DeleteGradeAsync(grade.Id));
    }

    [Fact]
    public async Task LockGradeAsync_ShouldOnlyAllowTheEvaluatorWhoCreatedTheGrade()
    {
        var admin = MockUser(Guid.NewGuid(), "Admin");
        await using var context = CreateDbContext(admin);
        var seed = await SeedDataAsync(context);
        var supervisor = new GradingService(context, MockUser(seed.SupervisorId, "Lecturer"));
        var grade = await supervisor.CreateGradeAsync(ManualRequest(seed.RegistrationId, 80));
        var otherLecturer = new GradingService(context, MockUser(seed.ReviewerId, "Lecturer"));

        await Assert.ThrowsAsync<UnauthorizedAccessException>(() => otherLecturer.LockGradeAsync(grade.Id));
        Assert.False((await context.Grades.SingleAsync(g => g.Id == grade.Id)).IsLocked);
        Assert.True((await supervisor.LockGradeAsync(grade.Id)).IsLocked);
    }

    [Fact]
    public async Task Admin_ShouldLockTheFinalStudentResultOnlyAfterAllThreeEvaluatorGradesAreLocked()
    {
        var adminId = Guid.NewGuid();
        await using var context = CreateDbContext(MockUser(adminId, "Admin"));
        var seed = await SeedDataAsync(context);
        var graders = new[]
        {
            (seed.SupervisorId, "Supervisor", 90d),
            (seed.ChairmanId, "Chairman", 80d),
            (seed.ReviewerId, "Reviewer", 70d)
        };
        foreach (var (lecturerId, _, score) in graders)
        {
            var service = new GradingService(context, MockUser(lecturerId, "Lecturer"));
            var grade = await service.CreateGradeAsync(ManualRequest(seed.RegistrationId, score));
            await service.LockGradeAsync(grade.Id);
        }

        var admin = new GradingService(context, MockUser(adminId, "Admin"));
        var finalResult = await admin.LockFinalResultAsync(seed.RegistrationId, seed.StudentId);
        Assert.True(finalResult.IsFinalLocked);
        Assert.Equal(80d, finalResult.FinalScore);
        Assert.Equal("Pass", finalResult.ResultStatus);
    }

    [Fact]
    public async Task GenerateStudentGradeReportPdfAsync_ShouldRequirePublishedResultAndUse100PointScale()
    {
        var adminId = Guid.NewGuid();
        await using var context = CreateDbContext(MockUser(adminId, "Admin"));
        var seed = await SeedDataAsync(context);
        var stats = new StatisticsService(context, TimeProvider.System);

        await Assert.ThrowsAsync<KeyNotFoundException>(() => stats.GenerateStudentGradeReportPdfAsync(seed.StudentId));

        foreach (var (lecturerId, score) in new[]
        {
            (seed.SupervisorId, 90d), (seed.ChairmanId, 80d), (seed.ReviewerId, 70d)
        })
        {
            var service = new GradingService(context, MockUser(lecturerId, "Lecturer"));
            var grade = await service.CreateGradeAsync(ManualRequest(seed.RegistrationId, score));
            await service.LockGradeAsync(grade.Id);
        }

        var admin = new GradingService(context, MockUser(adminId, "Admin"));
        await admin.LockFinalResultAsync(seed.RegistrationId, seed.StudentId);
        var pdfBytes = await stats.GenerateStudentGradeReportPdfAsync(seed.StudentId);

        Assert.True(pdfBytes.Length > 100);
        Assert.Equal((byte)'%', pdfBytes[0]);
        Assert.Equal((byte)'P', pdfBytes[1]);
        Assert.Equal((byte)'D', pdfBytes[2]);
        Assert.Equal((byte)'F', pdfBytes[3]);
    }
}
