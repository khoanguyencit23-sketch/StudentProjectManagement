using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;
using Moq;
using StudentProjectManagement.Data;
using StudentProjectManagement.DTOs.Grading;
using StudentProjectManagement.Models;
using StudentProjectManagement.Services;
using StudentProjectManagement.Services.Interfaces;

namespace StudentProjectManagement.UnitTests.Grading;

public sealed class GradingBusinessRuleTests
{
    private sealed record Seed(
        Guid SupervisorId,
        Guid ChairmanId,
        Guid ReviewerId,
        Guid StudentId,
        Guid TopicId,
        Guid RegistrationId,
        Guid CommitteeId,
        Guid CriteriaId);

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

    private static async Task<Seed> SeedAsync(ApplicationDbContext db)
    {
        var supervisorId = Guid.NewGuid();
        var chairmanId = Guid.NewGuid();
        var reviewerId = Guid.NewGuid();
        var studentId = Guid.NewGuid();

        db.Users.AddRange(
            new User { Id = supervisorId, FullName = "Supervisor One", Email = "supervisor@example.test", PasswordHash = "hash" },
            new User { Id = chairmanId, FullName = "Chairman One", Email = "chairman@example.test", PasswordHash = "hash" },
            new User { Id = reviewerId, FullName = "Reviewer One", Email = "reviewer@example.test", PasswordHash = "hash" },
            new User { Id = studentId, FullName = "Student One", Email = "student@example.test", PasswordHash = "hash" });

        var topic = new Topic
        {
            Id = Guid.NewGuid(),
            Title = "AI Capstone",
            Description = "AI project",
            Major = "Computer Science",
            Domain = "Artificial Intelligence",
            MaxSlots = 2,
            CurrentSlots = 1,
            Status = TopicStatus.Assigned,
            SupervisorId = supervisorId
        };
        db.Topics.Add(topic);

        var registration = new TopicRegistration
        {
            Id = Guid.NewGuid(),
            TopicId = topic.Id,
            StudentId = studentId,
            Status = RegistrationStatus.Approved,
            ProposalUrl = "https://example.test/proposal"
        };
        db.TopicRegistrations.Add(registration);

        var committee = new DefenseCommittee
        {
            Id = Guid.NewGuid(),
            Name = "Final Defense Committee",
            DefenseDate = DateTimeOffset.UtcNow.AddDays(7),
            Location = "Hall A"
        };
        db.DefenseCommittees.Add(committee);
        db.CommitteeMembers.AddRange(
            new CommitteeMember { Id = Guid.NewGuid(), CommitteeId = committee.Id, LecturerId = chairmanId, MemberRole = "Chairman" },
            new CommitteeMember { Id = Guid.NewGuid(), CommitteeId = committee.Id, LecturerId = reviewerId, MemberRole = "Reviewer" });
        db.DefenseSlots.Add(new DefenseSlot
        {
            Id = Guid.NewGuid(),
            CommitteeId = committee.Id,
            TopicRegistrationId = registration.Id,
            ScheduledTime = DateTimeOffset.UtcNow.AddDays(7),
            Room = "A101",
            Status = "Scheduled"
        });

        var criteria = new EvaluationCriteria
        {
            Id = Guid.NewGuid(),
            Name = "Implementation",
            Description = "Code quality and implementation",
            MaxScore = 10,
            Weight = 100
        };
        db.EvaluationCriteria.Add(criteria);
        await db.SaveChangesAsync();

        return new Seed(
            supervisorId,
            chairmanId,
            reviewerId,
            studentId,
            topic.Id,
            registration.Id,
            committee.Id,
            criteria.Id);
    }

    private static CreateGradeRequest ManualRequest(Guid registrationId, double score) => new()
    {
        TopicRegistrationId = registrationId,
        ManualTotalScore = score,
        Comment = "Evaluation comment"
    };

    [Fact]
    public async Task CreateGradeAsync_ShouldRejectManualScoreOutsideZeroToOneHundred()
    {
        await using var db = CreateDbContext(MockUser(Guid.NewGuid(), "Admin"));
        var seed = await SeedAsync(db);
        var service = new GradingService(db, MockUser(seed.SupervisorId, "Lecturer"));

        await Assert.ThrowsAsync<ArgumentException>(() =>
            service.CreateGradeAsync(ManualRequest(seed.RegistrationId, 100.01)));

        await Assert.ThrowsAsync<ArgumentException>(() =>
            service.CreateGradeAsync(ManualRequest(seed.RegistrationId, -0.1)));

        Assert.Empty(await db.Grades.ToListAsync());
    }

    [Fact]
    public async Task CreateGradeAsync_ShouldRejectNegativeDetailScore()
    {
        await using var db = CreateDbContext(MockUser(Guid.NewGuid(), "Admin"));
        var seed = await SeedAsync(db);
        var service = new GradingService(db, MockUser(seed.SupervisorId, "Lecturer"));

        await Assert.ThrowsAsync<ArgumentException>(() =>
            service.CreateGradeAsync(new CreateGradeRequest
            {
                TopicRegistrationId = seed.RegistrationId,
                Details = new List<GradeDetailRequest>
                {
                    new() { CriteriaId = seed.CriteriaId, Score = -1 }
                }
            }));

        Assert.Empty(await db.Grades.ToListAsync());
    }

    [Fact]
    public async Task CreateGradeAsync_ShouldRejectCriterionBasedScoring()
    {
        await using var db = CreateDbContext(MockUser(Guid.NewGuid(), "Admin"));
        var seed = await SeedAsync(db);
        var service = new GradingService(db, MockUser(seed.SupervisorId, "Lecturer"));

        await Assert.ThrowsAsync<ArgumentException>(() =>
            service.CreateGradeAsync(new CreateGradeRequest
            {
                TopicRegistrationId = seed.RegistrationId,
                Details = new List<GradeDetailRequest>
                {
                    new() { CriteriaId = seed.CriteriaId, Score = 8 },
                    new() { CriteriaId = seed.CriteriaId, Score = 9 }
                }
            }));

        Assert.Empty(await db.Grades.ToListAsync());
    }

    [Fact]
    public async Task CreateGradeAsync_ShouldDeriveChairmanAndReviewerFromCommitteeAssignments()
    {
        await using var db = CreateDbContext(MockUser(Guid.NewGuid(), "Admin"));
        var seed = await SeedAsync(db);

        var chairmanService = new GradingService(db, MockUser(seed.ChairmanId, "Lecturer"));
        var chairman = await chairmanService.CreateGradeAsync(ManualRequest(seed.RegistrationId, 85));

        var reviewerService = new GradingService(db, MockUser(seed.ReviewerId, "Lecturer"));
        var reviewer = await reviewerService.CreateGradeAsync(ManualRequest(seed.RegistrationId, 95));

        Assert.Equal("Chairman", chairman.EvaluationType);
        Assert.Equal("Reviewer", reviewer.EvaluationType);
        Assert.Equal(seed.ChairmanId, chairman.GradedBy);
        Assert.Equal(seed.ReviewerId, reviewer.GradedBy);
        Assert.Equal(seed.StudentId, chairman.StudentId);
        Assert.Equal(seed.StudentId, reviewer.StudentId);
        Assert.Equal(85, chairman.TotalScore);
        Assert.Equal(95, reviewer.TotalScore);
    }

    [Fact]
    public async Task CreateGradeAsync_ShouldNotAllowAdministratorToGrade()
    {
        await using var db = CreateDbContext(MockUser(Guid.NewGuid(), "Admin"));
        var seed = await SeedAsync(db);
        var adminService = new GradingService(db, MockUser(Guid.NewGuid(), "Admin"));

        await Assert.ThrowsAsync<UnauthorizedAccessException>(() =>
            adminService.CreateGradeAsync(ManualRequest(seed.RegistrationId, 85)));

        Assert.Empty(await db.Grades.ToListAsync());
    }

    [Fact]
    public async Task UpdateAndDeleteGradeAsync_ShouldOnlyAllowTheOriginalEvaluator()
    {
        await using var db = CreateDbContext(MockUser(Guid.NewGuid(), "Admin"));
        var seed = await SeedAsync(db);

        var supervisor = new GradingService(db, MockUser(seed.SupervisorId, "Lecturer"));
        var reviewer = new GradingService(db, MockUser(seed.ReviewerId, "Lecturer"));
        var grade = await supervisor.CreateGradeAsync(ManualRequest(seed.RegistrationId, 88));

        await Assert.ThrowsAsync<UnauthorizedAccessException>(() =>
            reviewer.UpdateGradeAsync(grade.Id, new UpdateGradeRequest
            {
                ManualTotalScore = 99
            }));
        await Assert.ThrowsAsync<UnauthorizedAccessException>(() =>
            reviewer.DeleteGradeAsync(grade.Id));

        var persisted = await db.Grades.AsNoTracking().SingleAsync(x => x.Id == grade.Id);
        Assert.Equal(88, persisted.TotalScore);
        Assert.Equal(seed.SupervisorId, persisted.GradedBy);
    }

    [Fact]
    public async Task GetMyGradesByTopicAsync_ShouldReturnOnlyTheCurrentLecturersGrades()
    {
        await using var db = CreateDbContext(MockUser(Guid.NewGuid(), "Admin"));
        var seed = await SeedAsync(db);
        var supervisor = new GradingService(db, MockUser(seed.SupervisorId, "Lecturer"));
        var reviewer = new GradingService(db, MockUser(seed.ReviewerId, "Lecturer"));

        await supervisor.CreateGradeAsync(ManualRequest(seed.RegistrationId, 85));
        await reviewer.CreateGradeAsync(ManualRequest(seed.RegistrationId, 95));

        var result = await reviewer.GetMyGradesByTopicAsync(seed.TopicId);

        var grade = Assert.Single(result);
        Assert.Equal(seed.ReviewerId, grade.GradedBy);
        Assert.Equal("Reviewer", grade.EvaluationType);
        Assert.Equal(seed.StudentId, grade.StudentId);
    }

    [Fact]
    public async Task GetFinalGradeByRegistrationAsync_ShouldRemainIncompleteUntilAllThreeGradesAreLocked()
    {
        await using var db = CreateDbContext(MockUser(Guid.NewGuid(), "Admin"));
        var seed = await SeedAsync(db);
        var adminId = Guid.NewGuid();
        var adminService = new GradingService(db, MockUser(adminId, "Admin"));

        var supervisorService = new GradingService(db, MockUser(seed.SupervisorId, "Lecturer"));
        var supervisor = await supervisorService.CreateGradeAsync(ManualRequest(seed.RegistrationId, 90));

        var chairmanService = new GradingService(db, MockUser(seed.ChairmanId, "Lecturer"));
        var chairman = await chairmanService.CreateGradeAsync(ManualRequest(seed.RegistrationId, 80));

        await adminService.LockGradeAsync(supervisor.Id);
        await adminService.LockGradeAsync(chairman.Id);

        var incomplete = await adminService.GetFinalGradeByRegistrationAsync(seed.RegistrationId);
        Assert.False(incomplete.IsComplete);
        Assert.Null(incomplete.FinalScore);
        Assert.Equal(90, incomplete.SupervisorScore);
        Assert.Equal(80, incomplete.ChairmanScore);
        Assert.Null(incomplete.ReviewerScore);

        var reviewerService = new GradingService(db, MockUser(seed.ReviewerId, "Lecturer"));
        var reviewer = await reviewerService.CreateGradeAsync(ManualRequest(seed.RegistrationId, 100));
        await adminService.LockGradeAsync(reviewer.Id);

        var complete = await adminService.GetFinalGradeByRegistrationAsync(seed.RegistrationId);
        Assert.True(complete.IsComplete);
        Assert.Equal(90, complete.FinalScore);
    }

    [Fact]
    public async Task GetGradeByRegistrationAsync_ShouldDenyStudentAccessToEvaluatorLevelDetails()
    {
        await using var db = CreateDbContext(MockUser(Guid.NewGuid(), "Admin"));
        var seed = await SeedAsync(db);
        var supervisor = new GradingService(db, MockUser(seed.SupervisorId, "Lecturer"));
        await supervisor.CreateGradeAsync(ManualRequest(seed.RegistrationId, 85));

        var student = new GradingService(db, MockUser(seed.StudentId, "Student"));

        await Assert.ThrowsAsync<UnauthorizedAccessException>(() =>
            student.GetGradeByRegistrationAsync(seed.RegistrationId));
    }

    [Fact]
    public async Task GetFinalGradeByRegistrationAsync_ShouldAllowStudentToViewOwnCompletedFinalResult()
    {
        await using var db = CreateDbContext(MockUser(Guid.NewGuid(), "Admin"));
        var seed = await SeedAsync(db);
        var admin = new GradingService(db, MockUser(Guid.NewGuid(), "Admin"));

        var supervisor = new GradingService(db, MockUser(seed.SupervisorId, "Lecturer"));
        var chairman = new GradingService(db, MockUser(seed.ChairmanId, "Lecturer"));
        var reviewer = new GradingService(db, MockUser(seed.ReviewerId, "Lecturer"));

        var supervisorGrade = await supervisor.CreateGradeAsync(ManualRequest(seed.RegistrationId, 80));
        var chairmanGrade = await chairman.CreateGradeAsync(ManualRequest(seed.RegistrationId, 90));
        var reviewerGrade = await reviewer.CreateGradeAsync(ManualRequest(seed.RegistrationId, 100));
        await admin.LockGradeAsync(supervisorGrade.Id);
        await admin.LockGradeAsync(chairmanGrade.Id);
        await admin.LockGradeAsync(reviewerGrade.Id);

        var student = new GradingService(db, MockUser(seed.StudentId, "Student"));
        var result = await student.GetFinalGradeByRegistrationAsync(seed.RegistrationId);

        Assert.True(result.IsComplete);
        Assert.Equal(90d, result.FinalScore);
    }

    [Fact]
    public async Task GetFinalGradeByRegistrationAsync_ShouldDenyStudentWhoDoesNotOwnRegistration()
    {
        await using var db = CreateDbContext(MockUser(Guid.NewGuid(), "Admin"));
        var seed = await SeedAsync(db);
        var otherStudentId = Guid.NewGuid();
        db.Users.Add(new User
        {
            Id = otherStudentId,
            FullName = "Other Student",
            Email = "other-student@example.test",
            PasswordHash = "hash"
        });
        await db.SaveChangesAsync();

        var service = new GradingService(db, MockUser(otherStudentId, "Student"));

        await Assert.ThrowsAsync<UnauthorizedAccessException>(() =>
            service.GetFinalGradeByRegistrationAsync(seed.RegistrationId));
    }

    [Fact]
    public async Task UpdateGradeAsync_ShouldRejectScoreAboveOneHundred_AndPreserveExistingScore()
    {
        await using var db = CreateDbContext(MockUser(Guid.NewGuid(), "Admin"));
        var seed = await SeedAsync(db);
        var supervisorService = new GradingService(db, MockUser(seed.SupervisorId, "Lecturer"));
        var grade = await supervisorService.CreateGradeAsync(ManualRequest(seed.RegistrationId, 82));

        await Assert.ThrowsAsync<ArgumentException>(() =>
            supervisorService.UpdateGradeAsync(grade.Id, new UpdateGradeRequest
            {
                ManualTotalScore = 100.01,
                Comment = "Invalid replacement"
            }));

        var persisted = await db.Grades.AsNoTracking().SingleAsync(x => x.Id == grade.Id);
        Assert.Equal(82, persisted.TotalScore);
        Assert.Equal(seed.StudentId, persisted.StudentId);
    }

    [Fact]
    public async Task CreateGradeAsync_ShouldRejectUnknownEvaluationCriteria()
    {
        await using var db = CreateDbContext(MockUser(Guid.NewGuid(), "Admin"));
        var seed = await SeedAsync(db);
        var service = new GradingService(db, MockUser(seed.SupervisorId, "Lecturer"));

        await Assert.ThrowsAsync<ArgumentException>(() =>
            service.CreateGradeAsync(new CreateGradeRequest
            {
                TopicRegistrationId = seed.RegistrationId,
                Details = new List<GradeDetailRequest>
                {
                    new() { CriteriaId = Guid.NewGuid(), Score = 50 }
                }
            }));

        Assert.Empty(await db.Grades.ToListAsync());
    }

    [Fact]
    public async Task CreateGradeAsync_ShouldRejectWeightedCriteriaScoring()
    {
        await using var db = CreateDbContext(MockUser(Guid.NewGuid(), "Admin"));
        var seed = await SeedAsync(db);
        var service = new GradingService(db, MockUser(seed.SupervisorId, "Lecturer"));

        await Assert.ThrowsAsync<ArgumentException>(() =>
            service.CreateGradeAsync(new CreateGradeRequest
            {
                TopicRegistrationId = seed.RegistrationId,
                Details = new List<GradeDetailRequest>
                {
                    new() { CriteriaId = seed.CriteriaId, Score = 85 }
                }
            }));

        Assert.Empty(await db.Grades.ToListAsync());
    }

    [Fact]
    public async Task CreateEvaluationCriteriaAsync_ShouldRejectInvalidMaxScoreOrWeight()
    {
        await using var db = CreateDbContext(MockUser(Guid.NewGuid(), "Admin"));
        var adminService = new GradingService(db, MockUser(Guid.NewGuid(), "Admin"));

        await Assert.ThrowsAsync<ArgumentException>(() =>
            adminService.CreateCriteriaAsync(new CreateEvaluationCriteriaRequest
            {
                Name = "Invalid max score",
                MaxScore = 0,
                Weight = 50
            }));

        await Assert.ThrowsAsync<ArgumentException>(() =>
            adminService.CreateCriteriaAsync(new CreateEvaluationCriteriaRequest
            {
                Name = "Invalid weight",
                MaxScore = 10,
                Weight = 0
            }));

        Assert.Empty(await db.EvaluationCriteria.ToListAsync());
    }
}
