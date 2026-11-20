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

    private static async Task<(Guid SupervisorId, Guid CouncilMemberId, Guid StudentId, Guid TopicId, Guid RegistrationId, Guid CriteriaId)> SeedDataAsync(ApplicationDbContext context)
    {
        var supervisorId = Guid.NewGuid();
        var councilMemberId = Guid.NewGuid();
        var studentId = Guid.NewGuid();

        context.Users.Add(new User { Id = supervisorId, FullName = "Dr. Supervisor", Email = "sup@spm.local", PasswordHash = "hash" });
        context.Users.Add(new User { Id = councilMemberId, FullName = "Dr. Council", Email = "council@spm.local", PasswordHash = "hash" });
        context.Users.Add(new User { Id = studentId, FullName = "Student One", Email = "student1@spm.local", PasswordHash = "hash" });

        var topic = new Topic
        {
            Id = Guid.NewGuid(),
            Title = "AI Capstone Project",
            Description = "A capstone project on AI",
            Major = "Computer Science",
            MaxSlots = 2,
            CurrentSlots = 1,
            Status = TopicStatus.Assigned,
            SupervisorId = supervisorId
        };
        context.Topics.Add(topic);

        var registration = new TopicRegistration
        {
            Id = Guid.NewGuid(),
            TopicId = topic.Id,
            StudentId = studentId,
            Status = RegistrationStatus.Approved,
            ProposalUrl = "https://example.com/proposal"
        };
        context.TopicRegistrations.Add(registration);

        // Add defense committee with councilMemberId
        var committee = new DefenseCommittee
        {
            Id = Guid.NewGuid(),
            Name = "Capstone Committee 01",
            DefenseDate = DateTimeOffset.UtcNow.AddDays(7),
            Location = "Hall A"
        };
        context.DefenseCommittees.Add(committee);

        context.CommitteeMembers.Add(new CommitteeMember
        {
            Id = Guid.NewGuid(),
            CommitteeId = committee.Id,
            LecturerId = councilMemberId,
            MemberRole = "Member"
        });

        context.DefenseSlots.Add(new DefenseSlot
        {
            Id = Guid.NewGuid(),
            CommitteeId = committee.Id,
            TopicRegistrationId = registration.Id,
            ScheduledTime = DateTimeOffset.UtcNow.AddDays(7),
            Room = "101",
            Status = "Scheduled"
        });

        var criteria = new EvaluationCriteria
        {
            Id = Guid.NewGuid(),
            Name = "Implementation",
            Description = "Code quality and working demo",
            MaxScore = 10,
            Weight = 1.0
        };
        context.EvaluationCriteria.Add(criteria);

        await context.SaveChangesAsync();
        return (supervisorId, councilMemberId, studentId, topic.Id, registration.Id, criteria.Id);
    }

    [Fact]
    public async Task CreateGradeAsync_ShouldSucceed_WhenSupervisorGradesWithDetails()
    {
        var adminUser = MockUser(Guid.NewGuid(), "Admin");
        await using var context = CreateDbContext(adminUser);
        var seed = await SeedDataAsync(context);

        var supervisorUser = MockUser(seed.SupervisorId, "Lecturer");
        var gradingService = new GradingService(context, supervisorUser);

        var request = new CreateGradeRequest
        {
            TopicRegistrationId = seed.RegistrationId,
            Comment = "Excellent work!",
            Details = new List<GradeDetailRequest>
            {
                new() { CriteriaId = seed.CriteriaId, Score = 9.0, Comment = "Very clean code" }
            }
        };

        var result = await gradingService.CreateGradeAsync(request);

        Assert.NotNull(result);
        Assert.Equal(9.0, result.TotalScore);
        Assert.Equal("Supervisor", result.EvaluationType);
        Assert.False(result.IsLocked);
        Assert.Equal("A", result.LetterGrade);
        Assert.True(result.IsPassed);
    }

    [Fact]
    public async Task CreateGradeAsync_ShouldAllowBothSupervisorAndCouncilMemberToGradeSameStudent()
    {
        var adminUser = MockUser(Guid.NewGuid(), "Admin");
        await using var context = CreateDbContext(adminUser);
        var seed = await SeedDataAsync(context);

        // 1. Supervisor grades
        var supervisorService = new GradingService(context, MockUser(seed.SupervisorId, "Lecturer"));
        var supervisorGrade = await supervisorService.CreateGradeAsync(new CreateGradeRequest
        {
            TopicRegistrationId = seed.RegistrationId,
            ManualTotalScore = 8.5,
            Comment = "Supervisor evaluation"
        });

        Assert.Equal("Supervisor", supervisorGrade.EvaluationType);

        // 2. Council member grades same student & registration
        var councilService = new GradingService(context, MockUser(seed.CouncilMemberId, "Lecturer"));
        var councilGrade = await councilService.CreateGradeAsync(new CreateGradeRequest
        {
            TopicRegistrationId = seed.RegistrationId,
            ManualTotalScore = 8.0,
            Comment = "Council member evaluation"
        });

        Assert.Equal("CouncilMember", councilGrade.EvaluationType);

        // Both grades should exist in DB for the same registration
        var grades = await context.Grades.Where(g => g.TopicRegistrationId == seed.RegistrationId).ToListAsync();
        Assert.Equal(2, grades.Count);
    }

    [Fact]
    public async Task CreateGradeAsync_ShouldThrowInvalidOperationException_WhenSameEvaluatorGradesTwice()
    {
        var adminUser = MockUser(Guid.NewGuid(), "Admin");
        await using var context = CreateDbContext(adminUser);
        var seed = await SeedDataAsync(context);

        var supervisorService = new GradingService(context, MockUser(seed.SupervisorId, "Lecturer"));
        await supervisorService.CreateGradeAsync(new CreateGradeRequest
        {
            TopicRegistrationId = seed.RegistrationId,
            ManualTotalScore = 8.0
        });

        // Grading again by same supervisor should throw
        await Assert.ThrowsAsync<InvalidOperationException>(() => supervisorService.CreateGradeAsync(new CreateGradeRequest
        {
            TopicRegistrationId = seed.RegistrationId,
            ManualTotalScore = 9.0
        }));
    }

    [Fact]
    public async Task UpdateGradeAsync_ShouldThrowInvalidOperationException_WhenGradeIsLocked()
    {
        var adminUser = MockUser(Guid.NewGuid(), "Admin");
        await using var context = CreateDbContext(adminUser);
        var seed = await SeedDataAsync(context);

        var supervisorService = new GradingService(context, MockUser(seed.SupervisorId, "Lecturer"));
        var grade = await supervisorService.CreateGradeAsync(new CreateGradeRequest
        {
            TopicRegistrationId = seed.RegistrationId,
            ManualTotalScore = 8.0
        });

        // Admin locks the grade
        var adminService = new GradingService(context, adminUser);
        var lockedGrade = await adminService.LockGradeAsync(grade.Id);
        Assert.True(lockedGrade.IsLocked);

        // Supervisor tries to update locked grade -> throws
        await Assert.ThrowsAsync<InvalidOperationException>(() => supervisorService.UpdateGradeAsync(grade.Id, new UpdateGradeRequest
        {
            ManualTotalScore = 9.0
        }));
    }

    [Fact]
    public async Task DeleteGradeAsync_ShouldThrowInvalidOperationException_WhenGradeIsLocked()
    {
        var adminUser = MockUser(Guid.NewGuid(), "Admin");
        await using var context = CreateDbContext(adminUser);
        var seed = await SeedDataAsync(context);

        var supervisorService = new GradingService(context, MockUser(seed.SupervisorId, "Lecturer"));
        var grade = await supervisorService.CreateGradeAsync(new CreateGradeRequest
        {
            TopicRegistrationId = seed.RegistrationId,
            ManualTotalScore = 7.5
        });

        // Admin locks the grade
        var adminService = new GradingService(context, adminUser);
        await adminService.LockGradeAsync(grade.Id);

        // Deleting should throw
        await Assert.ThrowsAsync<InvalidOperationException>(() => supervisorService.DeleteGradeAsync(grade.Id));
    }

    [Fact]
    public async Task LockGradeAsync_ShouldThrowUnauthorizedAccessException_WhenNotAdmin()
    {
        var adminUser = MockUser(Guid.NewGuid(), "Admin");
        await using var context = CreateDbContext(adminUser);
        var seed = await SeedDataAsync(context);

        var supervisorUser = MockUser(seed.SupervisorId, "Lecturer");
        var supervisorService = new GradingService(context, supervisorUser);
        var grade = await supervisorService.CreateGradeAsync(new CreateGradeRequest
        {
            TopicRegistrationId = seed.RegistrationId,
            ManualTotalScore = 8.0
        });

        // Lecturer tries to lock grade -> throws UnauthorizedAccessException
        await Assert.ThrowsAsync<UnauthorizedAccessException>(() => supervisorService.LockGradeAsync(grade.Id));
    }

    [Fact]
    public async Task GenerateStudentGradeReportPdfAsync_ShouldGenerateValidPdf_WhenAllRequiredGradesAreLocked()
    {
        var adminUser = MockUser(Guid.NewGuid(), "Admin");
        await using var context = CreateDbContext(adminUser);
        var seed = await SeedDataAsync(context);

        // The final report is available only after Supervisor, Chairman and Reviewer
        // evaluations all exist and have been locked by an administrator.
        var committee = await context.DefenseCommittees
            .Include(c => c.Members)
            .SingleAsync();

        var reviewerId = Guid.NewGuid();
        context.Users.Add(new User
        {
            Id = reviewerId,
            FullName = "Dr. Reviewer",
            Email = "reviewer@spm.local",
            PasswordHash = "hash"
        });
        context.CommitteeMembers.Add(new CommitteeMember
        {
            Id = Guid.NewGuid(),
            CommitteeId = committee.Id,
            LecturerId = seed.CouncilMemberId,
            MemberRole = "Chairman"
        });
        context.CommitteeMembers.Add(new CommitteeMember
        {
            Id = Guid.NewGuid(),
            CommitteeId = committee.Id,
            LecturerId = reviewerId,
            MemberRole = "Reviewer"
        });
        await context.SaveChangesAsync();

        var supervisorService = new GradingService(context, MockUser(seed.SupervisorId, "Lecturer"));
        var supervisorGrade = await supervisorService.CreateGradeAsync(new CreateGradeRequest
        {
            TopicRegistrationId = seed.RegistrationId,
            Comment = "Supervisor evaluation",
            Details = new List<GradeDetailRequest>
            {
                new() { CriteriaId = seed.CriteriaId, Score = 9.5 }
            }
        });

        var chairmanService = new GradingService(context, MockUser(seed.CouncilMemberId, "Lecturer"));
        var chairmanGrade = await chairmanService.CreateGradeAsync(new CreateGradeRequest
        {
            TopicRegistrationId = seed.RegistrationId,
            Comment = "Chairman evaluation",
            ManualTotalScore = 9.0
        });

        var reviewerService = new GradingService(context, MockUser(reviewerId, "Lecturer"));
        var reviewerGrade = await reviewerService.CreateGradeAsync(new CreateGradeRequest
        {
            TopicRegistrationId = seed.RegistrationId,
            Comment = "Reviewer evaluation",
            ManualTotalScore = 8.5
        });

        var adminService = new GradingService(context, adminUser);
        await adminService.LockGradeAsync(supervisorGrade.Id);
        await adminService.LockGradeAsync(chairmanGrade.Id);
        await adminService.LockGradeAsync(reviewerGrade.Id);

        var finalGrade = await adminService.GetFinalGradeByRegistrationAsync(seed.RegistrationId);
        Assert.True(finalGrade.IsComplete);
        Assert.Equal(9.0, finalGrade.FinalScore);

        var statisticsService = new StatisticsService(context, TimeProvider.System);
        var pdfBytes = await statisticsService.GenerateStudentGradeReportPdfAsync(seed.StudentId);

        Assert.NotNull(pdfBytes);
        Assert.NotEmpty(pdfBytes);
        // PDF magic bytes start with %PDF
        Assert.True(pdfBytes.Length > 100);
        Assert.Equal((byte)'%', pdfBytes[0]);
        Assert.Equal((byte)'P', pdfBytes[1]);
        Assert.Equal((byte)'D', pdfBytes[2]);
        Assert.Equal((byte)'F', pdfBytes[3]);
    }
}
